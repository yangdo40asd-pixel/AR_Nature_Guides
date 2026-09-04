using UnityEngine;

/// <summary>
/// 앱 화면 전환의 단일 진입점.
/// Inspector SetActive 연결 대신 모든 탭/메뉴 버튼이 여기를 거친다.
/// </summary>
public static class AppScreenFlow
{
    public enum Screen
    {
        MainExplore,
        Dictionary,
        TeacherProfile,
    }

    public static Screen CurrentScreen { get; private set; } = Screen.MainExplore;

    public static void NavigateTo(Screen screen)
    {
        switch (screen)
        {
            case Screen.MainExplore:
                ShowMainExplore();
                break;
            case Screen.Dictionary:
                ShowDictionary();
                break;
            case Screen.TeacherProfile:
                ShowTeacherProfile();
                break;
        }
    }

    public static void ShowMainExplore()
    {
        CurrentScreen = Screen.MainExplore;

        HideTeacherProfile();
        SetDictionaryActive(false);
        SetInfoCardActive(false);

        PlantContext.Clear(true);
        MainScreenHudController.RestoreAfterOverlay();
        MainScreenHudController.EnforceAlwaysInactivePanels();
        RefreshQuickAskButtons();
        RefreshOverlayUi();
        UiButtonBinder.BindAll();

        // Week 3: 캐릭터 시스템 가시성 갱신
        RefreshWeek3CharacterSystem();

        if (UIManager.Instance != null)
            UIManager.Instance.SetUIState(UIManager.AppState.Idle);

        Debug.Log("[AppScreenFlow] 메인 탐험 화면");
    }

    public static void ShowDictionary()
    {
        CurrentScreen = Screen.Dictionary;

        HideTeacherProfile();
        SetDictionaryActive(true);
        SetInfoCardActive(false);

        PlantContext.Clear(true);
        RefreshDictionaryData();
        MainScreenHudController.HideForOverlay();
        HideQuickAskButtons();
        MainScreenHudController.EnforceAlwaysInactivePanels();
        RefreshOverlayUi();

        // Week 3: 캐릭터 시스템 가시성 갱신
        RefreshWeek3CharacterSystem();

        Debug.Log("[AppScreenFlow] 도감 화면");
    }

    public static void ShowTeacherProfile()
    {
        CurrentScreen = Screen.TeacherProfile;

        if (TeacherProfilePanelManager.Instance == null)
        {
            Debug.LogError("[AppScreenFlow] TeacherProfilePanelManager가 없습니다. Play 모드에서 DemoFeatureBootstrap이 붙었는지 확인하세요.");
            return;
        }

        TeacherProfilePanelManager.Instance.Show();
        RefreshOverlayUi();
        RefreshWeek3CharacterSystem();

        Debug.Log("[AppScreenFlow] 선생님 프로필 화면");
    }

    public static void ClosePlantInfoCard()
    {
        SetInfoCardActive(false);

        switch (CurrentScreen)
        {
            case Screen.Dictionary:
                SetDictionaryActive(true);
                MainScreenHudController.HideForOverlay();
                HideQuickAskButtons();
                break;

            case Screen.MainExplore:
                MainScreenHudController.RestoreAfterOverlay();
                RefreshQuickAskButtons();
                break;

            case Screen.TeacherProfile:
                if (TeacherProfilePanelManager.Instance != null)
                    TeacherProfilePanelManager.Instance.Show();
                break;
        }

        if (GeminiManager.Instance != null)
            GeminiManager.Instance.ResetSeasonalImages();

        PlantContext.Clear();
        MainScreenHudController.EnforceAlwaysInactivePanels();
        RefreshOverlayUi();

        Debug.Log($"[AppScreenFlow] 식물 상세 카드 닫기 → 복귀 화면: {CurrentScreen}");
    }

    private static void HideTeacherProfile()
    {
        if (TeacherProfilePanelManager.Instance != null)
            TeacherProfilePanelManager.Instance.Hide();
    }

    private static void SetDictionaryActive(bool active)
    {
        GameObject dictionary = SceneObjectFinder.Find("Plant_Dictionary_Panel");
        if (dictionary != null)
            dictionary.SetActive(active);
    }

    private static void SetInfoCardActive(bool active)
    {
        GameObject infoCard = SceneObjectFinder.Find("Plant_Info_Card_Panel");
        if (infoCard != null)
            infoCard.SetActive(active);
    }

    private static void RefreshDictionaryData()
    {
        GameObject dictionary = SceneObjectFinder.Find("Plant_Dictionary_Panel");
        if (dictionary == null)
            return;

        PlantDictionaryUI dictUI = dictionary.GetComponent<PlantDictionaryUI>();
        if (dictUI != null)
            dictUI.RefreshDictionary();
    }

    public static void RefreshOverlayUi()
    {
        if (BottomNavVisibilityManager.Instance != null)
            BottomNavVisibilityManager.Instance.RefreshVisibility();

        if (QuickPlantAskManager.Instance != null)
            QuickPlantAskManager.Instance.RefreshVisibility();
    }

    private static void HideQuickAskButtons()
    {
        if (QuickPlantAskManager.Instance != null)
            QuickPlantAskManager.Instance.SetButtonsVisible(false);
    }

    private static void RefreshQuickAskButtons()
    {
        if (QuickPlantAskManager.Instance != null)
            QuickPlantAskManager.Instance.RefreshVisibility();
    }

    private static void RefreshWeek3CharacterSystem()
    {
        if (CharacterDirector.Instance != null)
            CharacterDirector.Instance.ResetForHome();

        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.RefreshVisibility();

        if (CharacterARPresenter.Instance != null)
            CharacterARPresenter.Instance.RefreshVisibility();
    }
}