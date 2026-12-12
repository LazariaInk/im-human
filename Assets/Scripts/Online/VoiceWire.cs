using System;
using System.Globalization;

namespace ImHuman.Online
{
    internal static class VoiceWire
    {
        internal const int Rate = 16000, Samples = 320, IncomingSize = 679;
        private const int Header = 23, SenderBytes = 16;

        internal static bool TryHeader(string room, string match, out byte[] header)
        {
            header = null;
            if (room == null || room.Length != 6) return false;
            var data = new byte[Header];
            data[0] = 1;
            for (int i = 0; i < 6; i++)
            {
                if (room[i] < '0' || room[i] > '9') return false;
                data[i + 1] = (byte)room[i];
            }
            if (!string.IsNullOrEmpty(match))
            {
                if (!Guid.TryParse(match, out var guid) || guid == Guid.Empty) return false;
                string hex = guid.ToString("N");
                for (int i = 0; i < 16; i++)
                    data[7 + i] = byte.Parse(hex.Substring(i * 2, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
            }
            header = data;
            return true;
        }

        internal static byte[] Encode(byte[] header, float[] pcm)
        {
            var data = new byte[Header + Samples * 2];
            Buffer.BlockCopy(header, 0, data, 0, Header);
            for (int i = 0; i < Samples; i++)
            {
                int value = (int)Math.Round(Math.Max(-1, Math.Min(1, pcm[i])) * (pcm[i] < 0 ? 32768 : 32767));
                data[Header + 2 * i] = unchecked((byte)value);
                data[Header + 2 * i + 1] = unchecked((byte)(value >> 8));
            }
            return data;
        }

        internal static bool TryDecode(byte[] header, byte[] data, out string sender, float[] pcm)
        {
            sender = null;
            if (header == null || data == null || data.Length != IncomingSize) return false;
            for (int i = 0; i < Header; i++)
                if (data[i] != header[i]) return false;
            sender = Guid.ParseExact(BitConverter.ToString(data, Header, SenderBytes).Replace("-", ""), "N").ToString();
            for (int i = 0; i < Samples; i++)
            {
                int offset = Header + SenderBytes + i * 2;
                pcm[i] = unchecked((short)(data[offset] | data[offset + 1] << 8)) / 32768f;
            }
            return true;
        }
    }
}
