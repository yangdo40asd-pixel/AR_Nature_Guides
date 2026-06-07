using UnityEngine;
using System;
using UnityEngine.Android; // 런타임 마이크 권한 요청을 위한 네임스페이스 추가

public class STTManager : MonoBehaviour
{
    private static STTManager _instance;
    public static STTManager Instance => _instance;

    [Header("STT 실시간 인식 상태")]
    public string lastRecognizedText = "";
    public bool isListening = false;

    private AndroidJavaObject speechRecognizer;
    private AndroidJavaObject recognizerIntent;
    private RecognitionListenerProxy listenerProxy;
    private AndroidJavaObject mainActivity;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        // 앱 실행 시 안드로이드 런타임 마이크 권한 요청 (권한이 없을 경우 팝업 호출)
        if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
        {
            Permission.RequestUserPermission(Permission.Microphone);
        }

        InitializeNativeSTT();
#endif
    }

    private void InitializeNativeSTT()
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
                using (AndroidJavaClass speechRecognizerClass = new AndroidJavaClass("android.speech.SpeechRecognizer"))
                {
                    if (!speechRecognizerClass.CallStatic<bool>("isRecognitionAvailable", mainActivity))
                    {
                        Debug.LogError("이 안드로이드 기기에서는 시스템 STT 기능을 지원하지 않습니다.");
                        return;
                    }
                    speechRecognizer = speechRecognizerClass.CallStatic<AndroidJavaObject>("createSpeechRecognizer", mainActivity);
                }

                // C#에서 구현한 프록시 리스너를 네이티브 스피치 레코그나이저에 결합
                listenerProxy = new RecognitionListenerProxy(this);
                speechRecognizer.Call("setRecognitionListener", listenerProxy);

                // 인텐트 설정 (자연어 음성 인식 및 한국어 지정)
                using (AndroidJavaClass intentClass = new AndroidJavaClass("android.content.Intent"))
                {
                    recognizerIntent = new AndroidJavaObject("android.content.Intent", intentClass.GetStatic<string>("ACTION_RECOGNIZE_SPEECH"));
                    recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "language_model_free_form");
                    recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE", "ko-KR");
                    recognizerIntent.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PARTIAL_RESULTS", true); // 실시간 인식 켜기
                }
                Debug.Log("안드로이드 순정 STT 시스템 초기화 완료.");
            }));
        }
        catch (Exception ex)
        {
            Debug.LogError($"네이티브 STT 인프라 초기화 실패: {ex.Message}");
        }
    }

    /// <summary>
    /// UI 버튼 또는 이벤트 발생 시 음성인식을 시작하는 인터페이스
    /// </summary>
    public void StartSpeechRecognition()
    {
        if (isListening) return;

        // 정확성 및 예외 대비: 컴포넌트나 게임 오브젝트가 비활성 상태이면 코루틴 구동 불가하므로 사전 차단
        if (!isActiveAndEnabled)
        {
            Debug.LogWarning("[STTManager] 컴포넌트 또는 게임오브젝트가 비활성화되어 있어 음성 인식을 시작할 수 없습니다.");
            return;
        }

        isListening = true;
        lastRecognizedText = "";

        // 어떤 플랫폼이든 즉시 UI 상태를 '녹음 중'으로 전이
        if (UIManager.Instance != null)
        {
            UIManager.Instance.SetUIState(UIManager.AppState.Listening);
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        if (speechRecognizer == null)
        {
            isListening = false;
            if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Idle);
            return;
        }

        mainActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            speechRecognizer.Call("startListening", recognizerIntent);
            Debug.Log("안드로이드 네이티브 STT 수신 시작");
        }));
#else
        // [에디터 테스트 가상 분기]: 실기기가 아닐 때 2초 후 가상 결과 전달 및 AI 분석 실행
        Debug.LogWarning("[플랫폼_시뮬레이터] 가상 음성 인식을 시작합니다. (2초 대기)");
        StartCoroutine(EditorTestRoutine());
#endif
    }

    /// <summary>
    /// 에디터 환경에서 UI 흐름 검증을 위한 가상 지연 코루틴 (안드로이드 네이티브 콜백 OnNativeResults 모방)
    /// </summary>
    private System.Collections.IEnumerator EditorTestRoutine()
    {
        yield return new WaitForSeconds(2f);
        Debug.LogWarning("[에디터 시뮬레이션] 2초 경과. 가상 음성 결과 전달 및 AI 분석 실행.");
        OnNativeResults("튤립에 대해 설명해줘", true);
    }

    /// <summary>
    /// 음성인식을 명시적으로 중단하는 인터페이스
    /// </summary>
    public void StopSpeechRecognition()
    {
        if (!isListening) return;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (speechRecognizer == null)
        {
            isListening = false;
            return;
        }
        mainActivity.Call("runOnUiThread", new AndroidJavaRunnable(() =>
        {
            speechRecognizer.Call("stopListening");
            isListening = false;
            Debug.Log("안드로이드 네이티브 STT 수신 중지");
        }));
#else
        isListening = false;
        Debug.Log("[에디터 시뮬레이션] 음성 수신 중지");
#endif
    }

    public void OnNativeResults(string text, bool isFinal)
    {
        lastRecognizedText = text;
        if (isFinal)
        {
            isListening = false;
            Debug.Log($"[STT 최종 확정 문장]: {text}");

            // [UI 연동 추가]: 상태를 'AI 분석 중'으로 변경
            if (UIManager.Instance != null) UIManager.Instance.SetUIState(UIManager.AppState.Processing);

            if (GeminiManager.Instance != null)
            {
                GeminiManager.Instance.RequestPlantInfo("진달래", text);
            }
        }
    }

    private void OnDestroy()
    {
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
}

/// <summary>
/// 안드로이드 OS의 RecognitionListener 기능을 유니티 C#단으로 바이패스하는 프록시 클래스
/// </summary>
public class RecognitionListenerProxy : AndroidJavaProxy
{
    private STTManager manager;

    public RecognitionListenerProxy(STTManager manager) : base("android.speech.RecognitionListener")
    {
        this.manager = manager;
    }

    public void onReadyForSpeech(AndroidJavaObject @params) { }
    public void onBeginningOfSpeech() { }
    public void onRmsChanged(float rmsdB) { }
    public void onBufferReceived(byte[] buffer) { }
    public void onEndOfSpeech() { }

    public void onError(int error)
    {
        manager.isListening = false;
        Debug.LogError($"안드로이드 STT 자체 에러 발생 (코드: {error})");
    }

    public void onResults(AndroidJavaObject results)
    {
        string finalResult = GetTextFromBundle(results, "results_recognition");
        manager.OnNativeResults(finalResult, true);
    }

    public void onPartialResults(AndroidJavaObject partialResults)
    {
        string partialResult = GetTextFromBundle(partialResults, "results_recognition");
        manager.OnNativeResults(partialResult, false);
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