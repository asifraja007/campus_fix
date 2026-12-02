using System.Buffers.Binary;

namespace CampusFix.Services;
public static class CampusImage
{
    // Identify the stored MIME type from bytes. Original names and client MIME types are discarded.
    public static string? Format(byte[] data)
    {
        var b = data.AsSpan();
        if (b.Length >= 45 && b.StartsWith(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }) && b.Slice(12, 4).SequenceEqual("IHDR"u8) && b[^8..^4].SequenceEqual("IEND"u8) && Size(BinaryPrimitives.ReadUInt32BigEndian(b[16..]), BinaryPrimitives.ReadUInt32BigEndian(b[20..])))
            return "image/png";
        if (b.Length < 12 || b[0] != 255 || b[1] != 216 || b[^2] != 255 || b[^1] != 217)
            return null;
        for (int i = 2; i + 9 < b.Length;)
        {
            if (b[i++] != 255)
                return null;
            while (i < b.Length && b[i] == 255)
                i++;
            if (i + 8 >= b.Length)
                return null;
            var marker = b[i++];
            int length = BinaryPrimitives.ReadUInt16BigEndian(b[i..]);
            if (length < 2 || i + length > b.Length)
                return null;
            if (marker is 0xc0 or 0xc1 or 0xc2)
                return length >= 8 && Size(BinaryPrimitives.ReadUInt16BigEndian(b[(i + 3)..]), BinaryPrimitives.ReadUInt16BigEndian(b[(i + 5)..])) ? "image/jpeg" : null;
            i += length;
        }

        return null;
    }

    static bool Size(uint w, uint h) => w > 0 && h > 0 && (ulong)w * h <= 24_000_000;
}
