using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using YOLOParsing;

/// <summary>
/// Week 4: 인식, Gemini, 캐릭터 UI, TTS 상태를 하나로 연결하는 라우팅 허브.
/// </summary>
[DefaultExecutionOrder(100)]
public class CharacterDirector : MonoBehaviour
{
    public enum CharacterState
    {
        Hidden,
        Idle,
        Detected,
        Listening,
        Thinking,
        Speaking,
        Success,
        Fail,
        Error
    }

    public enum CrewRole
    {
        Explorer,   // 탐험대원 (char_idle)
        Sprout,     // 새싹 요정 (char_success)
        Detective   // 식물 탐정 (char_fail)
    }

    public const string CrewExplorer = "탐험대원";
    public const string CrewSprout = "새싹 요정";
    public const string CrewDetective = "식물 탐정";

    public static CharacterDirector Instance { get; private set; }
    public CharacterState CurrentState { get; private set; } = CharacterState.Hidden;
    public CrewRole CurrentRole { get; private set; } = CrewRole.Explorer;
    public string LastDialogue { get; private set; } = string.Empty;

    public void SetRole(CrewRole role)
    {
        CurrentRole = role;
        CharacterChatController.Instance?.SetPortraitForRole(role);
    }

    [Header("Detection Settings")]
    [SerializeField] private float successConfidenceThreshold = 0.4f;
    [SerializeField] private float detectionTimeoutSeconds = 3f;
    [SerializeField] private float reannounceSeconds = 8f;

    [Header("Local Messages")]
    [SerializeField] private string thinkingMessage = "잠깐만! 이 식물을 살펴보고 있어...";
    [SerializeField] private string[] failMessages =
    {
        "음~ 잘 안 보여! 꽃이 화면 가운데 오도록 다시 찍어줄래?",
        "식물에 조금 더 가까이 다가가서 촬영 버튼을 눌러볼까?",
        "단서가 부족해! 꽃이 잘 보이게 밝은 곳에서 다시 찍어줘!"
    };

    private float lastDetectionTime;
    private bool isWatchingForTimeout;
    private readonly RecognitionRequestGate recognitionRequestGate = new RecognitionRequestGate();
    private bool ttsEventsSubscribed;
    private bool awaitingCharacterSpeech;
    private string activeCharacterUtteranceId;
    private bool awaitingResponse;
    public bool IsAwaitingResponse => awaitingResponse;
    private float responseDeadline;
    private GeminiRequestType activeRequestType;
    public int ConversationId { get; private set; }
    public string ObservationPlant { get; private set; }
    public bool IsCurrentConversation(int id) => id == ConversationId;

    private void BeginConversation(string plantName, GeminiRequestType requestType)
    {
        ConversationId++;
        ObservationPlant = plantName;
        activeRequestType = requestType;
        awaitingResponse = true;
        responseDeadline = Time.realtimeSinceStartup + 25f;
        awaitingCharacterSpeech = false;
        activeCharacterUtteranceId = null;
        TTSManager.Instance?.Stop();
        GeminiManager.Instance?.CancelPendingConversationRequests();

    }

    public string ActiveCharacterUtteranceId => activeCharacterUtteranceId;
    public bool IsAwaitingCharacterSpeech => awaitingCharacterSpeech;
    public void SpeakCharacterDialogueForTest(string dialogue) => SpeakCharacterDialogue(dialogue);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    /// <summary>
    /// 에디터 모드 및 단위 테스트에서 싱글톤 인스턴스를 주입하거나 해제하기 위한 메서드.
    /// </summary>
    public static void SetInstanceForTest(CharacterDirector instance)
    {
        Instance = instance;
    }

    private void Start()
    {
        EnsureSpeechBubble();
        TrySubscribeTtsEvents();
        SetState(CharacterState.Idle);

        if (Application.isEditor)
            CreateEditorTestButtons();
    }

    private void OnDestroy()
    {
        UnsubscribeTtsEvents();
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (editorTestButtons != null)
            editorTestButtons.SetActive(AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore);
        if (!ttsEventsSubscribed)
            TrySubscribeTtsEvents();

        if (awaitingResponse && Time.realtimeSinceStartup > responseDeadline)
        {
            GeminiManager.Instance?.CancelPendingConversationRequests();
            HandleLocalError("답변을 기다리는 시간이 길어졌어. 잠시 후 다시 물어봐 줄래?");
            return;
        }

        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore)
            return;

        if (isWatchingForTimeout && Time.time - lastDetectionTime > detectionTimeoutSeconds)
        {
            isWatchingForTimeout = false;
            OnDetectFail();
        }
    }

    public bool IsDetectionAccepted(float confidence)
    {
        return !float.IsNaN(confidence) && !float.IsInfinity(confidence) && confidence >= successConfidenceThreshold;
    }
    public float DetectionThreshold => successConfidenceThreshold;

    /// <summary>
    /// PlantContext와 크롭 이미지가 확정된 다음 호출한다.
    /// </summary>
    public void RetryRecognition()
    {
        if (awaitingResponse || !ObservationSession.Current.HasPlant) return;
        recognitionRequestGate.Reset();
        ObservationSession.Current.RetryDescription();
        OnDetectSuccess(ObservationSession.Current.PlantName, PlantContext.LastConfidence);
    }

    public void OnDetectSuccess(string plantName, float confidence)
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore || CurrentState == CharacterState.Listening)
            return;
        if (awaitingResponse && (activeRequestType == GeminiRequestType.Question || ObservationPlant == plantName))
            return;
        // Cloud synthesis is asynchronous; do not restart the same observation while its voice is preparing.
        if ((awaitingCharacterSpeech || CurrentState == CharacterState.Speaking) && ObservationPlant == plantName)
            return;
        lastDetectionTime = Time.time;
        isWatchingForTimeout = false;

        if (!IsDetectionAccepted(confidence))
        {
            BeginDetectionTimeout();
            return;
        }

        if (string.IsNullOrWhiteSpace(plantName) || plantName == "알 수 없는 식물")
        {
            BeginDetectionTimeout();
            return;
        }

        if (!recognitionRequestGate.TryAcquire(plantName, Time.time, reannounceSeconds))
        {
            Debug.Log($"[CharacterDirector] '{plantName}' 반복 인식 요청 생략");
            return;
        }

        SetState(CharacterState.Detected);
        BeginConversation(plantName, GeminiRequestType.Recognition);
        ShowThinking();

        if (GeminiManager.Instance == null)
        {
            HandleLocalError("GeminiManager를 찾을 수 없어 설명을 시작하지 못했어.");
            return;
        }

        GeminiManager.Instance.RequestCharacterRecognition(plantName, confidence);
        Debug.Log($"[CharacterDirector] 인식 응답 요청: {plantName} (conf={confidence:F2})");
    }

    public void BeginDetectionTimeout()
    {
        if (awaitingResponse || awaitingCharacterSpeech || CurrentState == CharacterState.Listening || CurrentState == CharacterState.Speaking)
            return;
        if (isWatchingForTimeout)
            return;

        isWatchingForTimeout = true;
        lastDetectionTime = Time.time;
    }

    public void BeginQuestion()
    {
        // 공통 채팅 경로와 Gemini 진입점의 연속 호출을 같은 질문으로 취급한다.
        if (awaitingResponse && activeRequestType == GeminiRequestType.Question && CurrentState == CharacterState.Thinking)
            return;
        isWatchingForTimeout = false;
        BeginConversation(PlantContext.CurrentPlantName, GeminiRequestType.Question);
        ShowThinking();
    }

    public void ApplyCharacterResponse(PlantCharacterResponse response, GeminiRequestType requestType = GeminiRequestType.Recognition, bool isFallback = false)
    {
        awaitingResponse = false;
        if (response == null)
        {
            HandleLocalError("답을 정리하지 못했어. 다시 한번 물어봐 줄래?");
            return;
        }

        response.ApplySafeDefaults(PlantContext.CurrentPlantName);
        if (isFallback)
        {
            HandleLocalError(response.dialogue);
            return;
        }

        LastDialogue = response.dialogue;
        if (requestType == GeminiRequestType.Question)
            CharacterChatController.Instance?.AddGeminiAssistantMessage(LastDialogue);

        // 먼저 패널을 열어 비활성 썸네일에서 일회성 반응이 소실되지 않게 한다.

        // 정상 응답은 항상 새싹 요정 역할로 일원화
        SetRole(CrewRole.Sprout);
        CharacterARPresenter.Instance?.SetWorldState(CharacterBaseMotion.Idle);
        if (requestType == GeminiRequestType.Recognition)
        {
            CharacterChatController.Instance?.PlayReaction(CharacterReaction.Celebrate);
            // Placement owns the one-shot world celebration; a later network answer must not replay it.
        }
        ApplyEmotion(response.Emotion);
        if (requestType != GeminiRequestType.Recognition && response.Animation == CharacterAnimation.Idle)
        {
            CharacterChatController.Instance?.PlayReaction(CharacterReaction.Appear);
        }
        else if (requestType != GeminiRequestType.Recognition)
        {
            CharacterChatController.Instance?.PlayExpression(response.Animation);
            CharacterReaction reaction = response.Animation == CharacterAnimation.Wave ? CharacterReaction.Wave :
                response.Animation == CharacterAnimation.Nod ? CharacterReaction.Nod :
                response.Animation == CharacterAnimation.Celebrate ? CharacterReaction.Celebrate :
                response.Animation == CharacterAnimation.Encourage ? CharacterReaction.Encourage : CharacterReaction.None;
            CharacterARPresenter.Instance?.PlayWorldReaction(reaction);
        }

        EnsureSpeechBubble();
        if (SpeechBubbleView.Instance != null && AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat)
        {
            SpeechBubbleView.Instance.SetAutoHide(false);
            SpeechBubbleView.Instance.ShowWithText(LastDialogue);
        }

        string prefix = $"[{CrewSprout}] ";
        CharacterChatController.Instance?.AppendLine(prefix + LastDialogue);

        SetState(CharacterState.Success);
        if (TTSManager.Instance != null)
            SpeakCharacterDialogue(requestType == GeminiRequestType.Recognition ? ObservationSession.Current.Bubble : LastDialogue);
        else
            CompleteSpeaking();
    }

    public void OnDetectFail()
    {
        awaitingResponse = false;
        ConversationId++;
        ObservationSession.Current.Reject();
        ARPlacementController.Ensure().RefreshRole();
        lastDetectionTime = Time.time;
        isWatchingForTimeout = false;
        GeminiManager.Instance?.CancelCharacterRecognition();

        string message = GetRandomMessage(failMessages);
        LastDialogue = message;
        SetRole(CrewRole.Detective);
        SetState(CharacterState.Fail);

        EnsureSpeechBubble();
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat) SpeechBubbleView.Instance?.ShowWithText(message);
        CharacterChatController.Instance?.AppendLine($"[{CrewDetective}] {message}");

        CharacterChatController.Instance?.PlayReaction(CharacterReaction.FailShake);

        if (TTSManager.Instance != null)
            SpeakCharacterDialogue(message);
        else
            CompleteSpeaking();
    }

    public void PauseSpeech()
    {
        awaitingCharacterSpeech = false;
        activeCharacterUtteranceId = null;
        TTSManager.Instance?.Stop();
        if (!awaitingResponse) SetState(CharacterState.Idle);
    }

    public void CancelPendingQuestion()
    {
        if (!awaitingResponse || activeRequestType != GeminiRequestType.Question) return;
        ConversationId++;
        awaitingResponse = false;
        isWatchingForTimeout = false;
        GeminiManager.Instance?.CancelPendingConversationRequests();
        PauseSpeech();
        SetState(CharacterState.Idle);
    }

    public void ReplayLastDialogue()
    {
        if (awaitingResponse || CurrentState == CharacterState.Listening) return;
        CharacterARPresenter.Instance?.CancelDeparture();
        if (string.IsNullOrWhiteSpace(LastDialogue))
            return;

        if (TTSManager.Instance != null)
            SpeakCharacterDialogue(LastDialogue, true);
        else
            CompleteSpeaking();
    }

    /// <summary>
    /// 이전 호출부 호환용. 최고 결과 선택은 YOLOVisualizer에서만 수행한다.
    /// </summary>
    public void ProcessYOLOResults(List<BoundingBoxPrediction> predictions)
    {
        if (predictions == null || predictions.Count == 0)
            BeginDetectionTimeout();
    }

    public void ResetForHome()
    {
        ConversationId++;
        awaitingResponse = false;
        CharacterARPresenter.Instance?.HideWorld();
        isWatchingForTimeout = false;
        recognitionRequestGate.Reset();
        LastDialogue = string.Empty;
        awaitingCharacterSpeech = false;
        activeCharacterUtteranceId = null;

        GeminiManager.Instance?.CancelCharacterRecognition();
        TTSManager.Instance?.Stop();
        CharacterChatController.Instance?.StopMotion();
        SpeechBubbleView.Instance?.Hide();
        SetRole(CrewRole.Explorer);
        SetState(CharacterState.Hidden);
    }

    public void ResetToExplorer()
    {
        ConversationId++;
        awaitingResponse = false;
        CharacterARPresenter.Instance?.HideWorld();
        isWatchingForTimeout = false;
        recognitionRequestGate.Reset();
        LastDialogue = string.Empty;
        awaitingCharacterSpeech = false;
        activeCharacterUtteranceId = null;

        GeminiManager.Instance?.CancelCharacterRecognition();
        TTSManager.Instance?.Stop();
        CharacterChatController.Instance?.StopMotion();
        CharacterChatController.Instance?.StartIdleMotion();
        SetRole(CrewRole.Explorer);
        SpeechBubbleView.Instance?.Hide();
        SetState(CharacterState.Idle);
    }

    public void StartListening()
    {
        BeginConversation(PlantContext.CurrentPlantName, GeminiRequestType.Question);
        awaitingResponse = false;
        SetRole(CrewRole.Explorer);
        SetState(CharacterState.Listening);
        CharacterChatController.Instance?.StartListeningMotion();
        CharacterARPresenter.Instance?.SetWorldState(CharacterBaseMotion.Listening);
    }

    public void StopListening()
    {
        if (CurrentState == CharacterState.Listening)
        {
            SetState(CharacterState.Idle);
            CharacterChatController.Instance?.StartIdleMotion();
            CharacterARPresenter.Instance?.SetWorldState(CharacterBaseMotion.Idle);

        }
    }

    private void ShowThinking()
    {
        SetRole(CrewRole.Explorer);
        SetState(CharacterState.Thinking);
        CharacterChatController.Instance?.PlayExpression(CharacterAnimation.Think);
        // Chat thinking does not change the observation's AR role.

        EnsureSpeechBubble();
        if (SpeechBubbleView.Instance != null)
        {
            SpeechBubbleView.Instance.SetAutoHide(false);
            SpeechBubbleView.Instance.ShowWithText(thinkingMessage);
        }
    }

    private void ApplyEmotion(CharacterEmotion emotion)
    {
        // 감정(emotion)은 캐릭터 역할 자체를 바꾸지 않고 일회성 표정/리액션 힌트로만 분리한다.
        // 역할(Role)은 사건(정상 응답: Sprout, 실패/오류: Detective, 분석/대기: Explorer)에 의해서만 결정된다.
    }

    public void HandleLocalError(string message)
    {
        awaitingResponse = false;
        if (activeRequestType == GeminiRequestType.Recognition) ObservationSession.Current.Fail(message);
        LastDialogue = message;
        SetRole(CrewRole.Detective);
        SetState(CharacterState.Error);
        CharacterChatController.Instance?.StopMotion();
        CharacterChatController.Instance?.AppendLine($"[안내] {message}");

        EnsureSpeechBubble();
        SpeechBubbleView.Instance?.ShowWithText(message);
        CharacterChatController.Instance?.PlayReaction(CharacterReaction.Encourage);

        if (TTSManager.Instance != null)
            SpeakCharacterDialogue(message);
        else
            CompleteSpeaking();
    }

    private void SetState(CharacterState state)
    {
        CurrentState = state;
        Debug.Log($"[CharacterDirector] 상태 → {state}");
    }

    private void TrySubscribeTtsEvents()
    {
        if (ttsEventsSubscribed || TTSManager.Instance == null)
            return;

        TTSManager.Instance.OnSpeechStarted += HandleSpeechStarted;
        TTSManager.Instance.OnSpeechCompleted += HandleSpeechCompleted;
        TTSManager.Instance.OnSpeechError += HandleSpeechError;
        ttsEventsSubscribed = true;
    }

    private void UnsubscribeTtsEvents()
    {
        if (!ttsEventsSubscribed || TTSManager.Instance == null)
            return;

        TTSManager.Instance.OnSpeechStarted -= HandleSpeechStarted;
        TTSManager.Instance.OnSpeechCompleted -= HandleSpeechCompleted;
        TTSManager.Instance.OnSpeechError -= HandleSpeechError;
        ttsEventsSubscribed = false;
    }

    private void HandleSpeechStarted(string utteranceId)
    {
        if (NatureVoicePolicy.IsPreview(utteranceId)) return;
        if (!awaitingCharacterSpeech)
            return;

        activeCharacterUtteranceId = utteranceId;
        SetState(CharacterState.Speaking);
        CharacterChatController.Instance?.StartSpeakingMotion();
        CharacterARPresenter.Instance?.SetWorldState(CharacterBaseMotion.Speaking);
        SpeechBubbleView.Instance?.SetAutoHide(false);
    }

    private void HandleSpeechCompleted(string utteranceId)
    {
        if (NatureVoicePolicy.IsPreview(utteranceId)) return;
        if (!awaitingCharacterSpeech)
            return;

        if (!string.IsNullOrEmpty(activeCharacterUtteranceId) &&
            !string.IsNullOrEmpty(utteranceId) &&
            utteranceId != activeCharacterUtteranceId)
        {
            return;
        }

        activeCharacterUtteranceId = null;
        awaitingCharacterSpeech = false;
        CompleteSpeaking();
    }

    private void HandleSpeechError(string utteranceId, string error)
    {
        if (NatureVoicePolicy.IsPreview(utteranceId)) return;
        if (!awaitingCharacterSpeech)
            return;

        if (!string.IsNullOrEmpty(activeCharacterUtteranceId) &&
            !string.IsNullOrEmpty(utteranceId) &&
            utteranceId != activeCharacterUtteranceId)
        {
            return;
        }

        activeCharacterUtteranceId = null;
        awaitingCharacterSpeech = false;
        Debug.LogWarning($"[CharacterDirector] TTS 오류: {error}");
        CompleteSpeaking();
    }

    private void SpeakCharacterDialogue(string dialogue, bool manual = false)
    {
        if (TTSManager.Instance == null || string.IsNullOrWhiteSpace(dialogue))
        {
            CompleteSpeaking();
            return;
        }

        TrySubscribeTtsEvents();
        // Speak 내부 QUEUE_FLUSH로 이전 완료 이벤트가 먼저 발생할 수 있으므로
        // 이전 발화를 명시적으로 정리한 뒤 새 발화를 캐릭터 소유로 표시한다.
        TTSManager.Instance.Stop();
        awaitingCharacterSpeech = true;
        activeCharacterUtteranceId = null;
        if (!NatureVoiceSettings.Dispatch(dialogue, ExplorerPreferences.AutoVoice, manual, text => TTSManager.Instance.Speak(text)))
        {
            awaitingCharacterSpeech = false;
            activeCharacterUtteranceId = null;
            CompleteSpeaking();
        }
    }

    private void CompleteSpeaking()
    {
        QuickPlantAskManager.Instance?.RefreshVisibility();
        CharacterChatController.Instance?.StartIdleMotion();
        // 발화 종료 후에도 마지막 발화 캐릭터(새싹 요정 / 식물 탐정)의 초상화를 화면에 유지한다.
        SetState(CharacterState.Idle);
        CharacterARPresenter.Instance?.SetWorldState(CharacterBaseMotion.Idle);


        if (SpeechBubbleView.Instance != null)
            SpeechBubbleView.Instance.SetAutoHide(true, 5f);
    }

    private static void EnsureSpeechBubble()
    {
        RectTransform cluster = CharacterUiCanvas.EnsureCluster();
        if (cluster == null)
            return;

        RectTransform anchor = cluster.Find(CharacterARPresenter.AnchorName) as RectTransform;
        if (anchor == null)
        {
            GameObject anchorObject = new GameObject(CharacterARPresenter.AnchorName, typeof(RectTransform));
            anchorObject.transform.SetParent(cluster, false);
            anchor = anchorObject.GetComponent<RectTransform>();
        }

        anchor.anchorMin = new Vector2(0.5f, 0.5f);
        anchor.anchorMax = new Vector2(0.5f, 0.5f);
        anchor.pivot = new Vector2(0.5f, 0.5f);
        anchor.anchoredPosition = new Vector2(0f, 280f);
        anchor.sizeDelta = new Vector2(560f, 110f);

        SpeechBubbleView.EnsureOnAnchor(anchor);
    }

    private static string GetRandomMessage(string[] messages)
    {
        if (messages == null || messages.Length == 0)
            return string.Empty;
        return messages[Random.Range(0, messages.Length)];
    }

    [ContextMenu("Test Success Detection")]
    public void TestSuccessDetection()
    {
        PrepareSimulation();
        PlantContext.SetCurrentPlant("튤립", 0.95f);
        ObservationSession.Current.Detect("튤립", 0.95f);
        OnDetectSuccess("튤립", 0.95f);
    }

    [ContextMenu("Test Character JSON")]
    public void TestCharacterResponse()
    {
        PrepareSimulation();
        PlantContext.SetCurrentPlant("튤립", 0.95f);
        ObservationSession.Current.Detect("튤립", 0.95f);
        ObservationSession.Current.Resolve(ObservationSession.Current.Id,
            new PlantSaveEntry { plantName = "튤립", isFilled = true, description = "봄에 알록달록 피어나는 꽃이야. (테스트 데이터)" });
        PlantCharacterResponse response = new PlantCharacterResponse
        {
            plantName = "튤립",
            dialogue = "야호! 튤립을 찾았구나! 봄바람이 불 때 알록달록 피어나는 꽃이야.",
            emotion = "happy",
            animation = "wave"
        };
        response.ApplySafeDefaults("튤립");
        ApplyCharacterResponse(response, GeminiRequestType.Recognition);
    }

    [ContextMenu("Test Fail Detection")]
    public void TestFailDetection()
    {
        PrepareSimulation();
        OnDetectFail();
    }

    private GameObject editorTestButtons;
    private void PrepareSimulation()
    {
        // Explicit debug action only. No fake world position and no JSON-test DB write.
        AppScreenFlow.ShowMainExplore();
        ObservationSession.Current.Begin(ObservationSource.General);
    }

    private void CreateEditorTestButtons()
    {
        RectTransform cluster = CharacterUiCanvas.Ensure().transform as RectTransform;
        if (cluster == null)
            return;

        Transform old = cluster.Find("Week4_Editor_Test_Buttons");
        if (old != null)
            Object.Destroy(old.gameObject);

        GameObject root = new GameObject("Week4_Editor_Test_Buttons", typeof(RectTransform));
        editorTestButtons = root;
        root.transform.SetParent(cluster, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = rootRect.anchorMax = new Vector2(0.5f, 1f);
        rootRect.pivot = new Vector2(0.5f, 1f);
        rootRect.anchoredPosition = new Vector2(0f, -150f);
        rootRect.sizeDelta = new Vector2(480f, 60f);

        CreateTestButton(root.transform, "Btn_Test_Success", "Gemini 요청", new Vector2(-160f, 0f), TestSuccessDetection);
        CreateTestButton(root.transform, "Btn_Test_Response", "가짜 JSON", Vector2.zero, TestCharacterResponse);
        CreateTestButton(root.transform, "Btn_Test_Fail", "실패 테스트", new Vector2(160f, 0f), TestFailDetection);
    }

    private static void CreateTestButton(
        Transform parent,
        string objectName,
        string label,
        Vector2 anchoredPos,
        UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObj.transform.SetParent(parent, false);

        RectTransform rect = buttonObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(150f, 54f);

        Image image = buttonObj.GetComponent<Image>();
        image.color = new Color(0.18f, 0.55f, 0.32f, 0.92f);

        Button button = buttonObj.GetComponent<Button>();
        button.onClick.AddListener(onClick);

        GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(buttonObj.transform, false);
        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        tmp.text = label;
        tmp.fontSize = 18f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        if (font != null)
            tmp.font = font;
    }
}
