using UnityEngine;
using System;

public class TTSManager : MonoBehaviour
{
    private static TTSManager _instance;
    public static TTSManager Instance => _instance;

    private AndroidJavaObject ttsObject;
    [System.Diagnostics.CodeAnalysis.SuppressMessage("CodeQuality", "CS0414")]
    private bool isInitialized = false;

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        InitializeNativeTTS();
#endif
    }

    private void InitializeNativeTTS()
    {
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity");
                AndroidJavaProxy initListener = new TTSInitListenerProxy(this);

                // 안드로이드 내장 TextToSpeech 객체 생성
                ttsObject = new AndroidJavaObject("android.speech.tts.TextToSpeech", currentActivity, initListener);
            }
        }
        catch (Exception ex)
        {
            Debug.LogError($"네이티브 TTS 인프라 초기화 실패: {ex.Message}");
        }
    }

    public void OnInitSuccess()
    {
        isInitialized = true;

        // TTS 출력 언어를 한국어(Locale.KOREAN)로 강제 설정
        using (AndroidJavaClass localeClass = new AndroidJavaClass("java.util.Locale"))
        {
            AndroidJavaObject koreanLocale = localeClass.GetStatic<AndroidJavaObject>("KOREAN");
            ttsObject.Call<int>("setLanguage", koreanLocale);
        }

        // [여자 선생님 목소리] 음높이(Pitch) 높이고, 말 속도 살짝 느리게
        ttsObject.Call<int>("setPitch", 1.2f);       // 1.0 기본, 높을수록 높은 음
        ttsObject.Call<int>("setSpeechRate", 0.9f);  // 1.0 기본, 낮을수록 천천히
        Debug.Log("안드로이드 순정 TTS 시스템 초기화 완료. (여자 선생님 목소리 설정 적용)");
    }

    /// <summary>
    /// 문자열을 입력받아 음성으로 출력하는 인터페이스
    /// </summary>
    public void Speak(string text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            Debug.LogWarning("[TTS] ❌ 출력 실패: 전달된 텍스트가 비어있습니다.");
            return;
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!isInitialized)
        {
            Debug.LogWarning("[TTS] ❌ 출력 실패: TTS 시스템이 아직 초기화되지 않았습니다. (OnInitSuccess 미호출)");
            return;
        }
        if (ttsObject == null)
        {
            Debug.LogWarning("[TTS] ❌ 출력 실패: ttsObject가 null입니다. (네이티브 TTS 생성 실패)");
            return;
        }
        
        // QUEUE_FLUSH(0) 옵션을 사용하여 이전 음성이 나오고 있다면 중단하고 새로운 음성을 즉시 출력
        int result = ttsObject.Call<int>("speak", text, 0, null, null);
        if (result == -1) // TextToSpeech.ERROR
        {
            Debug.LogError($"[TTS] ❌ 출력 실패: Android TTS speak() 호출이 ERROR를 반환했습니다. 텍스트: '{text}'");
        }
        else
        {
            Debug.Log($"[TTS] ✅ 출력 성공: '{text}'");
        }
#else
        Debug.Log($"[TTS 가상 에뮬레이터 출력]: {text}");
#endif
    }

    private void OnDestroy()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null)
        {
            ttsObject.Call("stop");
            ttsObject.Call("shutdown");
        }
#endif
    }
}

/// <summary>
/// 안드로이드 TTS 초기화 이벤트를 수신하는 프록시 클래스
/// </summary>
public class TTSInitListenerProxy : AndroidJavaProxy
{
    private TTSManager manager;

    public TTSInitListenerProxy(TTSManager manager) : base("android.speech.tts.TextToSpeech$OnInitListener")
    {
        this.manager = manager;
    }

    public void onInit(int status)
    {
        if (status == 0) // 0: TextToSpeech.SUCCESS
        {
            manager.OnInitSuccess();
        }
        else
        {
            Debug.LogError($"안드로이드 네이티브 TTS 시스템 엔진 가동 실패 (코드: {status})");
        }
    }
}