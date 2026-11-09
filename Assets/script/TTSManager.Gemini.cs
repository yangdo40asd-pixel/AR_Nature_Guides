using System;
using System.Collections;
using System.Text;
using UnityEngine;
using UnityEngine.Networking;

/// <summary>Cloud synthesis uses the same utterance events as the native phone engine.</summary>
public partial class TTSManager
{
    private Coroutine geminiSpeechCoroutine;
    private UnityWebRequest geminiSpeechRequest;
    private AudioSource geminiAudioSource;
    private AudioClip generatedSpeechClip;
    private string cloudNotice;
    private string speechFailureNotice;
    private string previewGeminiVoiceId = "";
    public bool UsesGeminiVoice => ExplorerPreferences.UseCloudVoice;
    public string SelectedGeminiVoiceId => ExplorerPreferences.CloudVoiceId;
    public bool IsPreparing { get; private set; }
    public string ActivityNotice => IsPreparing ? "목소리를 준비하고 있어요…" :
        IsSpeaking ? "이야기를 읽어주고 있어요." : speechFailureNotice ?? "";
    public string PreviewGeminiVoiceId => IsPreviewing ? previewGeminiVoiceId : "";
    public string SpeechStatus => !string.IsNullOrEmpty(cloudNotice) ? cloudNotice :
        !UsesGeminiVoice ? VoiceNotice :
        GeminiSpeechPolicy.Find(SelectedGeminiVoiceId).Name + " 목소리로 이야기를 들려줘요.";

    public void SelectGeminiVoice(string id)
    {
        Stop();
        ExplorerPreferences.SelectCloudVoice(id);
        cloudNotice = null;
    }

    public void UsePhoneVoice()
    {
        Stop(); ExplorerPreferences.SelectPhoneVoice(); cloudNotice = null;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!nativeReady) RefreshVoiceOptions();
        else ApplyVoicePreferences();
#endif
    }

    public void ResetSpeechVoice()
    {
        Stop(); ExplorerPreferences.ResetVoiceOptions(); cloudNotice = null;
    }

    public void PreviewGeminiVoice(string voiceId)
    {
        if (disposed || !isActiveAndEnabled) return;
        var preset = GeminiSpeechPolicy.Find(voiceId);
        if (IsPreviewing && PreviewGeminiVoiceId == preset.Id) { Stop(); return; }
        CharacterDirector.Instance?.PauseSpeech();
        Stop();
        string id = "preview_" + (++utteranceSequence);
        currentUtteranceId = id;
        IsPreparing = true;
        speechDeadline = Time.realtimeSinceStartup + 10;
        previewGeminiVoiceId = preset.Id;
        var clip = Resources.Load<AudioClip>(preset.SampleResource);
        if (clip == null)
        { CloudSpeechError(id, "미리 듣기 예문을 불러오지 못했어요."); return; }
        cloudNotice = preset.Name + " · 기본 음색 예문을 듣고 있어요.";
        // No setting is saved by an audition; original samples retain their natural pitch and pace.
        geminiSpeechCoroutine = StartCoroutine(PlayGeminiAudio(id, clip));
    }

    private bool OwnsSpeech(string id) => !disposed && isActiveAndEnabled && id == currentUtteranceId;

    private void StartGeminiSpeech(string text, string id)
    {
        IsPreparing = true;
        cloudNotice = "목소리를 준비하고 있어요…";
        // Preparation has its own deadline; speaking time starts only once audio is actually played.
        speechDeadline = Time.realtimeSinceStartup + GeminiSpeechProtocol.TimeoutSeconds + 5;
        geminiSpeechCoroutine = StartCoroutine(SynthesizeGeminiSpeech(text, id));
    }

    private IEnumerator SynthesizeGeminiSpeech(string text, string id)
    {
        // Assign the coroutine before any early failure can synchronously raise a terminal event.
        yield return null;
        if (!OwnsSpeech(id)) yield break;
        if (!TrySendGeminiRequest(text, out var request, out var operation))
        { CloudSpeechError(id, "음성 서비스 연결을 확인해 주세요. 글로는 계속 볼 수 있어요."); yield break; }
        yield return operation;
        if (!OwnsSpeech(id)) yield break;
        bool success = request.result == UnityWebRequest.Result.Success;
        long status = request.responseCode;
        string response = success ? request.downloadHandler.text : null;
        geminiSpeechRequest = null;
        request.Dispose();
        if (!success) { CloudSpeechError(id, GeminiSpeechProtocol.FailureNotice(status)); yield break; }
        if (!GeminiSpeechProtocol.TryReadAudio(response, out var pcm, out string error))
        { CloudSpeechError(id, error); yield break; }
        if (!TryCreateSpeechClip(pcm))
        { CloudSpeechError(id, "목소리를 재생할 준비를 하지 못했어요."); yield break; }
        cloudNotice = "이야기를 들려주고 있어요.";
        yield return PlayGeminiAudio(id, generatedSpeechClip);
    }

    private IEnumerator PlayGeminiAudio(string id, AudioClip clip)
    {
        yield return null;
        if (!OwnsSpeech(id)) yield break;
        if (!TryPrepareAudioSource(clip))
        { CloudSpeechError(id, "목소리를 재생할 준비를 하지 못했어요."); yield break; }
        float loadDeadline = Time.realtimeSinceStartup + 5;
        while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < loadDeadline)
        { yield return null; if (!OwnsSpeech(id)) yield break; }
        if (clip.loadState != AudioDataLoadState.Loaded)
        { CloudSpeechError(id, "미리 듣기 소리를 불러오지 못했어요."); yield break; }
        IsPreparing = false;
        speechDeadline = Time.realtimeSinceStartup + clip.length + 5;
        if (!TryStartAudio())
        { CloudSpeechError(id, "목소리를 재생하지 못했어요. 다시 들어 주세요."); yield break; }
        BeginSpeech(id); // Character talking motion starts at playback, never during HTTP preparation.
        while (OwnsSpeech(id) && geminiAudioSource != null && geminiAudioSource.isPlaying) yield return null;
        if (!OwnsSpeech(id)) yield break;
        geminiSpeechCoroutine = null;
        ReleaseGeminiAudio();
        cloudNotice = null;
        CompleteSpeech(id);
    }

    private bool TrySendGeminiRequest(string text, out UnityWebRequest request, out UnityWebRequestAsyncOperation operation)
    {
        request = null; operation = null;
        try
        {
            string key = GeminiManager.Instance != null ? GeminiManager.Instance.ActiveApiKey : null;
            if (string.IsNullOrWhiteSpace(key)) return false;
            string body = GeminiSpeechProtocol.CreateRequest(text, SelectedGeminiVoiceId,
                ExplorerPreferences.VoicePitch, ExplorerPreferences.VoiceRate);
            request = new UnityWebRequest(GeminiSpeechProtocol.Endpoint, UnityWebRequest.kHttpVerbPOST);
            request.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body));
            request.downloadHandler = new DownloadHandlerBuffer();
            request.SetRequestHeader("Content-Type", "application/json");
            request.SetRequestHeader("x-goog-api-key", key);
            request.timeout = GeminiSpeechProtocol.TimeoutSeconds;
            request.redirectLimit = 0; // Never forward the credential to a redirect host.
            geminiSpeechRequest = request;
            operation = request.SendWebRequest();
            return true;
        }
        catch (Exception)
        {
            request?.Dispose(); geminiSpeechRequest = null;
            return false;
        }
    }

    private bool TryCreateSpeechClip(WavePcmData pcm)
    {
        try
        {
            generatedSpeechClip = AudioClip.Create("Gemini_Speech", pcm.Samples.Length / pcm.Channels,
                pcm.Channels, pcm.Frequency, false);
            return generatedSpeechClip != null && generatedSpeechClip.SetData(pcm.Samples, 0);
        }
        catch (Exception) { return false; }
    }

    private bool TryPrepareAudioSource(AudioClip clip)
    {
        try
        {
            if (geminiAudioSource == null)
            {
                // Separate source: never reuse the title screen's BGM or character sound sources.
                geminiAudioSource = gameObject.AddComponent<AudioSource>();
                geminiAudioSource.playOnAwake = false; geminiAudioSource.loop = false;
                geminiAudioSource.spatialBlend = 0; geminiAudioSource.ignoreListenerPause = false;
            }
            // Previews retain the original timbre. Synthesis style handles generated prosody.
            geminiAudioSource.pitch = 1; geminiAudioSource.volume = 1;
            geminiAudioSource.clip = clip;
            if (clip.loadState == AudioDataLoadState.Unloaded) clip.LoadAudioData();
            return true;
        }
        catch (Exception) { return false; }
    }

    private bool TryStartAudio()
    {
        try { geminiAudioSource.Play(); return geminiAudioSource.isPlaying; }
        catch (Exception) { return false; }
    }

    private void CloudSpeechError(string id, string message)
    {
        if (!OwnsSpeech(id)) return;
        geminiSpeechCoroutine = null;
        ReleaseGeminiAudio();
        cloudNotice = message;
        // Do not silently replace a chosen teacher voice with a rejected phone timbre.
        RaiseSpeechError(id, message);
    }

    private void CancelGeminiSpeech()
    {
        if (geminiSpeechRequest != null)
        {
            var request = geminiSpeechRequest; geminiSpeechRequest = null;
            try { request.Abort(); } catch (Exception) { }
            try { request.Dispose(); } catch (Exception) { }
        }
        if (geminiSpeechCoroutine != null) { StopCoroutine(geminiSpeechCoroutine); geminiSpeechCoroutine = null; }
        IsPreparing = false; previewGeminiVoiceId = ""; cloudNotice = null; speechFailureNotice = null;
        ReleaseGeminiAudio();
    }

    private void ReleaseGeminiAudio()
    {
        if (geminiAudioSource != null) { geminiAudioSource.Stop(); geminiAudioSource.clip = null; }
        if (generatedSpeechClip != null) { Destroy(generatedSpeechClip); generatedSpeechClip = null; }
        // Resources-owned preview clips are not destroyed.
    }
}
