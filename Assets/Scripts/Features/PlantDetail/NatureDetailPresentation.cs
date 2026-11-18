using System;

using System.Collections.Generic;


public static class NatureDetailPresentation
{
    public static string Text(string value) => string.IsNullOrWhiteSpace(value) ? "아직 준비된 정보가 없어요." : value;
    public static string Speech(PlantSaveEntry entry) => entry == null ? "" : entry.plantName + ". " + Text(entry.description) + " " + Text(entry.ecologyInfo);
    public static PlantSaveEntry From(PlantSaveEntry entry)
    {
        if (entry == null) return null;
        return new PlantSaveEntry { plantName = Text(entry.plantName), scientificName = Text(entry.scientificName),
            description = Text(entry.description), ecologyInfo = Text(entry.ecologyInfo), bloomSeason = Text(entry.bloomSeason),
            springInfo = Text(entry.springInfo), summerInfo = Text(entry.summerInfo), autumnInfo = Text(entry.autumnInfo), winterInfo = Text(entry.winterInfo),
            capturedPhotoBase64 = entry.capturedPhotoBase64, discoveredDate = entry.discoveredDate, isFilled = entry.isFilled, slotIndex = entry.slotIndex };
    }
}
