using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 프로필(선생님) 탭 — 음성 인식(STT)으로 질문하고, 답변은 TTS + 대화 로그로 표시한다.
/// </summary>
[DefaultExecutionOrder(90)]
public class TeacherProfilePanelManager : MonoBehaviour
{
    public static TeacherProfilePanelManager Instance { get; private set; }
    public static bool IsVisible => Instance != null && Instance.m_IsVisible;

    private const string PanelName = "Panel_Teacher_Profile";
    private const int LayoutVersion = 2;

    private const float CardPosY = 505f;
    private const float CardWidth = 920f;
    private const float CardHeight = 220f;
    private const float BubbleWidth = 600f;
    private const float AvatarSize = 140f;
    private const float ConversationBubbleUser = 420f;
    private const float ConversationBubbleTeacher = 560f;

    private const string WelcomeMessage =
        "안녕! 나는 <color=#1E88E5>자연 선생님</color>이야.\n" +
        "아래 <color=#1E88E5>마이크 버튼</color>을 누르고\n" +
        "궁금한 걸 말해봐!";

    [SerializeField] private Sprite teacherAvatarSprite;

    private GameObject panelRoot;
    private RectTransform conversationScrollRect;
    private RectTransform conversationContent;
    private ScrollRect conversationScroll;
    private TextMeshProUGUI statusText;
    private TextMeshProUGUI partialUserText;
    private GameObject partialUserRow;
    private Button micButton;
    private TMP_FontAsset maplestoryFont;
    private bool m_IsVisible;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(this);
            return;
        }

        ResolveAvatarSprite();
        maplestoryFont = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        EnsurePanelBuilt();
        Hide();
    }

    public void Show()
    {
        // Legacy entry point routes to the explorer profile, not a second chatbot.
        AppScreenFlow.ShowTeacherProfile();
    }

    public void Hide()
    {
        if (panelRoot != null)
            panelRoot.SetActive(false);

        m_IsVisible = false;
        ClearPartialUserRow();
        RefreshBottomNavigation();
    }

    public void UpdatePartialSpeech(string text)
    {
        if (!m_IsVisible || string.IsNullOrWhiteSpace(text))
            return;

        EnsurePartialUserRow();
        partialUserRow.SetActive(true);
        partialUserText.text = text;
        SetStatus("듣고 있어요...");
        ScrollToBottom();
    }

    public void ConfirmUserSpeech(string text)
    {
        if (!m_IsVisible || string.IsNullOrWhiteSpace(text))
            return;

        ClearPartialUserRow();
        AppendMessage(text, true);
        SetStatus(string.Empty);
        ScrollToBottom();
    }

    public void SetProcessing(bool processing)
    {
        IsProcessing = processing;
        if (!m_IsVisible)
            return;

        SetStatus(processing ? "선생님이 답을 준비하고 있어요..." : string.Empty);
    }

    public bool IsProcessing { get; private set; }

    public void CancelListening()
    {
        ClearPartialUserRow();
        SetProcessing(false);
    }

    public void SetStatusListening()
    {
        if (!m_IsVisible)
            return;

        SetListeningFeedback(true);
        SetStatus("듣고 있어요... 다시 누르면 취소돼요.");
    }

    public void SetListeningFeedback(bool listening)
    {
        if (micButton == null) return;
        var label = micButton.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.text = listening ? "취소" : "말하기";
        if (micButton.image != null)
            micButton.image.color = listening ? new Color(0.8f, 0.22f, 0.2f) : new Color(0.17f, 0.55f, 0.28f, 0.95f);
    }

    public void OnTeacherAnswerReceived(string answer)
    {
        if (!m_IsVisible || string.IsNullOrWhiteSpace(answer))
            return;

        SetProcessing(false);
        AppendMessage(answer, false);
        ScrollToBottom();

        if (TTSManager.Instance != null)
            TTSManager.Instance.Speak(StripRichText(answer));
    }

    public void OnTeacherError(string message)
    {
        if (!m_IsVisible)
            return;

        SetProcessing(false);
        string safe = string.IsNullOrWhiteSpace(message)
            ? "잠시 문제가 생겼어요. 다시 말해줄래?"
            : message;
        AppendMessage(safe, false);
        ScrollToBottom();

        if (TTSManager.Instance != null)
            TTSManager.Instance.Speak(StripRichText(safe));
    }

    private static void RefreshBottomNavigation()
    {
        if (BottomNavVisibilityManager.Instance != null)
            BottomNavVisibilityManager.Instance.RefreshVisibility();
    }

    private void CloseOtherScreens()
    {
        GameObject dictionary = SceneObjectFinder.Find("Plant_Dictionary_Panel");
        if (dictionary != null)
            dictionary.SetActive(false);

        GameObject infoCard = SceneObjectFinder.Find("Plant_Info_Card_Panel");
        if (infoCard != null)
            infoCard.SetActive(false);

        if (FlowerARDisplayManager.Instance != null)
            FlowerARDisplayManager.Instance.ClearActiveModel();
    }

    private void ResolveAvatarSprite()
    {
        if (teacherAvatarSprite != null)
            return;

        teacherAvatarSprite = Resources.Load<Sprite>("TeacherProfile/teacher_avatar");
    }

    private void EnsurePanelBuilt()
    {
        DestroyStalePanel();

        if (panelRoot == null)
            panelRoot = BuildPanelRoot();

        ApplyFullLayout();
    }

    private void DestroyStalePanel()
    {
        GameObject existing = SceneObjectFinder.Find(PanelName);
        if (existing == null)
            return;

        Transform marker = existing.transform.Find($"LayoutVersion_{LayoutVersion}");
        if (marker != null)
        {
            panelRoot = existing;
            return;
        }

        if (Application.isPlaying)
            Destroy(existing);
        else
            DestroyImmediate(existing);

        panelRoot = null;
        conversationContent = null;
        conversationScroll = null;
        conversationScrollRect = null;
        statusText = null;
        partialUserRow = null;
        partialUserText = null;
        micButton = null;
    }

    private GameObject BuildPanelRoot()
    {
        Canvas canvas = FindOverlayCanvas();
        if (canvas == null)
            return null;

        panelRoot = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
        panelRoot.transform.SetParent(canvas.transform, false);

        RectTransform panelRect = panelRoot.GetComponent<RectTransform>();
        panelRect.anchorMin = Vector2.zero;
        panelRect.anchorMax = Vector2.one;
        panelRect.offsetMin = new Vector2(0f, 190f);
        panelRect.offsetMax = Vector2.zero;

        Image panelBg = panelRoot.GetComponent<Image>();
        panelBg.color = new Color(0.97f, 0.98f, 0.95f, 0.98f);
        panelBg.raycastTarget = true;

        new GameObject($"LayoutVersion_{LayoutVersion}", typeof(RectTransform)).transform.SetParent(panelRoot.transform, false);

        BuildTeacherCard(panelRoot.transform);
        BuildConversationScroll(panelRoot.transform);
        BuildMicButton(panelRoot.transform);
        return panelRoot;
    }

    private void BuildTeacherCard(Transform parent)
    {
        GameObject card = CreateUiObject("Teacher_Card", parent);
        RectTransform cardRect = card.GetComponent<RectTransform>();
        cardRect.anchorMin = new Vector2(0.5f, 0.5f);
        cardRect.anchorMax = new Vector2(0.5f, 0.5f);
        cardRect.pivot = new Vector2(0.5f, 0.5f);
        cardRect.sizeDelta = new Vector2(CardWidth, CardHeight);
        cardRect.anchoredPosition = new Vector2(0f, CardPosY);

        Image cardBg = card.AddComponent<Image>();
        cardBg.color = new Color(1f, 1f, 1f, 0.96f);
        cardBg.raycastTarget = false;

        float rowLeft = -CardWidth * 0.5f + 28f;
        float rowTop = CardHeight * 0.5f - 28f;

        GameObject avatarObj = CreateUiObject("Img_Teacher_Avatar", card.transform);
        RectTransform avatarRect = avatarObj.GetComponent<RectTransform>();
        avatarRect.anchorMin = new Vector2(0.5f, 0.5f);
        avatarRect.anchorMax = new Vector2(0.5f, 0.5f);
        avatarRect.pivot = new Vector2(0f, 1f);
        avatarRect.sizeDelta = new Vector2(AvatarSize, AvatarSize);
        avatarRect.anchoredPosition = new Vector2(rowLeft, rowTop);

        Image avatarImage = avatarObj.AddComponent<Image>();
        avatarImage.preserveAspect = true;
        avatarImage.raycastTarget = false;
        if (teacherAvatarSprite != null)
            avatarImage.sprite = teacherAvatarSprite;

        GameObject bubble = CreateUiObject("Teacher_Message_Bubble", card.transform);
        RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
        bubbleRect.anchorMin = new Vector2(0.5f, 0.5f);
        bubbleRect.anchorMax = new Vector2(0.5f, 0.5f);
        bubbleRect.pivot = new Vector2(0f, 1f);
        bubbleRect.sizeDelta = new Vector2(BubbleWidth, 150f);
        bubbleRect.anchoredPosition = new Vector2(rowLeft + AvatarSize + 24f, rowTop);

        Image bubbleBg = bubble.AddComponent<Image>();
        bubbleBg.color = new Color(0.93f, 0.97f, 1f, 1f);
        bubbleBg.raycastTarget = false;

        GameObject textObj = CreateUiObject("Text_Teacher_Message", bubble.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(20f, 14f);
        textRect.offsetMax = new Vector2(-20f, -14f);

        TextMeshProUGUI message = textObj.AddComponent<TextMeshProUGUI>();
        message.text = WelcomeMessage;
        message.fontSize = 24f;
        message.alignment = TextAlignmentOptions.TopLeft;
        message.color = new Color(0.12f, 0.16f, 0.2f, 1f);
        message.richText = true;
        message.enableWordWrapping = true;
        message.overflowMode = TextOverflowModes.Overflow;
        ApplyFont(message);

        ContentSizeFitter bubbleFitter = bubble.AddComponent<ContentSizeFitter>();
        bubbleFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        bubbleFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        LayoutElement bubbleLayout = bubble.AddComponent<LayoutElement>();
        bubbleLayout.minWidth = BubbleWidth;
        bubbleLayout.preferredWidth = BubbleWidth;
    }

    private void BuildConversationScroll(Transform parent)
    {
        GameObject scrollObj = CreateUiObject("Conversation_Scroll", parent);
        conversationScrollRect = scrollObj.GetComponent<RectTransform>();
        conversationScrollRect.anchorMin = new Vector2(0.04f, 0.17f);
        conversationScrollRect.anchorMax = new Vector2(0.96f, 0.68f);
        conversationScrollRect.offsetMin = Vector2.zero;
        conversationScrollRect.offsetMax = Vector2.zero;

        Image scrollBg = scrollObj.AddComponent<Image>();
        scrollBg.color = new Color(1f, 1f, 1f, 0.45f);
        scrollBg.raycastTarget = true;

        conversationScroll = scrollObj.AddComponent<ScrollRect>();
        conversationScroll.horizontal = false;
        conversationScroll.movementType = ScrollRect.MovementType.Clamped;
        conversationScroll.scrollSensitivity = 24f;

        GameObject viewport = CreateUiObject("Viewport", scrollObj.transform);
        RectTransform viewportRect = viewport.GetComponent<RectTransform>();
        StretchFull(viewportRect, 6f);

        Image viewportImage = viewport.AddComponent<Image>();
        viewportImage.color = new Color(1f, 1f, 1f, 0.01f);
        Mask mask = viewport.AddComponent<Mask>();
        mask.showMaskGraphic = false;

        GameObject content = CreateUiObject("Conversation_Content", viewport.transform);
        conversationContent = content.GetComponent<RectTransform>();
        conversationContent.anchorMin = new Vector2(0f, 1f);
        conversationContent.anchorMax = new Vector2(1f, 1f);
        conversationContent.pivot = new Vector2(0.5f, 1f);
        conversationContent.anchoredPosition = Vector2.zero;
        conversationContent.sizeDelta = new Vector2(0f, 0f);

        VerticalLayoutGroup contentLayout = content.AddComponent<VerticalLayoutGroup>();
        contentLayout.padding = new RectOffset(10, 10, 10, 10);
        contentLayout.spacing = 14f;
        contentLayout.childAlignment = TextAnchor.UpperLeft;
        contentLayout.childControlWidth = true;
        contentLayout.childControlHeight = true;
        contentLayout.childForceExpandWidth = true;
        contentLayout.childForceExpandHeight = false;

        ContentSizeFitter fitter = content.AddComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        conversationScroll.viewport = viewportRect;
        conversationScroll.content = conversationContent;

        GameObject statusObj = CreateUiObject("Text_Conversation_Status", content.transform);
        LayoutElement statusLayout = statusObj.AddComponent<LayoutElement>();
        statusLayout.preferredHeight = 30f;
        statusText = statusObj.AddComponent<TextMeshProUGUI>();
        statusText.fontSize = 18f;
        statusText.alignment = TextAlignmentOptions.Center;
        statusText.color = new Color(0.35f, 0.45f, 0.38f, 1f);
        ApplyFont(statusText);
        statusObj.SetActive(false);
    }

    private void BuildMicButton(Transform parent)
    {
        GameObject micObj = CreateUiObject("Btn_Teacher_Voice", parent);
        RectTransform micRect = micObj.GetComponent<RectTransform>();
        micRect.anchorMin = new Vector2(0.5f, 0f);
        micRect.anchorMax = new Vector2(0.5f, 0f);
        micRect.pivot = new Vector2(0.5f, 0f);
        micRect.sizeDelta = new Vector2(240f, 72f);
        micRect.anchoredPosition = new Vector2(0f, 28f);

        Image micImage = micObj.AddComponent<Image>();
        micImage.color = new Color(0.17f, 0.55f, 0.28f, 0.95f);

        GameObject micLabelObj = CreateUiObject("Text", micObj.transform);
        StretchFull(micLabelObj.GetComponent<RectTransform>(), 0f);

        TextMeshProUGUI micLabel = micLabelObj.AddComponent<TextMeshProUGUI>();
        micLabel.text = "🎤 말하기";
        micLabel.fontSize = 24f;
        micLabel.alignment = TextAlignmentOptions.Center;
        micLabel.color = Color.white;
        ApplyFont(micLabel);

        micButton = micObj.AddComponent<Button>();
        BindMicButton();
    }

    private void ApplyFullLayout()
    {
        if (panelRoot == null)
            return;

        Transform card = panelRoot.transform.Find("Teacher_Card");
        if (card != null)
        {
            RectTransform cardRect = card.GetComponent<RectTransform>();
            cardRect.anchoredPosition = new Vector2(0f, CardPosY);
            cardRect.sizeDelta = new Vector2(CardWidth, CardHeight);

            Transform bubble = card.Find("Teacher_Message_Bubble");
            if (bubble != null)
            {
                RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
                bubbleRect.sizeDelta = new Vector2(BubbleWidth, bubbleRect.sizeDelta.y);
            }

            Transform welcomeText = card.Find("Teacher_Message_Bubble/Text_Teacher_Message");
            if (welcomeText != null)
            {
                TextMeshProUGUI message = welcomeText.GetComponent<TextMeshProUGUI>();
                if (message != null)
                {
                    message.text = WelcomeMessage;
                    message.enableWordWrapping = true;
                    ApplyFont(message);
                }
            }
        }

        Transform scroll = panelRoot.transform.Find("Conversation_Scroll");
        if (scroll != null)
        {
            conversationScrollRect = scroll.GetComponent<RectTransform>();
            conversationScrollRect.anchorMin = new Vector2(0.04f, 0.17f);
            conversationScrollRect.anchorMax = new Vector2(0.96f, 0.68f);
            conversationScrollRect.offsetMin = Vector2.zero;
            conversationScrollRect.offsetMax = Vector2.zero;

            conversationScroll = scroll.GetComponent<ScrollRect>();
            Transform content = scroll.Find("Viewport/Conversation_Content");
            if (content != null)
                conversationContent = content.GetComponent<RectTransform>();

            Transform status = content != null ? content.Find("Text_Conversation_Status") : null;
            if (status != null)
                statusText = status.GetComponent<TextMeshProUGUI>();
        }

        Transform mic = panelRoot.transform.Find("Btn_Teacher_Voice");
        if (mic != null)
            micButton = mic.GetComponent<Button>();

        BindMicButton();
    }

    private void BindMicButton()
    {
        if (micButton == null)
            return;

        micButton.onClick.RemoveAllListeners();
        micButton.onClick.AddListener(() =>
        {
            if (STTManager.Instance != null)
                STTManager.Instance.ToggleSpeechRecognition();
        });
    }

    private void AppendMessage(string text, bool isUser)
    {
        if (conversationContent == null)
            return;

        float bubbleWidth = isUser ? ConversationBubbleUser : ConversationBubbleTeacher;
        float textWidth = bubbleWidth - 32f;

        GameObject row = CreateUiObject(isUser ? "User_Message_Row" : "Teacher_Message_Row", conversationContent);
        RectTransform rowRect = row.GetComponent<RectTransform>();
        rowRect.anchorMin = new Vector2(0f, 1f);
        rowRect.anchorMax = new Vector2(1f, 1f);
        rowRect.pivot = new Vector2(isUser ? 1f : 0f, 1f);

        LayoutElement rowLayout = row.AddComponent<LayoutElement>();
        rowLayout.minHeight = 44f;

        HorizontalLayoutGroup rowGroup = row.AddComponent<HorizontalLayoutGroup>();
        rowGroup.childAlignment = isUser ? TextAnchor.UpperRight : TextAnchor.UpperLeft;
        rowGroup.childControlWidth = false;
        rowGroup.childControlHeight = true;
        rowGroup.childForceExpandWidth = false;
        rowGroup.childForceExpandHeight = false;
        rowGroup.padding = new RectOffset(isUser ? 48 : 0, isUser ? 0 : 48, 0, 0);

        if (!isUser)
        {
            GameObject spacer = CreateUiObject("Spacer", row.transform);
            LayoutElement spacerLayout = spacer.AddComponent<LayoutElement>();
            spacerLayout.flexibleWidth = 1f;
            spacerLayout.minWidth = 0f;
        }

        GameObject bubble = CreateUiObject("Bubble", row.transform);
        RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
        bubbleRect.sizeDelta = new Vector2(bubbleWidth, 10f);

        LayoutElement bubbleLayout = bubble.AddComponent<LayoutElement>();
        bubbleLayout.minWidth = bubbleWidth;
        bubbleLayout.preferredWidth = bubbleWidth;
        bubbleLayout.flexibleWidth = 0f;

        Image bubbleBg = bubble.AddComponent<Image>();
        bubbleBg.raycastTarget = false;
        bubbleBg.color = isUser
            ? new Color(0.86f, 0.95f, 0.87f, 1f)
            : new Color(0.93f, 0.97f, 1f, 1f);

        GameObject textObj = CreateUiObject("Text", bubble.transform);
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(0f, 1f);
        textRect.pivot = new Vector2(0f, 1f);
        textRect.anchoredPosition = new Vector2(16f, -12f);
        textRect.sizeDelta = new Vector2(textWidth, 10f);

        TextMeshProUGUI tmp = textObj.AddComponent<TextMeshProUGUI>();
        tmp.text = text;
        tmp.fontSize = 22f;
        tmp.alignment = isUser ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
        tmp.color = new Color(0.12f, 0.16f, 0.2f, 1f);
        tmp.richText = true;
        tmp.enableWordWrapping = true;
        tmp.overflowMode = TextOverflowModes.Overflow;
        ApplyFont(tmp);

        ContentSizeFitter textFitter = textObj.AddComponent<ContentSizeFitter>();
        textFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        ContentSizeFitter bubbleFitter = bubble.AddComponent<ContentSizeFitter>();
        bubbleFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        bubbleFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        if (isUser)
        {
            GameObject spacer = CreateUiObject("Spacer", row.transform);
            LayoutElement spacerLayout = spacer.AddComponent<LayoutElement>();
            spacerLayout.flexibleWidth = 1f;
            spacerLayout.minWidth = 0f;
        }

        if (statusText != null)
            statusText.transform.SetAsLastSibling();
    }

    private void EnsurePartialUserRow()
    {
        if (conversationContent == null)
            return;

        if (partialUserRow == null)
        {
            float bubbleWidth = ConversationBubbleUser;
            float textWidth = bubbleWidth - 32f;

            partialUserRow = CreateUiObject("User_Message_Partial", conversationContent);
            HorizontalLayoutGroup rowGroup = partialUserRow.AddComponent<HorizontalLayoutGroup>();
            rowGroup.childAlignment = TextAnchor.UpperRight;
            rowGroup.childControlWidth = false;
            rowGroup.childControlHeight = true;
            rowGroup.padding = new RectOffset(48, 0, 0, 0);

            GameObject spacer = CreateUiObject("Spacer", partialUserRow.transform);
            LayoutElement spacerLayout = spacer.AddComponent<LayoutElement>();
            spacerLayout.flexibleWidth = 1f;

            GameObject bubble = CreateUiObject("Bubble", partialUserRow.transform);
            RectTransform bubbleRect = bubble.GetComponent<RectTransform>();
            bubbleRect.sizeDelta = new Vector2(bubbleWidth, 10f);

            LayoutElement bubbleLayout = bubble.AddComponent<LayoutElement>();
            bubbleLayout.minWidth = bubbleWidth;
            bubbleLayout.preferredWidth = bubbleWidth;

            Image bubbleBg = bubble.AddComponent<Image>();
            bubbleBg.color = new Color(0.78f, 0.9f, 0.8f, 0.92f);
            bubbleBg.raycastTarget = false;

            GameObject textObj = CreateUiObject("Text", bubble.transform);
            RectTransform textRect = textObj.GetComponent<RectTransform>();
            textRect.anchorMin = new Vector2(0f, 1f);
            textRect.anchorMax = new Vector2(0f, 1f);
            textRect.pivot = new Vector2(0f, 1f);
            textRect.anchoredPosition = new Vector2(16f, -12f);
            textRect.sizeDelta = new Vector2(textWidth, 10f);

            partialUserText = textObj.AddComponent<TextMeshProUGUI>();
            partialUserText.fontSize = 22f;
            partialUserText.alignment = TextAlignmentOptions.TopRight;
            partialUserText.color = new Color(0.12f, 0.16f, 0.2f, 0.85f);
            partialUserText.fontStyle = FontStyles.Italic;
            partialUserText.enableWordWrapping = true;
            ApplyFont(partialUserText);

            ContentSizeFitter textFitter = textObj.AddComponent<ContentSizeFitter>();
            textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            ContentSizeFitter bubbleFitter = bubble.AddComponent<ContentSizeFitter>();
            bubbleFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        }

        partialUserRow.transform.SetAsLastSibling();
        if (statusText != null)
            statusText.transform.SetAsLastSibling();
    }

    private void ClearPartialUserRow()
    {
        if (partialUserRow != null)
            partialUserRow.SetActive(false);

        if (partialUserText != null)
            partialUserText.text = string.Empty;
    }

    private void SetStatus(string text)
    {
        if (statusText == null)
            return;

        statusText.text = text;
        statusText.gameObject.SetActive(!string.IsNullOrEmpty(text));
    }

    private void ScrollToBottom()
    {
        if (conversationScroll == null)
            return;

        Canvas.ForceUpdateCanvases();
        LayoutRebuilder.ForceRebuildLayoutImmediate(conversationContent);
        conversationScroll.verticalNormalizedPosition = 0f;
    }

    private void ApplyFont(TextMeshProUGUI tmp)
    {
        if (tmp != null && maplestoryFont != null)
            tmp.font = maplestoryFont;
    }

    private static GameObject CreateUiObject(string objectName, Transform parent)
    {
        GameObject obj = new GameObject(objectName, typeof(RectTransform));
        obj.transform.SetParent(parent, false);
        return obj;
    }

    private static void StretchFull(RectTransform rect, float padding)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(padding, padding);
        rect.offsetMax = new Vector2(-padding, -padding);
    }

    private static string StripRichText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return text;

        return System.Text.RegularExpressions.Regex.Replace(text, "<.*?>", string.Empty);
    }

    private static Canvas FindOverlayCanvas()
    {
        Canvas[] canvases = Object.FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas canvas in canvases)
        {
            if (canvas.renderMode == RenderMode.ScreenSpaceOverlay && canvas.gameObject.activeInHierarchy)
                return canvas;
        }

        return canvases.Length > 0 ? canvases[0] : null;
    }
}
