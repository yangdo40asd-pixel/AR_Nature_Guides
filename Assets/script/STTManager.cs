using UnityEngine;
using System;
using UnityEngine.Android; // 런타임 마이크 권한 요청을 위한 네임스페이스 추가

public class STTManager : MonoBehaviour
{
    private static STTManager _instance;
    public static STTManager Instance => _instance;

    [Header("STT 실시간 인식 상태")]
    public string lastRecognizedText = "";
    public volatile bool isListening = false;

    private AndroidJavaObject speechRecognizer;
    private AndroidJavaObject recognizerIntent;
    private RecognitionListenerProxy listenerProxy;
    private AndroidJavaObject mainActivity;
    private volatile int listeningSession;
    private AppScreenFlow.Screen listeningScreen;
    private Coroutine editorRecognitionCoroutine;
    private float listeningDeadline;
    private readonly NaturePermissionRequest microphoneRequest = new NaturePermissionRequest();
    private PermissionCallbacks microphoneCallbacks;
    private bool nativeReady, nativeInitializing;
    private float nativePrepareDeadline;
    private volatile bool destroyed;

    public void ToggleSpeechRecognition()
    {
        if (isListening || microphoneRequest.Pending) StopSpeechRecognition();
        else StartSpeechRecognition();
    }

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);
    }

    private void PrepareMicrophone()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (nativeInitializing) return;
        int id = microphoneRequest.Begin();
        if (id < 0) return;
        CharacterChatController.Instance?.SetListeningFeedback(true);
        try
        {
            if (Permission.HasUserAuthorizedPermission(Permission.Microphone)) MicrophonePermissionResult(id, true);
            else
            {
                microphoneCallbacks = new PermissionCallbacks();
                microphoneCallbacks.PermissionGranted += _ => MicrophonePermissionResult(id, true);
                microphoneCallbacks.PermissionDenied += _ => MicrophonePermissionResult(id, false);
                microphoneCallbacks.PermissionDeniedAndDontAskAgain += _ => MicrophonePermissionResult(id, false);
                Permission.RequestUserPermission(Permission.Microphone, microphoneCallbacks);
            }
        }
        catch (Exception) { FinishMicrophonePreparation(id, false); }
#endif
    }
    private void MicrophonePermissionResult(int id, bool granted)
    {
        if (this == null || id != microphoneRequest.Generation || !microphoneRequest.Pending) return;
        microphoneCallbacks = null;
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Chat || !isActiveAndEnabled)
        { microphoneRequest.Cancel(); CharacterChatController.Instance?.SetListeningFeedback(false); return; }
        if (!granted) { FinishMicrophonePreparation(id, false); return; }
        if (nativeReady) { FinishMicrophonePreparation(id, true); return; }
        if (nativeInitializing) return;
        nativeInitializing = true; nativePrepareDeadline = Time.realtimeSinceStartup + 10;
        InitializeNativeSTT(id);
    }
    private void FinishMicrophonePreparation(int id, bool success)
    {
        if (this == null || !microphoneRequest.Complete(id, isActiveAndEnabled && AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat)) return;
        microphoneCallbacks = null;
        CharacterChatController.Instance?.SetListeningFeedback(false);
        if (success) StartSpeechRecognition();
        else CharacterChatController.Instance?.AppendLine("[안내] 음성 입력을 준비하지 못했어. 설정에서 마이크 권한과 음성 인식 앱을 확인해 줘. 글자로도 질문할 수 있어!");
    }
    private void InitializeNativeSTT(int requestId)
    {
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                mainActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
            }

            // 안드로이드 SpeechRecognizer는 반드시 메인 UI 스레드에서 생성 및 호출되어야 합니다.
            mainActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                if (destroyed) return;
                try
                {
                using (AndroidJavaClass speechRecognizerClass = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                {
                    if (!speechRecognizerClass.CallStatic<bool>("isRecognitionAvailable", mainActivity))
                    {
                        throw new InvalidOperationException("System speech recognition unavailable");
                    }
                    speechRecognizer = speechRecognizerClass.CallStatic<AndroidJavaObject>("createSpeechRecognizer", mainActivity);
                }

                // C#에서 구현한 프록시 리스너를 네이티브 스피치 레코그나이저에 결합
                listenerProxy = new RecognitionListenerProxy(this);
                speechRecognizer.Call("setRecognitionListener", listenerProxy);

                // 인텐트 설정 (자연어 음성 인식 및 한국어 지정)
                // 인텐트 설정 (자연어 음성 인식 및 한국어 지정)
                recognizerIntent = new AndroidJavaObject("android.content.Intent", "android.speech.action.RECOGNIZE_SPEECH");
                recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form");
                recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE", "ko-KR");
                recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true); // 실시간 인식 켜기
                recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extras.SPEECH_INPUT_COMPLETE_SILENCE_LENGTH_MILLIS", 3000); // 말이 완전히 끝난 후 대기 시간 (3초)
                recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extras.SPEECH_INPUT_POSSIBLY_COMPLETE_SILENCE_LENGTH_MILLIS", 3000); // 멈칫할 때 대기 시간 (3초)

                Debug.Log("안드로이드 순정 STT 시스템 초기화 완료.");
                _mainThreadActions.Enqueue(() =>
                {
                    nativeInitializing = false; nativeReady = true;
                    FinishMicrophonePreparation(requestId, true);
                });
                }
                catch (Exception ex)
                {
                    Debug.LogWarning("[STT] " + ex.Message);
                    _mainThreadActions.Enqueue(() => { nativeInitializing = false; FinishMicrophonePreparation(requestId, false); });
                }
            }));
        }
        catch (Exception ex)
        {
            Debug.LogError($"네이티브 STT 인프라 초기화 실패: {ex.Message}");
            nativeInitializing = false; FinishMicrophonePreparation(requestId, false);
        }
    }

    /// <summary>
    /// UI 버튼 또는 이벤트 발생 시 음성인식을 시작하는 인터페이스
    /// </summary>
    public void StartSpeechRecognition()
    {
        if (isListening || AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Chat) return;
        if (CharacterDirector.Instance != null && CharacterDirector.Instance.IsAwaitingResponse) return;

        // 정확성 및 예외 대비: 컴포넌트나 게임 오브젝트가 비활성 상태이면 코루틴 구동 불가하므로 사전 차단
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[STTManager] 컴포넌트 또는 게임오브젝트가 비활성화되어 있어 음성 인식을 시작할 수 없습니다.");
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!nativeReady || !Permission.HasUserAuthorizedPermission(Permission.Microphone))
        { PrepareMicrophone(); return; }
#endif

        // TTS가 말하고 있는 도중 마이크를 누르면 TTS를 즉시 정지해 음성 충돌을 방지한다 (W5-B-2).
        if (TTSManager.Instance != null && TTSManager.Instance.IsSpeaking)
        {
            Debug.Log("[STT] 발화 중인 TTS 중지");
            TTSManager.Instance.Stop();
        }

        // 음성 질문이 들어가는 시점의 식물 이미지 프레임 캡처
        PlantContext.CaptureCurrentFrame();

        isListening = true;
        listeningDeadline = Time.realtimeSinceStartup + 30f;
        int session = ++listeningSession;
        listeningScreen = AppScreenFlow.CurrentScreen;
        lastRecognizedText = "";

        // 현재 어떤 식물에 대해 질문하는지 확인 (중요!)
        if (!PlantContext.HasCurrentPlant)
        {
            Debug.LogWarning("[STT] ⚠️ 현재 PlantContext에 인식된 식물이 없습니다. " +
                             "카메라로 식물을 먼저 비춰서 인식시킨 후 음성 질문을 하는 것을 추천합니다.");
        }
        else
        {
            Debug.Log($"[STT] 현재 인식된 식물: {PlantContext.CurrentPlantName} 에 대해 질문합니다.");
        }


            if (UIManager.Instance != null)
                UIManager.Instance.SetUIState(UIManager.AppState.Listening);

            if (CharacterChatController.Instance != null)
            {
                CharacterChatController.Instance.RefreshVisibility();
                CharacterChatController.Instance.SetListeningFeedback(true);
                CharacterChatController.Instance.SetInputText("듣고 있어요... 🎙️");
                if (CharacterDirector.Instance != null)
                    CharacterDirector.Instance.StartListening();
                else
                    CharacterChatController.Instance.StartListeningMotion();
            }


#if UNITY_ANDROID && !UNITY_EDITOR
        // 실제 녹음 시작 전 마이크 권한 재검증
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            EndListening();
            Debug.LogError("[STT] 마이크 권한이 없어 녹음을 시작할 수 없습니다.");
            if (CharacterChatController.Instance != null)
            {
                CharacterChatController.Instance.SetInputText(string.Empty);
                CharacterChatController.Instance.AppendLine("<color=#FF5555>[안내] 마이크 권한이 거부되었습니다. 스마트폰 설정에서 허용해주세요.</color>");
            }
            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateListeningText("<color=#FF0000>마이크 권한이 거부되었습니다.\n스마트폰 설정에서 마이크 권한을 허용해주세요.</color>");
                // 3초 후 Idle 상태로 복귀하는 코루틴 호출 (UIManager 내부 구조에 따라 즉시 복귀할 수도 있음)
            }
            return;
        }

        if (speechRecognizer == null)
        {
            EndListening();
            if (CharacterChatController.Instance != null)
            {
                CharacterChatController.Instance.SetInputText(string.Empty);
                CharacterChatController.Instance.AppendLine("<color=#FF5555>[안내] 기기에서 음성 인식 엔진을 찾을 수 없습니다.</color>");
            }
            if (UIManager.Instance != null) UIManager.Instance.UpdateListeningText("<color=#FF0000>기기에서 음성 인식 엔진을 찾을 수 없습니다.\nGoogle 앱이 설치되어 있는지 확인해주세요.</color>");
            return;
        }

        mainActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            try
            {
                if (session != listeningSession || !isListening)
                    return;
                // 인식기마다 세션이 고정된 리스너를 사용해 이전 콜백을 격리한다.
                speechRecognizer.Call("cancel");
                speechRecognizer.Call("destroy");
                using (AndroidJavaClass recognizerClass = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                    speechRecognizer = recognizerClass.CallStatic<AndroidJavaObject>("createSpeechRecognizer", mainActivity);
                listenerProxy = new RecognitionListenerProxy(this, session);
                speechRecognizer.Call("setRecognitionListener", listenerProxy);
                speechRecognizer.Call("startListening", recognizerIntent);
                Debug.Log("안드로이드 네이티브 STT 수신 시작");
            }
            catch (Exception e)
            {
                string errorMsg = e.Message;
                Debug.LogError($"[STT] 녹음 시작 실패: {errorMsg}");
                _mainThreadActions.Enqueue(() =>
                {
                    if (session != listeningSession)
                        return;
                    EndListening();
                    if (CharacterChatController.Instance != null)
                    {
                        CharacterChatController.Instance.SetInputText(string.Empty);
                        CharacterChatController.Instance.AppendLine($"<color=#FF5555>[안내] 마이크 초기화 실패: {errorMsg}</color>");
                    }
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.UpdateListeningText($"<color=#FF0000>마이크 초기화 실패:\n{errorMsg}</color>");
                    }
                });
            }
        }));
#else
        // [에디터 테스트 가상 분기]: 실기기가 아닐 때 3초 후 가상 결과 전달 및 AI 분석 실행
        Debug.LogWarning("[플랫폼_시뮬레이터] 가상 음성 인식을 시작합니다. (3초 대기)");
        editorRecognitionCoroutine = StartCoroutine(EditorTestRoutine(session));
#endif
    }

    /// <summary>
    /// 에디터 환경에서 UI 흐름 검증을 위한 가상 지연 코루틴 (안드로이드 네이티브 콜백 OnNativeResults 모방)
    ///
    /// 개선점:
    /// - PlantContext에 현재 인식된 식물이 있으면 그 식물을 사용
    /// - 다양한 아이 질문 샘플을 사용 (항상 같은 문장만 나오지 않게)
    /// - 실제 STT 흐름과 비슷하게 테스트 가능하도록 만듦
    /// </summary>
    private System.Collections.IEnumerator EditorTestRoutine(int session)
    {
        // 에디터에서는 식물이 인식되지 않은 상태를 가정할 수 있으므로, 테스트를 위해 기본 식물 설정
        if (!PlantContext.HasCurrentPlant)
        {
            PlantContext.SetCurrentPlant("튤립", 0.85f); // 에디터 테스트용 기본값
        }

        string plant = PlantContext.CurrentPlantName;

        // 에디터 테스트용 다양한 질문 샘플 (아이들이 실제로 할 법한 질문들)
        string[] testQuestions = new string[]
        {
            $"{plant}은(는) 언제 꽃이 펴?",
            $"이 {plant}은(는) 물을 얼마나 자주 줘야 해?",
            $"{plant}의 꽃말이 뭐야?",
            $"이 식물은 햇빛을 좋아해?",
            $"{plant}은(는) 열매를 맺어?",
            $"이거 독이 있는 식물이야?",
            $"{plant} 이름의 뜻이 뭐야?"
        };

        string selectedQuestion = testQuestions[UnityEngine.Random.Range(0, testQuestions.Length)];

        // 3초 동안 타이핑되듯 부분 결과 시뮬레이션
        float duration = 3f;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            int charCount = Mathf.FloorToInt((elapsed / duration) * selectedQuestion.Length);
            string partial = selectedQuestion.Substring(0, charCount);
            OnNativeResults(partial, false, session);
            yield return null;
        }

        editorRecognitionCoroutine = null;
        OnNativeResults(selectedQuestion, true, session);
    }

    /// <summary>
    /// 음성인식을 명시적으로 중단하는 인터페이스
    /// </summary>
    private void EndListening()
    {
        isListening = false;
        CharacterChatController.Instance?.SetListeningFeedback(false);


        if (CharacterDirector.Instance != null)
            CharacterDirector.Instance.StopListening();
        else
            CharacterChatController.Instance?.StartIdleMotion();

        UIManager.Instance?.SetUIState(UIManager.AppState.Idle);
    }

    public void StopSpeechRecognition()
    {
        microphoneRequest.Cancel(); microphoneCallbacks = null;
        bool wasListening = isListening;
        ++listeningSession;
        if (editorRecognitionCoroutine != null)
        {
            StopCoroutine(editorRecognitionCoroutine);
            editorRecognitionCoroutine = null;
        }
        EndListening();
        lastRecognizedText = string.Empty;
        CharacterChatController.Instance?.SetInputText(string.Empty);
        if (!wasListening) return;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (speechRecognizer == null)
        {
            isListening = false;
            return;
        }
        AndroidJavaObject recognizerToCancel = speechRecognizer;
        mainActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            try { recognizerToCancel.Call("cancel"); }
            catch (Exception ex) { Debug.LogWarning($"[STT] 네이티브 취소 실패: {ex.Message}"); }
            Debug.Log("안드로이드 네이티브 STT 수신 중지");
        }));
#else
        isListening = false;
        Debug.Log("[에디터 시뮬레이션] 음성 수신 중지");
#endif
    }

    // 유니티 메인 스레드에서 실행하기 위한 큐
    private readonly System.Collections.Concurrent.ConcurrentQueue<Action> _mainThreadActions = new System.Collections.Concurrent.ConcurrentQueue<Action>();

    private void Update()
    {
        if (microphoneRequest.Pending && nativeInitializing && Time.realtimeSinceStartup > nativePrepareDeadline)
        {
            // Cancel auto-start, but do not create a second native initialization while the first is outstanding.
            FinishMicrophonePreparation(microphoneRequest.Generation, false);
        }
        if (isListening && Time.realtimeSinceStartup > listeningDeadline)
        {
            StopSpeechRecognition();
            CharacterChatController.Instance?.AppendLine("[안내] 음성 입력을 종료했어. 마이크를 눌러 다시 말해줄래?");
        }
        while (_mainThreadActions.TryDequeue(out var action))
        {
            action?.Invoke();
        }
    }

    private bool IsCurrentSession(int session)
    {
        return NatureQuestionGate.AcceptSpeech(isListening, session, listeningSession, (int)AppScreenFlow.CurrentScreen, (int)listeningScreen);
    }

    public void OnNativeResults(string text, bool isFinal, int session = -1)
    {
        int callbackSession = session < 0 ? listeningSession : session;
        _mainThreadActions.Enqueue(() =>
        {
            if (!IsCurrentSession(callbackSession))
                return;
            // 안드로이드가 마지막에 빈칸을 보낼 경우를 대비해, 빈칸이 아닐 때만 덮어씀
            if (!string.IsNullOrWhiteSpace(text))
            {
                lastRecognizedText = text;
            }



            // 부분 인식 결과 화면 및 챗봇에 실시간 표시
            if (!isFinal && !string.IsNullOrWhiteSpace(text))
            {
                if (CharacterChatController.Instance != null)
                    CharacterChatController.Instance.SetInputText(text);

                if (UIManager.Instance != null)
                    UIManager.Instance.UpdateListeningText(text);
            }

            if (isFinal)
            {
                EndListening();

                // 방금 들어온 값이 비어있어도, 기존에 안전하게 보관해둔 문장이 있으면 그걸 최종으로 사용!
                string finalText = string.IsNullOrWhiteSpace(text) ? lastRecognizedText : text;

                // 너무 짧거나 빈 결과는 무시
                if (string.IsNullOrWhiteSpace(finalText) || finalText.Length < 2)
                {
                    Debug.LogWarning("[STT] 인식 결과가 너무 짧습니다. 다시 시도해 주세요.");
                    if (CharacterChatController.Instance != null)
                        CharacterChatController.Instance.SetInputText(string.Empty);
                    if (CharacterDirector.Instance != null)
                        CharacterDirector.Instance.StopListening();
                    else
                        CharacterChatController.Instance?.StartIdleMotion();
                    if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Idle);
                    return;
                }

                Debug.Log($"[STT 최종 확정 문장]: {finalText}");

                // [UI 연동 추가]: 상태를 'AI 분석 중'으로 변경
                if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Processing);

                if (CharacterChatController.Instance != null)
                {
                    CharacterChatController.Instance.SetInputText(finalText);
                    CharacterChatController.Instance.SubmitUserQuestion(finalText, QuestionSource.Speech);
                }
                else if (GeminiManager.Instance != null)
                {
                    // PlantContext에서 현재 YOLO가 인식한 식물 이름을 가져온다.
                    string plantName = PlantContext.HasCurrentPlant
                        ? PlantContext.CurrentPlantName
                        : "알 수 없는 식물";

                    Debug.Log($"[STT] Gemini 호출 → 식물: {plantName}, 질문: {finalText}");
                    GeminiManager.Instance.RequestPlantInfo(plantName, finalText);
                }
            }
        });
    }

    public void OnNativeError(int error, int session = -1)
    {
        int callbackSession = session < 0 ? listeningSession : session;
        _mainThreadActions.Enqueue(() =>
        {
            if (!IsCurrentSession(callbackSession))
                return;
            EndListening();

            // 무슨 에러(error) 코드가 뜨든 상관없이, 이미 수집된 텍스트가 2글자 이상 있다면 자폭하지 않고 강제 성공 처리!
            if (!string.IsNullOrWhiteSpace(lastRecognizedText) && lastRecognizedText.Length >= 2)
            {
                Debug.LogWarning($"[STT 강제 복구] 안드로이드 STT 에러({error}) 무시. 수집된 문장으로 제미나이 강제 호출: {lastRecognizedText}");



                if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Processing);

                if (CharacterChatController.Instance != null)
                {
                    CharacterChatController.Instance.SetInputText(lastRecognizedText);
                    CharacterChatController.Instance.SubmitUserQuestion(lastRecognizedText, QuestionSource.Speech);
                }
                else if (GeminiManager.Instance != null)
                {
                    string plantName = PlantContext.HasCurrentPlant ? PlantContext.CurrentPlantName : "알 수 없는 식물";
                    Debug.Log($"[STT] Gemini 호출 → 식물: {plantName}, 질문: {lastRecognizedText}");
                    GeminiManager.Instance.RequestPlantInfo(plantName, lastRecognizedText);
                }
                return;
            }

            Debug.LogError($"안드로이드 STT 자체 에러 발생 (코드: {error})");



            if (CharacterChatController.Instance != null)
                CharacterChatController.Instance.SetInputText(string.Empty);

            if (CharacterDirector.Instance != null)
                CharacterDirector.Instance.StopListening();
            else
                CharacterChatController.Instance?.StartIdleMotion();

            if (UIManager.Instance != null)
            {
                UIManager.Instance.UpdateListeningText($"<color=#FF0000>음성 인식 종료 (코드: {error})\n다시 시도해 주세요.</color>");
                StartCoroutine(WaitAndResetUI(3f));
            }
        });
    }

    private System.Collections.IEnumerator WaitAndResetUI(float delay)
    {
        yield return new WaitForSeconds(delay);
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIState(UIManager.AppState.Idle);
        }
    }

    private void OnDestroy()
    {
        destroyed = true; microphoneRequest.Cancel(); microphoneCallbacks = null;
        ++listeningSession;
        if (_instance == this)
            _instance = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (speechRecognizer != null)
        {
            mainActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
            {
                speechRecognizer.Call("destroy");
            }));
        }
#endif
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && isListening) StopSpeechRecognition();
    }
}

/// <summary>
/// 안드로이드 OS의 RecognitionListener 기능을 유니티 C#단으로 바이패스하는 프록시 클래스
/// </summary>
public class RecognitionListenerProxy : AndroidJavaProxy
{
    private STTManager manager;
    private readonly int session;

    public RecognitionListenerProxy(STTManager manager, int session = 0) : base("android.speech.RecognitionListener")
    {
        this.manager = manager;
        this.session = session;
    }

    public void onReadyForSpeech(AndroidJavaObject @params) { }
    public void onBeginningOfSpeech() { }
    public void onRmsChanged(float rmsdB) { }
    public void onBufferReceived(byte[] buffer) { }
    public void onEndOfSpeech() { }

    public void onError(int error)
    {
        manager.OnNativeError(error, session);
    }

    public void onResults(AndroidJavaObject results)
    {
        string finalResult = GetTextFromBundle(results, "results_recognition");
        manager.OnNativeResults(finalResult, true, session);
    }

    public void onPartialResults(AndroidJavaObject partialResults)
    {
        string partialResult = GetTextFromBundle(partialResults, "results_recognition");
        manager.OnNativeResults(partialResult, false, session);
    }

    public void onEvent(int eventType, AndroidJavaObject @params) { }

    private string GetTextFromBundle(AndroidJavaObject bundle, string key)
    {
        if (bundle == null) return "";
        AndroidJavaObject list = bundle.Call<AndroidJavaObject>("getStringArrayList", key);
        if (list != null)
        {
            int size = list.Call<int>("size");
            if (size > 0)
            {
                return list.Call<string>("get", 0); // 가장 신뢰도 높은 첫 번째 텍스트 인덱스 반환
            }
        }
        return "";
    }
}
