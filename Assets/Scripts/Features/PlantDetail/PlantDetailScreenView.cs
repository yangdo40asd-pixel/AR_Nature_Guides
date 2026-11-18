using System.Collections.Generic;

using TMPro;

using UnityEngine;

using UnityEngine.InputSystem;

using UnityEngine.UI;

using static NatureScreens;

/// <summary>Creates detail content and returns its owned gallery to the screen coordinator.</summary>
internal static class PlantDetailScreenView
{
    public static PlantDetailGalleryView BuildDetail(RectTransform content, RectTransform safe, ref PlantSaveEntry rememberedDetail, ref PlantPhotoPart rememberedPhotoPart, ref string rememberedPhotoId, Dictionary<string, Image> seasonImages)
    {
        var entry = NatureDetailPresentation.From(AppScreenFlow.SelectedDetail);

        if (entry == null) { NatureUiTheme.Text("NoDetail", content, "아직 식물 정보를 준비하지 못했어요."); return null; }
        var plantHeading = NatureUiTheme.Rect("Plant_Heading", content);
        var headingLayout = plantHeading.gameObject.AddComponent<HorizontalLayoutGroup>();
        headingLayout.spacing = 24;
        headingLayout.childControlWidth = headingLayout.childControlHeight = true;
        headingLayout.childForceExpandWidth = headingLayout.childForceExpandHeight = false;
        headingLayout.childAlignment = TextAnchor.MiddleLeft;
        var plantNames = NatureUiTheme.Rect("Plant_Names", plantHeading);
        NatureUiTheme.Vertical(plantNames, 0, 14);
        var namesLayout = plantNames.gameObject.AddComponent<LayoutElement>();
        namesLayout.minWidth = namesLayout.preferredWidth = 0;
        namesLayout.flexibleWidth = 1;
        NatureUiTheme.Text("Plant_Name", plantNames, entry.plantName, 52);
        NatureUiTheme.Text("Scientific_Name", plantNames, DetailText(entry.scientificName), 27, NatureUiTheme.Muted);
        CreateDetailChatShortcut(plantHeading);
        var detailGallery = PlantDetailGalleryView.Create(content, safe, entry);
        detailGallery.BuildReferenceStrip();
        if (object.ReferenceEquals(rememberedDetail, AppScreenFlow.SelectedDetail))
            detailGallery.RestoreSelection(rememberedPhotoPart, rememberedPhotoId);
        else
        {
            rememberedPhotoPart = PlantPhotoPart.MyPhoto;
            rememberedPhotoId = "";
        }
        rememberedDetail = AppScreenFlow.SelectedDetail;
        var referencePhotos = detailGallery.gameObject.AddComponent<PlantReferencePhotoService>();
        var observations = detailGallery.gameObject.AddComponent<PlantObservationContentService>();
        var gallery = detailGallery;
        referencePhotos.Load(entry, gallery.ApplyReference);
        observations.Load(entry, gallery.SetObservations);
        gallery.SetReferenceRetry(() =>
        {
            referencePhotos.Load(entry, gallery.ApplyReference);
            observations.Load(entry, gallery.SetObservations);
        });
        var actions = NatureUiTheme.Row(content);
        NatureUiTheme.Button(actions, "이 식물 질문하기", AppScreenFlow.OpenChat);
        NatureUiTheme.Button(actions, "설명 듣기", () => ExplorerPreferences.SpeakManual(DetailSpeech(entry)), false);
        DetailSection(content, "꽃 피는 시기", entry.bloomSeason);
        DetailSection(content, "어떤 식물일까요?", entry.description);
        DetailSection(content, "어디에서 살까요?", entry.ecologyInfo);
        NatureUiTheme.Text("Seasons_Title", content, "계절 따라 달라지는 모습", 36);
        NatureUiTheme.Text("Reference_Note", content, "아래 이미지는 계절을 이해하기 위한 참고 사진이에요.", 24, NatureUiTheme.Muted);
        string[] slots = { "Spring_Slot", "Summer_Slot", "Autumn_Slot", "Winter_Slot" };
        string[] labels = { "봄", "여름", "가을", "겨울" };
        string[] texts = { entry.springInfo, entry.summerInfo, entry.autumnInfo, entry.winterInfo };
        RectTransform seasonRow = null;
        for (int i = 0; i < 4; i++)
        {
            if (i % 2 == 0)
            {
                seasonRow = NatureUiTheme.Rect("Season_Row_" + (i / 2), content);
                var rowLayout = seasonRow.gameObject.AddComponent<HorizontalLayoutGroup>();
                rowLayout.spacing = 24;
                rowLayout.childControlWidth = rowLayout.childControlHeight = true;
                rowLayout.childForceExpandWidth = rowLayout.childForceExpandHeight = true;
            }
            var card = NatureUiTheme.Panel(slots[i], seasonRow, Color.white); NatureUiTheme.Vertical(card);
            // Share the row equally; let wrapped text determine its height.
            var cardLayout = card.gameObject.AddComponent<LayoutElement>();
            cardLayout.minWidth = cardLayout.preferredWidth = 0;
            cardLayout.flexibleWidth = 1;
            NatureUiTheme.Text("Season", card, labels[i], 34);
            var description = NatureUiTheme.Text("Description", card, DetailText(texts[i]), 29);
            // Fill spare space above the image so paired images stay aligned.
            description.gameObject.AddComponent<LayoutElement>().flexibleHeight = 1;
            var photoRect = NatureUiTheme.Rect("ReferencePhoto", card); NatureUiTheme.Height(photoRect, 200);
            var image = photoRect.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
            image.color = Color.white; seasonImages[slots[i]] = image;
        }
        GeminiManager.Instance?.LoadSeasonalImages(entry.scientificName);
        return detailGallery;
    }
    private static void CreateDetailChatShortcut(Transform parent)
    {
        var rect = NatureUiTheme.Rect("Btn_DetailChat", parent);
        var layout = NatureUiTheme.Height(rect, 160);
        layout.minWidth = layout.preferredWidth = 180;
        layout.flexibleWidth = layout.flexibleHeight = 0;
        rect.gameObject.AddComponent<CanvasRenderer>();
        var icon = rect.gameObject.AddComponent<Image>();
        icon.sprite = Resources.Load<Sprite>("icon_chatbot");
        icon.preserveAspect = true;
        icon.color = icon.sprite != null ? Color.white : Color.clear;
        var button = rect.gameObject.AddComponent<Button>();
        button.targetGraphic = icon;
        button.onClick.AddListener(AppScreenFlow.OpenChat);
    }
    internal static void DetailSection(Transform parent, string title, string text)
    {
        var card = NatureUiTheme.Panel(title, parent, Color.white); NatureUiTheme.Vertical(card, 28, 18);
        NatureUiTheme.Text("Title", card, title, 34); NatureUiTheme.Text("Body", card, DetailText(text), 30);
    }

}
