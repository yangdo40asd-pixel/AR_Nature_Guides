using System;

using System.Collections.Generic;


public sealed class NatureVoiceSettings
{
    private readonly Func<int> read;
    private readonly Action<int> write;
    public NatureVoiceSettings(Func<int> read, Action<int> write) { this.read = read; this.write = write; }
    public bool AutoVoice { get => read() == 1; set => write(value ? 1 : 0); }
    public static bool Dispatch(string text, bool automaticEnabled, bool manual, Action<string> speak)
    {
        if (string.IsNullOrWhiteSpace(text) || (!manual && !automaticEnabled) || speak == null) return false;
        speak(text); return true;
    }
}

public enum NatureVoiceListState { Loading, Ready, Empty, Partial, Failed }

/// <summary>Voice enumeration health is independent of the default engine's ability to speak.</summary>
public static class NatureVoiceListPolicy
{
    public static NatureVoiceListState Classify(int readCount, int availableCount, int failedCount, bool queryFailed)
    {
        if (queryFailed || failedCount > 0) return readCount > 0 ? NatureVoiceListState.Partial : NatureVoiceListState.Failed;
        return availableCount > 0 ? NatureVoiceListState.Ready : NatureVoiceListState.Empty;
    }
    public static bool Complete(NatureVoiceListState state) => state == NatureVoiceListState.Ready || state == NatureVoiceListState.Empty;
    public static bool PreserveSelection(NatureVoiceListState state, string savedId, string appliedId) =>
        !Complete(state) && !string.IsNullOrEmpty(savedId) && string.IsNullOrEmpty(appliedId);
    public static string Notice(NatureVoiceListState state, int count)
    {
        switch (state)
        {
            case NatureVoiceListState.Loading: return "목소리 목록을 준비하고 있어요…";
            case NatureVoiceListState.Ready: return "고를 수 있는 한국어 목소리가 " + count + "개 있어요. 눌러서 들어 보세요.";
            case NatureVoiceListState.Empty: return "기본 목소리로 들을 수 있어요. 다른 한국어 목소리는 휴대폰 설정에서 확인해 주세요.";
            case NatureVoiceListState.Partial: return count > 0 ? "일부 목소리만 확인했어요. 다른 목소리는 목록을 다시 확인해 주세요." : "목소리 목록을 모두 확인하지 못했어요. 기본 목소리는 들을 수 있어요.";
            default: return "목소리 목록을 가져오지 못했어요. 목록을 다시 확인하거나 휴대폰 설정을 살펴보세요.";
        }
    }
}

public sealed class NatureVoiceOption
{
    public readonly string Engine, Id, Language;
    public readonly bool Network, Installed;
    public NatureVoiceOption(string engine, string id, string language, bool network, bool installed = true)
    { Engine = engine; Id = id; Language = language; Network = network; Installed = installed; }
}

public interface INatureVoiceEngine
{
    bool SetKorean();
    bool SelectVoice(string id);
    bool SetPitch(float value);
    bool SetRate(float value);
}

public readonly struct NatureVoiceApplication
{
    public readonly bool Ready;
    public readonly string Voice, Notice;
    public readonly float Pitch, Rate;
    public NatureVoiceApplication(bool ready, string voice, float pitch, float rate, string notice)
    { Ready = ready; Voice = voice; Pitch = pitch; Rate = rate; Notice = notice; }
}

public static class NatureVoicePolicy
{
    public const float DefaultPitch = 1.2f, DefaultRate = .9f;
    public static float Pitch(float value) => Valid(value, .8f, 1.4f, DefaultPitch);
    public static float Rate(float value) => Valid(value, .7f, 1.2f, DefaultRate);
    private static float Valid(float value, float min, float max, float fallback) =>
        float.IsNaN(value) || float.IsInfinity(value) ? fallback : Math.Max(min, Math.Min(max, value));
    public static bool IsPreview(string id) => id != null && id.StartsWith("preview_", StringComparison.Ordinal);
    public static List<NatureVoiceOption> Available(IEnumerable<NatureVoiceOption> options, string engine)
    {
        var result = new List<NatureVoiceOption>(); var ids = new HashSet<string>(StringComparer.Ordinal);
        if (options != null) foreach (var option in options)
            if (option != null && option.Engine == engine && option.Installed && !string.IsNullOrWhiteSpace(option.Id) &&
                (string.Equals(option.Language,"ko",StringComparison.OrdinalIgnoreCase) || (option.Language ?? "").StartsWith("ko-",StringComparison.OrdinalIgnoreCase)) && ids.Add(option.Id)) result.Add(option);
        result.Sort((a,b)=>StringComparer.Ordinal.Compare(a.Id,b.Id));
        return result;
    }
    public static NatureVoiceApplication Apply(INatureVoiceEngine engine, List<NatureVoiceOption> options,
        string activeEngine, string savedEngine, string voice, float pitch, float rate)
    {
        pitch = Pitch(pitch); rate = Rate(rate);
        if (!engine.SetKorean()) return new NatureVoiceApplication(false,"",pitch,rate,"한국어 음성을 사용할 수 없어요. 휴대폰의 음성 데이터를 확인해 주세요.");
        string selected = ""; bool requested = !string.IsNullOrEmpty(voice);
        if (requested && savedEngine == activeEngine && options.Exists(v => v.Id == voice) && engine.SelectVoice(voice)) selected = voice;
        else if (requested && !engine.SetKorean()) return new NatureVoiceApplication(false,"",pitch,rate,"기본 한국어 음성으로 바꾸지 못했어요.");
        if (!engine.SetPitch(pitch)) { pitch = DefaultPitch; if (!engine.SetPitch(pitch)) return new NatureVoiceApplication(false,selected,pitch,rate,"목소리 높낮이를 적용하지 못했어요."); }
        if (!engine.SetRate(rate)) { rate = DefaultRate; if (!engine.SetRate(rate)) return new NatureVoiceApplication(false,selected,pitch,rate,"읽는 속도를 적용하지 못했어요."); }
        return new NatureVoiceApplication(true,selected,pitch,rate,requested && selected == "" ? "저장한 목소리가 없어 기본 목소리로 바꿨어요." : "휴대폰마다 제공되는 목소리가 달라요.");
    }
}

public sealed class NatureVoicePreferenceStore
{
    private readonly Func<string,float,float> number;
    private readonly Func<string,string> text;
    private readonly Action<string,float> writeNumber;
    private readonly Action<string,string> writeText;
    private readonly Action<string> delete;
    public NatureVoicePreferenceStore(Func<string,float,float> number,Func<string,string> text,Action<string,float> writeNumber,Action<string,string> writeText,Action<string> delete)
    {this.number=number;this.text=text;this.writeNumber=writeNumber;this.writeText=writeText;this.delete=delete;}
    public float Pitch {get=>NatureVoicePolicy.Pitch(number("Nature_VoicePitch",NatureVoicePolicy.DefaultPitch));set=>writeNumber("Nature_VoicePitch",NatureVoicePolicy.Pitch(value));}
    public float Rate {get=>NatureVoicePolicy.Rate(number("Nature_VoiceRate",NatureVoicePolicy.DefaultRate));set=>writeNumber("Nature_VoiceRate",NatureVoicePolicy.Rate(value));}
    public string Id=>text("Nature_VoiceId")??"";
    public string Engine=>text("Nature_VoiceEngine")??"";
    public void Select(string engine,string id){writeText("Nature_VoiceEngine",engine??"");writeText("Nature_VoiceId",id??"");}
    public void Reset(){foreach(string key in new[]{"Nature_VoicePitch","Nature_VoiceRate","Nature_VoiceEngine","Nature_VoiceId"})delete(key);}
}
