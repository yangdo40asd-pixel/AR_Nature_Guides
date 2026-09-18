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
        Thinking,
        Speaking,
        Success,
        Fail,
        Error
    }

    public const string CrewExplorer = "탐험대원";
    public const string CrewSprout = "새싹 요정";
    public const string CrewDetective = "식물 탐정";

    public static CharacterDirector Instance { get; private set; }
    public CharacterState CurrentState { get; private set; } = CharacterState.Hidden;
    public string LastDialogue { get; private set; } = string.Empty;

    [Header("Detection Settings")]
    [SerializeField] private float successConfidenceThreshold = 0.4f;
    [SerializeField] private float detectionTimeoutSeconds = 3f;
    [SerializeField] private float reannounceSeconds = 8f;

    [Header("Local Messages")]
    [SerializeField] private string thinkingMessage = "잠깐만! 이 식물을 살펴보고 있어...";
    [SerializeField] private string[] failMessages =
    {
        "음~ 돋보기로 봐도 잘 안 보여! 꽃이 화면 가운데 오도록 다시 비춰줄래?",
        "사건 현장 조사 중! 식물에 조금 더 가까이 다가가 볼까?",
        "단서가 부족해! 꽃이 잘 보이게 밝은 곳에서 다시 비춰줘!"
    };

    private float lastDetectionTime;
    private bool isWatchingForTimeout;
    private readonly RecognitionRequestGate recognitionRequestGate = new RecognitionRequestGate();
    private bool ttsEventsSubscribed;
    private bool awaitingCharacterSpeech;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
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
        if (!ttsEventsSubscribed)
            TrySubscribeTtsEvents();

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
        return confidence >= successConfidenceThreshold;
    }

    /// <summary>
    /// PlantContext와 크롭 이미지가 확정된 다음 호출한다.
    /// </summary>
    public void OnDetectSuccess(string plantName, float confidence)
    {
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

        CharacterChatController.Instance?.SetChatbotOpen(true);
        SetState(CharacterState.Detected);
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
        if (isWatchingForTimeout)
            return;

        isWatchingForTimeout = true;
        lastDetectionTime = Time.time;
    }

    public void BeginQuestion()
    {
        isWatchingForTimeout = false;
        GeminiManager.Instance?.CancelCharacterRecognition();
        ShowThinking();
    }

    public void ApplyCharacterResponse(PlantCharacterResponse response, GeminiRequestType requestType)
    {
        if (response == null)
        {
            HandleLocalError("답을 정리하지 못했어. 다시 한번 물어봐 줄래?");
            return;
        }

        response.ApplySafeDefaults(PlantContext.CurrentPlantName);
        LastDialogue = response.dialogue;

        ApplyEmotion(response.Emotion);
        CharacterChatController.Instance?.PlayExpression(response.Animation);

        EnsureSpeechBubble();
        if (SpeechBubbleView.Instance != null)
        {
            SpeechBubbleView.Instance.SetAutoHide(false);
            SpeechBubbleView.Instance.ShowWithText(LastDialogue);
        }

        string prefix = $"[{CrewSprout}] ";
        CharacterChatController.Instance?.AppendLine(prefix + LastDialogue);
        CharacterARPresenter.Instance?.ShowSprout();

        CharacterChatController.Instance?.SetChatbotOpen(true);
        SetState(CharacterState.Success);
        if (TTSManager.Instance != null)
            SpeakCharacterDialogue(LastDialogue);
        else
            CompleteSpeaking();
    }

    public void OnDetectFail()
    {
        lastDetectionTime = Time.time;
        isWatchingForTimeout = false;
        GeminiManager.Instance?.CancelCharacterRecognition();

        string message = GetRandomMessage(failMessages);
        LastDialogue = message;
        SetState(CharacterState.Fail);

        CharacterARPresenter.Instance?.ShowDetective();

        EnsureSpeechBubble();
        SpeechBubbleView.Instance?.ShowWithText(message);
        CharacterChatController.Instance?.AppendLine($"[{CrewDetective}] {message}");

        if (TTSManager.Instance != null)
            SpeakCharacterDialogue(message);
    }

    public void ReplayLastDialogue()
    {
        if (string.IsNullOrWhiteSpace(LastDialogue))
            return;

        SpeakCharacterDialogue(LastDialogue);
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
        isWatchingForTimeout = false;
        recognitionRequestGate.Reset();
        LastDialogue = string.Empty;
        awaitingCharacterSpeech = false;

        GeminiManager.Instance?.CancelCharacterRecognition();
        TTSManager.Instance?.Stop();
        CharacterChatController.Instance?.StopMotion();
        SpeechBubbleView.Instance?.Hide();
        CharacterARPresenter.Instance?.ShowExplorer();
        SetState(CharacterState.Hidden);
    }

    public void ResetToExplorer()
    {
        isWatchingForTimeout = false;
        recognitionRequestGate.Reset();
        LastDialogue = string.Empty;
        awaitingCharacterSpeech = false;

        GeminiManager.Instance?.CancelCharacterRecognition();
        TTSManager.Instance?.Stop();
        CharacterChatController.Instance?.StopMotion();
        CharacterChatController.Instance?.StartIdleMotion();
        CharacterARPresenter.Instance?.ShowExplorer();
        SpeechBubbleView.Instance?.Hide();
        SetState(CharacterState.Idle);
    }

    private void ShowThinking()
    {
        SetState(CharacterState.Thinking);
        CharacterARPresenter.Instance?.ShowExplorer();
        CharacterChatController.Instance?.PlayExpression(CharacterAnimation.Think);

        EnsureSpeechBubble();
        if (SpeechBubbleView.Instance != null)
        {
            SpeechBubbleView.Instance.SetAutoHide(false);
            SpeechBubbleView.Instance.ShowWithText(thinkingMessage);
        }
    }

    private void ApplyEmotion(CharacterEmotion emotion)
    {
        switch (emotion)
        {
            case CharacterEmotion.Happy:
            case CharacterEmotion.Surprised:
            default:
                CharacterARPresenter.Instance?.ShowSprout();
                break;
            case CharacterEmotion.Sad:
                CharacterARPresenter.Instance?.ShowDetective();
                break;
        }
    }

    private void HandleLocalError(string message)
    {
        LastDialogue = message;
        SetState(CharacterState.Error);
        CharacterARPresenter.Instance?.ShowFail();
        CharacterChatController.Instance?.StopMotion();
        CharacterChatController.Instance?.AppendLine($"[안내] {message}");

        EnsureSpeechBubble();
        SpeechBubbleView.Instance?.ShowWithText(message);
        SpeakCharacterDialogue(message);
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
        if (!awaitingCharacterSpeech)
            return;

        SetState(CharacterState.Speaking);
        CharacterChatController.Instance?.StartSpeakingMotion();
        SpeechBubbleView.Instance?.SetAutoHide(false);
    }

    private void HandleSpeechCompleted(string utteranceId)
    {
        if (!awaitingCharacterSpeech)
            return;

        awaitingCharacterSpeech = false;
        CompleteSpeaking();
    }

    private void HandleSpeechError(string utteranceId, string error)
    {
        if (!awaitingCharacterSpeech)
            return;

        awaitingCharacterSpeech = false;
        Debug.LogWarning($"[CharacterDirector] TTS 오류: {error}");
        CompleteSpeaking();
    }

    private void SpeakCharacterDialogue(string dialogue)
    {
        if (TTSManager.Instance == null || string.IsNullOrWhiteSpace(dialogue))
            return;

        // Speak 내부 QUEUE_FLUSH로 이전 완료 이벤트가 먼저 발생할 수 있으므로
        // 이전 발화를 명시적으로 정리한 뒤 새 발화를 캐릭터 소유로 표시한다.
        TTSManager.Instance.Stop();
        awaitingCharacterSpeech = true;
        TTSManager.Instance.Speak(dialogue);
    }

    private void CompleteSpeaking()
    {
        CharacterChatController.Instance?.StartIdleMotion();
        // 발화 종료 후에도 마지막 발화 캐릭터(새싹 요정 / 식물 탐정)의 초상화를 화면에 유지한다.
        SetState(CharacterState.Idle);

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
        PlantContext.SetCurrentPlant("튤립", 0.95f);
        OnDetectSuccess("튤립", 0.95f);
    }

    [ContextMenu("Test Character JSON")]
    public void TestCharacterResponse()
    {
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
        OnDetectFail();
    }

    private void CreateEditorTestButtons()
    {
        RectTransform cluster = CharacterUiCanvas.EnsureCluster();
        if (cluster == null)
            return;

        Transform old = cluster.Find("Week4_Editor_Test_Buttons");
        if (old != null)
            Object.Destroy(old.gameObject);

        GameObject root = new GameObject("Week4_Editor_Test_Buttons", typeof(RectTransform));
        root.transform.SetParent(cluster, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = new Vector2(-80f, 771f);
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
