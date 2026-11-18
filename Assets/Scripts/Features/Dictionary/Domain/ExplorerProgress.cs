using System;

using System.Collections.Generic;


public static class ExplorerProgress
{
    public static int Count(IEnumerable<PlantSaveEntry> entries)
    {
        int count = 0; if (entries != null) foreach (var entry in entries) if (entry != null && entry.isFilled) count++;
        return Math.Min(PlantDictionaryConfig.MaxCardSlots, count);
    }
    public static string Title(int count) => count >= 4 ? "자연 탐험 대장" : count >= 2 ? "초록 탐험가" : "새싹 탐험가";
    public static int Remaining(int count) => Math.Max(0, PlantDictionaryConfig.MaxCardSlots - count);
    public static int Percent(int count) => Math.Max(0, Math.Min(100, count * 100 / PlantDictionaryConfig.MaxCardSlots));
    public static string Next(int count) => count >= 4 ? "이번 도감을 모두 채웠어요!" : $"다음 칭호까지 {Math.Max(0, (count < 2 ? 2 : 4) - count)}종 남았어요";
}
