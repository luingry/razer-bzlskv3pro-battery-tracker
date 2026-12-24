using System;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Interop;
using System.Windows.Threading;
using Microsoft.Win32;
using SwissTechKnife.Sdk;

namespace BasiliskBattery.Module
{
    /// <summary>
    /// Reads the mouse every 30 seconds, and right after a device is plugged or removed, the PC wakes up or the user asks.
    /// All device I/O happens on one background thread that sleeps in between; results reach the UI thread.
    /// </summary>
    internal sealed class MouseMonitor : IDisposable
    {
        private const int Interval = 30000;
        /// <summary>Plugging a cable raises a burst of events, before the device can answer: let it settle.</summary>
        private const int Settle = 600;
        private const int WmDeviceChange = 0x0219;

        private readonly Dispatcher _dispatcher;
        private readonly IModuleLog _log;
        private readonly Action<Reading> _apply;
        private readonly ManualResetEvent _stop = new ManualResetEvent(false);
        private readonly AutoResetEvent _wake = new AutoResetEvent(false);
        private volatile bool _devicesChanged;
        private Thread _thread;
        private HwndSource _window;
        private IntPtr _registration;

        public MouseMonitor(Dispatcher dispatcher, IModuleLog log, Action<Reading> apply)
        {
            _dispatcher = dispatcher;
            _log = log;
            _apply = apply;
        }

        /// <summary>UI thread.</summary>
        public void Start()
        {
            if (_thread != null)
            {
                return;
            }
            _window = new HwndSource(new HwndSourceParameters("BasiliskBattery.Devices") { ParentWindow = new IntPtr(-3), WindowStyle = 0 });
            _window.AddHook(OnMessage);
            var filter = new DeviceInterfaceFilter { Size = Marshal.SizeOf(typeof(DeviceInterfaceFilter)), Type = 5, Class = new Guid("4d1e55b2-f16f-11cf-88cb-001111000030") };
            _registration = RegisterDeviceNotification(_window.Handle, ref filter, 0);
            SystemEvents.PowerModeChanged += OnPowerModeChanged;
            _thread = new Thread(Work) { IsBackground = true, Name = "Basilisk battery" };
            _thread.Start();
        }

        public void Refresh()
        {
            _devicesChanged = true;
            _wake.Set();
        }

        /// <summary>UI thread. Returns once the thread is done with the device (a pending transfer is canceled).</summary>
        public void Dispose()
        {
            if (_thread == null)
            {
                return;
            }
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
            if (_registration != IntPtr.Zero)
            {
                UnregisterDeviceNotification(_registration);
                _registration = IntPtr.Zero;
            }
            _window.Dispose();
            _stop.Set();
            if (_thread.Join(2000))
            {
                _stop.Dispose();
                _wake.Dispose();
            }
            _thread = null;
        }

        private void Work()
        {
            var mouse = new RazerMouse();
            var signals = new WaitHandle[] { _stop, _wake };
            ReadStatus logged = ReadStatus.Searching;
            do
            {
                Reading reading;
                try
                {
                    if (_devicesChanged)
                    {
                        _devicesChanged = false;
                        mouse.Reset();
                    }
                    reading = mouse.Read(_stop);
                }
                catch (Exception ex)
                {
                    _log.Error("Could not read the mouse", ex);
                    reading = new Reading(ReadStatus.NoAnswer);
                }
                if (_stop.WaitOne(0))
                {
                    return;
                }
                if (reading.Status != logged)
                {
                    logged = reading.Status;
                    _log.Info(logged == ReadStatus.Ok
                        ? $"{Protocol.Model(reading.ProductId)} ({reading.ProductId:X4}): {reading.Percent}%, charging {reading.Charging?.ToString() ?? "unknown"}"
                        : $"{logged} (error {reading.Error})");
                }
                _dispatcher.BeginInvoke(new Action(() => _apply(reading)));
                if (WaitHandle.WaitAny(signals, Interval) == 1 && _stop.WaitOne(Settle))
                {
                    return;
                }
            }
            while (!_stop.WaitOne(0));
        }

        private IntPtr OnMessage(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            // Arrival or removal of a HID device.
            if (message == WmDeviceChange && ((int)wParam == 0x8000 || (int)wParam == 0x8004))
            {
                Refresh();
            }
            return IntPtr.Zero;
        }

        private void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.Resume)
            {
                try { Refresh(); }
                catch (ObjectDisposedException) { /* Stopped while the event was on its way. */ }
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct DeviceInterfaceFilter { public int Size; public int Type; public int Reserved; public Guid Class; public short Name; }

        [DllImport("user32.dll", EntryPoint = "RegisterDeviceNotificationW", SetLastError = true)]
        private static extern IntPtr RegisterDeviceNotification(IntPtr recipient, ref DeviceInterfaceFilter filter, int flags);

        [DllImport("user32.dll")]
        private static extern bool UnregisterDeviceNotification(IntPtr handle);
    }
}
