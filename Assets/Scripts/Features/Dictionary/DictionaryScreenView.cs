using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>Builds discovery cards without owning navigation or observation state.</summary>
internal static class DictionaryScreenView
{
    public static void BuildDictionary(RectTransform content)
    {
        int count = LocalDBManager.Instance != null ? LocalDBManager.Instance.GetFilledSlotCount() : 0;
        BuildProgress(content, count);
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
            var card = NatureUiTheme.Panel("Discovery_" + i, content, Color.white);
            var row = card.gameObject.AddComponent<HorizontalLayoutGroup>();
            row.padding = new RectOffset(32, 32, 32, 32);
            row.spacing = 30;
            row.childAlignment = TextAnchor.MiddleLeft;
            row.childControlWidth = row.childControlHeight = true;
            row.childForceExpandWidth = row.childForceExpandHeight = false;

            const float photoSize = 320;
            var photoSlot = NatureUiTheme.Rect("Discovery_Photo_Slot", card);
            var photoWidth = NatureUiTheme.Height(photoSlot, photoSize);
            photoWidth.minWidth = 96;
            photoWidth.preferredWidth = photoSize;
            NatureUiTheme.Photo(photoSlot, entry.capturedPhotoBase64, squarePreview: true);

            var info = NatureUiTheme.Rect("Discovery_Info", card);
            var infoLayout = info.gameObject.AddComponent<LayoutElement>();
            infoLayout.minWidth = 178;
            infoLayout.preferredWidth = 400;
            infoLayout.flexibleWidth = 1;
            NatureUiTheme.Vertical(info, 0, 14);
            NatureUiTheme.Text("Plant_Name", info, entry.plantName, 48);
            NatureUiTheme.Text("Found_Date", info,
                string.IsNullOrEmpty(entry.discoveredDate) ? "내가 발견한 식물" : entry.discoveredDate + " 발견",
                30, NatureUiTheme.Muted);

            var details = NatureUiTheme.Button(info, "식물 이야기 보기", () => AppScreenFlow.OpenDetail(entry), false);
            NatureUiTheme.Height(details, 92);
            var label = details.GetComponentInChildren<TextMeshProUGUI>();
            label.fontSizeMax = 34;
            label.alignment = TextAlignmentOptions.MidlineLeft;
            NatureUiTheme.Stretch(label.rectTransform, 22, 8, 56, 8);
            var arrow = NatureUiTheme.Text("Open_Arrow", details.transform, ">", 34, NatureUiTheme.Green);
            arrow.rectTransform.anchorMin = new Vector2(1, 0);
            arrow.rectTransform.anchorMax = Vector2.one;
            arrow.rectTransform.offsetMin = new Vector2(-54, 0);
            arrow.rectTransform.offsetMax = new Vector2(-14, 0);
            arrow.alignment = TextAlignmentOptions.Center;
        }
    }

    private static void BuildProgress(RectTransform content, int count)
    {
        var summary = NatureUiTheme.Panel("Collection_Summary", content, NatureUiTheme.Pale);
        NatureUiTheme.Vertical(summary, 32, 16);
        int capacity = PlantDictionaryConfig.MaxCardSlots;
        NatureUiTheme.Text("Count", summary, $"내가 만난 식물  {count} / {capacity}", 42);

        var row = NatureUiTheme.Row(summary, 68);
        var layout = row.GetComponent<HorizontalLayoutGroup>();
        layout.spacing = 12;
        layout.childForceExpandWidth = false;
        for (int i = 0; i < capacity; i++)
        {
            var slot = NatureUiTheme.Rect("Progress_Leaf_" + (i + 1), row);
            var size = NatureUiTheme.Height(slot, 56);
            size.minWidth = 36;
            size.preferredWidth = 65;
            var leaf = DrawLeaf("Leaf", slot, NatureUiTheme.Green);
            leaf.localRotation = Quaternion.Euler(0, 0, -40);
            if (i >= count)
                DrawLeaf("Leaf_Interior", leaf, NatureUiTheme.Pale).localScale = Vector3.one * 0.75f;
        }

        var divider = NatureUiTheme.Panel("Progress_Divider", row, NatureUiTheme.Muted, false);
        divider.GetComponent<Graphic>().raycastTarget = false;
        var dividerSize = NatureUiTheme.Height(divider, 48);
        dividerSize.minWidth = dividerSize.preferredWidth = 2;
        int remaining = ExplorerProgress.Remaining(count);
        var label = NatureUiTheme.Text("Progress", row, $"남은 자리 {remaining}개", 30, NatureUiTheme.Muted);
        label.alignment = TextAlignmentOptions.MidlineLeft;
        label.enableAutoSizing = true;
        label.fontSizeMin = 22;
        label.fontSizeMax = 30;
        var labelSize = label.gameObject.AddComponent<LayoutElement>();
        labelSize.minWidth = 98;
        labelSize.preferredWidth = 240;
        labelSize.flexibleWidth = 1;
    }

    private static RectTransform DrawLeaf(string name, Transform parent, Color color)
    {
        var leaf = NatureUiTheme.Rect(name, parent);
        leaf.gameObject.AddComponent<CanvasRenderer>();
        var graphic = leaf.gameObject.AddComponent<CharacterEffectGraphic>();
        graphic.Symbol = CharacterEffectGraphic.Shape.Leaf;
        graphic.color = color;
        graphic.raycastTarget = false;
        NatureUiTheme.Stretch(leaf);
        return leaf;
    }
}
