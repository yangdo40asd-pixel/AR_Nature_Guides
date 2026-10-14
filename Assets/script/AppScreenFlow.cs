using UnityEngine;

/// <summary>Root tabs end an observation; detail/chat are child screens and preserve it.</summary>
public static class AppScreenFlow
{
    public enum Screen { MainExplore, Dictionary, TeacherProfile, Chat, PlantDetail }
    private static readonly NatureNavigation navigation = new NatureNavigation();
    public static Screen CurrentScreen => (Screen)navigation.Current;
    public static PlantSaveEntry SelectedDetail { get; private set; }

    public static void NavigateTo(Screen screen)
    {
        if (screen == Screen.Chat) { OpenChat(); return; }
        if (screen == Screen.PlantDetail) { OpenDetail(ObservationSession.Current.Detail); return; }
        PrepareScreenTransition(screen);
        navigation.Root((NatureScreen)screen);
        SelectedDetail = null;
        RefreshOverlayUi();
    }
    public static void ShowMainExplore() => NavigateTo(Screen.MainExplore);
    public static void ShowDictionary() => NavigateTo(Screen.Dictionary);
    public static void ShowTeacherProfile() => NavigateTo(Screen.TeacherProfile);

    public static void OpenDetail(PlantSaveEntry entry)
    {
        if (entry == null) return;
        PauseInput();
        if (CurrentScreen == Screen.Dictionary)
        {
            GeminiManager.Instance?.CancelPendingConversationRequests();
            CharacterDirector.Instance?.ResetToExplorer();
            PlantContext.SelectNamedPlant(entry.plantName, entry.capturedPhotoBase64);
            int id = ObservationSession.Current.Begin(ObservationSource.Saved);
            ObservationSession.Current.Resolve(id, entry);
            ObservationSession.Current.SetSaved(ObservationSaveState.AlreadySaved);
            CharacterChatController.Instance?.Clear();
        }
        SelectedDetail = entry;
        navigation.Open(NatureScreen.Detail);
        RefreshOverlayUi();
    }
    public static void OpenChat()
    {
        PauseInput();
        navigation.Open(NatureScreen.Chat);
        RefreshOverlayUi();
    }
    public static void GoBack()
    {
        PauseInput();
        navigation.Back();
        if (CurrentScreen == Screen.Dictionary)
        {
            GeminiManager.Instance?.CancelPendingConversationRequests();
            CharacterDirector.Instance?.ResetToExplorer();
            PlantContext.Clear();
            ObservationSession.Current.End();
            SelectedDetail = null;
        }
        RefreshOverlayUi();
    }
    public static void ClosePlantInfoCard() => GoBack();

    private static void PauseInput()
    {
        STTManager.Instance?.StopSpeechRecognition();
        CharacterDirector.Instance?.PauseSpeech();
        TTSManager.Instance?.Stop();
    }
    private static void PrepareScreenTransition(Screen destination)
    {
        PauseInput();
        GeminiManager.Instance?.CancelPendingConversationRequests();
        GeminiManager.Instance?.ResetSeasonalImages();
        CharacterDirector.Instance?.ResetToExplorer();
        foreach (var visualizer in Object.FindObjectsByType<YOLOVisualizer>())
            visualizer.ClearObservationVisuals();
        ARPlacementController.Instance?.ResetPlacement();
        ARFrameProvider.Instance?.ResumeCamera();
        PlantContext.Clear(true);
        ObservationSession.Current.End();
        CharacterChatController.Instance?.Clear();
    }
    public static void RefreshOverlayUi()
    {
        // Legacy scene objects remain serialized for recovery but no longer own full-screen pages.
        foreach (string name in new[] { "Plant_Dictionary_Panel", "Plant_Info_Card_Panel", "Panel_Bottom_Nav" })
        {
            var old = SceneObjectFinder.Find(name);
            if (old != null) old.SetActive(false);
        }
        TeacherProfilePanelManager.Instance?.Hide();
        MainScreenHudController.SetHudVisible(CurrentScreen == Screen.MainExplore);
        QuickPlantAskManager.Instance?.SetButtonsVisible(false);
        GalleryManager.Instance?.SetPreviewVisible(CurrentScreen == Screen.MainExplore);
        NatureScreens.Ensure().Show(CurrentScreen);
        CharacterChatController.Instance?.RefreshVisibility();
        CharacterARPresenter.Instance?.RefreshVisibility();
    }
}
