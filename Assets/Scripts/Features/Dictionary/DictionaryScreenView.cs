using System.Collections.Generic;

using TMPro;

using UnityEngine;

using UnityEngine.InputSystem;

using UnityEngine.UI;


/// <summary>Builds discovery cards without owning navigation or observation state.</summary>
internal static class DictionaryScreenView
{
    public static void BuildDictionary(RectTransform content)
    {

        int count = LocalDBManager.Instance != null ? LocalDBManager.Instance.GetFilledSlotCount() : 0;
        var summary = NatureUiTheme.Panel("Collection_Summary", content, NatureUiTheme.Pale); NatureUiTheme.Vertical(summary);
        NatureUiTheme.Text("Count", summary, $"내가 만난 식물  {count} / {PlantDictionaryConfig.MaxCardSlots}", 36);
        NatureUiTheme.Text("Progress", summary, $"도감 {ExplorerProgress.Percent(count)}% 완성 · 남은 자리 {ExplorerProgress.Remaining(count)}개", 26, NatureUiTheme.Muted);
        if (count == 0)
        {
            var empty = NatureUiTheme.Panel("Empty_Collection", content, Color.white); NatureUiTheme.Vertical(empty, 32, 26);
            NatureUiTheme.Text("Empty_Title", empty, "첫 번째 식물을 찾아볼까요?", 35);
            NatureUiTheme.Text("Empty_Hint", empty, "꽃을 촬영하면 사진과 이야기가 이곳에 차곡차곡 모여요.", 29, NatureUiTheme.Muted);
            NatureUiTheme.Button(empty, "식물 찾으러 가기", AppScreenFlow.ShowMainExplore);
        }
        if (LocalDBManager.Instance == null) return;
        for (int i = 0; i < PlantDictionaryConfig.MaxCardSlots; i++)
        {
            PlantSaveEntry entry = LocalDBManager.Instance.GetSlotEntry(i);
            if (entry == null || !entry.isFilled) continue;
            var card = NatureUiTheme.Panel("Discovery_" + i, content, Color.white); NatureUiTheme.Vertical(card, 24, 16);
            NatureUiTheme.Photo(card, entry.capturedPhotoBase64, 310);
            NatureUiTheme.Text("Plant_Name", card, entry.plantName, 40);
            NatureUiTheme.Text("Found_Date", card, string.IsNullOrEmpty(entry.discoveredDate) ? "내가 발견한 식물" : entry.discoveredDate + " 발견", 25, NatureUiTheme.Muted);
            NatureUiTheme.Button(card, "식물 이야기 보기", () => AppScreenFlow.OpenDetail(entry), false);
        }
    }

}
