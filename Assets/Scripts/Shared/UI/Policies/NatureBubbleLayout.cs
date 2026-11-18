using System;

using System.Collections.Generic;


/// <summary>Screen coordinates, independent of Camera/TMP so bounds can be tested off-device.</summary>
public static class NatureBubbleLayout
{
    public static bool Place(float x, float y, float width, float height, float left, float bottom,
        float right, float top, out float px, out float py)
    {
        px = py = 0;
        if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y)) return false;
        if (width <= 0 || height <= 0 || right - left < width || top - bottom < height) return false;
        px = Math.Max(left + width / 2, Math.Min(right - width / 2, x));
        float above = y + 38 + height / 2;
        py = above + height / 2 <= top ? above : y - 38 - height / 2;
        py = Math.Max(bottom + height / 2, Math.Min(top - height / 2, py));
        return true;
    }
}
