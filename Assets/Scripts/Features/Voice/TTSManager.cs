using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using UnityEngine;

public partial class TTSManager : MonoBehaviour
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
    private bool nativeReady, nativeInitializing, refreshingVoices, refreshAfterSettings;
    private int nativeGeneration;
    private float nativeInitDeadline;
    private string voiceNotice = "음성을 준비하고 있어요…";
    private string actionableNotice;
    private volatile bool disposed;
    public IReadOnlyList<NatureVoiceOption> VoiceOptions => voiceOptions;
    public string VoiceEngine { get; private set; } = "";
    public NatureVoiceListState VoiceListState { get; private set; } = NatureVoiceListState.Loading;
    public string VoiceListNotice => NatureVoiceListPolicy.Notice(VoiceListState, voiceOptions.Count);
    public bool CanRefreshVoices => !disposed && !nativeInitializing && !refreshingVoices &&
        Application.platform == RuntimePlatform.Android && !Application.isEditor;
    public string VoiceNotice
    {
        get => UsesGeminiVoice ? SpeechStatus : !string.IsNullOrEmpty(actionableNotice) ? actionableNotice :
            !Application.isEditor && Application.platform == RuntimePlatform.Android && isInitialized &&
            VoiceListState != NatureVoiceListState.Ready ? VoiceListNotice : voiceNotice;
        private set => voiceNotice = value;
    }
    public bool CanPreview => !disposed && isActiveAndEnabled && (UsesGeminiVoice ||
        (isInitialized && Application.platform == RuntimePlatform.Android && !Application.isEditor));
    public bool IsPreviewing => (IsSpeaking || IsPreparing) && NatureVoicePolicy.IsPreview(currentUtteranceId);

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
        if (!UsesGeminiVoice) InitializeNativeTTS();
#else
        isInitialized = true;
        VoiceNotice = "목소리 선택과 미리 듣기는 Android 휴대폰에서 사용할 수 있어요.";
#endif
    }

    private void Update()
    {
        if (disposed) return;
        ExplorerPreferences.FlushVoiceSave();
        while (mainThreadActions.TryDequeue(out Action action))
            action?.Invoke();
        if (nativeInitializing && Time.realtimeSinceStartup > nativeInitDeadline)
        {
            nativeInitializing = nativeReady = isInitialized = false;
            ++nativeGeneration; // discard a late callback from the timed-out initialization
            VoiceListState = NatureVoiceListState.Failed;
            actionableNotice = "음성 준비가 지연됐어요. 목록을 다시 확인해 주세요.";
        }
        if ((IsSpeaking || IsPreparing) && Time.realtimeSinceStartup > speechDeadline)
        {
            Stop();
            actionableNotice = "음성 준비나 재생이 지연돼 멈췄어요. 다시 들어 주세요.";
            cloudNotice = actionableNotice;
            speechFailureNotice = actionableNotice;
        }
    }

    private void InitializeNativeTTS()
    {
        if (disposed || nativeInitializing) return;
        actionableNotice = null;
        nativeInitializing = true;
        nativeInitDeadline = Time.realtimeSinceStartup + 15f;
        int generation = ++nativeGeneration;
        try
        {
            using (AndroidJavaClass unityPlayer = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            {
                using (AndroidJavaObject currentActivity = unityPlayer.GetStatic<AndroidJavaObject>("currentActivity"))
                {
                AndroidJavaProxy initListener = new TTSInitListenerProxy(this, generation);
                ttsObject = new AndroidJavaObject(
                    "android.speech.tts.TextToSpeech",
                    currentActivity,
                    initListener);
                }
            }
        }
        catch (Exception ex)
        {
            isInitialized = false;
            nativeInitializing = false;
            VoiceListState = NatureVoiceListState.Failed;
            actionableNotice = "휴대폰 음성 기능을 준비하지 못했어요.";
            Debug.LogError($"네이티브 TTS 인프라 초기화 실패: {ex.Message}");
        }
    }

    public void OnInitSuccess(int generation = -1)
    {
        if (disposed) return;
        mainThreadActions.Enqueue(() =>
        {
            if (disposed || (generation >= 0 && generation != nativeGeneration)) return;
            nativeInitializing = false;
            try
            {
                nativeReady = isInitialized = true;
                LoadVoiceOptions();
                isInitialized = ApplyVoicePreferences();

                // Unity의 AndroidJavaProxy가 구현할 수 있는 공식 인터페이스를 사용한다.
                // 발화 시작은 speak 성공 직후, 완료는 네이티브 listener에서 전달한다.
                utteranceListener = new TTSUtteranceCompletedProxy(this);
                ttsObject.Call<int>("setOnUtteranceCompletedListener", utteranceListener);
                Debug.Log("[TTS] 안드로이드 TTS 초기화 및 완료 이벤트 연결 성공");
            }
            catch (Exception ex)
            {
                nativeReady = isInitialized = false;
                VoiceListState = NatureVoiceListState.Failed;
                actionableNotice = "한국어 음성을 준비하지 못했어요. 휴대폰 음성 설정을 확인해 주세요.";
                Debug.LogError($"[TTS] 초기 설정 실패: {ex.Message}");
            }
        });
    }

    public void OnInitError(int status, int generation = -1)
    {
        if (disposed) return;
        mainThreadActions.Enqueue(() =>
        {
            if (disposed || (generation >= 0 && generation != nativeGeneration)) return;
            nativeInitializing = false;
            isInitialized = false;
            nativeReady = false;
            VoiceListState = NatureVoiceListState.Failed;
            actionableNotice = "음성을 준비하지 못했어요. 휴대폰 음성 설정을 확인해 주세요.";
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
        if (UsesGeminiVoice) { PreviewGeminiVoice(SelectedGeminiVoiceId); return; }
        CharacterDirector.Instance?.PauseSpeech();
        SpeakInternal("안녕! 나와 함께 식물의 비밀을 알아볼까?", true);
    }

    public bool ApplyVoicePreferences()
    {
        if (disposed) return false;
        if (UsesGeminiVoice) return true;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject == null) return false;
        try
        {
        var applied = NatureVoicePolicy.Apply(new NativeVoiceEngine(this), voiceOptions, VoiceEngine,
            ExplorerPreferences.VoiceEngine, ExplorerPreferences.VoiceId, ExplorerPreferences.VoicePitch, ExplorerPreferences.VoiceRate);
        VoiceNotice = applied.Notice;
        actionableNotice = applied.Ready ? null : applied.Notice;
        if (applied.Ready && (ExplorerPreferences.VoiceId != applied.Voice || ExplorerPreferences.VoiceEngine != VoiceEngine ||
            ExplorerPreferences.VoicePitch != applied.Pitch || ExplorerPreferences.VoiceRate != applied.Rate))
        {
            // An incomplete query cannot prove that the saved voice disappeared.
            if (!NatureVoiceListPolicy.PreserveSelection(VoiceListState, ExplorerPreferences.VoiceId, applied.Voice))
                ExplorerPreferences.SelectVoice(VoiceEngine, applied.Voice);
            ExplorerPreferences.VoicePitch = applied.Pitch; ExplorerPreferences.VoiceRate = applied.Rate;
        }
        isInitialized = applied.Ready;
        return applied.Ready;
        }
        catch (Exception ex)
        {
            actionableNotice = "목소리를 적용하지 못했어요. 휴대폰 음성 설정을 확인해 주세요.";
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
        if (refreshingVoices) return;
        refreshingVoices = true;
        VoiceListState = NatureVoiceListState.Loading;
        string engine = VoiceEngine;
        int sourceCount = 0, readCount = 0, failedCount = 0;
        bool queryFailed = false;
        string errorType = "none";
        var staged = new Dictionary<string, AndroidJavaObject>();
        var candidates = new List<NatureVoiceOption>();
        try
        {
            engine = ttsObject.Call<string>("getDefaultEngine") ?? "";
            using (var set = ttsObject.Call<AndroidJavaObject>("getVoices"))
            {
                if (set == null) throw new InvalidOperationException("Voice set is unavailable");
                using (var iterator = set.Call<AndroidJavaObject>("iterator"))
                {
                    if (iterator == null) throw new InvalidOperationException("Voice iterator is unavailable");
                    while (iterator.Call<bool>("hasNext"))
                    {
                        sourceCount++;
                        // If iteration itself fails, abort the query rather than retrying the same broken iterator forever.
                        AndroidJavaObject voice = iterator.Call<AndroidJavaObject>("next");
                        try
                        {
                            string id = voice.Call<string>("getName");
                            string language;
                            using (var locale = voice.Call<AndroidJavaObject>("getLocale"))
                                language = locale.Call<string>("getLanguage");
                            bool installed = true;
                            using (var features = voice.Call<AndroidJavaObject>("getFeatures"))
                                if (features != null) installed = !features.Call<bool>("contains", "notInstalled");
                            var candidate = new NatureVoiceOption(engine, id, language,
                                voice.Call<bool>("isNetworkConnectionRequired"), installed);
                            readCount++;
                            // Retain native references only for voices the application can offer.
                            if (NatureVoicePolicy.Available(new[] { candidate }, engine).Count != 0 && !staged.ContainsKey(id))
                            {
                                staged.Add(id, voice);
                                candidates.Add(candidate);
                                voice = null; // ownership transferred to the staged dictionary
                            }
                        }
                        catch (Exception ex) { failedCount++; errorType = ex.GetType().Name; }
                        finally { voice?.Dispose(); }
                    }
                }
            }
        }
        catch (Exception ex) { queryFailed = true; errorType = ex.GetType().Name; }
        finally
        {
            VoiceListState = NatureVoiceListPolicy.Classify(readCount, candidates.Count, failedCount, queryFailed);
            bool retainCache = !NatureVoiceListPolicy.Complete(VoiceListState) && engine == VoiceEngine;
            if (retainCache)
            {
                foreach (var previous in voiceOptions)
                    if (!staged.ContainsKey(previous.Id) && nativeVoices.TryGetValue(previous.Id, out var handle))
                    { staged.Add(previous.Id, handle); candidates.Add(previous); }
            }
            foreach (var previous in nativeVoices)
                if (!staged.TryGetValue(previous.Key, out var kept) || !ReferenceEquals(previous.Value, kept)) previous.Value.Dispose();
            nativeVoices.Clear();
            foreach (var voice in staged) nativeVoices.Add(voice.Key, voice.Value);
            voiceOptions.Clear();
            voiceOptions.AddRange(NatureVoicePolicy.Available(candidates, engine));
            VoiceEngine = engine;
            refreshingVoices = false;
            // Engine package and counts are technical diagnostics; no speech text or images are logged.
            Debug.Log("[TTS] 목록 엔진=" + engine + " 원본=" + sourceCount + " 읽음=" + readCount +
                " 선택=" + voiceOptions.Count + " 실패=" + failedCount + " 상태=" + VoiceListState + " 오류=" + errorType);
        }
    }

    public void RefreshVoiceOptions()
    {
        if (!CanRefreshVoices) return;
        actionableNotice = null;
        Stop();
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!nativeReady || ttsObject == null)
        {
            if (ttsObject != null) { try { ttsObject.Call("shutdown"); } catch (Exception) { } ttsObject.Dispose(); ttsObject = null; }
            VoiceListState = NatureVoiceListState.Loading;
            InitializeNativeTTS();
            return;
        }
        try
        {
            string currentEngine = ttsObject.Call<string>("getDefaultEngine") ?? "";
            if (!string.IsNullOrEmpty(VoiceEngine) && currentEngine != VoiceEngine)
            {
                // Follow a user change of the phone's default engine; never force a different provider.
                nativeReady = isInitialized = false;
                VoiceListState = NatureVoiceListState.Loading;
                foreach (var voice in nativeVoices.Values) voice.Dispose();
                nativeVoices.Clear(); voiceOptions.Clear();
                ttsObject.Call("shutdown"); ttsObject.Dispose(); ttsObject = null;
                InitializeNativeTTS();
                return;
            }
        }
        catch (Exception ex) { Debug.LogWarning("[TTS] 엔진 확인 실패: " + ex.GetType().Name); }
#endif
        LoadVoiceOptions(); // one user action or settings return performs at most one enumeration
        ApplyVoicePreferences();
    }

    public bool OpenSystemVoiceSettings()
    {
        if (disposed) return false;
#if UNITY_ANDROID && !UNITY_EDITOR
        Stop();
        try
        {
        using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        {
            foreach (string action in new[] { "com.android.settings.TTS_SETTINGS", "android.settings.ACCESSIBILITY_SETTINGS" })
            {
                try
                {
                    using (var intent = new AndroidJavaObject("android.content.Intent", action)) activity.Call("startActivity", intent);
                    refreshAfterSettings = true;
                    actionableNotice = null;
                    return true;
                }
                catch (Exception ex) { Debug.LogWarning("[TTS] 설정 화면 열기 실패: " + ex.GetType().Name); }
            }
        }
        }
        catch (Exception ex) { Debug.LogWarning("[TTS] 설정 연결 실패: " + ex.GetType().Name); }
        actionableNotice = "설정 화면을 열지 못했어요. 휴대폰 설정에서 한국어 음성 데이터를 확인해 주세요.";
#endif
        return false;
    }

    private void OnApplicationFocus(bool focused)
    {
        if (!focused || !refreshAfterSettings) return;
        refreshAfterSettings = false;
        RefreshVoiceOptions();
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
        if (disposed || !isActiveAndEnabled) return;
        Stop();
        if (string.IsNullOrWhiteSpace(text))
        {
            RaiseSpeechError(string.Empty, "전달된 텍스트가 비어 있습니다.");
            return;
        }

        string utteranceId = (preview ? "preview_" : "character_") + (++utteranceSequence);
        currentUtteranceId = utteranceId;
        speechDeadline = Time.realtimeSinceStartup + Mathf.Clamp(text.Length * 0.35f * NatureVoicePolicy.DefaultRate / ExplorerPreferences.VoiceRate + 15f, 20f, 300f);

        if (UsesGeminiVoice)
        {
            StartGeminiSpeech(text, utteranceId);
            return;
        }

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
            Debug.Log("[TTS] 발화 시작");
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
        Debug.Log("[TTS 에디터 가상 출력]");
#endif
    }

    public void Stop()
    {
        string stoppedId = currentUtteranceId;
        CancelGeminiSpeech();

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

        if (!string.IsNullOrEmpty(stoppedId))
            CompleteSpeech(stoppedId);
    }

    public void OnNativeSpeechCompleted(string utteranceId)
    {
        if (disposed) return;
        mainThreadActions.Enqueue(() => { if (!disposed) CompleteSpeech(utteranceId); });
    }

    private IEnumerator EditorSpeechRoutine(string utteranceId, float duration)
    {
        yield return new WaitForSecondsRealtime(duration);
        editorSpeechCoroutine = null;
        CompleteSpeech(utteranceId);
    }

    private void BeginSpeech(string utteranceId)
    {
        if (disposed) return;
        IsSpeaking = true;
        OnSpeechStarted?.Invoke(utteranceId);
    }

    private void CompleteSpeech(string utteranceId)
    {
        if (disposed || string.IsNullOrEmpty(utteranceId) || utteranceId != currentUtteranceId)
            return;

        IsSpeaking = false;
        IsPreparing = false;
        currentUtteranceId = null;
        OnSpeechCompleted?.Invoke(utteranceId);
    }

    private void RaiseSpeechError(string utteranceId, string error)
    {
        if (disposed || (!string.IsNullOrEmpty(utteranceId) && utteranceId != currentUtteranceId)) return;
        IsSpeaking = false;
        IsPreparing = false;
        currentUtteranceId = null;
        actionableNotice = error;
        speechFailureNotice = error;
        Debug.LogError($"[TTS] 출력 실패: {error}");
        OnSpeechError?.Invoke(utteranceId, error);
    }

    private void OnDestroy()
    {
        if (disposed) return;
        disposed = true;
        ++nativeGeneration;
        nativeReady = nativeInitializing = isInitialized = refreshAfterSettings = false;
        while (mainThreadActions.TryDequeue(out _)) { }
        ExplorerPreferences.FlushVoiceSave(true);
        Stop();
        IsSpeaking = false; currentUtteranceId = null;
        foreach (var voice in nativeVoices.Values)
            try { voice.Dispose(); } catch (Exception ex) { Debug.LogWarning("[TTS] 음성 참조 정리 실패: " + ex.GetType().Name); }
        nativeVoices.Clear();
        voiceOptions.Clear();
#if UNITY_ANDROID && !UNITY_EDITOR
        if (ttsObject != null)
        {
            try { ttsObject.Call("shutdown"); }
            catch (Exception ex) { Debug.LogWarning("[TTS] 엔진 종료 실패: " + ex.GetType().Name); }
            finally
            {
                try { ttsObject.Dispose(); }
                catch (Exception ex) { Debug.LogWarning("[TTS] 엔진 참조 정리 실패: " + ex.GetType().Name); }
                ttsObject = null;
            }
        }
#endif
        utteranceListener = null;
        OnSpeechStarted = null; OnSpeechCompleted = null; OnSpeechError = null;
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
    private readonly int generation;

    public TTSInitListenerProxy(TTSManager manager, int generation = -1)
        : base("android.speech.tts.TextToSpeech$OnInitListener")
    {
        this.manager = manager;
        this.generation = generation;
    }

    public void onInit(int status)
    {
        if (status == 0)
            manager.OnInitSuccess(generation);
        else
            manager.OnInitError(status, generation);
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
