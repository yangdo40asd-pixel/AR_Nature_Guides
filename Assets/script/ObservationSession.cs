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
    public const float Margin = 24, Gap = 24, DockHeight = 200, ReopenHeight = 80;
    public const float ResultBottom = Margin + DockHeight + Gap;
    public readonly float Width, CardHeight;
    private NatureExploreLayout(float width, float height) { Width = width; CardHeight = height; }
    public static NatureExploreLayout Measure(float safeWidth, float safeHeight, float contentHeight)
    {
        float width = Math.Max(0, Math.Min(1040, safeWidth - Margin * 2));
        float available = Math.Max(0, safeHeight - ResultBottom - Margin);
        float limit = Math.Min(available, Math.Min(520, Math.Max(320, safeHeight * .32f)));
        return new NatureExploreLayout(width, Math.Min(limit, Math.Max(180, contentHeight)));
    }
    public float BubbleBottom(bool cardOpen) => ResultBottom + (cardOpen ? CardHeight : ReopenHeight) + Gap;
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
