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
/// Week 3~5: 화면 중앙 캐릭터 채팅창. 왼쪽 캐릭터 초상화 + 대화 로그 + 하단 텍스트 입력창.
/// </summary>
public class CharacterChatController : MonoBehaviour
{
    public static CharacterChatController Instance { get; private set; }

    public const string PanelName = "Panel_Character_Chat";
    public const string IdleGreeting = "[탐험대원] 안녕! 카메라를 식물에 비춰봐. 내가 찾아줄게!";
    private const string LayoutMarkerName = "LayoutVersion_8";

    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TextMeshProUGUI chatText;
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private TMP_InputField inputField;
    [SerializeField] private Button sendButton;
    [SerializeField] private Button micButton;
    [SerializeField] private int maxLines = 10;

    private bool isChatbotOpen = true;
    public bool IsChatbotOpen => isChatbotOpen;

    private ScrollRect scrollRect;
    private readonly List<string> chatHistory = new List<string>();
    private Sprite idleSprite;
    private Sprite successSprite;
    private Sprite failSprite;
    private RectTransform thumbnailRect;
    private Coroutine motionCoroutine;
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

        if (chatHistory.Count == 0)
            AppendLine(IdleGreeting);
    }

    private void OnDestroy()
    {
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
        RectTransform cluster = CharacterUiCanvas.EnsureCluster();
        if (cluster == null)
        {
            Debug.LogError("[CharacterChatController] 중앙 클러스터를 만들 수 없습니다.");
            return;
        }

        DestroyNamed(cluster.parent, PanelName);
        DestroyNamed(cluster, CharacterARPresenter.AnchorName);

        Transform existing = cluster.Find(PanelName);
        if (existing != null && existing.Find(LayoutMarkerName) == null)
        {
            DestroyNamed(cluster, PanelName);
            existing = null;
        }

        if (existing != null)
        {
            chatPanel = existing.gameObject;
            chatText = existing.GetComponentInChildren<TextMeshProUGUI>(true);
            scrollRect = existing.GetComponentInChildren<ScrollRect>(true);
            inputField = existing.GetComponentInChildren<TMP_InputField>(true);
            sendButton = existing.Find("Chat_Input_Row/Btn_Chat_Send")?.GetComponent<Button>();
            micButton = existing.Find("Chat_Input_Row/Btn_Chat_Mic")?.GetComponent<Button>();
            if (micButton != null)
            {
                micButton.onClick.RemoveAllListeners();
                micButton.onClick.AddListener(OnMicButtonClicked);
            }
            Transform thumb = existing.Find("CharacterThumbnail");
            if (thumb != null)
            {
                thumbnailImage = thumb.GetComponent<Image>();
                thumbnailRect = thumb.GetComponent<RectTransform>();
                CaptureThumbnailBasePosition();
            }
            ApplyPanelLayout(chatPanel.GetComponent<RectTransform>());
            return;
        }

        GameObject panelObj = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(cluster, false);
        chatPanel = panelObj;

        Image panelImage = panelObj.GetComponent<Image>();
        panelImage.color = new Color(1f, 1f, 1f, 0.94f);

        ApplyPanelLayout(panelObj.GetComponent<RectTransform>());
        new GameObject(LayoutMarkerName, typeof(RectTransform)).transform.SetParent(panelObj.transform, false);

        GameObject thumbObj = new GameObject("CharacterThumbnail", typeof(RectTransform), typeof(Image));
        thumbObj.transform.SetParent(panelObj.transform, false);
        thumbnailImage = thumbObj.GetComponent<Image>();

        RectTransform thumbRect = thumbObj.GetComponent<RectTransform>();
        thumbnailRect = thumbRect;
        thumbRect.anchorMin = new Vector2(0f, 0.5f);
        thumbRect.anchorMax = new Vector2(0f, 0.5f);
        thumbRect.pivot = new Vector2(0f, 0.5f);
        thumbRect.anchoredPosition = new Vector2(16f, 14f);
        thumbRect.sizeDelta = new Vector2(120f, 140f);
        CaptureThumbnailBasePosition();

        thumbnailImage.preserveAspect = true;
        thumbnailImage.raycastTarget = false;
        SetPortraitIdle();

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");

        // 스크롤 뷰 (메시지 목록)
        GameObject scrollObj = new GameObject("Chat_Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObj.transform.SetParent(panelObj.transform, false);

        RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(148f, 52f); // 하단 입력줄 공간 확보
        scrollRt.offsetMax = new Vector2(-12f, -10f);

        Image scrollBg = scrollObj.GetComponent<Image>();
        scrollBg.color = new Color(0.96f, 0.98f, 0.94f, 0.95f);

        scrollRect = scrollObj.GetComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;

        GameObject viewportObj = new GameObject("Chat_Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        GameObject contentObj = new GameObject("Chat_Content", typeof(RectTransform), typeof(ContentSizeFitter));
        contentObj.transform.SetParent(viewportObj.transform, false);
        RectTransform contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textObj = new GameObject("Chat_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(contentObj.transform, false);
        chatText = textObj.GetComponent<TextMeshProUGUI>();

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.offsetMin = new Vector2(8f, 0f);
        textRect.offsetMax = new Vector2(-8f, 0f);

        chatText.fontSize = 20f;
        chatText.alignment = TextAlignmentOptions.TopLeft;
        chatText.color = new Color(0.12f, 0.16f, 0.2f, 1f);
        chatText.enableWordWrapping = true;
        chatText.raycastTarget = false;
        if (font != null) chatText.font = font;

        ContentSizeFitter textFitter = textObj.AddComponent<ContentSizeFitter>();
        textFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        scrollRect.content = contentRect;
        scrollRect.viewport = viewportRect;

        // 하단 질문 입력 영역 (W5-A)
        GameObject inputRow = new GameObject("Chat_Input_Row", typeof(RectTransform));
        inputRow.transform.SetParent(panelObj.transform, false);

        RectTransform inputRowRt = inputRow.GetComponent<RectTransform>();
        inputRowRt.anchorMin = new Vector2(0f, 0f);
        inputRowRt.anchorMax = new Vector2(1f, 0f);
        inputRowRt.pivot = new Vector2(0.5f, 0f);
        inputRowRt.anchoredPosition = Vector2.zero;
        inputRowRt.offsetMin = new Vector2(148f, 8f);
        inputRowRt.offsetMax = new Vector2(-12f, 44f);

        // 입력창
        GameObject inputObj = new GameObject("Chat_InputField", typeof(RectTransform), typeof(Image), typeof(TMP_InputField));
        inputObj.transform.SetParent(inputRow.transform, false);

        RectTransform inputRt = inputObj.GetComponent<RectTransform>();
        inputRt.anchorMin = Vector2.zero;
        inputRt.anchorMax = Vector2.one;
        inputRt.offsetMin = Vector2.zero;
        inputRt.offsetMax = new Vector2(-118f, 0f);

        Image inputBg = inputObj.GetComponent<Image>();
        inputBg.color = new Color(1f, 1f, 1f, 0.98f);

        GameObject textArea = new GameObject("Text Area", typeof(RectTransform), typeof(RectMask2D));
        textArea.transform.SetParent(inputObj.transform, false);
        RectTransform textAreaRt = textArea.GetComponent<RectTransform>();
        textAreaRt.anchorMin = Vector2.zero;
        textAreaRt.anchorMax = Vector2.one;
        textAreaRt.offsetMin = new Vector2(8f, 2f);
        textAreaRt.offsetMax = new Vector2(-8f, -2f);

        GameObject placeholderObj = new GameObject("Placeholder", typeof(RectTransform), typeof(TextMeshProUGUI));
        placeholderObj.transform.SetParent(textArea.transform, false);
        TextMeshProUGUI placeholderText = placeholderObj.GetComponent<TextMeshProUGUI>();
        placeholderText.text = "캐릭터에게 질문해 보세요...";
        placeholderText.fontSize = 17f;
        placeholderText.color = new Color(0.55f, 0.55f, 0.55f, 0.9f);
        placeholderText.alignment = TextAlignmentOptions.MidlineLeft;
        if (font != null) placeholderText.font = font;

        RectTransform placeholderRt = placeholderObj.GetComponent<RectTransform>();
        placeholderRt.anchorMin = Vector2.zero;
        placeholderRt.anchorMax = Vector2.one;
        placeholderRt.offsetMin = Vector2.zero;
        placeholderRt.offsetMax = Vector2.zero;

        GameObject inputTextObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        inputTextObj.transform.SetParent(textArea.transform, false);
        TextMeshProUGUI inputText = inputTextObj.GetComponent<TextMeshProUGUI>();
        inputText.fontSize = 17f;
        inputText.color = new Color(0.12f, 0.16f, 0.2f, 1f);
        inputText.alignment = TextAlignmentOptions.MidlineLeft;
        if (font != null) inputText.font = font;

        RectTransform textInputRt = inputTextObj.GetComponent<RectTransform>();
        textInputRt.anchorMin = Vector2.zero;
        textInputRt.anchorMax = Vector2.one;
        textInputRt.offsetMin = Vector2.zero;
        textInputRt.offsetMax = Vector2.zero;

        inputField = inputObj.GetComponent<TMP_InputField>();
        inputField.textViewport = textAreaRt;
        inputField.textComponent = inputText;
        inputField.placeholder = placeholderText;
        if (font != null) inputField.fontAsset = font;
        inputField.pointSize = 17f;
        inputField.characterLimit = 100;
        inputField.lineType = TMP_InputField.LineType.SingleLine;
        inputField.onSubmit.AddListener(OnSubmitInput);

        // 마이크(음성 질문) 버튼
        GameObject micBtnObj = new GameObject("Btn_Chat_Mic", typeof(RectTransform), typeof(Image), typeof(Button));
        micBtnObj.transform.SetParent(inputRow.transform, false);

        RectTransform micBtnRt = micBtnObj.GetComponent<RectTransform>();
        micBtnRt.anchorMin = new Vector2(1f, 0f);
        micBtnRt.anchorMax = new Vector2(1f, 1f);
        micBtnRt.pivot = new Vector2(1f, 0.5f);
        micBtnRt.anchoredPosition = new Vector2(-60f, 0f);
        micBtnRt.sizeDelta = new Vector2(50f, 0f);

        Image micBtnImg = micBtnObj.GetComponent<Image>();
        micBtnImg.color = new Color(0.24f, 0.55f, 0.92f, 1f);

        micButton = micBtnObj.GetComponent<Button>();
        micButton.onClick.AddListener(OnMicButtonClicked);

        GameObject micTextObj = new GameObject("Mic_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        micTextObj.transform.SetParent(micBtnObj.transform, false);
        TextMeshProUGUI micText = micTextObj.GetComponent<TextMeshProUGUI>();
        micText.text = "음성";
        micText.fontSize = 17f;
        micText.color = Color.white;
        micText.alignment = TextAlignmentOptions.Center;
        if (font != null) micText.font = font;

        RectTransform micTextRt = micTextObj.GetComponent<RectTransform>();
        micTextRt.anchorMin = Vector2.zero;
        micTextRt.anchorMax = Vector2.one;
        micTextRt.offsetMin = Vector2.zero;
        micTextRt.offsetMax = Vector2.zero;

        // 전송 버튼
        GameObject sendBtnObj = new GameObject("Btn_Chat_Send", typeof(RectTransform), typeof(Image), typeof(Button));
        sendBtnObj.transform.SetParent(inputRow.transform, false);

        RectTransform sendBtnRt = sendBtnObj.GetComponent<RectTransform>();
        sendBtnRt.anchorMin = new Vector2(1f, 0f);
        sendBtnRt.anchorMax = new Vector2(1f, 1f);
        sendBtnRt.pivot = new Vector2(1f, 0.5f);
        sendBtnRt.anchoredPosition = Vector2.zero;
        sendBtnRt.sizeDelta = new Vector2(56f, 0f);

        Image sendBtnImg = sendBtnObj.GetComponent<Image>();
        sendBtnImg.color = new Color(0.22f, 0.65f, 0.35f, 1f);

        sendButton = sendBtnObj.GetComponent<Button>();
        sendButton.onClick.AddListener(OnSendButtonClicked);

        GameObject sendTextObj = new GameObject("Send_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        sendTextObj.transform.SetParent(sendBtnObj.transform, false);
        TextMeshProUGUI sendText = sendTextObj.GetComponent<TextMeshProUGUI>();
        sendText.text = "전송";
        sendText.fontSize = 17f;
        sendText.color = Color.white;
        sendText.alignment = TextAlignmentOptions.Center;
        if (font != null) sendText.font = font;

        RectTransform sendTextRt = sendTextObj.GetComponent<RectTransform>();
        sendTextRt.anchorMin = Vector2.zero;
        sendTextRt.anchorMax = Vector2.one;
        sendTextRt.offsetMin = Vector2.zero;
        sendTextRt.offsetMax = Vector2.zero;
    }

    private static void ApplyPanelLayout(RectTransform panelRect)
    {
        if (panelRect == null)
            return;

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(640f, 250f);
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

    public void PlayExpression(CharacterAnimation animation)
    {
        activeExpression = animation;
        StartMotionLoop(speaking: false);
    }

    public void StartSpeakingMotion()
    {
        StartMotionLoop(speaking: true);
    }

    public void StartIdleMotion()
    {
        activeExpression = CharacterAnimation.Idle;
        StartMotionLoop(speaking: false);
    }

    public void StopMotion()
    {
        if (motionCoroutine != null)
        {
            StopCoroutine(motionCoroutine);
            motionCoroutine = null;
        }

        ResetThumbnailTransform();
    }

    private void StartMotionLoop(bool speaking)
    {
        StopMotion();
        if (!isActiveAndEnabled || thumbnailRect == null || chatPanel == null || !chatPanel.activeInHierarchy)
            return;

        motionCoroutine = StartCoroutine(AnimatePortrait(speaking));
    }

    private IEnumerator AnimatePortrait(bool speaking)
    {
        float elapsed = 0f;
        while (true)
        {
            elapsed += Time.unscaledDeltaTime;
            float speed = speaking ? 9f : (activeExpression == CharacterAnimation.Think ? 3.5f : 2f);
            float wave = Mathf.Sin(elapsed * speed);
            float scaleAmount = speaking ? 0.045f : 0.018f;
            float verticalAmount = speaking ? 3f : 2f;
            float rotation = 0f;

            if (activeExpression == CharacterAnimation.Wave)
                rotation = wave * 3.5f;
            else if (activeExpression == CharacterAnimation.Nod)
                verticalAmount = speaking ? 5f : 4f;
            else if (activeExpression == CharacterAnimation.Celebrate)
                scaleAmount += 0.025f;
            else if (activeExpression == CharacterAnimation.Encourage)
                rotation = wave * 1.5f;

            thumbnailRect.localScale = Vector3.one * (1f + Mathf.Max(0f, wave) * scaleAmount);
            thumbnailRect.anchoredPosition = thumbnailBasePosition + Vector2.up * (wave * verticalAmount);
            thumbnailRect.localRotation = Quaternion.Euler(0f, 0f, rotation);
            yield return null;
        }
    }

    private void CaptureThumbnailBasePosition()
    {
        if (thumbnailRect != null)
            thumbnailBasePosition = thumbnailRect.anchoredPosition;
    }

    private void ResetThumbnailTransform()
    {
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

        if (chatPanel == null || chatText == null)
            CreateChatPanelUI();

        chatHistory.Add(message);
        while (chatHistory.Count > maxLines)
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

    private string lastSubmittedQuestion = "";
    private float lastSubmittedTime = -10f;

    public void AppendUserMessage(string message)
    {
        if (string.IsNullOrWhiteSpace(message))
            return;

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
        if (string.IsNullOrWhiteSpace(questionText))
            return false;

        string trimmed = questionText.Trim();
        if (trimmed.Length < 1)
            return false;

        // 음성 인식 중복 및 충돌 방지: 음성 수신 중일 때 텍스트 전송 차단
        if (source == QuestionSource.Text && STTManager.Instance != null && STTManager.Instance.isListening)
        {
            Debug.LogWarning("[CharacterChatController] 음성 인식 중에는 텍스트 전송이 제한됩니다.");
            return false;
        }

        // Thinking 상태일 때 중복 전송 방지
        if (CharacterDirector.Instance != null &&
            CharacterDirector.Instance.CurrentState == CharacterDirector.CharacterState.Thinking)
        {
            Debug.LogWarning("[CharacterChatController] 이미 질문을 처리 중입니다. 중복 요청 방지.");
            return false;
        }

        // 짧은 시간 내 동일 질문 중복 방지 (STT 중복 콜백 / 연속 클릭 방어)
        if (trimmed == lastSubmittedQuestion && (Time.unscaledTime - lastSubmittedTime) < 2f)
        {
            Debug.LogWarning($"[CharacterChatController] 동일한 질문 중복 전송 방지: '{trimmed}'");
            return false;
        }

        lastSubmittedQuestion = trimmed;
        lastSubmittedTime = Time.unscaledTime;

        // 사용자 질문을 채팅창에 즉시 기록
        AppendUserMessage(trimmed);

        if (inputField != null)
            inputField.text = string.Empty;

        if (!string.IsNullOrWhiteSpace(targetPlantName))
        {
            PlantContext.UpdateResolvedPlantName(targetPlantName, 1f);
        }

        string plantName = PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물"
            ? PlantContext.CurrentPlantName
            : "이 식물";

        CharacterDirector.Instance?.BeginQuestion();

        if (GeminiManager.Instance != null)
        {
            Debug.Log($"[CharacterChatController] 공통 질문 요청 전송 ({source}): 식물={plantName}, 질문='{trimmed}'");
            GeminiManager.Instance.RequestPlantInfo(plantName, trimmed);
        }
        else
        {
            Debug.LogError("[CharacterChatController] GeminiManager 인스턴스를 찾을 수 없습니다.");
            CharacterDirector.Instance?.OnDetectFail();
        }

        return true;
    }

    public void Clear()
    {
        chatHistory.Clear();
        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        if (chatText == null)
            return;

        chatText.text = string.Join("\n", chatHistory);
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 0f;
    }

    private void OnMicButtonClicked()
    {
        if (STTManager.Instance != null)
        {
            Debug.Log("[CharacterChatController] 음성 질문 버튼 클릭 → STT 시작");
            STTManager.Instance.StartSpeechRecognition();
        }
        else
        {
            Debug.LogWarning("[CharacterChatController] STTManager 인스턴스를 찾을 수 없습니다.");
        }
    }

    public void ToggleVisibility()
    {
        SetChatbotOpen(!isChatbotOpen);
    }

    public void SetChatbotOpen(bool open)
    {
        isChatbotOpen = open;
        RefreshVisibility();
    }

    public void SetVisible(bool visible)
    {
        if (chatPanel == null)
            CreateChatPanelUI();

        if (chatPanel != null)
            chatPanel.SetActive(visible);

        if (visible)
        {
            StartIdleMotion();
        }
        else
        {
            StopMotion();
            SpeechBubbleView.Instance?.Hide();
        }
    }

    public void RefreshVisibility()
    {
        bool screenAllows = AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore ||
                            AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Dictionary;
        SetVisible(screenAllows && isChatbotOpen);
    }
}
