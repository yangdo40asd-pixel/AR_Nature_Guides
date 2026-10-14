using System;
using System.Collections;
using System.Collections.Concurrent;
using UnityEngine;

public class TTSManager : MonoBehaviour
{
    private static TTSManager _instance;
    public static TTSManager Instance => _instance;

    public event Action<string> OnSpeechStarted;
    public event Action<string> OnSpeechCompleted;
    public event Action<string, string> OnSpeechError;

    public bool IsSpeaking { get; private set; }

    private readonly ConcurrentQueue<Action> mainThreadActions = new ConcurrentQueue<Action>();
    private AndroidJavaObject ttsObject;
    private TTSUtteranceCompletedProxy utteranceListener;
    private bool isInitialized;
    private string currentUtteranceId;
    private int utteranceSequence;
    private Coroutine editorSpeechCoroutine;
    private float speechDeadline;

    private void Awake()
    {
        if (_instance == null)
            _instance = this;
        else
            Destroy(gameObject);
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        InitializeNativeTTS();
#else
        isInitialized = true;
#endif
    }

    private void Update()
    {
        while (mainThreadActions.TryDequeue(out Action action))
            action?.Invoke();
        if (IsSpeaking && Time.realtimeSinceStartup > speechDeadline)
        {
            string expiredId = currentUtteranceId;
            Stop();
            RaiseSpeechError(expiredId, "음성 재생 완료 신호를 받지 못해 재생을 종료했습니다.");
        }
    }

    private void InitializeNativeTTS()
    {
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaProxy initListener = new TTSInitListenerProxy(this);
                ttsObject = new AndroidJavaObject(
                    "android.speech.tts.TextToSpeech",
                    currentActivity,
                    initListener);
            }
        }
        catch (Exception ex)
        {
            isInitialized = false;
            Debug.LogError($"네이티브 TTS 인프라 초기화 실패: {ex.Message}");
        }
    }

    public void OnInitSuccess()
    {
        mainThreadActions.Enqueue(() =>
        {
            try
            {
                isInitialized = true;

                using (AndroidJavaClass localeClass = new AndroidJavaClass("java.util.Locale"))
                {
                    AndroidJavaObject koreanLocale = localeClass.GetStatic<AndroidJavaObject>("KOREAN");
                    ttsObject.Call<int>("setLanguage", koreanLocale);
                }

                ttsObject.Call<int>("setPitch", 1.2f);
                ttsObject.Call<int>("setSpeechRate", 0.9f);

                // Unity의 AndroidJavaProxy가 구현할 수 있는 공식 인터페이스를 사용한다.
                // 발화 시작은 speak 성공 직후, 완료는 네이티브 listener에서 전달한다.
                utteranceListener = new TTSUtteranceCompletedProxy(this);
                ttsObject.Call<int>("setOnUtteranceCompletedListener", utteranceListener);
                Debug.Log("[TTS] 안드로이드 TTS 초기화 및 완료 이벤트 연결 성공");
            }
            catch (Exception ex)
            {
                isInitialized = false;
                Debug.LogError($"[TTS] 초기 설정 실패: {ex.Message}");
            }
        });
    }

    public void OnInitError(int status)
    {
        mainThreadActions.Enqueue(() =>
        {
            isInitialized = false;
            Debug.LogError($"안드로이드 네이티브 TTS 시스템 엔진 가동 실패 (코드: {status})");
        });
    }

    /// <summary>
    /// 새 대사를 즉시 발화한다. 기존 발화가 있으면 종료 처리 후 교체한다.
    /// </summary>
    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            RaiseSpeechError(string.Empty, "전달된 텍스트가 비어 있습니다.");
            return;
        }

        Stop();
        string utteranceId = $"character_{++utteranceSequence}";
        currentUtteranceId = utteranceId;
        speechDeadline = Time.realtimeSinceStartup + Mathf.Clamp(text.Length * 0.35f + 15f, 20f, 180f);

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!isInitialized || ttsObject == null)
        {
            RaiseSpeechError(utteranceId, "TTS 시스템이 아직 초기화되지 않았습니다.");
            return;
        }

        try
        {
            // API 21+ 4-인자 오버로드. utteranceId가 완료 listener로 전달된다.
            int result;
            using (AndroidJavaObject parameters = new AndroidJavaObject("android.os.Bundle"))
            {
                result = ttsObject.Call<int>("speak", text, 0, parameters, utteranceId);
            }
            if (result == -1)
            {
                RaiseSpeechError(utteranceId, "Android TTS speak()가 오류를 반환했습니다.");
                return;
            }

            BeginSpeech(utteranceId);
            Debug.Log($"[TTS] 발화 시작: '{text}'");
        }
        catch (Exception ex)
        {
            RaiseSpeechError(utteranceId, ex.Message);
        }
#else
        BeginSpeech(utteranceId);
        editorSpeechCoroutine = StartCoroutine(EditorSpeechRoutine(
            utteranceId,
            Mathf.Clamp(text.Length * 0.075f, 0.8f, 8f)));
        Debug.Log($"[TTS 에디터 가상 출력]: {text}");
#endif
    }

    public void Stop()
    {
        string stoppedId = currentUtteranceId;

#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null && IsSpeaking)
        {
            try { ttsObject.Call<int>("stop"); }
            catch (Exception ex) { Debug.LogWarning($"[TTS] 네이티브 중단 실패: {ex.Message}"); }
        }
#else
        if (editorSpeechCoroutine != null)
        {
            StopCoroutine(editorSpeechCoroutine);
            editorSpeechCoroutine = null;
        }
#endif

        if (IsSpeaking)
            CompleteSpeech(stoppedId);
    }

    public void OnNativeSpeechCompleted(string utteranceId)
    {
        mainThreadActions.Enqueue(() => CompleteSpeech(utteranceId));
    }

    private IEnumerator EditorSpeechRoutine(string utteranceId, float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        editorSpeechCoroutine = null;
        CompleteSpeech(utteranceId);
    }

    private void BeginSpeech(string utteranceId)
    {
        IsSpeaking = true;
        OnSpeechStarted?.Invoke(utteranceId);
    }

    private void CompleteSpeech(string utteranceId)
    {
        if (!IsSpeaking || string.IsNullOrEmpty(utteranceId) || utteranceId != currentUtteranceId)
            return;

        IsSpeaking = false;
        currentUtteranceId = null;
        OnSpeechCompleted?.Invoke(utteranceId);
    }

    private void RaiseSpeechError(string utteranceId, string error)
    {
        IsSpeaking = false;
        currentUtteranceId = null;
        Debug.LogError($"[TTS] 출력 실패: {error}");
        OnSpeechError?.Invoke(utteranceId, error);
    }

    private void OnDestroy()
    {
        Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null)
        {
            ttsObject.Call("shutdown");
            ttsObject.Dispose();
            ttsObject = null;
        }
#endif
        if (_instance == this)
            _instance = null;
    }
}

/// <summary>
/// Android TextToSpeech 초기화 이벤트 프록시.
/// </summary>
public class TTSInitListenerProxy : AndroidJavaProxy
{
    private readonly TTSManager manager;

    public TTSInitListenerProxy(TTSManager manager)
        : base("android.speech.tts.TextToSpeech$OnInitListener")
    {
        this.manager = manager;
    }

    public void onInit(int status)
    {
        if (status == 0)
            manager.OnInitSuccess();
        else
            manager.OnInitError(status);
    }
}

/// <summary>
/// Android 발화 완료 이벤트 프록시. UtteranceProgressListener는 추상 클래스라
/// AndroidJavaProxy로 직접 구현할 수 없어 공식 완료 인터페이스를 사용한다.
/// </summary>
public class TTSUtteranceCompletedProxy : AndroidJavaProxy
{
    private readonly TTSManager manager;

    public TTSUtteranceCompletedProxy(TTSManager manager)
        : base("android.speech.tts.TextToSpeech$OnUtteranceCompletedListener")
    {
        this.manager = manager;
    }

    public void onUtteranceCompleted(string utteranceId)
    {
        manager.OnNativeSpeechCompleted(utteranceId);
    }
}
