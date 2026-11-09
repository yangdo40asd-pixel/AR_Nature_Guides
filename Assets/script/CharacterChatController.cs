using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using System.Collections;

public enum QuestionSource
{
    Text,
    Speech,
    QuickButton
}

/// <summary>
/// 전용 대화 화면: 선택 식물/사진, 캐릭터, 대화 목록, 텍스트·음성 입력.
/// </summary>
public class CharacterChatController : MonoBehaviour
{
    public static CharacterChatController Instance { get; private set; }

    public const string PanelName = "Panel_Character_Chat";
    public const string IdleGreeting = "[탐험대원] 안녕! 식물을 비추고 촬영 버튼을 눌러봐. 내가 찾아줄게!";
    private const string LayoutMarkerName = "LayoutVersion_8";

    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TextMeshProUGUI chatText;
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private Button micButton;
    [SerializeField] private int maxLines = 60;

    private bool isChatbotOpen = false;
    private bool ownsChatPanel;
    private TextMeshProUGUI contextTitle, activityLabel;
    private RectTransform inputRowRect, recommendationRect;
    private RectTransform contextPhotoRoot;
    private byte[] shownPhoto;
    public bool IsChatbotOpen => isChatbotOpen;

    private ScrollRect scrollRect;
    private readonly List<string> chatHistory = new List<string>();
    private readonly List<GeminiChatMessage> geminiHistory = new List<GeminiChatMessage>();
    private readonly List<string> renderedMessages = new List<string>();
    private bool scrollToLatest;
    private int appliedRecommendationDirection = -1;
    private readonly Button[] recommendationButtons = new Button[2];
    private NatureChatSuggestion[] recommendations;
    private int recommendationVersion = -1;
    private string recommendationAnswer;

    private void RefreshRecommendations()
    {
        if (recommendations != null && recommendationVersion == conversation.Version && recommendationAnswer == conversation.LastAnswer) return;
        recommendations = NatureChatPolicy.Suggestions(conversation);
        recommendationVersion = conversation.Version; recommendationAnswer = conversation.LastAnswer;
        for (int i = 0; i < recommendationButtons.Length; i++)
        {
            if (recommendationButtons[i] == null) continue;
            var label = recommendationButtons[i].GetComponentInChildren<TextMeshProUGUI>();
            label.text = recommendations[i].Label; label.enableAutoSizing = false; label.fontSize = 30;
        }
    }

    private void PrepareEntry()
    {
        SynchronizeConversation();
        if (!conversation.Greeted)
        {
            conversation.MarkGreeted();
            if (chatHistory.Count == 0) AppendLine("[탐험대원] " + NatureChatPolicy.Greeting(conversation));
        }
        RefreshRecommendations();
    }
    private readonly NatureChatSession conversation = new NatureChatSession();
    public NatureChatSession Conversation => conversation;

    public void SynchronizeConversation()
    {
        var session = ObservationSession.Current;
        bool previous = conversation.Initialized;
        if (!conversation.Synchronize(session.Id, session.Source, session.Outcome, PlantContext.CurrentPlantName)) return;
        if (previous) CharacterDirector.Instance?.CancelPendingQuestion();
        questionGate.Reset(); chatHistory.Clear(); geminiHistory.Clear();
        if (chatText != null) RefreshDisplay();
    }
    private Sprite idleSprite;
    private Sprite successSprite;
    private Sprite failSprite;
    private RectTransform thumbnailRect;
    private CharacterMotionController motionController;
    private CharacterEmotionEffectController effectController;
    private Vector2 thumbnailBasePosition;
    private CharacterAnimation activeExpression = CharacterAnimation.Idle;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        LoadPortraits();
        CreateChatPanelUI();
    }

    private void Start()
    {
        if (chatPanel == null || chatText == null)
            CreateChatPanelUI();

        RefreshVisibility();
        SetPortraitIdle();
        StartIdleMotion();

    }

    private void OnDisable()
    {
        StopMotion();
    }

    private void OnDestroy()
    {
        StopMotion();
        ReleaseOwnedPanel();
        if (Instance == this)
            Instance = null;
    }

    private void LoadPortraits()
    {
        idleSprite = LoadSprite("Character/char_idle");
        successSprite = LoadSprite("Character/char_success");
        failSprite = LoadSprite("Character/char_fail");
    }

    private static Sprite LoadSprite(string resourcePath)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite != null)
            return sprite;

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
            return null;

        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    private void CreateChatPanelUI()
    {
        ReleaseOwnedPanel();
        HideLegacyPanels();
        RectTransform root = NatureUiTheme.Panel(PanelName, CharacterUiCanvas.Ensure().transform, NatureUiTheme.Background, false);
        chatPanel = root.gameObject; ownsChatPanel = true; ApplyPanelLayout(root);
        RectTransform safe = NatureUiTheme.Rect("Chat_SafeArea", root); NatureUiTheme.Stretch(safe); safe.gameObject.AddComponent<SafeAreaLayout>();
        var back = NatureUiTheme.Button(safe, "뒤로", AppScreenFlow.GoBack, false);
        var backRect = (RectTransform)back.transform; backRect.anchorMin = backRect.anchorMax = new Vector2(0, 1);
        backRect.pivot = new Vector2(0, 1); backRect.anchoredPosition = new Vector2(32, -28); backRect.sizeDelta = new Vector2(110, 72);
        var title = NatureUiTheme.Text("Chat_Title", safe, "자연 친구와 이야기", 42);
        title.rectTransform.anchorMin = new Vector2(0, 1); title.rectTransform.anchorMax = Vector2.one;
        title.rectTransform.offsetMin = new Vector2(174, -110); title.rectTransform.offsetMax = new Vector2(-32, -28);
        thumbnailRect = NatureUiTheme.Rect("CharacterThumbnail", safe);
        thumbnailRect.anchorMin = thumbnailRect.anchorMax = new Vector2(0, 1); thumbnailRect.pivot = new Vector2(0, 1);
        thumbnailRect.anchoredPosition = new Vector2(48, -145); thumbnailRect.sizeDelta = new Vector2(130, 145);
        thumbnailImage = thumbnailRect.gameObject.AddComponent<Image>(); thumbnailImage.preserveAspect = true; thumbnailImage.raycastTarget = false;
        CaptureThumbnailBasePosition(); SetPortraitIdle();
        contextTitle = NatureUiTheme.Text("Chat_Target", safe, "", 32);
        contextTitle.rectTransform.anchorMin = new Vector2(0, 1); contextTitle.rectTransform.anchorMax = Vector2.one;
        contextTitle.rectTransform.offsetMin = new Vector2(216, -300); contextTitle.rectTransform.offsetMax = new Vector2(-210, -156);
        contextPhotoRoot = NatureUiTheme.Rect("Selected_Plant_Photo", safe);
        contextPhotoRoot.anchorMin = contextPhotoRoot.anchorMax = Vector2.one;
        contextPhotoRoot.pivot = Vector2.one; contextPhotoRoot.anchoredPosition = new Vector2(-36, -150);
        contextPhotoRoot.sizeDelta = new Vector2(145, 145);
        NatureUiTheme.Scroll(safe, 325, 290, out scrollRect);
        // Compatibility reference for existing test adapters, not the visible message list.
        chatText = NatureUiTheme.Text("Chat_Log_Model", safe, "", 24); chatText.gameObject.SetActive(false);
        recommendationRect = NatureUiTheme.Row(safe, 64);
        recommendationRect.anchorMin = Vector2.zero; recommendationRect.anchorMax = new Vector2(1, 0);
        recommendationRect.offsetMin = new Vector2(32, 158); recommendationRect.offsetMax = new Vector2(-32, 222);
        for (int i = 0; i < recommendationButtons.Length; i++)
        {
            int slot = i;
            recommendationButtons[i] = NatureUiTheme.Button(recommendationRect, "질문", () =>
            {
                RefreshRecommendations();
                if (recommendations != null) SubmitUserQuestion(recommendations[slot].Question, QuestionSource.QuickButton);
            }, false);
        }
        recommendations = null;
        activityLabel = NatureUiTheme.Text("Chat_Activity", safe, "", 24, NatureUiTheme.Muted);
        activityLabel.rectTransform.anchorMin = Vector2.zero; activityLabel.rectTransform.anchorMax = new Vector2(1, 0);
        activityLabel.rectTransform.offsetMin = new Vector2(36, 232); activityLabel.rectTransform.offsetMax = new Vector2(-36, 282);
        inputRowRect = NatureUiTheme.Rect("Chat_Input_Row", safe);
        inputRowRect.anchorMin = Vector2.zero; inputRowRect.anchorMax = new Vector2(1, 0);
        inputRowRect.offsetMin = new Vector2(32, 32); inputRowRect.offsetMax = new Vector2(-32, 132);
        var inputRect = NatureUiTheme.Panel("Chat_InputField", inputRowRect, Color.white);
        NatureUiTheme.Stretch(inputRect, 0, 0, 240, 0);
        var area = NatureUiTheme.Rect("Text Area", inputRect); NatureUiTheme.Stretch(area, 18, 12, 18, 12);
        area.gameObject.AddComponent<RectMask2D>();
        var placeholder = NatureUiTheme.Text("Placeholder", area, "궁금한 것을 적어 주세요", 34, NatureUiTheme.Muted);
        NatureUiTheme.Stretch(placeholder.rectTransform); placeholder.alignment = TextAlignmentOptions.MidlineLeft;
        var value = NatureUiTheme.Text("Input_Text", area, "", 36); NatureUiTheme.Stretch(value.rectTransform); value.alignment = TextAlignmentOptions.MidlineLeft;
        inputField = inputRect.gameObject.AddComponent<TMP_InputField>(); inputField.targetGraphic = inputRect.GetComponent<Graphic>();
        inputField.textViewport = area; inputField.textComponent = value; inputField.placeholder = placeholder;
        inputField.fontAsset = NatureUiTheme.Font; inputField.pointSize = 36; inputField.characterLimit = 500;
        inputField.lineType = TMP_InputField.LineType.SingleLine; inputField.onSubmit.AddListener(OnSubmitInput);
        micButton = NatureUiTheme.Button(inputRowRect, "음성", OnMicButtonClicked, false);
        RectTransform mic = (RectTransform)micButton.transform; mic.anchorMin = new Vector2(1, 0); mic.anchorMax = Vector2.one;
        mic.offsetMin = new Vector2(-226, 0); mic.offsetMax = new Vector2(-120, 0);
        sendButton = NatureUiTheme.Button(inputRowRect, "전송", OnSendButtonClicked);
        RectTransform send = (RectTransform)sendButton.transform; send.anchorMin = new Vector2(1, 0); send.anchorMax = Vector2.one;
        send.offsetMin = new Vector2(-106, 0); send.offsetMax = Vector2.zero;
        chatPanel.SetActive(AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat);
        renderedMessages.Clear();
        appliedRecommendationDirection = -1;
        RefreshDisplay();
    }

    private void ReleaseOwnedPanel()
    {
        if (chatPanel != null)
        {
            chatPanel.SetActive(false);
            if (ownsChatPanel)
            {
                if (Application.isPlaying) Destroy(chatPanel);
                else DestroyImmediate(chatPanel);
            }
        }
        chatPanel = null; ownsChatPanel = false;
    }

    private void HideLegacyPanels()
    {
        // Old test panels can be serialized in the scene independently of this
        // controller. Only our owned, full-screen panel may ever be displayed.
        foreach (var rect in FindObjectsByType<RectTransform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (rect.name == PanelName && rect.gameObject != chatPanel)
                rect.gameObject.SetActive(false);
    }

    private static void ApplyPanelLayout(RectTransform panelRect) => NatureUiTheme.Stretch(panelRect);

    private void Update()
    {
        if (chatPanel == null || !chatPanel.activeInHierarchy) return;
        PrepareEntry();
        bool listening = STTManager.Instance != null && STTManager.Instance.isListening;
        bool pending = CharacterDirector.Instance != null && CharacterDirector.Instance.IsAwaitingResponse;
        string target = conversation.Plant;
        contextTitle.text = target == null ? "자연과 식물 이야기를 나눠요." : target +
            (conversation.Entry == NatureChatEntry.Candidate ? "로 보여요. 확인 중이에요." : "에 대해 이야기하고 있어요.");
        byte[] photo = target == null ? null : PlantContext.LastCapturedJpgBytes;
        if (!ReferenceEquals(photo, shownPhoto))
        {
            NatureUiTheme.Clear(contextPhotoRoot); shownPhoto = photo;
            if (photo != null && photo.Length > 0)
            {
                var image = NatureUiTheme.Photo(contextPhotoRoot, Convert.ToBase64String(photo), 145);
                NatureUiTheme.Stretch((RectTransform)image.transform.parent);
            }
        }
        contextPhotoRoot.gameObject.SetActive(photo != null && photo.Length > 0);
        contextTitle.rectTransform.offsetMax = new Vector2(photo != null ? -210 : -40, -156);
        activityLabel.text = listening ? "듣고 있어요. 음성 버튼을 다시 누르면 취소돼요." : pending ? "답변을 준비하고 있어요…" :
            TTSManager.Instance != null ? TTSManager.Instance.ActivityNotice : "";
        sendButton.interactable = !pending && !listening;
        micButton.interactable = !pending;
        inputField.interactable = !pending && !listening;
        foreach (var button in recommendationButtons) if (button != null) button.interactable = !pending && !listening;
        float available = ((RectTransform)inputRowRect.parent).rect.height;
        float keyboard = Screen.width > 0 && TouchScreenKeyboard.visible ? TouchScreenKeyboard.area.height / CharacterUiCanvas.Ensure().scaleFactor : 0;
        var layout = NatureChatLayout.Measure(((RectTransform)inputRowRect.parent).rect.width, available, keyboard);
        float lift = layout.Lift;
        inputRowRect.offsetMin = new Vector2(32, 32 + lift); inputRowRect.offsetMax = new Vector2(-32, 132 + lift);
        recommendationRect.offsetMin = new Vector2(32, 146 + lift); recommendationRect.offsetMax = new Vector2(-32, 146 + lift + layout.RecommendationHeight);
        activityLabel.rectTransform.offsetMin = new Vector2(36, 154 + lift + layout.RecommendationHeight); activityLabel.rectTransform.offsetMax = new Vector2(-36, 206 + lift + layout.RecommendationHeight);
        ((RectTransform)scrollRect.transform).offsetMin = new Vector2(32, layout.ScrollBottom);
        int direction = layout.StackRecommendations ? 1 : 0;
        if (direction != appliedRecommendationDirection)
        {
            var horizontal = recommendationRect.GetComponent<HorizontalLayoutGroup>();
            if (horizontal != null) horizontal.enabled = direction == 0;
            var vertical = recommendationRect.GetComponent<VerticalLayoutGroup>();
            if (direction == 1 && vertical == null) vertical = recommendationRect.gameObject.AddComponent<VerticalLayoutGroup>();
            if (vertical != null) { vertical.enabled = direction == 1; vertical.spacing = 12; vertical.childControlWidth = vertical.childControlHeight = true; vertical.childForceExpandWidth = vertical.childForceExpandHeight = true; }
            appliedRecommendationDirection = direction;
        }
    }

    private static void DestroyNamed(Transform parent, string objectName)
    {
        if (parent == null)
            return;

        Transform found = parent.Find(objectName);
        if (found == null)
            return;

        found.name = objectName + "_old";
        found.gameObject.SetActive(false);
        if (Application.isPlaying)
            Destroy(found.gameObject);
        else
            DestroyImmediate(found.gameObject);
    }

    public void SetPortraitIdle()
    {
        ApplyPortrait(idleSprite, new Color(0.55f, 0.85f, 0.55f, 1f));
    }

    public void SetPortraitSuccess()
    {
        ApplyPortrait(successSprite, new Color(1f, 0.85f, 0.2f, 1f));
    }

    public void SetPortraitFail()
    {
        ApplyPortrait(failSprite, new Color(1f, 0.55f, 0.7f, 1f));
    }

    public void SetPortraitExplorer() => SetPortraitIdle();
    public void SetPortraitSprout() => SetPortraitSuccess();
    public void SetPortraitDetective() => SetPortraitFail();

    public void SetPortraitForRole(CharacterDirector.CrewRole role)
    {
        switch (role)
        {
            case CharacterDirector.CrewRole.Explorer:
                SetPortraitExplorer();
                break;
            case CharacterDirector.CrewRole.Sprout:
                SetPortraitSprout();
                break;
            case CharacterDirector.CrewRole.Detective:
                SetPortraitDetective();
                break;
        }
    }

    private void EnsureMotionController()
    {
        if (motionController != null)
            return;

        if (thumbnailRect != null)
        {
            motionController = thumbnailRect.GetComponent<CharacterMotionController>();
            if (motionController == null)
                motionController = thumbnailRect.gameObject.AddComponent<CharacterMotionController>();

            motionController.Initialize(thumbnailRect);
        }
        else
        {
            motionController = GetComponent<CharacterMotionController>();
            if (motionController == null)
                motionController = gameObject.AddComponent<CharacterMotionController>();
        }
    }

    private void EnsureEffectController()
    {
        if (effectController != null || thumbnailRect == null) return;
        GameObject go = new GameObject("Character_Effects", typeof(RectTransform), typeof(CharacterEmotionEffectController));
        go.transform.SetParent(thumbnailRect, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(.5f, 1f);
        rect.sizeDelta = new Vector2(144f, 64f);
        rect.anchoredPosition = new Vector2(0,-38);
        effectController = go.GetComponent<CharacterEmotionEffectController>();
        effectController.Initialize(rect);
    }

    public CharacterEffect ActiveEffect => effectController != null ? effectController.ActiveEffect : CharacterEffect.None;

    public void SetEffect(CharacterEffect effect)
    {
        EnsureEffectController();
        effectController?.SetBaseEffect(effect);
    }

    public void SuppressEffects(bool value)
    {
        EnsureEffectController();
        effectController?.SetSuppressed(value);
    }

    private void PlayEffectForReaction(CharacterReaction reaction)
    {
        EnsureEffectController();
        if(!IsChatbotOpen || effectController == null || !effectController.CanPlay)return;
        if (reaction == CharacterReaction.Celebrate && ObservationSession.Current.HasPlant &&
            NatureObservationEffects.Shared.TryPlay(ObservationSession.Current.Id,CharacterEffect.Celebrate,effectController.CanPlay)) effectController.PlayOnce(CharacterEffect.Celebrate);
        if(reaction==CharacterReaction.FailShake&&ObservationSession.Current.Outcome==ObservationOutcome.NotFound&&
            NatureObservationEffects.Shared.TryPlay(ObservationSession.Current.Id,CharacterEffect.NotFound,effectController.CanPlay))effectController.PlayOnce(CharacterEffect.NotFound);
        if (reaction == CharacterReaction.Encourage) effectController?.PlayOnce(CharacterEffect.Encourage);
    }

    public void PlayExpression(CharacterAnimation animation)
    {
        activeExpression = animation;
        EnsureMotionController();

        switch (animation)
        {
            case CharacterAnimation.Think:
                SetEffect(CharacterEffect.Thinking);
                motionController?.SetBaseMotion(CharacterBaseMotion.Thinking);
                break;
            case CharacterAnimation.Wave:
                motionController?.PlayReaction(CharacterReaction.Wave);
                break;
            case CharacterAnimation.Nod:
                motionController?.PlayReaction(CharacterReaction.Nod);
                break;
            case CharacterAnimation.Celebrate:
                PlayEffectForReaction(CharacterReaction.Celebrate);
                motionController?.PlayReaction(CharacterReaction.Celebrate);
                break;
            case CharacterAnimation.Encourage:
                PlayEffectForReaction(CharacterReaction.Encourage);
                motionController?.PlayReaction(CharacterReaction.Encourage);
                break;
            case CharacterAnimation.Idle:
            default:
                SetEffect(CharacterEffect.None);
                motionController?.SetBaseMotion(CharacterBaseMotion.Idle);
                break;
        }
    }

    public void PlayReaction(CharacterReaction reaction, float duration = -1f, Action onComplete = null)
    {
        PlayEffectForReaction(reaction);
        EnsureMotionController();
        motionController?.PlayReaction(reaction, duration, onComplete);
    }

    public void StartSpeakingMotion()
    {
        SetEffect(CharacterEffect.None);
        EnsureMotionController();
        motionController?.SetBaseMotion(CharacterBaseMotion.Speaking);
    }

    public void StartListeningMotion()
    {
        SetEffect(CharacterEffect.Listening);
        EnsureMotionController();
        motionController?.SetBaseMotion(CharacterBaseMotion.Listening);
    }

    public void StartIdleMotion()
    {
        SetEffect(CharacterEffect.None);
        activeExpression = CharacterAnimation.Idle;
        EnsureMotionController();
        motionController?.SetBaseMotion(CharacterBaseMotion.Idle);
    }

    public void StopMotion()
    {
        EnsureMotionController();
        motionController?.StopAllMotion();
        effectController?.StopEffects();
    }

    private void CaptureThumbnailBasePosition()
    {
        if (thumbnailRect != null)
        {
            thumbnailBasePosition = thumbnailRect.anchoredPosition;
            EnsureMotionController();
            motionController?.CaptureBaseTransform();
        }
    }

    private void ResetThumbnailTransform()
    {
        if (motionController != null)
        {
            motionController.ResetTransform();
            return;
        }

        if (thumbnailRect == null)
            return;

        thumbnailRect.localScale = Vector3.one;
        thumbnailRect.localRotation = Quaternion.identity;
        thumbnailRect.anchoredPosition = thumbnailBasePosition;
    }

    private void ApplyPortrait(Sprite sprite, Color fallback)
    {
        if (thumbnailImage == null)
            return;

        thumbnailImage.sprite = sprite;
        thumbnailImage.color = sprite != null ? Color.white : fallback;
        thumbnailImage.enabled = true;
    }

    public void AppendLine(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;

        SynchronizeConversation();

        if (chatPanel == null || chatText == null)
            CreateChatPanelUI();

        if (message.StartsWith("[안내]") && chatHistory.Count > 0 && chatHistory[chatHistory.Count - 1] == message) return;
        chatHistory.Add(message);
        while (chatHistory.Count > Mathf.Max(1, maxLines))
            chatHistory.RemoveAt(0);

        RefreshDisplay();
    }

    public void SetInputText(string text)
    {
        if (inputField != null)
        {
            inputField.text = text ?? string.Empty;
        }
    }

    private readonly NatureQuestionGate questionGate = new NatureQuestionGate();

    public void AppendUserMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        scrollToLatest = true;
        AppendLine($"<color=#1B5E20><b>[나]</b></color> {message.Trim()}");
    }

    private void OnSendButtonClicked()
    {
        if (inputField == null) return;
        string text = inputField.text;
        if (SubmitUserQuestion(text, QuestionSource.Text))
        {
            inputField.text = string.Empty;
            inputField.ActivateInputField();
        }
    }

    private void OnSubmitInput(string value)
    {
        if (SubmitUserQuestion(value, QuestionSource.Text))
        {
            if (inputField != null)
            {
                inputField.text = string.Empty;
                inputField.ActivateInputField();
            }
        }
    }

    /// <summary>
    /// Week 5: 텍스트·음성(STT)·빠른 질문이 공유하는 단일 공통 질문 전송 경로 (W5-A-3).
    /// </summary>
    public bool SubmitUserQuestion(string questionText, QuestionSource source, string targetPlantName = null)
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Chat) return false;
        if (string.IsNullOrWhiteSpace(questionText))
            return false;

        string trimmed = questionText.Trim();
        if (trimmed.Length < 1)
            return false;

        CharacterDirector director = CharacterDirector.Instance;
        if (director == null) director = GetComponent<CharacterDirector>() ?? FindAnyObjectByType<CharacterDirector>();
        if (!questionGate.TrySubmit(trimmed, source == QuestionSource.Speech,
            STTManager.Instance != null && STTManager.Instance.isListening,
            director != null && (director.IsAwaitingResponse || director.CurrentState == CharacterDirector.CharacterState.Thinking),
            Time.unscaledTime)) return false;

        if (!string.IsNullOrWhiteSpace(targetPlantName))
            PlantContext.SelectNamedPlant(targetPlantName);
        SynchronizeConversation();
        conversation.RecordQuestion(trimmed, NatureChatPolicy.Classify(trimmed, conversation.LastAnswer != null));
        // 사용자 질문을 채팅창에 즉시 기록
        AppendUserMessage(trimmed);
        AddGeminiMessage("user", trimmed);

        if (inputField != null)
            inputField.text = string.Empty;

        string plantName = PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물"
            ? PlantContext.CurrentPlantName
            : "이 식물";

        CharacterDirector.Instance?.BeginQuestion();

        if (GeminiManager.Instance != null)
        {
            Debug.Log($"[CharacterChatController] 공통 질문 요청 전송 ({source}): 식물={plantName}, 질문='{trimmed}'");
            if (PlantCatalog.Normalize(PlantContext.CurrentPlantName) == null)
                GeminiManager.Instance.RequestTeacherConversation(trimmed);
            else GeminiManager.Instance.RequestPlantInfo(plantName, trimmed);
        }
        else
        {
            Debug.LogError("[CharacterChatController] GeminiManager 인스턴스를 찾을 수 없습니다.");
            CharacterDirector.Instance?.HandleLocalError("답변 기능을 준비하지 못했어. 앱을 다시 열어줄래?");
        }

        return true;
    }

    public void Clear()
    {
        CharacterDirector.Instance?.CancelPendingQuestion();
        conversation.Reset();
        questionGate.Reset();
        chatHistory.Clear();
        geminiHistory.Clear();
        RefreshDisplay();
    }

    public List<GeminiChatMessage> GetGeminiHistory(int maxMessages)
    {
        SynchronizeConversation();
        int count = Mathf.Clamp(maxMessages, 0, geminiHistory.Count);
        int start = geminiHistory.Count - count;
        var result = new List<GeminiChatMessage>(count);
        for (int i = start; i < geminiHistory.Count; i++)
        {
            GeminiChatMessage message = geminiHistory[i];
            result.Add(new GeminiChatMessage(message.role, message.text));
        }
        return result;
    }

    public void AddGeminiAssistantMessage(string message)
    {
        SynchronizeConversation();
        conversation.RecordAnswer(message);
        AddGeminiMessage("model", message);
    }

    private void AddGeminiMessage(string role, string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

        geminiHistory.Add(new GeminiChatMessage(role, message.Trim()));
        const int maxGeminiMessages = 8;
        while (geminiHistory.Count > maxGeminiMessages)
            geminiHistory.RemoveAt(0);
    }

    private void RefreshDisplay()
    {
        if (chatText == null || scrollRect == null) return;
        float previousHeight = scrollRect.content.rect.height;
        float previousOffset = scrollRect.content.anchoredPosition.y;
        bool follow = NatureChatLayout.FollowNewMessage(scrollToLatest, scrollRect.verticalNormalizedPosition);
        chatText.text = string.Join("\n", chatHistory);
        bool prefix = renderedMessages.Count <= chatHistory.Count;
        for (int i = 0; prefix && i < renderedMessages.Count; i++) prefix = renderedMessages[i] == chatHistory[i];
        float removedHeight=0;
        if(!prefix)
        {
            int removed=chatHistory.Count==0?-1:renderedMessages.IndexOf(chatHistory[0]);
            if(removed<0)removedHeight=previousHeight;
            else
            {
                float spacing=scrollRect.content.GetComponent<VerticalLayoutGroup>().spacing;
                foreach(Transform child in scrollRect.content)
                    if(removed>0&&child.gameObject.activeSelf){removedHeight+=((RectTransform)child).rect.height+spacing;removed--;}
            }
        }
        if (!prefix) { NatureUiTheme.Clear(scrollRect.content); renderedMessages.Clear(); }
        for (int i = renderedMessages.Count; i < chatHistory.Count; i++)
        {
            string message = chatHistory[i];
            NatureChatLayout.SplitMessage(message, out string author, out string body, out bool user);
            var card = NatureUiTheme.Panel(user ? "User_Message" : "Character_Message", scrollRect.content,
                user ? NatureUiTheme.Pale : Color.white);
            NatureUiTheme.Vertical(card, 24, 12);
            var name = NatureUiTheme.Text("Author", card, author, 26, NatureUiTheme.Muted);
            name.alignment = user ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            var text = NatureUiTheme.Text("Message", card, body, NatureChatLayout.BodySize);
            text.enableAutoSizing = false; text.lineSpacing = 6; text.paragraphSpacing = 14;
            text.alignment = user ? TextAlignmentOptions.TopRight : TextAlignmentOptions.TopLeft;
            renderedMessages.Add(message);
        }
        Canvas.ForceUpdateCanvases();
        if (follow) scrollRect.verticalNormalizedPosition = 0f;
        else
        {
            float lost = removedHeight;
            scrollRect.content.anchoredPosition = new Vector2(0, Mathf.Clamp(previousOffset - lost, 0, Mathf.Max(0, scrollRect.content.rect.height - scrollRect.viewport.rect.height)));
        }
        scrollToLatest = false;
    }

    private void OnMicButtonClicked()
    {
        if (STTManager.Instance != null)
        {
            STTManager.Instance.ToggleSpeechRecognition();
        }
        else
        {
            Debug.LogWarning("[CharacterChatController] STTManager 인스턴스를 찾을 수 없습니다.");
        }
    }

    public void SetListeningFeedback(bool listening)
    {
        if (micButton == null) return;
        var label = micButton.GetComponentInChildren<TextMeshProUGUI>();
        if (label != null) label.text = listening ? "취소" : "음성";
        if (micButton.targetGraphic != null)
            micButton.targetGraphic.color = listening ? new Color(0.8f, 0.22f, 0.2f) : new Color(0.24f, 0.55f, 0.92f);
    }

    public void ToggleVisibility()
    {
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat) AppScreenFlow.GoBack();
        else AppScreenFlow.OpenChat();
    }

    public void SetChatbotOpen(bool open)
    {
        // Explicit legacy callers use the same page navigation, never an overlay.
        if (open && AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Chat) AppScreenFlow.OpenChat();
        else if (!open && AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat) AppScreenFlow.GoBack();
        else RefreshVisibility();
    }

    public void RestoreCurrentStateMotion()
    {
        if (CharacterDirector.Instance == null)
        {
            StartIdleMotion();
            return;
        }

        SetPortraitForRole(CharacterDirector.Instance.CurrentRole);

        switch (CharacterDirector.Instance.CurrentState)
        {
            case CharacterDirector.CharacterState.Speaking:
                StartSpeakingMotion();
                break;
            case CharacterDirector.CharacterState.Listening:
                StartListeningMotion();
                break;
            case CharacterDirector.CharacterState.Thinking:
                SetEffect(CharacterEffect.Thinking);
                activeExpression = CharacterAnimation.Think;
                EnsureMotionController();
                motionController?.SetBaseMotion(CharacterBaseMotion.Thinking);
                break;
            case CharacterDirector.CharacterState.Hidden:
                StopMotion();
                break;
            case CharacterDirector.CharacterState.Idle:
            default:
                StartIdleMotion();
                break;
        }
    }

    public void SetVisible(bool visible)
    {
        visible = visible && AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat;
        if (chatPanel == null)
            CreateChatPanelUI();

        if (chatPanel != null)
            chatPanel.SetActive(visible);

        if (visible)
        {
            RestoreCurrentStateMotion();
        }
        else
        {
            StopMotion();
            SpeechBubbleView.Instance?.Hide();
        }
    }

    public void RefreshVisibility()
    {
        HideLegacyPanels();
        SynchronizeConversation();
        isChatbotOpen = AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat;
        SetVisible(isChatbotOpen);
        if (isChatbotOpen) PrepareEntry();
    }
}
