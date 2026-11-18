using System;
using System.Collections.Generic;
using UnityEngine;
using YOLOParsing;

/// <summary>Numeric detection filtering and layout shared by inference, rendering and code checks.</summary>
public static class NatureDetectionPolicy
{
    public const float InputSize = 640f;
    public const float DefaultIouThreshold = .5f;
    public const int MaximumDetections = 20;

    public static bool Valid(Rect rect) => Finite(rect.x) && Finite(rect.y) &&
        Finite(rect.width) && Finite(rect.height) && rect.width > 0 && rect.height > 0 &&
        Finite(rect.x + rect.width) && Finite(rect.y + rect.height);

    private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);

    public static float IntersectionOverUnion(Rect a, Rect b)
    {
        if (!Valid(a) || !Valid(b)) return 0;
        double width = Math.Max(0, Math.Min((double)a.x + a.width, (double)b.x + b.width) - Math.Max(a.x, b.x));
        double height = Math.Max(0, Math.Min((double)a.y + a.height, (double)b.y + b.height) - Math.Max(a.y, b.y));
        double intersection = width * height;
        return (float)(intersection / ((double)a.width * a.height + (double)b.width * b.height - intersection));
    }

    public static List<BoundingBoxPrediction> Suppress(IList<BoundingBoxPrediction> candidates,
        float iouThreshold = DefaultIouThreshold, int maximum = MaximumDetections)
    {
        var selected = new List<BoundingBoxPrediction>();
        if (candidates == null || maximum <= 0) return selected;
        if (!Finite(iouThreshold)) iouThreshold = DefaultIouThreshold;
        iouThreshold = Math.Max(0, Math.Min(1, iouThreshold));
        var order = new List<int>();
        for (int i = 0; i < candidates.Count; i++)
        {
            var p = candidates[i];
            if (p.classIndex >= 0 && Finite(p.confidence) && p.confidence >= 0 && p.confidence <= 1 && Valid(p.rect))
                order.Add(i);
        }
        // Stable input order resolves equal scores; preserve the original prediction and mask coefficients.
        order.Sort((a, b) => {
            int score = candidates[b].confidence.CompareTo(candidates[a].confidence);
            return score != 0 ? score : a.CompareTo(b);
        });
        foreach (int index in order)
        {
            var candidate = candidates[index];
            bool duplicate = false;
            foreach (var previous in selected)
                if (previous.classIndex == candidate.classIndex && IntersectionOverUnion(previous.rect, candidate.rect) > iouThreshold)
                { duplicate = true; break; }
            if (duplicate) continue;
            selected.Add(candidate);
            if (selected.Count >= maximum) break;
        }
        return selected;
    }

    /// <summary>Top-left model pixels become bottom-left screen pixels within the actual fitted photo.</summary>
    public static bool TryProject(Rect modelBox, Rect photo, out Rect screenBox)
    {
        screenBox = default;
        if (!Valid(modelBox) || !Valid(photo)) return false;
        float left = Math.Max(0, modelBox.x), right = Math.Min(InputSize, modelBox.x + modelBox.width);
        float top = Math.Max(0, modelBox.y), bottom = Math.Min(InputSize, modelBox.y + modelBox.height);
        if (right <= left || bottom <= top) return false;
        screenBox = new Rect(photo.x + left / InputSize * photo.width,
            photo.y + (1 - bottom / InputSize) * photo.height,
            (right - left) / InputSize * photo.width, (bottom - top) / InputSize * photo.height);
        return Valid(screenBox);
    }

    public static bool TryBadge(Rect box, Rect photo, float pixelsPerUnit, out Rect badge)
    {
        badge = default;
        if (!Valid(box) || !Valid(photo) || !Finite(pixelsPerUnit) || pixelsPerUnit <= 0) return false;
        float padding = 4 * pixelsPerUnit;
        float width = Math.Min(190 * pixelsPerUnit, photo.width - 2 * padding);
        float height = 38 * pixelsPerUnit;
        if (width < 64 * pixelsPerUnit || photo.height < height + 2 * padding) return false;
        float x = Math.Max(photo.x + padding, Math.Min(photo.x + photo.width - width - padding, box.x));
        float y = box.y + box.height + padding;
        if (y + height > photo.y + photo.height - padding) y = box.y + box.height - height - padding;
        y = Math.Max(photo.y + padding, Math.Min(photo.y + photo.height - height - padding, y));
        badge = new Rect(x, y, width, height);
        return true;
    }
}
