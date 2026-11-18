using System;

using System.Collections.Generic;


public sealed class GeminiChatMessage
{
    public string role;
    public string text;
    public GeminiChatMessage(string role, string text) { this.role = role; this.text = text; }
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
