// Limited checkpoint tests: real production logic only; not Unity or device execution.
internal static class RefactorChecks
{
    public static void Run()
    {
        int count = 0;
        void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException("FAIL: " + label);
            count++; Console.WriteLine("PASS [refactor-policy] " + label);
        }
        var s = new ObservationSession();
        int id = s.Begin(ObservationSource.Camera);
        Check(s.Outcome == ObservationOutcome.Analyzing && !s.CanPlace, "analysis starts without placement");
        s.Detect("민들레", .4f);
        Check(s.HasPlant && s.DescriptionPending && s.CanPlace && s.Role == "Sprout", "candidate threshold and success role");
        Check(!ObservationSession.AcceptsDetection("민들레", .399f) && !ObservationSession.AcceptsDetection("민들레", float.NaN) &&
            !ObservationSession.AcceptsDetection("민들레", float.PositiveInfinity) && !ObservationSession.AcceptsDetection("unknown", 1), "invalid detections rejected");
        s.SetPlacement(true); s.Fail("network");
        Check(s.HasPlant && s.PlacementValid && !s.DescriptionPending && s.SaveState == ObservationSaveState.None, "description failure preserves observation, not saved");
        s.RetryDescription();
        Check(s.DescriptionPending && s.Notice == null, "description retry resets notice");
        var entry = new PlantSaveEntry { plantName = "장미", isFilled = true, description = "장미 설명", scientificName = "Rosa", capturedPhotoBase64 = "sample" };
        Check(s.Resolve(id, entry) && !s.PlacementValid && s.PlantName == "장미", "renamed result invalidates old pose");
        s.SetSaved(ObservationSaveState.Saved);
        Check(s.SaveNotice.Contains("저장"), "actual save result supplies notice");
        s.Begin(ObservationSource.Camera); s.Reject();
        Check(s.Role == "Detective" && s.CanPlace && !s.DescriptionPending && s.Detail == null, "no detection selects detective without detail");
        Check(!s.Resolve(id, entry), "late response from old capture rejected");
        id = s.Begin(ObservationSource.Gallery); s.Detect("장미", 1); s.Resolve(id, entry);
        Check(s.HasPlant && !s.CanPlace, "gallery recognition has no world placement");
        s.End(); Check(!s.Active && s.Detail == null && !s.PlacementValid && !s.Resolve(id, entry), "ending observation clears context");
        foreach (var origin in new[] { NatureScreen.MainExplore, NatureScreen.Dictionary })
        {
            var nav = new NatureNavigation(); nav.Root(origin); nav.Open(NatureScreen.Detail); nav.Open(NatureScreen.Chat);
            nav.Back(); bool detail = nav.Current == NatureScreen.Detail; nav.Back();
            Check(detail && nav.Current == origin, "detail/chat return path: " + origin);
        }
        var gate = new NatureQuestionGate();
        Check(!gate.TrySubmit(" ", false, false, false, 0) && !gate.TrySubmit("A", false, false, true, 0) &&
            !gate.TrySubmit("A", false, true, false, 0), "empty, pending and listening text rejected");
        Check(gate.TrySubmit("A", true, true, false, 0) && !gate.TrySubmit("A", true, false, false, 1) &&
            gate.TrySubmit("A", false, false, false, 2), "final speech accepted once with cooldown");
        Check(!NatureQuestionGate.AcceptSpeech(false, 1, 1, 3, 3) && !NatureQuestionGate.AcceptSpeech(true, 1, 2, 3, 3) &&
            !NatureQuestionGate.AcceptSpeech(true, 1, 1, 0, 3) && NatureQuestionGate.AcceptSpeech(true, 2, 2, 3, 3), "speech cancel and screen/session guards");
        Check(NatureRecordPolicy.BeforeWrite(false, false, 0) == ObservationSaveState.Failed &&
            NatureRecordPolicy.BeforeWrite(true, true, 4) == ObservationSaveState.AlreadySaved &&
            NatureRecordPolicy.BeforeWrite(true, false, 4) == ObservationSaveState.Full &&
            NatureRecordPolicy.BeforeWrite(true, false, 3) == ObservationSaveState.None, "four-slot save policy");
        Check(ExplorerProgress.Count(new[] { null, entry, new PlantSaveEntry() }) == 1 && ExplorerProgress.Count(null) == 0 &&
            ExplorerProgress.Percent(1) == 25 && ExplorerProgress.Remaining(4) == 0, "sparse records and progress");
        Check(ExplorerProgress.Title(1) != ExplorerProgress.Title(2) && ExplorerProgress.Title(3) != ExplorerProgress.Title(4), "title boundaries");
        var a = NatureDetailPresentation.From(entry);
        var b = NatureDetailPresentation.From(new PlantSaveEntry { plantName = "튤립", isFilled = true });
        Check(a.scientificName == "Rosa" && b.scientificName != "Rosa" && b.capturedPhotoBase64 == null &&
            NatureDetailPresentation.Speech(b).StartsWith("튤립"), "missing detail never reuses previous fields/photo/speech");
        int setting = 1, calls = 0;
        var preferences = new NatureVoiceSettings(() => setting, value => setting = value);
        preferences.AutoVoice = false;
        Check(!new NatureVoiceSettings(() => setting, value => setting = value).AutoVoice, "voice setting persisted in fake store");
        NatureVoiceSettings.Dispatch("A", false, false, _ => calls++);
        NatureVoiceSettings.Dispatch("B", false, true, _ => calls++);
        NatureVoiceSettings.Dispatch("C", true, false, _ => calls++);
        Check(calls == 2, "automatic off versus manual voice dispatch");
        Check(NatureBubbleLayout.Place(-500, 900, 490, 125, -520, 0, 520, 920, out float x, out float y) &&
            x >= -275 && y <= 857.5f && y >= 62.5f, "bubble clamped at screen edge");
        Check(!NatureBubbleLayout.Place(0, 0, 490, 125, 0, 0, 100, 100, out _, out _) &&
            !NatureBubbleLayout.Place(float.NaN, 0, 490, 125, 0, 0, 1080, 1920, out _, out _), "bubble hidden when bounds invalid");
        Console.WriteLine($"CHECKPOINT: {count} refactor production-logic checks passed. ID-based coverage follows separately.");
    }
}
