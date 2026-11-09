using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>Full-screen record/detail/profile views and a compact live-camera result card.</summary>
public class NatureScreens : MonoBehaviour
{
    public static NatureScreens Instance { get; private set; }
    private RectTransform safe, page, pageBackdrop, result, resultContent, resultHeading, resultActions, actionDock, reopenResult, bubble;
    private TextMeshProUGUI bubbleText, reopenLabel;
    private TextMeshProUGUI resultAudioNotice;
    private ScrollRect resultScroll;
    private readonly NatureResultVisibility resultVisibility = new NatureResultVisibility();
    private NatureExploreLayout exploreLayout;
    private Vector2 lastSafeSize;
    private bool resultLayoutDirty = true;
    private RectTransform galleryCharacter;
    private CharacterMotionController galleryCharacterMotion;
    private CharacterEmotionEffectController galleryEffects;
    private CharacterEmotionEffectController savedEffects;
    private RectTransform savedEffectArea;
    private TextMeshProUGUI savedNoticeLabel;
    private int savedFeedbackObservation = -1;
    private Sprite gallerySuccessSprite;
    private int galleryCelebratedObservation = -1;
    private int revision = -1;
    private readonly Dictionary<string, Image> seasonImages = new Dictionary<string, Image>();
    private readonly List<Sprite> actionIconSprites = new List<Sprite>();
    private AppScreenFlow.Screen screen = AppScreenFlow.Screen.Title;
    private TextMeshProUGUI voiceChoiceLabel, voiceSettingsHint, phoneVoiceChoiceLabel, voiceAdjustmentHint, voiceComparisonHint;
    private Button voiceChoiceButton, previewVoiceButton, refreshVoicesButton, systemVoicesButton, phoneVoiceChoiceButton, phoneVoiceButton;
    private RectTransform geminiVoiceList, phoneVoiceControls;
    private bool voiceListExpanded;
    private readonly List<VoiceChoiceRow> geminiVoiceRows = new List<VoiceChoiceRow>();
    private sealed class VoiceChoiceRow
    {
        public string Id;
        public Button Preview, Select;
        public TextMeshProUGUI SelectLabel, PreviewLabel;
    }
    private string voiceSettingsOpenNotice;
    private Slider pitchSlider, rateSlider;
    private TextMeshProUGUI pitchValueLabel, rateValueLabel;
    public static NatureScreens Ensure()
    {
        if (Instance == null) new GameObject("Nature_Screens").AddComponent<NatureScreens>();
        return Instance;
    }
    private void Awake()
    {
        Instance = this;
        var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 60;
        var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920); scaler.matchWidthOrHeight = 0;
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
        pageBackdrop = NatureUiTheme.Panel("Page_Backdrop", transform, NatureUiTheme.Background, false);
        NatureUiTheme.Stretch(pageBackdrop); pageBackdrop.GetComponent<Graphic>().raycastTarget = false;
        pageBackdrop.gameObject.SetActive(false);
        safe = NatureUiTheme.Rect("SafeArea", transform); NatureUiTheme.Stretch(safe); safe.gameObject.AddComponent<SafeAreaLayout>();
        page = NatureUiTheme.Panel("Nature_Page", safe, NatureUiTheme.Background, false); NatureUiTheme.Stretch(page);
        CreateActionDock();
        result = NatureUiTheme.Panel("Observation_Result", safe, Color.white);
        resultHeading = NatureUiTheme.Row(result, 88);
        resultHeading.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        resultHeading.anchorMin = new Vector2(0, 1); resultHeading.anchorMax = Vector2.one;
        resultHeading.offsetMin = new Vector2(24, -96); resultHeading.offsetMax = new Vector2(-112, -16);
        var close = NatureUiTheme.Button(result, "X", DismissResult, false);
        close.name = "Btn_CloseObservation";
        var closeRect = (RectTransform)close.transform;
        closeRect.anchorMin = closeRect.anchorMax = Vector2.one;
        closeRect.pivot = Vector2.one; closeRect.anchoredPosition = new Vector2(-20, -20);
        closeRect.sizeDelta = new Vector2(80, 80);
        resultContent = NatureUiTheme.Scroll(result, 104, 104, out resultScroll);
        resultContent.GetComponent<VerticalLayoutGroup>().spacing = 12;
        // Keep the effect outside rebuilt resultContent; a revision must not destroy an active burst.
        savedEffectArea = NatureUiTheme.Rect("Saved_Leaves", result);
        savedEffectArea.sizeDelta = new Vector2(140,72);
        savedEffects = savedEffectArea.gameObject.AddComponent<CharacterEmotionEffectController>();
        savedEffects.Initialize(savedEffectArea);
        resultActions = NatureUiTheme.Row(result, 80);
        resultActions.anchorMin = Vector2.zero; resultActions.anchorMax = new Vector2(1, 0);
        resultActions.offsetMin = new Vector2(24, 12); resultActions.offsetMax = new Vector2(-24, 92);
        var reopen = NatureUiTheme.Button(safe, "결과 보기", ReopenResult, false);
        reopen.name = "Btn_ReopenObservation";
        reopenResult = (RectTransform)reopen.transform;
        reopenLabel = reopen.GetComponentInChildren<TextMeshProUGUI>();
        bubble = NatureUiTheme.Panel("AR_Dialogue", safe, Color.white);
        bubble.anchorMin = bubble.anchorMax = new Vector2(0.5f, 0.5f); bubble.sizeDelta = new Vector2(490, 125);
        bubble.GetComponent<Graphic>().raycastTarget = false;
        bubbleText = NatureUiTheme.Text("ShortDialogue", bubble, "", 27);
        NatureUiTheme.Stretch(bubbleText.rectTransform, 22, 15, 22, 15); bubbleText.alignment = TextAlignmentOptions.Center;
        bubbleText.enableAutoSizing = true; bubbleText.fontSizeMin = 22; bubbleText.fontSizeMax = 27;
        bubbleText.maxVisibleLines = 2; bubbleText.overflowMode = TextOverflowModes.Ellipsis;
        page.gameObject.SetActive(false); bubble.gameObject.SetActive(false); reopenResult.gameObject.SetActive(false);
        result.gameObject.SetActive(false); actionDock.gameObject.SetActive(false);
    }
    private void CreateActionDock()
    {
        actionDock = NatureUiTheme.Panel("Explore_ActionDock", safe, new Color(.965f, .975f, .94f, .96f));
        string[] names = { "Btn_Gallery_Open", "Btn_Menu_Leaf", "Btn_Capture_Main", "Btn_AR", "Btn_Refresh" };
        string[] labels = { "사진 선택", "탐험 기록", "촬영", "질문하기", "다시 탐험" };
        for (int i = 0; i < names.Length; i++)
        {
            // Reuse the real buttons so Inspector references and existing click bindings survive.
            var button = SceneObjectFinder.FindComponent<Button>(names[i]);
            if (button == null) continue;
            var slot = NatureUiTheme.Rect("Action_" + names[i], actionDock);
            slot.anchorMin = new Vector2(i / 5f, 0); slot.anchorMax = new Vector2((i + 1) / 5f, 1);
            slot.offsetMin = new Vector2(8, 12); slot.offsetMax = new Vector2(-8, -12);
            var rect = (RectTransform)button.transform;
            rect.SetParent(slot, false); rect.localScale = Vector3.one; rect.localRotation = Quaternion.identity;
            NatureUiTheme.Stretch(rect);
            var image = button.GetComponent<Image>();
            ConfigureActionIcon(names[i], image);
            AlignActionIcon(names[i], button, image);
            var label = NatureUiTheme.Text("Action_Label", slot, labels[i], 25);
            label.alignment = TextAlignmentOptions.Center;
            label.enableAutoSizing = false; label.textWrappingMode = TextWrappingModes.NoWrap;
            label.overflowMode = TextOverflowModes.Ellipsis;
            label.rectTransform.anchorMin = Vector2.zero; label.rectTransform.anchorMax = new Vector2(1, 0);
            label.rectTransform.offsetMin = Vector2.zero; label.rectTransform.offsetMax = new Vector2(0, 36);
        }
        // Its gallery child now lives in the dock; the old panel must not leave an invisible hit area.
        MainScreenHudController.EnforceAlwaysInactivePanels();
    }
    private void AlignActionIcon(string buttonName, Button button, Image hitTarget)
    {
        if (hitTarget == null || hitTarget.sprite == null) return;
        // Visible alpha bounds in the current source artwork, with a two-pixel
        // antialiasing margin. Normalize so imported texture downscaling is safe.
        Rect bounds;
        float artworkHeight;
        switch (buttonName)
        {
            case "Btn_Gallery_Open": bounds = new Rect(25f / 512, 25f / 512, 462f / 512, 462f / 512); artworkHeight = 512; break;
            case "Btn_Menu_Leaf": bounds = new Rect(22f / 128, 42f / 132, 84f / 128, 84f / 132); artworkHeight = 132; break;
            case "Btn_Capture_Main": bounds = new Rect(30f / 176, 46f / 176, 116f / 176, 116f / 176); artworkHeight = 176; break;
            case "Btn_AR": bounds = new Rect(44f / 554, 110f / 554, 466f / 554, 334f / 554); artworkHeight = 554; break;
            case "Btn_Refresh": bounds = new Rect(26f / 96, 26f / 96, 44f / 96, 44f / 96); artworkHeight = 96; break;
            default: return;
        }
        Sprite original = hitTarget.sprite;
        Rect source = original.rect;
        Rect crop = new Rect(source.x + source.width * bounds.x, source.y + source.height * bounds.y,
            source.width * bounds.width, source.height * bounds.height);
        var sprite = Sprite.Create(original.texture, crop, new Vector2(.5f, .5f),
            original.pixelsPerUnit, 0, SpriteMeshType.FullRect);
        sprite.name = original.name + "_DockAligned";
        actionIconSprites.Add(sprite);

        var iconRect = NatureUiTheme.Rect("Aligned_Icon", button.transform);
        iconRect.anchorMin = iconRect.anchorMax = new Vector2(.5f, 1f);
        iconRect.pivot = new Vector2(.5f, .5f); iconRect.anchoredPosition = new Vector2(0,-56);
        float visibleHeight = source.height * (bounds.height - 4f / artworkHeight);
        float scale = Mathf.Min((buttonName == "Btn_Capture_Main" ? 96 : 88) / visibleHeight, 112 / crop.width);
        iconRect.sizeDelta = new Vector2(crop.width * scale, crop.height * scale);
        var icon = iconRect.gameObject.AddComponent<Image>();
        icon.sprite = sprite; icon.color = hitTarget.color; icon.preserveAspect = true; icon.raycastTarget = false;
        // Keep the full 136 x 136 click target and existing Button listeners.
        // Only the visual child is fitted to the artwork's visible bounds.
        hitTarget.sprite = null; hitTarget.type = Image.Type.Simple;
        hitTarget.color = Color.clear; hitTarget.raycastTarget = true;
        button.targetGraphic = icon;
    }
    private static void ConfigureActionIcon(string buttonName, Image image)
    {
        if (image == null) return;
        image.preserveAspect = true;
        if (buttonName == "Btn_Gallery_Open")
        {
            // The original gallery button was a transparent hit target; its
            // visible photo sprite belonged to the now-hidden parent panel.
            var original = SceneObjectFinder.FindComponent<Image>("Bottom_Bar_Panel");
            if (original != null && original.sprite != null)
            {
                image.sprite = original.sprite;
                image.overrideSprite = null;
                image.type = Image.Type.Simple;
                image.color = Color.white;
                image.enabled = true;
            }
        }
        else if (buttonName == "Btn_Refresh")
        {
            // Tint only the arrow, not the dock background or its label.
            image.color = NatureUiTheme.Ink;
        }
    }
    private void DismissResult()
    {
        resultVisibility.Dismiss(ObservationSession.Current.Id);
        RefreshResultVisibility();
    }
    private void ReopenResult()
    {
        resultVisibility.Reopen(); BuildResult(); RefreshResultVisibility();
    }
    private void RefreshResultVisibility()
    {
        bool main = screen == AppScreenFlow.Screen.MainExplore;
        bool open = resultVisibility.IsOpen(ObservationSession.Current.Id);
        result.gameObject.SetActive(main && open);
        reopenResult.gameObject.SetActive(main && !open);
        actionDock.gameObject.SetActive(main);
    }
    private static void PlaceAboveBottom(RectTransform rect, float bottom, float width, float height)
    {
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 0); rect.pivot = new Vector2(.5f, 0);
        rect.anchoredPosition = new Vector2(0, bottom); rect.sizeDelta = new Vector2(width, height);
    }
    private void RefreshExploreLayout()
    {
        if (screen != AppScreenFlow.Screen.MainExplore) return;
        Vector2 size = safe.rect.size;
        if (!resultLayoutDirty && size == lastSafeSize) return;
        if (size.x <= 0 || size.y <= 0) return;
        lastSafeSize = size; resultLayoutDirty = false;
        exploreLayout = NatureExploreLayout.Measure(size.x, size.y, 320);
        PlaceAboveBottom(actionDock, NatureExploreLayout.Margin, exploreLayout.Width, NatureExploreLayout.DockHeight);
        PlaceAboveBottom(reopenResult, NatureExploreLayout.ResultBottom, 260, NatureExploreLayout.ReopenHeight);
        PlaceAboveBottom(result, NatureExploreLayout.ResultBottom, exploreLayout.Width, exploreLayout.CardHeight);
        if (result.gameObject.activeSelf)
        {
            // Set the final width before measuring wrapped text; only the body scrolls.
            LayoutRebuilder.ForceRebuildLayoutImmediate(resultContent);
            float footer = resultActions.gameObject.activeSelf ? 104 : 16;
            float desiredHeight = 104 + footer + LayoutUtility.GetPreferredHeight(resultContent);
            exploreLayout = NatureExploreLayout.Measure(size.x, size.y, desiredHeight);
            PlaceAboveBottom(result, NatureExploreLayout.ResultBottom, exploreLayout.Width, exploreLayout.CardHeight);
        }
    }
    public void Show(AppScreenFlow.Screen value)
    {
        if (screen == AppScreenFlow.Screen.TeacherProfile && value != screen)
        { TTSManager.Instance?.Stop(); ExplorerPreferences.FlushVoiceSave(true); }
        screen = value;
        pageBackdrop.gameObject.SetActive(value == AppScreenFlow.Screen.Dictionary ||
            value == AppScreenFlow.Screen.PlantDetail || value == AppScreenFlow.Screen.TeacherProfile);
        if (value == AppScreenFlow.Screen.Title)
        {
            page.gameObject.SetActive(false); RefreshResultVisibility();
            bubble.gameObject.SetActive(false);
            if (galleryCharacter != null) galleryCharacter.gameObject.SetActive(false);
            return;
        }
        page.gameObject.SetActive(value != AppScreenFlow.Screen.MainExplore && value != AppScreenFlow.Screen.Chat);
        RefreshResultVisibility();
        bubble.gameObject.SetActive(false);
        if (value == AppScreenFlow.Screen.MainExplore) BuildResult();
        else if (value != AppScreenFlow.Screen.Chat)
        {
            GeminiManager.Instance?.ResetSeasonalImages();
            seasonImages.Clear(); NatureUiTheme.Clear(page);
            if (value == AppScreenFlow.Screen.Dictionary) BuildDictionary();
            else if (value == AppScreenFlow.Screen.PlantDetail) BuildDetail();
            else BuildProfile();
        }
        revision = ObservationSession.Current.Revision;
        resultLayoutDirty = true;
    }
    private void Update()
    {
        if (screen == AppScreenFlow.Screen.TeacherProfile) RefreshVoicePanel();
        if (screen == AppScreenFlow.Screen.Title) return;
        if (screen == AppScreenFlow.Screen.MainExplore && resultAudioNotice != null)
        {
            string notice = TTSManager.Instance != null ? TTSManager.Instance.ActivityNotice : "";
            if (resultAudioNotice.text != notice)
            {
                resultAudioNotice.text = notice;
                resultAudioNotice.gameObject.SetActive(!string.IsNullOrEmpty(notice));
                resultLayoutDirty = true;
            }
        }
        if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            if (screen == AppScreenFlow.Screen.Chat || screen == AppScreenFlow.Screen.PlantDetail) AppScreenFlow.GoBack();
            else if (screen != AppScreenFlow.Screen.MainExplore) AppScreenFlow.ShowMainExplore();
            else if (result.gameObject.activeSelf) DismissResult();
        }
        if (screen == AppScreenFlow.Screen.MainExplore && revision != ObservationSession.Current.Revision)
        { RefreshResultVisibility(); BuildResult(); revision = ObservationSession.Current.Revision; }
    }
    private void LateUpdate()
    {
        RefreshExploreLayout();
        bool galleryVisible = RefreshGalleryCharacter();
        RefreshSavedEffect(); // Gallery success claims the simultaneous reward first.
        if (galleryVisible) return;
        var presenter = CharacterARPresenter.Instance;
        var camera = Camera.main;
        bool visible = screen == AppScreenFlow.Screen.MainExplore && presenter != null && presenter.IsWorldVisible && camera != null;
        if (!visible) { bubble.gameObject.SetActive(false); return; }
        Vector3 target = camera.WorldToScreenPoint(presenter.BubblePosition);
        if (target.z <= 0 || target.x < 0 || target.x > Screen.width || target.y < 0 || target.y > Screen.height)
        { bubble.gameObject.SetActive(false); return; }
        RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, target, null, out Vector2 local);
        Rect bounds = safe.rect;
        // Exclude camera action buttons and the result card from the text's legal area.
        bool fits = NatureBubbleLayout.Place(local.x, local.y, 490, 125, bounds.xMin + 20,
            bounds.yMin + exploreLayout.BubbleBottom(result.gameObject.activeSelf), bounds.xMax - 20, bounds.yMax - 30, out float x, out float y);
        bubble.gameObject.SetActive(fits);
        if (fits) { bubble.anchoredPosition = new Vector2(x, y); bubbleText.text = ObservationSession.Current.Bubble; }
    }

    public bool TryGetCharacterScreenArea(out Rect area)
    {
        area=default;
        if(screen!=AppScreenFlow.Screen.MainExplore || safe==null)return false;
        RefreshExploreLayout();
        Rect r=safe.rect;
        Vector2 low=RectTransformUtility.WorldToScreenPoint(null,safe.TransformPoint(new Vector3(r.xMin+24,r.yMin+exploreLayout.BubbleBottom(result.gameObject.activeSelf)+12,0)));
        Vector2 high=RectTransformUtility.WorldToScreenPoint(null,safe.TransformPoint(new Vector3(r.xMax-24,r.yMax-200,0)));
        area=Rect.MinMaxRect(low.x,low.y,high.x,high.y);
        return area.width>0&&area.height>0;
    }
    private bool RefreshGalleryCharacter()
    {
        var session = ObservationSession.Current;
        Rect photo = default;
        bool previewVisible = GalleryManager.Instance != null && GalleryManager.Instance.TryGetPreviewScreenRect(out photo);
        if (!NatureGalleryCharacterPolicy.CanShow((NatureScreen)screen, session, previewVisible))
        {
            if (galleryCharacter != null) galleryCharacter.gameObject.SetActive(false);
            return false;
        }
        EnsureGalleryCharacter();
        if (galleryCharacter == null) return false;
        // Fit inside the actual displayed photograph, above the result/dock, so
        // letterboxing and opening/closing the result do not obscure the character.
        RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, photo.min, null, out Vector2 photoMin);
        RectTransformUtility.ScreenPointToLocalPointInRectangle(safe, photo.max, null, out Vector2 photoMax);
        Rect area = safe.rect;
        float left = Mathf.Max(area.xMin, photoMin.x) + 30;
        float right = Mathf.Min(area.xMax, photoMax.x) - 30;
        float bottom = Mathf.Max(photoMin.y, area.yMin + exploreLayout.BubbleBottom(result.gameObject.activeSelf)) + 28;
        float top = Mathf.Min(area.yMax, photoMax.y) - 30;
        float scale = Mathf.Min(.85f, Mathf.Min((right - left) / 240, (top - bottom) / 430));
        if (scale < .4f)
        {
            galleryCharacter.gameObject.SetActive(false); bubble.gameObject.SetActive(false);
            return true;
        }
        bool plantOnRight = PlantContext.LastBoundingBox640.HasValue && PlantContext.LastBoundingBox640.Value.center.x > 320;
        float x = plantOnRight ? left + 120 * scale : right - 120 * scale;
        galleryCharacter.anchoredPosition = new Vector2(x, bottom);
        galleryCharacter.localScale = Vector3.one * scale;
        bool appearing = !galleryCharacter.gameObject.activeSelf;
        galleryCharacter.gameObject.SetActive(true);
        if (appearing) galleryCharacterMotion.SetBaseMotion(CharacterBaseMotion.Idle);
        if(galleryCelebratedObservation!=session.Id)galleryEffects.StopEffects();
        galleryEffects.SetLoopEffect(CharacterEffect.Celebrate);
        if (galleryCelebratedObservation != session.Id && galleryEffects != null && galleryEffects.CanPlay)
        {
            galleryCelebratedObservation = session.Id;
            if(NatureObservationEffects.Shared.TryPlay(session.Id,CharacterEffect.Celebrate))
            {galleryCharacterMotion.PlayReaction(CharacterReaction.Celebrate);galleryEffects?.PlayOnce(CharacterEffect.Celebrate);}
        }
        bool fits = NatureBubbleLayout.Place(x, bottom + 300 * scale, 490, 125, left,
            bottom + 320 * scale, right, top, out float bx, out float by);
        bubble.gameObject.SetActive(fits);
        if (fits) { bubble.anchoredPosition = new Vector2(bx, by); bubbleText.text = session.Bubble; }
        return true;
    }
    private void EnsureGalleryCharacter()
    {
        if (galleryCharacter != null) return;
        Sprite source = Resources.Load<Sprite>("Character/char_success");
        if (source == null) return;
        Rect sourceRect = source.rect;
        gallerySuccessSprite = Sprite.Create(source.texture,
            new Rect(sourceRect.x + sourceRect.width * .316f, sourceRect.y + sourceRect.height * .063f,
                sourceRect.width * .375f, sourceRect.height * .88f), new Vector2(.5f, 0), source.pixelsPerUnit);
        galleryCharacter = NatureUiTheme.Rect("Gallery_Success_Character", safe);
        galleryCharacter.anchorMin = galleryCharacter.anchorMax = new Vector2(.5f, .5f);
        galleryCharacter.pivot = new Vector2(.5f, 0); galleryCharacter.sizeDelta = new Vector2(240, 300);
        var portrait = NatureUiTheme.Rect("Portrait", galleryCharacter);
        portrait.anchorMin = portrait.anchorMax = new Vector2(.5f, 0); portrait.pivot = new Vector2(.5f, 0);
        portrait.sizeDelta = new Vector2(240, 300); portrait.anchoredPosition = Vector2.zero;
        var image = portrait.gameObject.AddComponent<Image>();
        image.sprite = gallerySuccessSprite; image.preserveAspect = true; image.raycastTarget = false;
        galleryCharacterMotion = portrait.gameObject.AddComponent<CharacterMotionController>();
        galleryCharacterMotion.Initialize(portrait);
        var effectRect=NatureUiTheme.Rect("Gallery_Character_Effects",portrait);
        effectRect.anchorMin=effectRect.anchorMax=new Vector2(.5f,1);effectRect.anchoredPosition=new Vector2(0,-50);
        effectRect.sizeDelta=new Vector2(240,80);
        galleryEffects=effectRect.gameObject.AddComponent<CharacterEmotionEffectController>();galleryEffects.Initialize(effectRect);
        galleryCharacter.gameObject.SetActive(false);
    }
    private RectTransform PageBody(string title, bool back = false)
    {
        var heading = NatureUiTheme.Text("Page_Title", page, title, 45);
        heading.rectTransform.anchorMin = new Vector2(0, 1); heading.rectTransform.anchorMax = Vector2.one;
        heading.rectTransform.offsetMin = new Vector2(back ? 160 : 42, -135); heading.rectTransform.offsetMax = new Vector2(-32, -35);
        if (back)
        {
            var button = NatureUiTheme.Button(page, "뒤로", AppScreenFlow.GoBack, false);
            var rect = (RectTransform)button.transform; rect.anchorMin = rect.anchorMax = new Vector2(0, 1);
            rect.pivot = new Vector2(0, 1); rect.anchoredPosition = new Vector2(32, -36); rect.sizeDelta = new Vector2(112, 76);
        }
        else BottomNavigation();
        return NatureUiTheme.Scroll(page, 155, back ? 28 : 142, out _);
    }
    private void BottomNavigation()
    {
        var bar = NatureUiTheme.Panel("Nature_BottomNav", page, Color.white, false);
        bar.anchorMin = Vector2.zero; bar.anchorMax = new Vector2(1, 0); bar.offsetMin = Vector2.zero; bar.offsetMax = new Vector2(0, 116);
        var layout = bar.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.padding = new RectOffset(22, 22, 14, 14); layout.spacing = 16;
        layout.childControlWidth = layout.childControlHeight = layout.childForceExpandWidth = layout.childForceExpandHeight = true;
        NatureUiTheme.Button(bar, "탐험하기", AppScreenFlow.ShowMainExplore, false);
        NatureUiTheme.Button(bar, "탐험 기록", AppScreenFlow.ShowDictionary, screen == AppScreenFlow.Screen.Dictionary);
        NatureUiTheme.Button(bar, "나의 탐험가", AppScreenFlow.ShowTeacherProfile, screen == AppScreenFlow.Screen.TeacherProfile);
    }
    private void BuildResult()
    {
        savedNoticeLabel = null;
        NatureUiTheme.Clear(resultHeading);
        NatureUiTheme.Clear(resultContent);
        NatureUiTheme.Clear(resultActions);
        var session = ObservationSession.Current;
        string title = !session.Active ? "오늘은 어떤 식물을 만날까요?" : session.Outcome == ObservationOutcome.Analyzing ? "사진을 살펴보고 있어요" :
            session.Outcome == ObservationOutcome.NotFound ? "식물을 찾지 못했어요" : session.HasPlant ? session.PlantName : "촬영을 다시 준비해 주세요";
        var headingRow = resultHeading;
        byte[] photo = PlantContext.LastCapturedJpgBytes;
        if (session.HasPlant && photo != null && photo.Length > 0)
        {
            var image = NatureUiTheme.Photo(headingRow, System.Convert.ToBase64String(photo), 76);
            var layout = image.transform.parent.GetComponent<LayoutElement>();
            layout.minWidth = layout.preferredWidth = 100; layout.flexibleWidth = 0;
        }
        var heading = NatureUiTheme.Text("Result_Title", headingRow, title, 36);
        heading.alignment = TextAlignmentOptions.MidlineLeft;
        heading.enableAutoSizing = false;
        heading.maxVisibleLines = 2; heading.overflowMode = TextOverflowModes.Ellipsis;
        heading.GetComponent<RectTransform>().sizeDelta = Vector2.zero;
        var headingLayout = heading.gameObject.AddComponent<LayoutElement>();
        headingLayout.minWidth = headingLayout.preferredWidth = 0; headingLayout.flexibleWidth = 1;
        string status = !session.Active ? AppStartupController.ExplorationNotice : NatureExplorePresentation.Status(session);
        NatureUiTheme.Text("Result_Status", resultContent, status, 28, NatureUiTheme.Muted);
        resultAudioNotice = NatureUiTheme.Text("Result_Audio_Status", resultContent, "", 26, NatureUiTheme.Muted);
        resultAudioNotice.gameObject.SetActive(false);
        string placement = session.CanPlace && !session.PlacementValid ? "주변 바닥을 비춘 뒤, 캐릭터가 설 자리를 눌러 주세요." : "";
        if (!string.IsNullOrEmpty(placement)) NatureUiTheme.Text("Placement_Save", resultContent, placement, 23, NatureUiTheme.Green);
        if(!string.IsNullOrEmpty(session.SaveNotice))
        {
            savedNoticeLabel=NatureUiTheme.Text("Save_Notice",resultContent,session.SaveNotice,25,NatureUiTheme.Green);
            if(session.SaveState==ObservationSaveState.Saved)
            {
                NatureUiTheme.Height(savedNoticeLabel,72);
                savedNoticeLabel.alignment=TextAlignmentOptions.MidlineLeft;
            }
        }
        bool actions = session.Detail != null || (session.HasPlant && !session.DescriptionPending && session.Detail == null);
        resultActions.gameObject.SetActive(actions);
        var bodyRect = (RectTransform)resultScroll.transform;
        NatureUiTheme.Stretch(bodyRect, 24, actions ? 104 : 16, 24, 104);
        var row = resultActions;
        if (session.Detail != null) NatureUiTheme.Button(row, "자세히 보기", () => AppScreenFlow.OpenDetail(session.Detail));
        if (session.HasPlant && !session.DescriptionPending && session.Detail == null)
            NatureUiTheme.Button(row, "설명 재시도", () => CharacterDirector.Instance?.RetryRecognition(), false);
        reopenLabel.text = session.Active ? "결과 보기" : "촬영 안내 보기";
        resultScroll.StopMovement(); resultScroll.verticalNormalizedPosition = 1;
        resultLayoutDirty = true;
    }
    private void RefreshSavedEffect()
    {
        var session=ObservationSession.Current;
        bool visible=screen==AppScreenFlow.Screen.MainExplore && result.gameObject.activeInHierarchy &&
            session.SaveState==ObservationSaveState.Saved && savedNoticeLabel!=null && savedNoticeLabel.gameObject.activeInHierarchy;
        if(visible)
        {
            RectTransform label=savedNoticeLabel.rectTransform;
            Vector3 point=label.TransformPoint(new Vector3(label.rect.xMax-80,label.rect.center.y,0));
            Vector3 viewportPoint=resultScroll.viewport.InverseTransformPoint(point);
            Rect viewport=resultScroll.viewport.rect;
            // The whole symbol area must fit the viewport, not just its center.
            visible=viewportPoint.y-36>=viewport.yMin && viewportPoint.y+36<=viewport.yMax && label.rect.width>=300;
            savedEffectArea.position=point;
        }
        savedEffects.SetSuppressed(!visible);
        if(session.SaveState!=ObservationSaveState.Saved)
        { savedEffects.StopEffects(); return; }
        if(savedFeedbackObservation==session.Id)return;
        // A save observed while hidden is skipped, not queued for an unrelated later reopen.
        savedFeedbackObservation=session.Id;
        if(visible && savedEffects.CanPlay && NatureObservationEffects.Shared.TryPlay(session.Id,CharacterEffect.Saved))
            savedEffects.PlayOnce(CharacterEffect.Saved);
    }
    private void BuildDictionary()
    {
        var content = PageBody("탐험 기록");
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
    private void BuildDetail()
    {
        var entry = NatureDetailPresentation.From(AppScreenFlow.SelectedDetail);
        var content = PageBody("식물 이야기", true);
        if (entry == null) { NatureUiTheme.Text("NoDetail", content, "아직 식물 정보를 준비하지 못했어요."); return; }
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
        NatureUiTheme.Photo(content, entry.capturedPhotoBase64, 400);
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
    public static string DetailText(string value) => NatureDetailPresentation.Text(value);
    public static string DetailSpeech(PlantSaveEntry entry) => NatureDetailPresentation.Speech(entry);
    private static void DetailSection(Transform parent, string title, string text)
    {
        var card = NatureUiTheme.Panel(title, parent, Color.white); NatureUiTheme.Vertical(card, 28, 18);
        NatureUiTheme.Text("Title", card, title, 34); NatureUiTheme.Text("Body", card, DetailText(text), 30);
    }
    public Image FindSeasonImage(string slot) => seasonImages.TryGetValue(slot, out var image) ? image : null;
    private void BuildProfile()
    {
        var content = PageBody("나의 탐험가");
        int count = LocalDBManager.Instance != null ? LocalDBManager.Instance.GetFilledSlotCount() : 0;
        var hero = NatureUiTheme.Panel("Explorer_Card", content, Color.white); NatureUiTheme.Vertical(hero, 28, 16);
        var heroRow = NatureUiTheme.Row(hero, 200);
        heroRow.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false;
        var portrait = NatureUiTheme.Rect("Explorer_Portrait", heroRow);
        var portraitLayout = portrait.gameObject.AddComponent<LayoutElement>();
        portraitLayout.minWidth = portraitLayout.preferredWidth = 160; portraitLayout.flexibleWidth = 0;
        var image = portrait.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
        Sprite original = Resources.Load<Sprite>("Character/char_idle");
        if (original != null)
        {
            Rect r = original.rect;
            var owner = portrait.gameObject.AddComponent<NaturePhotoOwner>();
            owner.Sprite = Sprite.Create(original.texture, new Rect(r.x + r.width * .215f, r.y + r.height * .07f,
                r.width * .63f, r.height * .875f), new Vector2(.5f,.5f), original.pixelsPerUnit);
            image.sprite = owner.Sprite; // Only this cropped Sprite is owned; keep the Resources texture.
        }
        else image.color = Color.clear;
        var intro = NatureUiTheme.Rect("Explorer_Introduction", heroRow); NatureUiTheme.Vertical(intro, 0, 14);
        intro.gameObject.AddComponent<LayoutElement>().flexibleWidth = 1;
        NatureUiTheme.Text("Explorer_Title", intro, ExplorerProgress.Title(count), 40);
        NatureUiTheme.Text("Explorer_Intro", intro, "작은 발견이 모여 자연과 더 가까워져요.", 29, NatureUiTheme.Muted);
        DetailSection(content, $"함께 알아본 식물  {count}종", ExplorerProgress.Next(count));
        var settings = NatureUiTheme.Panel("Preferences", content, Color.white); NatureUiTheme.Vertical(settings, 28, 20);
        NatureUiTheme.Text("Settings_Title", settings, "탐험 설정", 36);
        NatureUiTheme.Button(settings, "음성 자동 재생  " + (ExplorerPreferences.AutoVoice ? "켜짐" : "꺼짐"), () =>
        { ExplorerPreferences.AutoVoice = !ExplorerPreferences.AutoVoice; if (!ExplorerPreferences.AutoVoice) CharacterDirector.Instance?.PauseSpeech(); Show(screen); }, false);
        NatureUiTheme.Text("Voice_Hint", settings, "꺼 두어도 ‘설명 듣기’를 누르면 음성을 들을 수 있어요.", 26, NatureUiTheme.Muted);
        BuildVoicePreferences(content);
        DetailSection(content, "이렇게 탐험해요", "1. 꽃이나 잎을 화면에 담고 촬영해요.\n2. 캐릭터와 짧은 이야기를 살펴봐요.\n3. 자세히 보거나 궁금한 것을 질문해요.\n4. 탐험 기록에서 발견한 식물을 다시 만나요.");
    }
    private void BuildVoicePreferences(Transform content)
    {
        geminiVoiceRows.Clear();
        var panel = NatureUiTheme.Panel("Voice_Preferences",content,Color.white); NatureUiTheme.Vertical(panel,28,22);
        NatureUiTheme.Text("Title",panel,"목소리 설정",36);
        voiceChoiceButton = NatureUiTheme.Button(panel,"목소리 고르기",ToggleVoiceList,false);
        voiceChoiceLabel = voiceChoiceButton.GetComponentInChildren<TextMeshProUGUI>();
        voiceComparisonHint=NatureUiTheme.Text("Cloud_Voice_Hint",panel,"",26,NatureUiTheme.Muted);

        // Keep the chooser in the page's existing scroll view; opening it must not reset the page or save a voice.
        geminiVoiceList = NatureUiTheme.Rect("Gemini_Voice_List",panel); NatureUiTheme.Vertical(geminiVoiceList,0,18);
        foreach(var preset in GeminiSpeechPolicy.Voices)
        {
            string id=preset.Id;
            var card=NatureUiTheme.Panel("Voice_"+id,geminiVoiceList,NatureUiTheme.Background); NatureUiTheme.Vertical(card,22,12);
            NatureUiTheme.Text("Name",card,preset.Name,30);
            NatureUiTheme.Text("Description",card,preset.Description,26,NatureUiTheme.Muted);
            var actions=NatureUiTheme.Row(card,80);
            var preview=NatureUiTheme.Button(actions,"미리 듣기",()=>
            {
                voiceSettingsOpenNotice=null;
                var manager=TTSManager.Instance;
                if(manager!=null && manager.IsPreviewing && manager.PreviewGeminiVoiceId==id)manager.Stop();
                else manager?.PreviewGeminiVoice(id);
                RefreshVoicePanel();
            },false);
            var select=NatureUiTheme.Button(actions,"이 목소리 선택",()=>
            {
                voiceSettingsOpenNotice=null;
                TTSManager.Instance?.SelectGeminiVoice(id); RefreshVoicePanel();
            });
            geminiVoiceRows.Add(new VoiceChoiceRow{Id=id,Preview=preview,Select=select,
                SelectLabel=select.GetComponentInChildren<TextMeshProUGUI>(),PreviewLabel=preview.GetComponentInChildren<TextMeshProUGUI>()});
        }
        phoneVoiceButton=NatureUiTheme.Button(geminiVoiceList,"휴대폰 기본 목소리 사용",()=>
        {
            voiceSettingsOpenNotice=null;
            TTSManager.Instance?.UsePhoneVoice(); RefreshVoicePanel();
        },false);
        geminiVoiceList.gameObject.SetActive(voiceListExpanded);

        phoneVoiceControls=NatureUiTheme.Rect("Phone_Voice_Controls",panel); NatureUiTheme.Vertical(phoneVoiceControls,0,18);
        phoneVoiceChoiceButton=NatureUiTheme.Button(phoneVoiceControls,"휴대폰 목소리 선택",CycleVoice,false);
        phoneVoiceChoiceLabel=phoneVoiceChoiceButton.GetComponentInChildren<TextMeshProUGUI>();
        var voiceActions = NatureUiTheme.Row(phoneVoiceControls, 80);
        refreshVoicesButton = NatureUiTheme.Button(voiceActions,"목소리 다시 찾기",()=>
        {
            voiceSettingsOpenNotice=null;
            TTSManager.Instance?.RefreshVoiceOptions(); RefreshVoicePanel();
        },false);
        systemVoicesButton = NatureUiTheme.Button(voiceActions,"휴대폰 음성 설정",()=>
        {
            voiceSettingsOpenNotice=TTSManager.Instance!=null && TTSManager.Instance.OpenSystemVoiceSettings()
                ? null : "음성 설정을 열지 못했어요. 휴대폰 설정에서 음성 출력을 찾아 주세요.";
            RefreshVoicePanel();
        },false);
        pitchSlider=VoiceSlider(panel,"높낮이", "낮게", "높게", .8f,1.4f,ExplorerPreferences.VoicePitch,v=>ExplorerPreferences.VoicePitch=v);
        rateSlider=VoiceSlider(panel,"읽는 속도", "천천히", "빠르게", .7f,1.2f,ExplorerPreferences.VoiceRate,v=>ExplorerPreferences.VoiceRate=v);
        voiceAdjustmentHint=NatureUiTheme.Text("Voice_Adjustment_Hint",panel,"",26,NatureUiTheme.Muted);
        previewVoiceButton = NatureUiTheme.Button(panel,"미리 듣기",()=>TTSManager.Instance?.TogglePreview());
        NatureUiTheme.Button(panel,"목소리 설정 초기화",()=>
        {
            voiceSettingsOpenNotice=null;
            TTSManager.Instance?.ResetSpeechVoice(); RefreshVoicePanel();
        },false);
        voiceSettingsHint = NatureUiTheme.Text("Voice_Settings_Hint",panel,"",26,NatureUiTheme.Muted);
        RefreshVoicePanel();
    }

    private void ToggleVoiceList()
    {
        voiceListExpanded=!voiceListExpanded;
        if(!voiceListExpanded && TTSManager.Instance!=null && TTSManager.Instance.IsPreviewing)TTSManager.Instance.Stop();
        if(geminiVoiceList!=null)geminiVoiceList.gameObject.SetActive(voiceListExpanded);
        RefreshVoicePanel();
    }

    private Slider VoiceSlider(Transform parent,string title,string low,string high,float min,float max,float value,UnityEngine.Events.UnityAction<float> changed)
    {
        var row = NatureUiTheme.Rect("Slider_"+title,parent); NatureUiTheme.Height(row,160);
        var label=NatureUiTheme.Text("Title",row,title+"  "+value.ToString("0.0"),30);
        if(title=="높낮이")pitchValueLabel=label;else rateValueLabel=label;
        label.rectTransform.anchorMin=new Vector2(0,1); label.rectTransform.anchorMax=Vector2.one;
        label.rectTransform.offsetMin=new Vector2(0,-42); label.rectTransform.offsetMax=Vector2.zero;
        var rect=NatureUiTheme.Rect("Touch_Area",row);
        rect.anchorMin=Vector2.zero;rect.anchorMax=Vector2.one;rect.offsetMin=new Vector2(24,38);rect.offsetMax=new Vector2(-24,-48);
        var hit=rect.gameObject.AddComponent<Image>(); hit.color=new Color(1,1,1,.001f);
        var track=NatureUiTheme.Panel("Track",rect,NatureUiTheme.Pale,false);
        track.anchorMin=new Vector2(0,.5f);track.anchorMax=new Vector2(1,.5f);track.sizeDelta=new Vector2(0,14);
        track.GetComponent<Graphic>().raycastTarget=false;
        var fill=NatureUiTheme.Panel("Fill",track,NatureUiTheme.Green,false);NatureUiTheme.Stretch(fill);
        fill.GetComponent<Graphic>().raycastTarget=false;
        var handleArea=NatureUiTheme.Rect("HandleSlideArea",rect);
        handleArea.anchorMin=new Vector2(0,.5f);handleArea.anchorMax=new Vector2(1,.5f);
        handleArea.sizeDelta=new Vector2(0,54);
        var thumb=NatureUiTheme.Panel("Thumb",handleArea,NatureUiTheme.Green);thumb.sizeDelta=new Vector2(54,0);
        var slider=rect.gameObject.AddComponent<Slider>();slider.minValue=min;slider.maxValue=max;
        slider.fillRect=fill;slider.handleRect=thumb;slider.targetGraphic=thumb.GetComponent<Graphic>();
        slider.direction=Slider.Direction.LeftToRight;slider.SetValueWithoutNotify(value);
        foreach(bool right in new[]{false,true})
        {
            var ends=NatureUiTheme.Text(right?"High":"Low",row,right?high:low,24,NatureUiTheme.Muted);
            ends.alignment=right?TextAlignmentOptions.TopRight:TextAlignmentOptions.TopLeft;
            ends.rectTransform.anchorMin=Vector2.zero;ends.rectTransform.anchorMax=new Vector2(1,0);
            ends.rectTransform.offsetMin=Vector2.zero;ends.rectTransform.offsetMax=new Vector2(0,34);
        }
        slider.onValueChanged.AddListener(v=>{TTSManager.Instance?.Stop();changed(v);label.text=title+"  "+v.ToString("0.0");});
        return slider;
    }

    private void CycleVoice()
    {
        var manager=TTSManager.Instance;if(manager==null || manager.UsesGeminiVoice || !manager.CanPreview || manager.VoiceOptions.Count==0)return;
        manager.Stop();int current=-1;
        for(int i=0;i<manager.VoiceOptions.Count;i++)if(manager.VoiceOptions[i].Id==ExplorerPreferences.VoiceId)current=i;
        int next=(current+2)%(manager.VoiceOptions.Count+1)-1;
        ExplorerPreferences.SelectVoice(manager.VoiceEngine,next<0?"":manager.VoiceOptions[next].Id);
        manager.ApplyVoicePreferences(); RefreshVoicePanel();
    }

    private void RefreshVoicePanel()
    {
        if(voiceChoiceLabel==null || voiceSettingsHint==null || previewVoiceButton==null)return;
        var manager=TTSManager.Instance;string name="휴대폰 기본 목소리";
        bool cloud=manager!=null?manager.UsesGeminiVoice:ExplorerPreferences.UseCloudVoice;
        string selected=manager!=null?manager.SelectedGeminiVoiceId:ExplorerPreferences.CloudVoiceId;
        if(cloud)foreach(var preset in GeminiSpeechPolicy.Voices)if(preset.Id==selected){name=preset.Name;break;}
        voiceChoiceLabel.text=name+(voiceListExpanded?" · 목록 닫기":" · 목소리 고르기");
        voiceComparisonHint.text=cloud?"새 답변을 읽을 때 인터넷이 필요해요. 미리 듣기는 저장된 예문이에요.":"휴대폰 목소리를 사용 중이에요. 목소리 고르기에서 선생님 목소리도 들어 볼 수 있어요.";
        voiceChoiceButton.interactable=manager!=null;
        if(phoneVoiceControls!=null)phoneVoiceControls.gameObject.SetActive(!cloud);
        if(phoneVoiceButton!=null)
        {
            phoneVoiceButton.interactable=manager!=null && cloud;
            phoneVoiceButton.GetComponentInChildren<TextMeshProUGUI>().text=cloud?"휴대폰 기본 목소리 사용":"휴대폰 목소리 사용 중";
        }
        foreach(var row in geminiVoiceRows)
        {
            bool chosen=cloud && row.Id==selected;
            row.Preview.interactable=manager!=null;
            row.PreviewLabel.text=manager!=null && manager.IsPreviewing && manager.PreviewGeminiVoiceId==row.Id?"듣기 멈춤":"미리 듣기";
            row.Select.interactable=manager!=null && !chosen;
            row.SelectLabel.text=chosen?"선택됨":"이 목소리 선택";
        }
        if(pitchSlider!=null){pitchSlider.SetValueWithoutNotify(ExplorerPreferences.VoicePitch);pitchValueLabel.text="높낮이  "+ExplorerPreferences.VoicePitch.ToString("0.0");}
        if(rateSlider!=null){rateSlider.SetValueWithoutNotify(ExplorerPreferences.VoiceRate);rateValueLabel.text="읽는 속도  "+ExplorerPreferences.VoiceRate.ToString("0.0");}
        string phoneName="휴대폰 기본 목소리";
        if(manager!=null)for(int i=0;i<manager.VoiceOptions.Count;i++)
            if(manager.VoiceOptions[i].Id==ExplorerPreferences.VoiceId)phoneName="한국어 목소리 "+(i+1)+(manager.VoiceOptions[i].Network?" · 인터넷 필요":"");
        bool selectable=manager!=null && manager.CanPreview && manager.VoiceOptions.Count>0;
        if(phoneVoiceChoiceLabel!=null)phoneVoiceChoiceLabel.text=selectable?phoneName+"  ›":phoneName;
        if(phoneVoiceChoiceButton!=null)phoneVoiceChoiceButton.interactable=!cloud && selectable;
        previewVoiceButton.interactable=manager!=null && manager.CanPreview;
        refreshVoicesButton.interactable=manager!=null && manager.CanRefreshVoices;
        systemVoicesButton.interactable=Application.platform==RuntimePlatform.Android && !Application.isEditor;
        bool previewActive=manager!=null && manager.IsPreviewing;
        previewVoiceButton.GetComponentInChildren<TextMeshProUGUI>().text=previewActive?"듣기 멈춤":"선택한 목소리 미리 듣기";
        voiceAdjustmentHint.text=cloud?"미리 듣기는 원래 음색 예문이에요. 높낮이·속도는 새 답변을 읽을 때 반영돼요. 느낌은 목소리마다 조금 달라요.":"높낮이와 속도는 휴대폰 목소리에 적용돼요.";
        voiceSettingsHint.text=voiceSettingsOpenNotice ?? (manager!=null?manager.SpeechStatus:"음성을 준비하고 있어요…");
    }

    private void OnDestroy()
    {
        foreach (var sprite in actionIconSprites) if (sprite != null) Destroy(sprite);
        if (gallerySuccessSprite != null) Destroy(gallerySuccessSprite);
        if (Instance == this) Instance = null;
    }
}
