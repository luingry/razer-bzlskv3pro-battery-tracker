namespace BasiliskBattery.Module
{
    internal enum Tone { Unavailable, Low, Medium, High }

    /// <summary>Razer 90-byte feature reports; the same rules as src/protocol.h.</summary>
    internal static class Protocol
    {
        /// <summary>Windows report ID + 90-byte Razer payload.</summary>
        public const int ReportSize = 91;
        public const ushort VendorId = 0x1532;
        public const byte Battery = 0x80;
        public const byte Charging = 0x84;

        /// <summary>Some Windows HID drivers leave the zero report ID out of the byte count.</summary>
        public static bool FeatureLength(int bytes, byte reportId) => bytes == ReportSize || (reportId == 0 && bytes == ReportSize - 1);

        public static byte Checksum(byte[] packet)
        {
            byte crc = 0;
            for (int i = 3; i < 89; i++) crc ^= packet[i];
            return crc;
        }

        public static byte[] Request(byte command)
        {
            var packet = new byte[ReportSize];
            packet[2] = 0x1f;
            packet[6] = 2;
            packet[7] = 7;
            packet[8] = command;
            packet[89] = Checksum(packet);
            return packet;
        }

        public static bool Valid(byte[] packet, byte command) =>
            packet[0] == 0 && packet[1] == 2 && packet[2] == 0x1f &&
            packet[3] == 0 && packet[4] == 0 && packet[5] == 0 &&
            packet[6] == 2 && packet[7] == 7 && packet[8] == command &&
            packet[89] == Checksum(packet);

        public static int Percent(byte raw) => (raw * 100 + 127) / 255;

        public static Tone ToneOf(int percent) =>
            percent < 0 ? Tone.Unavailable : percent < 25 ? Tone.Low : percent < 50 ? Tone.Medium : Tone.High;

        public static bool Supported(ushort pid) => pid == 0x00aa || pid == 0x00ab || pid == 0x00cc || pid == 0x00cd;

        public static bool Wired(ushort pid) => pid == 0x00aa || pid == 0x00cc;

        public static string Model(ushort pid) => pid == 0x00cc || pid == 0x00cd ? "Basilisk V3 Pro 35K" : "Basilisk V3 Pro";
    }
}
