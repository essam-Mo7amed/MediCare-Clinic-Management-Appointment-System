using System.Buffers.Binary;
using System.Text;

namespace MediCare.Services.Clinical;

internal static class DocumentFormat
{
    public static bool Png(ReadOnlySpan<byte> data)
    {
        if (data.Length < 45 || !data[..8].SequenceEqual(new byte[] {137,80,78,71,13,10,26,10})) return false;
        bool image = false;
        for (int pos = 8; pos + 12 <= data.Length;)
        {
            int size = BinaryPrimitives.ReadInt32BigEndian(data[pos..]);
            if (size < 0 || size > data.Length - pos - 12) return false;
            var chunk = data.Slice(pos + 4, size + 4);
            var kind = chunk[..4];
            if (pos == 8 && (!kind.SequenceEqual("IHDR"u8) || size != 13 ||
                BinaryPrimitives.ReadUInt32BigEndian(chunk[4..]) is 0 or > 16384 ||
                BinaryPrimitives.ReadUInt32BigEndian(chunk[8..]) is 0 or > 16384)) return false;
            uint crc = uint.MaxValue;
            foreach (byte value in chunk)
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++) crc = (crc & 1) == 0 ? crc >> 1 : (crc >> 1) ^ 0xedb88320;
            }
            if (~crc != BinaryPrimitives.ReadUInt32BigEndian(data[(pos + 8 + size)..])) return false;
            pos += size + 12;
            if (kind.SequenceEqual("IDAT"u8) && size > 0) image = true;
            if (kind.SequenceEqual("IEND"u8)) return image && size == 0 && pos == data.Length;
        }
        return false;
    }

    public static bool Jpeg(ReadOnlySpan<byte> data)
    {
        if (data.Length < 12 || data[0] != 255 || data[1] != 216 || data[^2] != 255 || data[^1] != 217) return false;
        bool frame = false;
        for (int pos = 2; pos + 4 < data.Length;)
        {
            if (data[pos++] != 255) return false;
            byte marker = data[pos++];
            if (marker == 255) { pos--; continue; }
            int size = BinaryPrimitives.ReadUInt16BigEndian(data[pos..]);
            if (size < 2 || size > data.Length - pos) return false;
            if (marker is 0xc0 or 0xc1 or 0xc2) frame = size >= 11;
            if (marker == 0xda) return frame && size >= 6 && pos + size < data.Length - 2;
            pos += size;
        }
        return false;
    }

    public static bool Pdf(byte[] bytes)
    {
        if (!bytes.AsSpan().StartsWith("%PDF-"u8)) return false;
        string body = Encoding.Latin1.GetString(bytes);
        int trailer = body.LastIndexOf("startxref", StringComparison.Ordinal);
        int end = body.LastIndexOf("%%EOF", StringComparison.Ordinal);
        if (trailer < 0 || end <= trailer + 9 || !string.IsNullOrWhiteSpace(body[(end + 5)..])) return false;
        if (!int.TryParse(body[(trailer + 9)..end].Trim(), out int offset) || offset < 0 || offset >= trailer) return false;
        return body.AsSpan(offset).StartsWith("xref") && body.Contains("/Root") && body.Contains("endobj");
    }
}
