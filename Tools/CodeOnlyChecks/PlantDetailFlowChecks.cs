using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

/// <summary>State-flow regressions use production policies; Unity lifetime links are inspected separately.</summary>
internal static class PlantDetailFlowChecks
{
    public static void Run(string root)
    {
        int count = 0;
        void Check(bool condition, string label)
        {
            if (!condition) throw new InvalidOperationException("FAIL detail flow: " + label);
            count++;
        }

        var source = new PlantSaveEntry
        {
            plantName = "장미", scientificName = "Rosa hybrida (장미과)", isFilled = true, slotIndex = 1,
            capturedPhotoBase64 = "original-photo", discoveredDate = "10.21", discoveryCount = 3,
            description = "장미 설명", springInfo = "장미 봄 정보"
        };
        var navigation = new NatureNavigation();
        navigation.Root(NatureScreen.Dictionary);
        navigation.Open(NatureScreen.Detail);
        var entry = NatureDetailPresentation.From(source);
        string rose = PlantDetailIdentity.Key(entry.plantName, entry.scientificName);
        var firstView = new PlantDetailGallerySelection();
        firstView.Bind(1, rose);
        Check(firstView.SelectedPart == PlantPhotoPart.MyPhoto &&
            firstView.Select(1, rose, PlantPhotoPart.Leaf, "rose-leaf-v1", true),
            "detail begins on original photograph and accepts a matching available reference");
        PlantPhotoPart selectedPart = firstView.SelectedPart;
        string selectedId = firstView.SelectedId;

        navigation.Open(NatureScreen.Chat);
        Check(navigation.Current == NatureScreen.Chat && entry.capturedPhotoBase64 == "original-photo" &&
            source.capturedPhotoBase64 == "original-photo" && source.discoveryCount == 3 &&
            source.discoveredDate == "10.21" && source.slotIndex == 1,
            "reference exploration and chat retain the original observation record");
        navigation.Back();
        var returnedView = new PlantDetailGallerySelection();
        returnedView.Bind(2, rose);
        Check(navigation.Current == NatureScreen.Detail &&
            returnedView.Select(2, rose, selectedPart, selectedId, true) &&
            returnedView.SelectedPart == PlantPhotoPart.Leaf && returnedView.SelectedId == "rose-leaf-v1",
            "back to the same detail can restore a matching available reference in a fresh view owner");
        Check(!returnedView.Select(1, rose, PlantPhotoPart.Flower, "late-flower", true) &&
            returnedView.SelectedPart == PlantPhotoPart.Leaf,
            "late completion from the replaced view cannot override restored selection");

        navigation.Back();
        navigation.Open(NatureScreen.Detail);
        var tulipSource = new PlantSaveEntry
        {
            plantName = "튤립", scientificName = "Tulipa", isFilled = true, capturedPhotoBase64 = "tulip-photo",
            description = "튤립 설명", springInfo = "튤립 봄 정보"
        };
        var tulip = NatureDetailPresentation.From(tulipSource);
        string tulipKey = PlantDetailIdentity.Key(tulip.plantName, tulip.scientificName);
        returnedView.Bind(3, tulipKey);
        Check(returnedView.SelectedPart == PlantPhotoPart.MyPhoto && returnedView.SelectedId == "" &&
            !returnedView.Select(2, rose, PlantPhotoPart.Leaf, "rose-leaf-v1", true) &&
            tulip.capturedPhotoBase64 == "tulip-photo" && tulip.description == "튤립 설명" &&
            tulip.springInfo == "튤립 봄 정보",
            "another plant resets photo selection and cannot inherit a previous photo or field bundle");
        Check(!returnedView.Select(3, tulipKey, PlantPhotoPart.Whole, "tulip-whole-v1", false) &&
            returnedView.SelectedPart == PlantPhotoPart.MyPhoto,
            "loading or failed references cannot replace the valid original photograph");
        Check(returnedView.Select(3, tulipKey, PlantPhotoPart.Whole, "tulip-whole-v1", true) &&
            returnedView.Select(3, tulipKey, PlantPhotoPart.MyPhoto, "", true) &&
            returnedView.SelectedId == "",
            "retry or returning to original clears reference identity without changing stored material");

        var legacy = new PlantSaveEntry { plantName = "민들레", isFilled = true };
        var legacyView = NatureDetailPresentation.From(legacy);
        Check(legacyView.capturedPhotoBase64 == null && string.IsNullOrEmpty(legacyView.discoveredDate) &&
            legacyView.plantName == "민들레" && PlantObservationPolicy.IsValid(PlantObservationPolicy.Known("민들레")),
            "older records without new material still have identity and observation guidance");
        Check(source.capturedPhotoBase64 == "original-photo" && source.discoveryCount == 3 &&
            source.discoveredDate == "10.21" && source.description == "장미 설명",
            "all detail navigation paths leave the initial discovery untouched");

        string Read(string file) => SourceFiles.Read(root, file);
        string Method(string file, string method) => CSharpSyntaxTree.ParseText(Read(file)).GetRoot()
            .DescendantNodes().OfType<MethodDeclarationSyntax>().Single(node => node.Identifier.ValueText == method).ToString();
        bool Before(string text, string first, string second) => text.IndexOf(first, StringComparison.Ordinal) >= 0 &&
            text.IndexOf(first, StringComparison.Ordinal) < text.IndexOf(second, StringComparison.Ordinal);

        string detail = Method("NatureScreens", "BuildDetail");
        Check(detail.Contains("PlantDetailGalleryView.Create") && detail.Contains("RestoreSelection") &&
            detail.Contains("ReferenceEquals") && detail.Contains("referencePhotos.Load") &&
            detail.Contains("observations.Load") && detail.Contains("AppScreenFlow.OpenChat") &&
            detail.Contains("ExplorerPreferences.SpeakManual(DetailSpeech(entry))"),
            "normal detail entry connects gallery, same-entry restoration, observation copy, chat, and manual speech");
        string back = Method("AppScreenFlow", "GoBack");
        Check(Before(back, "TryCloseDetailOverlay()", "navigation.Back()"),
            "modal back closes the overlay before modifying navigation history");
        string show = Method("NatureScreens", "Show");
        Check(Before(show, "detailGallery.Suspend()", "page.gameObject.SetActive") &&
            show.Contains("rememberedPhotoPart = detailGallery.SelectedPart") &&
            show.Contains("rememberedPhotoId = detailGallery.SelectedId") && show.Contains("rememberedDetail = null"),
            "screen transitions save view selection then cancel resources, while root screens clear restoration identity");

        string gallery = Read("PlantDetailGalleryView");
        string suspend = Method("PlantDetailGalleryView", "Suspend");
        Check(Before(suspend, "mainImage.sprite = null", "Cancel()") && suspend.Contains("ClearReferences()") &&
            suspend.Contains("PlantReferencePhotoService") && suspend.Contains("PlantObservationContentService"),
            "suspending the view clears displayed image references before canceling both owned services");
        Check(!gallery.Contains("PlayerPrefs") && !gallery.Contains("LocalDBManager") &&
            !gallery.Contains("PlantContext.") && !gallery.Contains("capturedPhotoBase64 ="),
            "display-only gallery code has no observation database or question-image write path");
        Check(Read("PlantReferencePhotoService").Contains("Current(owner)") &&
            Read("PlantObservationContentService").Contains("Current(owner)") &&
            Method("PlantReferencePhotoService", "Cancel").Contains("++generation") &&
            Method("PlantObservationContentService", "Cancel").Contains("++generation"),
            "photo and generated-copy work both reject canceled view generations");

        string pause = Method("NatureScreens", "OnApplicationPause");
        Check(pause.Contains("screen != AppScreenFlow.Screen.PlantDetail") &&
            pause.Contains("pausedDetail = AppScreenFlow.SelectedDetail") &&
            pause.Contains("detailGallery.Suspend()") && pause.Contains("ReferenceEquals(pausedDetail, AppScreenFlow.SelectedDetail)") &&
            pause.Contains("detailGallery.ResumeContent()"),
            "app pause cancels the visible detail and resumes only the same selected entry");
        string resume = Method("PlantDetailGalleryView", "ResumeContent");
        Check(Before(resume, "previousPart = SelectedPart", "SelectPhoto(PlantPhotoPart.MyPhoto)") &&
            Before(resume, "RestoreSelection(previousPart, previousId)", "retryReferences?.Invoke()") &&
            resume.Contains("isActiveAndEnabled"),
            "resume keeps selected reference identity while restoring a safe original and restarting owned content");
        Check(detail.Contains("referencePhotos.Load(entry, gallery.ApplyReference)") &&
            detail.Contains("observations.Load(entry, gallery.SetObservations)") &&
            detail.Contains("gallery.SetReferenceRetry") && !detail.Contains("() => referencePhotos.Load(entry, detailGallery."),
            "retry callbacks capture their own view and refresh both photos and observation content");
        string referenceCancel = Method("PlantReferencePhotoService", "Cancel");
        Check(referenceCancel.Contains("try { previous.Dispose(); } catch (Exception)") &&
            Before(referenceCancel, "++generation", "Abort()") && referenceCancel.Contains("StopCoroutine") &&
            referenceCancel.Contains("sprites.Clear()"),
            "native disposal errors cannot skip coroutine cancellation and reference-asset cleanup");

        Console.WriteLine($"PLANT DETAIL FLOW RESULT: {count} production state-flow and static integration checks passed. No Unity/device execution.");
    }
}
