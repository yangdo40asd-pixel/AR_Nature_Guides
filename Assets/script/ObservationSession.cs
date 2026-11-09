using System;
using System.Collections.Generic;

public enum ObservationSource { Camera, Gallery, Saved, General }
public enum ObservationOutcome { Empty, Analyzing, Candidate, Recognized, NotFound, Error }
public enum ObservationSaveState { None, Saved, AlreadySaved, Full, Failed }
public enum NatureScreen { MainExplore = 0, Dictionary = 1, Profile = 2, Chat = 3, Detail = 4, Title = 5 }

/// <summary>A capture outlives individual questions and child screens. No Unity/native dependencies.</summary>
public sealed class ObservationSession
{
    public static ObservationSession Current { get; } = new ObservationSession();
    public int Id { get; private set; }
    public int Revision { get; private set; }
    public ObservationSource Source { get; private set; }
    public ObservationOutcome Outcome { get; private set; }
    public ObservationSaveState SaveState { get; private set; }
    public string PlantName { get; private set; }
    public string Notice { get; private set; }
    public PlantSaveEntry Detail { get; private set; }
    public bool DescriptionPending { get; private set; }
    public bool PlacementValid { get; private set; }
    public bool Active => Outcome != ObservationOutcome.Empty;
    public bool HasPlant => Outcome == ObservationOutcome.Candidate || Outcome == ObservationOutcome.Recognized;
    public bool CanPlace => Source == ObservationSource.Camera && (HasPlant || Outcome == ObservationOutcome.NotFound);
    public string Role => Outcome == ObservationOutcome.NotFound ? "Detective" : "Sprout";
    public string Bubble => Outcome == ObservationOutcome.NotFound ? "식물을 못 찾았어. 꽃이나 잎을 가까이 찍어볼까?" :
        !string.IsNullOrEmpty(Notice) ? "설명을 못 가져왔어. 다시 연결해 볼까?" : Outcome == ObservationOutcome.Candidate ? PlantName + "로 보여! 조금 더 알아볼게." :
        Outcome == ObservationOutcome.Recognized ? PlantName + "를 찾았어! 가까이서 살펴볼까?" : "사진을 살펴보고 있어요.";
    public string SaveNotice => SaveState == ObservationSaveState.Saved ? "도감에 저장했어요" :
        SaveState == ObservationSaveState.AlreadySaved ? "이미 도감에 있는 식물이에요" :
        SaveState == ObservationSaveState.Full ? "도감 4칸이 가득 차서 저장하지 못했어요" :
        SaveState == ObservationSaveState.Failed ? "저장하지 못했어요" : "";

    public int Begin(ObservationSource source)
    {
        Id++; Source = source; Outcome = ObservationOutcome.Analyzing;
        PlantName = null; Detail = null; Notice = null; SaveState = ObservationSaveState.None;
        DescriptionPending = false; PlacementValid = false; Touch(); return Id;
    }
    public static bool AcceptsDetection(string name, float confidence, float threshold = 0.4f) =>
        PlantCatalog.Normalize(name) != null && !float.IsNaN(confidence) && !float.IsInfinity(confidence) && confidence >= threshold;
    public void Detect(string name, float confidence, float threshold = 0.4f)
    {
        if (!AcceptsDetection(name, confidence, threshold)) { Reject(); return; }
        PlantName = PlantCatalog.Normalize(name); Outcome = ObservationOutcome.Candidate;
        DescriptionPending = true; Notice = null; Touch();
    }
    public void Reject()
    {
        Outcome = ObservationOutcome.NotFound; PlantName = null; Detail = null;
        DescriptionPending = false; SaveState = ObservationSaveState.None; Notice = null; Touch();
    }
    public bool Resolve(int id, PlantSaveEntry entry)
    {
        if (id != Id || !Active) return false;
        if (entry == null || PlantCatalog.Normalize(entry.plantName) == null) { Reject(); return false; }
        if (PlantName != entry.plantName) PlacementValid = false;
        PlantName = entry.plantName; Detail = entry; Outcome = ObservationOutcome.Recognized;
        DescriptionPending = false; Notice = null; Touch(); return true;
    }
    public void Fail(string message, bool analysis = false)
    {
        DescriptionPending = false; Notice = message;
        if (analysis || !Active)
        {
            Id++; Outcome = ObservationOutcome.Error; PlacementValid = false;
            PlantName = null; Detail = null; SaveState = ObservationSaveState.None;
        }
        Touch();
    }
    public void RetryDescription() { if (HasPlant) { DescriptionPending = true; Notice = null; Touch(); } }
    public void SetSaved(ObservationSaveState value) { SaveState = value; Touch(); }
    public void SetPlacement(bool valid) { if (PlacementValid != valid) { PlacementValid = valid; Touch(); } }
    public void End()
    {
        Id++; Outcome = ObservationOutcome.Empty; PlantName = null; Detail = null; Notice = null;
        PlacementValid = false; DescriptionPending = false; SaveState = ObservationSaveState.None; Touch();
    }
    private void Touch() => Revision++;
}

public enum NatureChatEntry { General, Analyzing, Candidate, Recognized, Saved, NotFound, Error }
public enum NatureChatIntent { Explain, Deepen, Observe, Clarify, Simplify }

public sealed class GeminiChatMessage
{
    public string role;
    public string text;
    public GeminiChatMessage(string role, string text) { this.role = role; this.text = text; }
}

public readonly struct NatureChatSuggestion
{
    public readonly string Label, Question;
    public NatureChatSuggestion(string label, string question) { Label = label; Question = question; }
}

public static class NatureChatPolicy
{
    public static string Greeting(NatureChatSession c)
    {
        switch (c.Entry)
        {
            case NatureChatEntry.Saved: return "도감에 모은 " + c.Plant + "네! 어떤 점이 궁금해?";
            case NatureChatEntry.Recognized: return c.Plant + "를 만났네! 궁금한 걸 함께 알아보자.";
            case NatureChatEntry.Candidate: return c.Plant + "로 보여. 아직 확인 중이야.";
            case NatureChatEntry.Analyzing: return "사진을 살펴보고 있어. 잠깐 기다려 줄래?";
            case NatureChatEntry.NotFound: return "아직 식물을 못 찾았어. 자연에 대해 물어봐도 좋아!";
            case NatureChatEntry.Error: return "이번 사진은 확인하지 못했어. 궁금한 자연 이야기를 나눠볼까?";
            default: return "안녕! 자연과 식물에 대해 어떤 점이 궁금해?";
        }
    }

    public static NatureChatSuggestion[] Suggestions(NatureChatSession c)
    {
        var suggestions=BuildSuggestions(c);
        for(int i=0;i<suggestions.Length;i++)
            if(suggestions[i].Question==c.LastQuestion)
                suggestions[i]=i==0?new NatureChatSuggestion("쉬운 예시로 알아보기","방금 답변의 내용을 다른 쉬운 예시로 설명해줘."):
                    new NatureChatSuggestion("다른 모습과 비교하기","방금 이야기한 내용과 다른 식물의 모습을 비교해 알려줘.");
        return suggestions;
    }

    private static NatureChatSuggestion[] BuildSuggestions(NatureChatSession c)
    {
        if (!string.IsNullOrWhiteSpace(c.LastAnswer))
        {
            string topic = (c.LastAnsweredQuestion ?? "") + " " + c.LastAnswer;
            if (topic.Contains("솜털") || topic.Contains("씨앗")) return new[] {
                new NatureChatSuggestion("어떻게 퍼질까?", "방금 이야기한 씨앗은 어떤 방법으로 다른 곳으로 이동해?"),
                new NatureChatSuggestion("직접 살펴보기", "방금 설명한 씨앗과 관련해 주변에서 무엇을 관찰하면 좋을까?") };
            if (topic.Contains("광합성") || topic.Contains("햇빛")) return new[] {
                new NatureChatSuggestion("더 자세히 알아보기", "방금 설명한 햇빛과 식물의 관계를 원리와 쉬운 예시로 더 자세히 설명해줘."),
                new NatureChatSuggestion("밤에는 어떨까?", "방금 설명한 식물은 햇빛이 없는 밤에는 어떻게 살아?") };
            if (topic.Contains("향기") || topic.Contains("곤충") || topic.Contains("꽃가루")) return new[] {
                new NatureChatSuggestion("꽃가루는 왜 옮길까?", "방금 설명한 꽃가루를 옮기는 일이 식물에게 왜 중요한지 더 자세히 알려줘."),
                new NatureChatSuggestion("곤충 관찰하기", "방금 설명한 꽃과 곤충의 관계를 관찰하려면 무엇을 살펴보면 좋을까?") };
            return new[] {
                new NatureChatSuggestion("더 자세히 알아보기", "방금 답변한 주제의 이유와 원리를 쉬운 예시와 함께 더 자세히 알려줘."),
                new NatureChatSuggestion("직접 살펴보기", "방금 이야기한 내용을 주변 자연에서 관찰하거나 비교하는 방법을 알려줘.") };
        }
        if (c.Plant != null) return new[] {
            new NatureChatSuggestion("어떤 특징이 있어?", c.Plant + "는 어떤 특징이 있어?"),
            new NatureChatSuggestion("계절마다 어떨까?", c.Plant + "는 계절에 따라 어떤 모습으로 달라져?") };
        if (c.Entry == NatureChatEntry.NotFound || c.Entry == NatureChatEntry.Error) return new[] {
            new NatureChatSuggestion("잘 찍는 방법", "꽃이나 잎을 사진에 어떻게 담으면 식물을 확인하기 쉬울까?"),
            new NatureChatSuggestion("햇빛은 왜 필요해?", "식물은 왜 햇빛이 필요해?") };
        return new[] {
            new NatureChatSuggestion("꽃은 왜 필까?", "식물은 왜 꽃을 피우는 거야?"),
            new NatureChatSuggestion("햇빛은 왜 필요해?", "식물은 왜 햇빛이 필요해?") };
    }

    public static NatureChatIntent Classify(string question, bool hasPreviousAnswer)
    {
        string q = (question ?? "").Trim().Replace(" ", "").TrimEnd('?', '!', '.', '？');
        bool explicitDepth = q.Contains("자세히") || q.Contains("원리") || q.Contains("더알려") || q.Contains("예시") || q.Contains("과정");
        bool simplify = q.Contains("어려워") || q.Contains("짧게") || q.Contains("간단히") || (q.Contains("쉽게") && !explicitDepth);
        if (simplify) return NatureChatIntent.Simplify;
        bool reference = q == "왜" || q == "왜그래" || q == "왜그런거야" || q == "더자세히" || q == "더알려줘";
        if (reference) return hasPreviousAnswer ? NatureChatIntent.Deepen : NatureChatIntent.Clarify;
        if (q.Contains("관찰") || q.Contains("찾았어") || q.Contains("안보여") || q.Contains("비교")) return NatureChatIntent.Observe;
        if (explicitDepth) return NatureChatIntent.Deepen;
        return NatureChatIntent.Explain;
    }

    public static string Instructions(NatureChatSession context, string question)
    {
        var intent = Classify(question, context != null && context.LastAnswer != null);
        string rule = "초등학생이 큰 글자로 읽는 답변이야. 답부터 말하고 쉬운 이유를 하나 덧붙여. " +
            "기본 답변은 2~3문장, 약 100~180자를 목표로 하고 새로운 개념을 한꺼번에 늘어놓지 마. 더 짧아도 뜻이 충분하면 늘리지 마. " +
            "새 용어는 바로 쉬운 말로 풀어줘. 인사·발견 축하·이미 했던 설명을 반복하지 마. " +
            "현재 질문의 요구를 충족하고 설명을 일부러 끊어 추가 버튼을 누르도록 강요하지 마. 선택한 식물과 다른 자연 주제 질문에도 답하되 선택 식물을 임의로 바꾸지 마. " +
            "사진이 없으면 본 것처럼 말하지 말고 사진으로 알 수 없는 사실·날짜·저장 여부는 지어내지 마. 관찰·퀴즈는 강요하지 마. ";
        if (context == null || context.Plant == null) rule += "현재 특정 식물의 종은 확인되지 않았으니 종을 단정하지 마. ";
        else if (context.Entry == NatureChatEntry.Candidate) rule += "현재 식물명은 잠정 후보야. 확정됐다고 말하지 마. ";
        if (intent == NatureChatIntent.Clarify) rule += "무엇을 가리키는지 알 수 있는 이전 대화가 없으므로 먼저 어떤 것이 궁금한지 짧게 확인해. ";
        else if (intent == NatureChatIntent.Simplify) rule += "쉽거나 짧은 재설명을 원해. 직전 주제를 가리키면 그 문맥을 유지하고 1~2문장으로 풀어줘. 새 질문 대상을 명시했다면 그 대상을 우선하고, 가리킬 문맥도 대상도 없으면 짧게 확인해. ";
        else if (intent == NatureChatIntent.Deepen) rule += "이번 심화 답변은 기본 분량 대신 3~5문장, 약 200~320자와 짧은 문단 2개 이내를 목표로 해. 문단 사이는 빈 줄로 구분해. 직전 주제의 원리와 쉬운 예시 하나를 설명하되 명시한 새 주제를 우선해. ";
        else if (intent == NatureChatIntent.Observe) rule += "아이가 말한 관찰 결과를 받아 이유나 차이를 설명하고 필요한 경우 관찰 제안을 선택사항으로 하나만 해. ";
        return rule;
    }

    public static string Escape(string value)
    {
        var b = new System.Text.StringBuilder();
        foreach (char ch in value ?? "")
        {
            if (ch == '"') b.Append("\\\"");
            else if (ch == '\\') b.Append("\\\\");
            else if (ch < 32) b.Append("\\u").Append(((int)ch).ToString("x4"));
            else b.Append(ch);
        }
        return b.ToString();
    }

    public static string HistoryJson(List<GeminiChatMessage> messages, string currentQuestion)
    {
        var turns = new List<GeminiChatMessage>();
        for (int i = Math.Max(0, messages.Count - 8); i < messages.Count; i++)
        {
            var m = messages[i];
            if (m == null || string.IsNullOrWhiteSpace(m.text) || (m.role != "user" && m.role != "model")) continue;
            if (i == messages.Count - 1 && m.role == "user" && m.text == currentQuestion) continue;
            if (turns.Count == 0 && m.role == "model") continue;
            if (turns.Count > 0 && turns[turns.Count - 1].role == m.role) turns[turns.Count - 1].text += "\n\n" + m.text;
            else turns.Add(new GeminiChatMessage(m.role, m.text));
        }
        var json = new List<string>();
        foreach (var m in turns) json.Add("{\"role\":\"" + m.role + "\",\"parts\":[{\"text\":\"" + Escape(m.text) + "\"}]}");
        return json.Count == 0 ? "" : string.Join(",", json) + ",";
    }
}

/// <summary>One conversation belongs to one observation/selected plant, not to one screen visit.</summary>
public sealed class NatureChatSession
{
    public int Version { get; private set; }
    public bool Initialized { get; private set; }
    public int ObservationId { get; private set; }
    public ObservationSource Source { get; private set; }
    public string Plant { get; private set; }
    public NatureChatEntry Entry { get; private set; }
    public bool Greeted { get; private set; }
    public string LastQuestion { get; private set; }
    public string LastAnswer { get; private set; }
    public string LastAnsweredQuestion { get; private set; }
    public NatureChatIntent Intent { get; private set; }

    public bool Synchronize(int id, ObservationSource source, ObservationOutcome outcome, string selectedPlant)
    {
        string plant = outcome == ObservationOutcome.NotFound || outcome == ObservationOutcome.Error ||
            outcome == ObservationOutcome.Analyzing ? null : PlantCatalog.Normalize(selectedPlant);
        bool changed = !Initialized || ObservationId != id || Source != source || Plant != plant;
        if (changed)
        {
            Version++; Greeted = false; LastQuestion = LastAnswer = LastAnsweredQuestion = null; Intent = NatureChatIntent.Explain;
        }
        Initialized = true; ObservationId = id; Source = source; Plant = plant;
        Entry = outcome == ObservationOutcome.Error ? NatureChatEntry.Error :
            outcome == ObservationOutcome.NotFound ? NatureChatEntry.NotFound :
            outcome == ObservationOutcome.Analyzing ? NatureChatEntry.Analyzing :
            outcome == ObservationOutcome.Candidate ? NatureChatEntry.Candidate :
            source == ObservationSource.Saved && plant != null ? NatureChatEntry.Saved :
            outcome == ObservationOutcome.Recognized && plant != null ? NatureChatEntry.Recognized : NatureChatEntry.General;
        return changed;
    }
    public void MarkGreeted() { Greeted = true; }
    public void RecordQuestion(string question, NatureChatIntent intent)
    { LastQuestion = question?.Trim(); Intent = intent; }
    public void RecordAnswer(string answer) { if (!string.IsNullOrWhiteSpace(answer)) { LastAnswer = answer.Trim(); LastAnsweredQuestion = LastQuestion; } }
    public bool Accepts(int version, int observationId) => Initialized && Version == version && ObservationId == observationId;
    public void Reset()
    { Version++; Initialized = false; Greeted = false; LastQuestion = LastAnswer = LastAnsweredQuestion = null; Plant = null; }
}

public readonly struct NatureChatLayout
{
    public const float BodySize = 40;
    public readonly float Lift, RecommendationHeight, ScrollBottom;
    public readonly bool StackRecommendations;
    private NatureChatLayout(float lift, bool stack)
    { Lift = lift; StackRecommendations = stack; RecommendationHeight = stack ? 172 : 80; ScrollBottom = lift + 220 + RecommendationHeight; }
    public static NatureChatLayout Measure(float width, float height, float keyboard)
    {
        width = float.IsNaN(width) || float.IsInfinity(width) ? 1080 : Math.Max(1, width);
        height = float.IsNaN(height) || float.IsInfinity(height) ? 1920 : Math.Max(1, height);
        keyboard = float.IsNaN(keyboard) || float.IsInfinity(keyboard) ? 0 : Math.Max(0, keyboard);
        bool stack = width < 820;
        float controls = 220 + (stack ? 172 : 80);
        return new NatureChatLayout(Math.Min(keyboard, Math.Max(0, height - 325 - controls - 120)), stack);
    }
    public static bool FollowNewMessage(bool userSubmitted, float normalizedPosition) => userSubmitted || normalizedPosition <= .05f;
    public static void SplitMessage(string message, out string author, out string body, out bool user)
    {
        string value = message ?? string.Empty;
        const string userPrefix = "<color=#1B5E20><b>[나]</b></color> ";
        if (value.StartsWith(userPrefix, StringComparison.Ordinal)) value = "[나] " + value.Substring(userPrefix.Length);
        author = "자연 친구"; body = value; user = value.StartsWith("[나]", StringComparison.Ordinal);
        int end = value.IndexOf(']');
        if (value.StartsWith("[", StringComparison.Ordinal) && end > 0 && end < 24)
        { author = value.Substring(1, end - 1); body = value.Substring(end + 1).TrimStart(); }
    }
}

public sealed class NatureNavigation
{
    private readonly Stack<NatureScreen> history = new Stack<NatureScreen>();
    public NatureScreen Current { get; private set; } = NatureScreen.Title;
    public void Root(NatureScreen screen) { history.Clear(); Current = screen; }
    public void Open(NatureScreen screen) { if (Current == NatureScreen.Title || screen == Current) return; history.Push(Current); Current = screen; }
    public void Back() { if (Current != NatureScreen.Title) Current = history.Count > 0 ? history.Pop() : NatureScreen.MainExplore; }
    public static bool IsChild(NatureScreen screen) => screen == NatureScreen.Chat || screen == NatureScreen.Detail;
}

public static class ExplorerProgress
{
    public static int Count(IEnumerable<PlantSaveEntry> entries)
    {
        int count = 0; if (entries != null) foreach (var entry in entries) if (entry != null && entry.isFilled) count++;
        return Math.Min(PlantDictionaryConfig.MaxCardSlots, count);
    }
    public static string Title(int count) => count >= 4 ? "자연 탐험 대장" : count >= 2 ? "초록 탐험가" : "새싹 탐험가";
    public static int Remaining(int count) => Math.Max(0, PlantDictionaryConfig.MaxCardSlots - count);
    public static int Percent(int count) => Math.Max(0, Math.Min(100, count * 100 / PlantDictionaryConfig.MaxCardSlots));
    public static string Next(int count) => count >= 4 ? "이번 도감을 모두 채웠어요!" : $"다음 칭호까지 {Math.Max(0, (count < 2 ? 2 : 4) - count)}종 남았어요";
}

public sealed class NatureQuestionGate
{
    private string last = "";
    private float time = -10;
    public bool TrySubmit(string value, bool speech, bool listening, bool pending, float now)
    {
        if (string.IsNullOrWhiteSpace(value) || pending || (listening && !speech)) return false;
        string text = value.Trim();
        if (text == last && now - time < 2f) return false;
        last = text; time = now; return true;
    }
    public void Reset() { last = ""; time = -10; }
    public static bool AcceptSpeech(bool listening, int callback, int session, int currentScreen, int sourceScreen) =>
        listening && callback == session && currentScreen == sourceScreen;
}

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

public static class NatureRecordPolicy
{
    public static ObservationSaveState BeforeWrite(bool available, bool exists, int filled) => !available ? ObservationSaveState.Failed :
        exists ? ObservationSaveState.AlreadySaved : filled >= PlantDictionaryConfig.MaxCardSlots ? ObservationSaveState.Full : ObservationSaveState.None;
}

public static class NatureDetailPresentation
{
    public static string Text(string value) => string.IsNullOrWhiteSpace(value) ? "아직 준비된 정보가 없어요." : value;
    public static string Speech(PlantSaveEntry entry) => entry == null ? "" : entry.plantName + ". " + Text(entry.description) + " " + Text(entry.ecologyInfo);
    public static PlantSaveEntry From(PlantSaveEntry entry)
    {
        if (entry == null) return null;
        return new PlantSaveEntry { plantName = Text(entry.plantName), scientificName = Text(entry.scientificName),
            description = Text(entry.description), ecologyInfo = Text(entry.ecologyInfo), bloomSeason = Text(entry.bloomSeason),
            springInfo = Text(entry.springInfo), summerInfo = Text(entry.summerInfo), autumnInfo = Text(entry.autumnInfo), winterInfo = Text(entry.winterInfo),
            capturedPhotoBase64 = entry.capturedPhotoBase64, discoveredDate = entry.discoveredDate, isFilled = entry.isFilled, slotIndex = entry.slotIndex };
    }
}

/// <summary>Screen coordinates, independent of Camera/TMP so bounds can be tested off-device.</summary>
public static class NatureBubbleLayout
{
    public static bool Place(float x, float y, float width, float height, float left, float bottom,
        float right, float top, out float px, out float py)
    {
        px = py = 0;
        if (float.IsNaN(x) || float.IsNaN(y) || float.IsInfinity(x) || float.IsInfinity(y)) return false;
        if (width <= 0 || height <= 0 || right - left < width || top - bottom < height) return false;
        px = Math.Max(left + width / 2, Math.Min(right - width / 2, x));
        float above = y + 38 + height / 2;
        py = above + height / 2 <= top ? above : y - 38 - height / 2;
        py = Math.Max(bottom + height / 2, Math.Min(top - height / 2, py));
        return true;
    }
}

/// <summary>One safe-area coordinate system for the camera controls and result card.</summary>
public readonly struct NatureExploreLayout
{
    public const float Margin = 24, Gap = 20, DockHeight = 176, ReopenHeight = 72;
    public const float ResultBottom = Margin + DockHeight + Gap;
    public readonly float Width, CardHeight;
    private NatureExploreLayout(float width, float height) { Width = width; CardHeight = height; }
    public static NatureExploreLayout Measure(float safeWidth, float safeHeight, float contentHeight)
    {
        if(float.IsNaN(safeWidth)||float.IsInfinity(safeWidth))safeWidth=1080;
        if(float.IsNaN(safeHeight)||float.IsInfinity(safeHeight))safeHeight=1920;
        if(float.IsNaN(contentHeight)||float.IsInfinity(contentHeight))contentHeight=160;
        float width = Math.Max(0, Math.Min(1040, safeWidth - Margin * 2));
        float available = Math.Max(0, safeHeight - ResultBottom - Margin);
        float limit = Math.Min(available, Math.Min(360, Math.Max(240, safeHeight * .22f)));
        return new NatureExploreLayout(width, Math.Min(limit, Math.Max(160, contentHeight)));
    }
    public float BubbleBottom(bool cardOpen) => ResultBottom + (cardOpen ? CardHeight : ReopenHeight) + Gap;
}

public static class NatureExplorePresentation
{
    public static string Status(ObservationSession session)
    {
        if (!string.IsNullOrEmpty(session.Notice)) return session.Notice;
        if (session.Outcome == ObservationOutcome.NotFound) return "촬영 버튼으로 다시 살펴봐요.";
        if (session.Outcome == ObservationOutcome.Analyzing || session.DescriptionPending) return "꽃과 잎의 정보를 확인하고 있어요…";
        if (session.Outcome == ObservationOutcome.Error) return "촬영 버튼으로 다시 시작할 수 있어요.";
        return "자세히 보거나 아래에서 궁금한 것을 질문해 보세요.";
    }
}

public static class NatureCharacterLayout
{
    public static float Scale(float distance, float fov, float safeFraction)
    {
        if (float.IsNaN(distance) || float.IsInfinity(distance) || distance <= 0) return 0;
        if(float.IsNaN(fov)||float.IsInfinity(fov))fov=60;
        if(float.IsNaN(safeFraction)||float.IsInfinity(safeFraction))safeFraction=1;
        fov = Math.Max(20,Math.Min(120,fov)); safeFraction=Math.Max(.1f,Math.Min(1,safeFraction));
        float projected = (float)(2 * distance * Math.Tan(fov*Math.PI/360) * .18 * safeFraction / .15);
        return Math.Min(Math.Max(.05f,Math.Min(.18f,distance*.095f))/.18f,projected);
    }
    public static bool Place(float center,float bottom,float width,float height,float left,float low,float right,float top,out float x,out float y)
    {
        x=center;y=bottom;
        if(width<=0||height<=0||width>right-left||height>top-low)return false;
        x=Math.Max(left+width/2,Math.Min(right-width/2,center));
        y=Math.Max(low,Math.Min(top-height,bottom));return true;
    }
}

public enum CharacterReaction { None, Appear, Wave, Nod, Celebrate, Encourage, FailShake }

internal readonly struct NatureWorldPose
{
    public readonly float X, Y, Degrees, ScaleX, ScaleY;
    public NatureWorldPose(float x = 0f, float y = 0f, float degrees = 0f, float scaleX = 1f, float scaleY = 1f)
    {
        X = x; Y = y; Degrees = degrees; ScaleX = scaleX; ScaleY = scaleY;
    }
}

/// <summary>One-shot poses and their screen clearance, measured in the world canvas's units.</summary>
internal static class NatureWorldReaction
{
    public const float PortraitWidth = 180f, PortraitHeight = 200f;
    public const float ReservedWidth = 250f, ReservedTop = 252f, ReservedBelow = 12f;
    public static readonly NatureWorldPose Rest = new NatureWorldPose(0f);

    private readonly struct Key
    {
        public readonly float Time;
        public readonly NatureWorldPose Pose;
        public Key(float time, float x = 0f, float y = 0f, float degrees = 0f, float scaleX = 1f, float scaleY = 1f)
        {
            Time = time;
            Pose = new NatureWorldPose(x, y, degrees, scaleX, scaleY);
        }
    }

    private static readonly Key[] Appearance =
    {
        new Key(0f, scaleX: .45f, scaleY: .45f),
        new Key(.27f, scaleX: 1.07f, scaleY: 1.07f),
        new Key(.42f)
    };

    private static readonly Key[] Celebration =
    {
        new Key(0f),
        new Key(.10f, scaleX: 1.08f, scaleY: .91f),
        new Key(.26f, y: 24f, degrees: -4f, scaleX: .94f, scaleY: 1.09f),
        new Key(.44f, scaleX: 1.07f, scaleY: .92f),
        new Key(.61f, y: 17f, degrees: 3f, scaleX: .96f, scaleY: 1.06f),
        new Key(.77f, scaleX: 1.04f, scaleY: .96f),
        new Key(.94f)
    };

    private static readonly Key[] Search =
    {
        new Key(0f),
        new Key(.22f, x: -8f, y: 2f, degrees: 6f),
        new Key(.34f, x: -8f, y: 2f, degrees: 6f),
        new Key(.59f, x: 8f, y: 2f, degrees: -6f),
        new Key(.73f, x: 8f, y: 2f, degrees: -6f),
        new Key(.89f, y: -10f, scaleX: 1.035f, scaleY: .95f),
        new Key(1.08f)
    };

    private static Key[] Keys(CharacterReaction reaction) => reaction switch
    {
        CharacterReaction.Appear => Appearance,
        CharacterReaction.Celebrate => Celebration,
        CharacterReaction.FailShake => Search,
        _ => null
    };

    public static float Duration(CharacterReaction reaction)
    {
        var keys = Keys(reaction);
        return keys != null ? keys[keys.Length - 1].Time : reaction == CharacterReaction.None ? 0f : .85f;
    }

    public static float EffectCue(CharacterReaction reaction) => reaction switch
    {
        CharacterReaction.Celebrate => .34f, // Star emission has a 0.10s lead-in before the first landing.
        CharacterReaction.FailShake => .22f,
        _ => 0f
    };

    public static NatureWorldPose Sample(CharacterReaction reaction, float seconds)
    {
        var keys = Keys(reaction);
        float duration = Duration(reaction);
        if (seconds >= duration || float.IsNaN(seconds)) return Rest;
        seconds = Math.Max(0f, seconds);
        if (keys == null)
        {
            float t = seconds / duration;
            if (reaction == CharacterReaction.Nod)
                return new NatureWorldPose(y: -10f * Math.Abs((float)Math.Sin(t * Math.PI * 2)));
            if (reaction == CharacterReaction.Encourage)
            {
                float scale = 1f + .0525f * (float)Math.Sin(t * Math.PI);
                return new NatureWorldPose(scaleX: scale, scaleY: scale);
            }
            return new NatureWorldPose(degrees: 6f * (float)Math.Sin(t * Math.PI * 4));
        }

        for (int i = 1; i < keys.Length; i++)
        {
            if (seconds > keys[i].Time) continue;
            Key from = keys[i - 1], to = keys[i];
            float t = (seconds - from.Time) / (to.Time - from.Time);
            t = t * t * (3f - 2f * t);
            return new NatureWorldPose(
                Mix(from.Pose.X, to.Pose.X, t), Mix(from.Pose.Y, to.Pose.Y, t),
                Mix(from.Pose.Degrees, to.Pose.Degrees, t),
                Mix(from.Pose.ScaleX, to.Pose.ScaleX, t), Mix(from.Pose.ScaleY, to.Pose.ScaleY, t));
        }
        return Rest;
    }

    private static float Mix(float a, float b, float t) => a + (b - a) * t;
}

public enum CharacterEffect { None, Thinking, Listening, Celebrate, Encourage, NotFound, Saved }
public enum NatureEffectShape { Dot, Star, Wave, Question, Leaf }

public readonly struct NatureEffectFrame
{
    public readonly bool Visible;
    public readonly NatureEffectShape Shape;
    public readonly float X,Y,Scale,Angle,Alpha;
    public NatureEffectFrame(bool visible,NatureEffectShape shape,float x,float y,float scale,float angle,float alpha)
    {Visible=visible;Shape=shape;X=x;Y=y;Scale=scale;Angle=angle;Alpha=alpha;}
}

public static class NatureEffectPolicy
{
    public static bool Burst(CharacterEffect e)=>e==CharacterEffect.Celebrate||e==CharacterEffect.Encourage||e==CharacterEffect.NotFound||e==CharacterEffect.Saved;
    public static float Duration(CharacterEffect e)=>e==CharacterEffect.NotFound?1.6f:e==CharacterEffect.Saved?1.2f:1.4f;
    public static bool CanLoop(CharacterEffect e)=>e==CharacterEffect.Celebrate||e==CharacterEffect.NotFound;
    public static float LoopPeriod(CharacterEffect e)=>Duration(e)+.35f;
    public const float QuestionSeparation = 22f;
    public static float SymbolSize(float width,float height)
    {
        if(float.IsNaN(width)||float.IsNaN(height)||float.IsInfinity(width)||float.IsInfinity(height)||width<16||height<16)return 0;
        // The smallest area still fits the largest symbol scale and its rotated bounds.
        return Math.Min(Math.Max(20,Math.Min(36,width*.16f)),Math.Min(width,height)*.6f);
    }
    public static NatureEffectFrame Frame(CharacterEffect effect,float elapsed,int index,float width,float height)
    {
        if(float.IsNaN(elapsed)||float.IsInfinity(elapsed)||float.IsNaN(width)||float.IsNaN(height)||float.IsInfinity(width)||float.IsInfinity(height))return default;
        int count=effect==CharacterEffect.None?0:effect==CharacterEffect.Thinking||effect==CharacterEffect.Saved?3:
            effect==CharacterEffect.Listening||effect==CharacterEffect.NotFound?1:effect==CharacterEffect.Encourage?2:5;
        if(index<0||index>=count||width<16||height<16||elapsed<0)return default;
        float wave=(float)(.5+.5*Math.Sin(elapsed*5-index*.8));
        if(effect==CharacterEffect.Thinking)return Fit(width,height,NatureEffectShape.Dot,(index-1)*Math.Min(16,width*.12f),wave*4,.65f,0,.4f+wave*.6f);
        if(effect==CharacterEffect.Listening)return Fit(width,height,NatureEffectShape.Wave,width*.3f,4,1+wave*.15f,0,.7f+wave*.3f);
        float delay=effect==CharacterEffect.Celebrate?.1f+index*.025f:effect==CharacterEffect.Saved?index*.06f:0;
        float lifetime=Duration(effect)-delay;
        float t=(elapsed-delay)/lifetime;
        if(t<0||t>=1)return default;
        float fade=(float)Math.Sin(Math.PI*t);
        if (effect == CharacterEffect.NotFound)
        {
            float scale = Math.Min(1.4f, .69f * Math.Min(width, height) / SymbolSize(width, height));
            float alpha = Math.Min(1f, fade * 2.4f);
            return Fit(width, height, NatureEffectShape.Question, width * .32f,
                -height * .1f + t * height * .25f, scale, 0f, alpha);
        }
        if(effect==CharacterEffect.Saved)return Fit(width,height,NatureEffectShape.Leaf,(index-1)*width*.24f+(float)Math.Sin(t*5+index)*width*.04f,-height*.2f+t*height*.65f,.8f,(float)Math.Sin(t*5+index)*18,fade);
        return Fit(width,height,NatureEffectShape.Star,(index%2==0?-1:1)*(width*.37f+t*width*.05f),-height*.25f+index*height*.12f+t*height*.28f,.65f+fade*.3f,0,fade);
    }
    private static NatureEffectFrame Fit(float width,float height,NatureEffectShape shape,float x,float y,float scale,float angle,float alpha)
    {
        float radius=SymbolSize(width,height)*scale*.71f;
        if(radius*2>width||radius*2>height)return default;
        return new NatureEffectFrame(true,shape,Math.Max(-width/2+radius,Math.Min(width/2-radius,x)),Math.Max(-height/2+radius,Math.Min(height/2-radius,y)),scale,angle,alpha);
    }
}

public sealed class NatureEffectTimeline
{
    private CharacterEffect baseline,burst,loop;
    private float stateTime,loopTime;
    public CharacterEffect Loop=>loop;
    public float Time=>burst==CharacterEffect.None&&baseline==CharacterEffect.None&&loop!=CharacterEffect.None?loopTime:stateTime;
    public CharacterEffect Active=>burst!=CharacterEffect.None?burst:baseline!=CharacterEffect.None?baseline:loop;
    public void SetBase(CharacterEffect effect)
    {
        if(baseline==effect)return;
        baseline=effect;
        if(effect==CharacterEffect.Thinking||effect==CharacterEffect.Listening){burst=CharacterEffect.None;stateTime=0;}
        else if(burst==CharacterEffect.None)stateTime=0;
    }
    public void SetLoop(CharacterEffect effect)
    {
        if(!NatureEffectPolicy.CanLoop(effect))effect=CharacterEffect.None;
        if(loop==effect)return; // Per-frame visibility refresh must not restart the animation.
        loop=effect;loopTime=0;
    }
    public void Play(CharacterEffect effect)
    {if(NatureEffectPolicy.Burst(effect)&&effect!=loop){burst=effect;stateTime=0;}}
    public void Tick(float delta)
    {
        if(float.IsNaN(delta)||float.IsInfinity(delta)||delta<0)return;
        if(loop!=CharacterEffect.None)
        {
            float period=NatureEffectPolicy.LoopPeriod(loop);
            loopTime=(loopTime+delta%period)%period;
        }
        if(burst!=CharacterEffect.None||baseline!=CharacterEffect.None)stateTime+=delta;
        else stateTime=0;
        if(burst!=CharacterEffect.None&&stateTime>=NatureEffectPolicy.Duration(burst)){burst=CharacterEffect.None;stateTime=0;}
    }
    public void Stop(){baseline=burst=loop=CharacterEffect.None;stateTime=loopTime=0;}
}

public sealed class NatureObservationEffects
{
    public static NatureObservationEffects Shared {get;}=new NatureObservationEffects();
    private int owner=-1;
    private bool success,notFound,saved;
    public bool TryPlay(int observation,CharacterEffect effect,bool visible=true)
    {
        if(!visible||observation<0)return false;
        if(owner>=0&&observation<owner)return false;
        if(owner!=observation){owner=observation;success=notFound=saved=false;}
        if(effect==CharacterEffect.Celebrate){if(success)return false;success=true;return true;}
        if(effect==CharacterEffect.NotFound){if(notFound)return false;notFound=true;return true;}
        if(effect==CharacterEffect.Saved){if(saved)return false;saved=true;return !success;}
        return true;
    }
    public void Reset(){owner=-1;success=notFound=saved=false;}
}

/// <summary>Closing is presentation-only; late replies cannot reopen the same observation.</summary>
public sealed class NatureResultVisibility
{
    private int? dismissedObservation;
    public bool IsOpen(int observationId) => dismissedObservation != observationId;
    public void Dismiss(int observationId) => dismissedObservation = observationId;
    public void Reopen() => dismissedObservation = null;
}

public static class NatureGalleryCharacterPolicy
{
    public static bool CanShow(NatureScreen screen, ObservationSession session, bool previewVisible) =>
        screen == NatureScreen.MainExplore && previewVisible && session.Source == ObservationSource.Gallery && session.HasPlant;
}

public static class NaturePlacementPolicy
{
    public const int MaxAutomaticAttempts = 4;
    public static bool CanRetry(int owner, ObservationSession session, int attempts, float now, float next,
        float moved, float rotated) => owner == session.Id && session.CanPlace && attempts < MaxAutomaticAttempts &&
        now >= next && moved <= 0.025f && rotated <= 2f;
    public static bool CanDisplay(NatureScreen screen, bool gallery, bool valid) =>
        screen == NatureScreen.MainExplore && !gallery && valid;
    public static bool ValidPoint(float x, float y, float z) =>
        !float.IsNaN(x) && !float.IsNaN(y) && !float.IsNaN(z) &&
        !float.IsInfinity(x) && !float.IsInfinity(y) && !float.IsInfinity(z);
}
