using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;
using Microsoft.Win32.SafeHandles;

namespace BasiliskBattery.Module
{
    /// <summary>
    /// Reads battery (07/80) and charging (07/84) from the mouse; the same transport as src/device.cpp. It never writes
    /// a setting. One thread at a time; every transfer gives up after 750 ms or as soon as <c>stop</c> is set.
    /// </summary>
    internal sealed class RazerMouse
    {
        private const int Attempts = 2;
        private const int TransferTimeout = 750;
        private const int ErrorIoPending = 997;
        private const int ErrorInvalidData = 13;
        private const int ErrorTimeout = 1460;
        private const int ErrorAborted = 995;
        private const uint SetFeature = 0xB0191;
        private const uint GetFeature = 0xB0192;

        private string _path;
        private ushort _pid;

        /// <summary>Forgets the device, so the next read looks for it again (a cable was plugged, the PC woke up).</summary>
        public void Reset() => _path = null;

        public Reading Read(WaitHandle stop)
        {
            if (_path != null)
            {
                Reading known = ReadPath(_path, _pid, stop);
                if (known.Status == ReadStatus.Ok)
                {
                    return known;
                }
                Reset();
            }

            bool found = false;
            int error = 0;
            ushort seen = 0;
            List<Candidate> candidates = FindCandidates(ref found, ref seen);
            // The cable first: with it plugged, the receiver may still be there but no longer speaks for the mouse.
            candidates.Sort((a, b) => Protocol.Wired(b.Pid).CompareTo(Protocol.Wired(a.Pid)));
            foreach (Candidate candidate in candidates)
            {
                if (stop.WaitOne(0))
                {
                    break;
                }
                Reading reading = ReadPath(candidate.Path, candidate.Pid, stop);
                if (reading.Status == ReadStatus.Ok)
                {
                    _path = candidate.Path;
                    _pid = candidate.Pid;
                    return reading;
                }
                error = reading.Error;
            }
            return new Reading(found ? ReadStatus.NoAnswer : ReadStatus.NotFound, pid: seen, error: error);
        }

        private static Reading ReadPath(string path, ushort pid, WaitHandle stop)
        {
            using (SafeFileHandle handle = Open(path))
            {
                if (handle.IsInvalid)
                {
                    return new Reading(ReadStatus.NoAnswer, pid: pid, error: Marshal.GetLastWin32Error());
                }
                if (!Query(handle, Protocol.Battery, stop, out byte raw, out int error))
                {
                    return new Reading(ReadStatus.NoAnswer, pid: pid, error: error);
                }
                bool? charging = null;
                if (Query(handle, Protocol.Charging, stop, out byte state, out _) && state <= 1)
                {
                    charging = state == 1;
                }
                return new Reading(ReadStatus.Ok, Protocol.Percent(raw), charging, pid);
            }
        }

        private static bool Query(SafeFileHandle handle, byte command, WaitHandle stop, out byte value, out int error)
        {
            value = 0;
            error = ErrorInvalidData;
            for (int attempt = 0; attempt < Attempts; attempt++)
            {
                byte[] packet = Protocol.Request(command);
                if (!Transfer(handle, SetFeature, packet, stop, out error)) return false;
                if (stop.WaitOne(60)) { error = ErrorAborted; return false; }
                Array.Clear(packet, 0, packet.Length);
                if (!Transfer(handle, GetFeature, packet, stop, out error)) return false;
                if (Protocol.Valid(packet, command))
                {
                    value = packet[10];
                    return true;
                }
                // Busy, stale or someone else's answer (Synapse, the standalone app): one retry.
                error = ErrorInvalidData;
                if (stop.WaitOne(100)) { error = ErrorAborted; return false; }
            }
            return false;
        }

        private static bool Transfer(SafeFileHandle handle, uint code, byte[] packet, WaitHandle stop, out int error)
        {
            IntPtr buffer = Marshal.AllocHGlobal(Protocol.ReportSize);
            IntPtr overlapped = Marshal.AllocHGlobal(Marshal.SizeOf(typeof(NativeOverlapped)));
            try
            {
                using (var done = new ManualResetEvent(false))
                {
                    Marshal.Copy(packet, 0, buffer, packet.Length);
                    var native = new NativeOverlapped { EventHandle = done.SafeWaitHandle.DangerousGetHandle() };
                    Marshal.StructureToPtr(native, overlapped, false);
                    error = 0;
                    bool ok = DeviceIoControl(handle, code, buffer, Protocol.ReportSize, buffer, Protocol.ReportSize, out int transferred, overlapped);
                    if (!ok)
                    {
                        error = Marshal.GetLastWin32Error();
                        if (error == ErrorIoPending)
                        {
                            int wait = WaitHandle.WaitAny(new[] { done, stop }, TransferTimeout);
                            if (wait == 0)
                            {
                                ok = GetOverlappedResult(handle, overlapped, out transferred, false);
                                error = ok ? 0 : Marshal.GetLastWin32Error();
                            }
                            else
                            {
                                error = wait == WaitHandle.WaitTimeout ? ErrorTimeout : ErrorAborted;
                                CancelIoEx(handle, overlapped);
                                // The driver owns both blocks until the cancellation completes: wait before freeing them.
                                GetOverlappedResult(handle, overlapped, out transferred, true);
                            }
                        }
                    }
                    if (!ok)
                    {
                        return false;
                    }
                    Marshal.Copy(buffer, packet, 0, packet.Length);
                    // SET_FEATURE reports no output count; GET_FEATURE must bring the whole payload.
                    if (code == GetFeature && !Protocol.FeatureLength(transferred, packet[0]))
                    {
                        error = ErrorInvalidData;
                        return false;
                    }
                    error = 0;
                    return true;
                }
            }
            finally
            {
                Marshal.FreeHGlobal(overlapped);
                Marshal.FreeHGlobal(buffer);
            }
        }

        private struct Candidate
        {
            public string Path;
            public ushort Pid;
        }

        private static List<Candidate> FindCandidates(ref bool found, ref ushort seen)
        {
            var result = new List<Candidate>();
            HidD_GetHidGuid(out Guid guid);
            IntPtr devices = SetupDiGetClassDevs(ref guid, IntPtr.Zero, IntPtr.Zero, 0x12); // PRESENT | DEVICEINTERFACE
            if (devices == new IntPtr(-1))
            {
                return result;
            }
            const int detailSize = 4096;
            IntPtr detail = Marshal.AllocHGlobal(detailSize);
            try
            {
                for (int i = 0; ; i++)
                {
                    var data = new InterfaceData { Size = Marshal.SizeOf(typeof(InterfaceData)) };
                    if (!SetupDiEnumDeviceInterfaces(devices, IntPtr.Zero, ref guid, i, ref data)) break;
                    Marshal.WriteInt32(detail, IntPtr.Size == 8 ? 8 : 6);
                    if (!SetupDiGetDeviceInterfaceDetail(devices, ref data, detail, detailSize, IntPtr.Zero, IntPtr.Zero)) continue;
                    string path = Marshal.PtrToStringUni(detail + 4);
                    // The path names the vendor: other devices are never opened.
                    if (path == null || path.IndexOf("vid_1532", StringComparison.OrdinalIgnoreCase) < 0) continue;
                    using (SafeFileHandle handle = Open(path))
                    {
                        var attributes = new Attributes { Size = Marshal.SizeOf(typeof(Attributes)) };
                        if (handle.IsInvalid || !HidD_GetAttributes(handle, ref attributes) ||
                            attributes.VendorId != Protocol.VendorId || !Protocol.Supported(attributes.ProductId)) continue;
                        found = true;
                        seen = attributes.ProductId;
                        if (FeatureReportLength(handle) == Protocol.ReportSize)
                        {
                            result.Add(new Candidate { Path = path, Pid = attributes.ProductId });
                        }
                    }
                }
            }
            finally
            {
                Marshal.FreeHGlobal(detail);
                SetupDiDestroyDeviceInfoList(devices);
            }
            return result;
        }

        private static int FeatureReportLength(SafeFileHandle handle)
        {
            if (!HidD_GetPreparsedData(handle, out IntPtr data)) return 0;
            try
            {
                return HidP_GetCaps(data, out Caps caps) == 0x00110000 ? caps.FeatureLength : 0;
            }
            finally
            {
                HidD_FreePreparsedData(data);
            }
        }

        /// <summary>No access rights requested: Windows owns the mouse, and feature reports do not need them.</summary>
        private static SafeFileHandle Open(string path) => CreateFile(path, 0, 3, IntPtr.Zero, 3, 0x40000000, IntPtr.Zero);

        [StructLayout(LayoutKind.Sequential)]
        private struct InterfaceData { public int Size; public Guid Class; public int Flags; public IntPtr Reserved; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Attributes { public int Size; public ushort VendorId; public ushort ProductId; public ushort Version; }

        [StructLayout(LayoutKind.Sequential)]
        private struct Caps
        {
            public ushort Usage, UsagePage, InputLength, OutputLength, FeatureLength;
            [MarshalAs(UnmanagedType.ByValArray, SizeConst = 27)] public ushort[] Rest;
        }

        [DllImport("hid.dll")] private static extern void HidD_GetHidGuid(out Guid guid);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static extern bool HidD_GetAttributes(SafeFileHandle device, ref Attributes attributes);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static extern bool HidD_GetPreparsedData(SafeFileHandle device, out IntPtr data);
        [DllImport("hid.dll")] [return: MarshalAs(UnmanagedType.U1)] private static extern bool HidD_FreePreparsedData(IntPtr data);
        [DllImport("hid.dll")] private static extern int HidP_GetCaps(IntPtr data, out Caps caps);
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetClassDevsW")] private static extern IntPtr SetupDiGetClassDevs(ref Guid guid, IntPtr enumerator, IntPtr parent, int flags);
        [DllImport("setupapi.dll")] private static extern bool SetupDiEnumDeviceInterfaces(IntPtr set, IntPtr info, ref Guid guid, int index, ref InterfaceData data);
        [DllImport("setupapi.dll", EntryPoint = "SetupDiGetDeviceInterfaceDetailW")] private static extern bool SetupDiGetDeviceInterfaceDetail(IntPtr set, ref InterfaceData data, IntPtr detail, int size, IntPtr required, IntPtr info);
        [DllImport("setupapi.dll")] private static extern bool SetupDiDestroyDeviceInfoList(IntPtr set);
        [DllImport("kernel32.dll", EntryPoint = "CreateFileW", CharSet = CharSet.Unicode, SetLastError = true)] private static extern SafeFileHandle CreateFile(string path, uint access, uint share, IntPtr security, uint disposition, uint flags, IntPtr template);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool DeviceIoControl(SafeFileHandle device, uint code, IntPtr input, int inputSize, IntPtr output, int outputSize, out int returned, IntPtr overlapped);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool GetOverlappedResult(SafeFileHandle file, IntPtr overlapped, out int transferred, bool wait);
        [DllImport("kernel32.dll", SetLastError = true)] private static extern bool CancelIoEx(SafeFileHandle file, IntPtr overlapped);
    }
}
