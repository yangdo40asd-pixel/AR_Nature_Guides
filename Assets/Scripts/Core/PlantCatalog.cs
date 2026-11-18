using System;
using System.Collections.Generic;

/// <summary>
/// YOLO, Gemini, 캐릭터가 함께 사용하는 식물 라벨의 단일 소유자.
/// </summary>
public static class PlantCatalog
{
    private static readonly string[] LabelsInternal =
    {
        "데이지",
        "민들레",
        "장미",
        "해바라기",
        "튤립"
    };

    public static IReadOnlyList<string> Labels => LabelsInternal;
    public static int Count => LabelsInternal.Length;
    public static string AllowedPlantsLabel => string.Join(", ", LabelsInternal);

    public static bool TryGetLabel(int classIndex, out string plantName)
    {
        if (classIndex >= 0 && classIndex < LabelsInternal.Length)
        {
            plantName = LabelsInternal[classIndex];
            return true;
        }

        plantName = "알 수 없는 식물";
        return false;
    }

    public static string Normalize(string plantName)
    {
        if (string.IsNullOrWhiteSpace(plantName))
            return null;

        string compact = plantName.Trim().Replace(" ", string.Empty);
        foreach (string label in LabelsInternal)
        {
            if (compact.Equals(label, StringComparison.Ordinal) || compact.Contains(label))
                return label;
        }

        return null;
    }
}
