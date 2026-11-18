using System;

/// <summary>Checks PNG/JPEG dimensions before Unity allocates a decoded texture.</summary>
public static class PlantImageHeader
{
    public static bool TrySize(byte[] bytes, out int width, out int height,
        int maximumBytes = PlantDetailCache.MaximumFileBytes)
    {
        width = height = 0;
        if (bytes == null || bytes.Length < 24 || bytes.Length > maximumBytes) return false;
        if (bytes[0] == 137 && bytes[1] == 80 && bytes[2] == 78 && bytes[3] == 71 &&
            bytes[4] == 13 && bytes[5] == 10 && bytes[6] == 26 && bytes[7] == 10 &&
            bytes[12] == 73 && bytes[13] == 72 && bytes[14] == 68 && bytes[15] == 82)
        {
            long w = U32(bytes, 16), h = U32(bytes, 20);
            if (w <= 0 || h <= 0 || w > int.MaxValue || h > int.MaxValue) return false;
            width = (int)w; height = (int)h;
            return true;
        }
        if (bytes[0] != 255 || bytes[1] != 216) return false;
        int position = 2;
        while (position < bytes.Length)
        {
            if (bytes[position++] != 255) return false;
            while (position < bytes.Length && bytes[position] == 255) position++;
            if (position >= bytes.Length) return false;
            int marker = bytes[position++];
            if (marker == 217 || marker == 218) return false;
            if (marker == 1 || (marker >= 208 && marker <= 215)) continue;
            if (position + 2 > bytes.Length) return false;
            int length = bytes[position] * 256 + bytes[position + 1];
            if (length < 2 || position + length > bytes.Length) return false;
            if (marker == 192 || marker == 193 || marker == 194)
            {
                if (length < 8) return false;
                height = bytes[position + 3] * 256 + bytes[position + 4];
                width = bytes[position + 5] * 256 + bytes[position + 6];
                return width > 0 && height > 0;
            }
            position += length;
        }
        return false;
    }

    private static long U32(byte[] bytes, int offset) => (long)bytes[offset] << 24 |
        (long)bytes[offset + 1] << 16 | (long)bytes[offset + 2] << 8 | bytes[offset + 3];
}
