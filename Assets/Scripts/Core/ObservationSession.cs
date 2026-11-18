using System;
using System.Collections.Generic;

public enum ObservationSource { Camera, Gallery, Saved, General }
public enum ObservationOutcome { Empty, Analyzing, Candidate, Recognized, NotFound, Error }
public enum ObservationSaveState { None, Saved, AlreadySaved, Full, Failed }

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
