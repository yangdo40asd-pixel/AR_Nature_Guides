using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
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
    private readonly List<NatureVoiceOption> voiceOptions = new List<NatureVoiceOption>();
    private readonly Dictionary<string,AndroidJavaObject> nativeVoices = new Dictionary<string,AndroidJavaObject>();
    public IReadOnlyList<NatureVoiceOption> VoiceOptions => voiceOptions;
    public string VoiceEngine { get; private set; } = "";
    public string VoiceNotice { get; private set; } = "음성을 준비하고 있어요…";
    public bool CanPreview => isInitialized && Application.platform == RuntimePlatform.Android && !Application.isEditor;
    public bool IsPreviewing => IsSpeaking && NatureVoicePolicy.IsPreview(currentUtteranceId);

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
        VoiceNotice = "목소리 선택과 미리 듣기는 Android 휴대폰에서 사용할 수 있어요.";
#endif
    }

    private void Update()
    {
        ExplorerPreferences.FlushVoiceSave();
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
            VoiceNotice = "휴대폰 음성 기능을 준비하지 못했어요.";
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

                try { LoadVoiceOptions(); }
                catch (Exception ex) { Debug.LogWarning("[TTS] 음성 목록을 조회하지 못해 기본 한국어 음성을 사용합니다: " + ex.GetType().Name); }
                isInitialized = ApplyVoicePreferences();

                // Unity의 AndroidJavaProxy가 구현할 수 있는 공식 인터페이스를 사용한다.
                // 발화 시작은 speak 성공 직후, 완료는 네이티브 listener에서 전달한다.
                utteranceListener = new TTSUtteranceCompletedProxy(this);
                ttsObject.Call<int>("setOnUtteranceCompletedListener", utteranceListener);
                Debug.Log("[TTS] 안드로이드 TTS 초기화 및 완료 이벤트 연결 성공");
            }
            catch (Exception ex)
            {
                isInitialized = false;
                VoiceNotice = "한국어 음성을 준비하지 못했어요. 휴대폰 음성 설정을 확인해 주세요.";
                Debug.LogError($"[TTS] 초기 설정 실패: {ex.Message}");
            }
        });
    }

    public void OnInitError(int status)
    {
        mainThreadActions.Enqueue(() =>
        {
            isInitialized = false;
            VoiceNotice = "음성을 준비하지 못했어요. 휴대폰 음성 설정을 확인해 주세요.";
            Debug.LogError($"안드로이드 네이티브 TTS 시스템 엔진 가동 실패 (코드: {status})");
        });
    }

    /// <summary>
    /// 새 대사를 즉시 발화한다. 기존 발화가 있으면 종료 처리 후 교체한다.
    /// </summary>
    public void Speak(string text)
    {
        SpeakInternal(text, false);
    }

    public void TogglePreview()
    {
        if (IsPreviewing) { Stop(); return; }
        if (!CanPreview) return;
        CharacterDirector.Instance?.PauseSpeech();
        SpeakInternal("안녕! 나와 함께 식물의 비밀을 알아볼까?", true);
    }

    public bool ApplyVoicePreferences()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject == null) return false;
        try
        {
        var applied = NatureVoicePolicy.Apply(new NativeVoiceEngine(this), voiceOptions, VoiceEngine,
            ExplorerPreferences.VoiceEngine, ExplorerPreferences.VoiceId, ExplorerPreferences.VoicePitch, ExplorerPreferences.VoiceRate);
        VoiceNotice = applied.Notice;
        if (applied.Ready && (ExplorerPreferences.VoiceId != applied.Voice || ExplorerPreferences.VoiceEngine != VoiceEngine ||
            ExplorerPreferences.VoicePitch != applied.Pitch || ExplorerPreferences.VoiceRate != applied.Rate))
        {
            ExplorerPreferences.SelectVoice(VoiceEngine, applied.Voice);
            ExplorerPreferences.VoicePitch = applied.Pitch; ExplorerPreferences.VoiceRate = applied.Rate;
        }
        isInitialized = applied.Ready;
        return applied.Ready;
        }
        catch (Exception ex)
        {
            VoiceNotice = "목소리를 적용하지 못했어요. 휴대폰 음성 설정을 확인해 주세요.";
            isInitialized = false;
            Debug.LogWarning("[TTS] 음성 설정 적용 실패: " + ex.GetType().Name);
            return false;
        }
#else
        return true;
#endif
    }

    private void LoadVoiceOptions()
    {
        foreach (var voice in nativeVoices.Values) voice.Dispose();
        nativeVoices.Clear(); voiceOptions.Clear();
        VoiceEngine = ttsObject.Call<string>("getDefaultEngine") ?? "";
        var candidates = new List<NatureVoiceOption>();
        using (var set = ttsObject.Call<AndroidJavaObject>("getVoices"))
        {
            if (set == null) return;
            using (var iterator = set.Call<AndroidJavaObject>("iterator"))
                while (iterator.Call<bool>("hasNext"))
                {
                    var voice = iterator.Call<AndroidJavaObject>("next");
                    string id = voice.Call<string>("getName");
                    string language;
                    using (var locale = voice.Call<AndroidJavaObject>("getLocale")) language = locale.Call<string>("getLanguage");
                    bool installed = true;
                    using (var features = voice.Call<AndroidJavaObject>("getFeatures"))
                        if (features != null) installed = !features.Call<bool>("contains", "notInstalled");
                    if (!string.IsNullOrWhiteSpace(id) && !nativeVoices.ContainsKey(id))
                    {
                        nativeVoices.Add(id,voice);
                        candidates.Add(new NatureVoiceOption(VoiceEngine,id,language,voice.Call<bool>("isNetworkConnectionRequired"),installed));
                    }
                    else voice.Dispose();
                }
        }
        voiceOptions.AddRange(NatureVoicePolicy.Available(candidates, VoiceEngine));
    }

    private sealed class NativeVoiceEngine : INatureVoiceEngine
    {
        private readonly TTSManager owner;
        public NativeVoiceEngine(TTSManager owner) { this.owner = owner; }
        public bool SetKorean()
        {
            using(var cls = new AndroidJavaClass("java.util.Locale"))
            using(var locale = cls.GetStatic<AndroidJavaObject>("KOREAN")) return owner.ttsObject.Call<int>("setLanguage",locale) >= 0;
        }
        public bool SelectVoice(string id) => owner.nativeVoices.TryGetValue(id,out var voice) && owner.ttsObject.Call<int>("setVoice",voice) == 0;
        public bool SetPitch(float value) => owner.ttsObject.Call<int>("setPitch",value) == 0;
        public bool SetRate(float value) => owner.ttsObject.Call<int>("setSpeechRate",value) == 0;
    }

    private void SpeakInternal(string text, bool preview)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            RaiseSpeechError(string.Empty, "전달된 텍스트가 비어 있습니다.");
            return;
        }

        Stop();
        string utteranceId = (preview ? "preview_" : "character_") + (++utteranceSequence);
        currentUtteranceId = utteranceId;
        speechDeadline = Time.realtimeSinceStartup + Mathf.Clamp(text.Length * 0.35f * NatureVoicePolicy.DefaultRate / ExplorerPreferences.VoiceRate + 15f, 20f, 300f);

#if UNITY_ANDROID && !UNITY_EDITOR
        if (!isInitialized || ttsObject == null)
        {
            RaiseSpeechError(utteranceId, "TTS 시스템이 아직 초기화되지 않았습니다.");
            return;
        }

        try
        {
            if (!ApplyVoicePreferences()) { RaiseSpeechError(utteranceId,VoiceNotice); return; }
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
        VoiceNotice = error;
        Debug.LogError($"[TTS] 출력 실패: {error}");
        OnSpeechError?.Invoke(utteranceId, error);
    }

    private void OnDestroy()
    {
        ExplorerPreferences.FlushVoiceSave(true);
        Stop();
        foreach (var voice in nativeVoices.Values) voice.Dispose();
        nativeVoices.Clear();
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

    private void OnApplicationPause(bool paused) { if (paused) { Stop(); ExplorerPreferences.FlushVoiceSave(true); } }
    private void OnDisable() { Stop(); ExplorerPreferences.FlushVoiceSave(true); }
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
