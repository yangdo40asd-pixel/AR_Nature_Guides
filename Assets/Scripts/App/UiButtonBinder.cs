using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 앱의 모든 UI 버튼을 코드로만 연결한다.
/// Inspector Persistent onClick(SetActive 등)과 충돌하지 않도록 RemoveAllListeners 후 1회만 바인딩한다.
/// </summary>
public static class UiButtonBinder
{
    public static void BindAll()
    {
        BindNavigation();
        BindMainHud();
        BindInfoCard();
        BindVoiceAndTts();
        BindFeaturePlaceholders();
    }

    private static void BindNavigation()
    {
        Bind("Btn_Nav_Home", () => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore));
        Bind("Btn_Nav_Dictionary", () => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.Dictionary));
        Bind("Btn_Nav_Profile", () => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.TeacherProfile));
        Bind("Btn_Menu_Leaf", () => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.Dictionary));
    }

    private static void BindMainHud()
    {
        Bind("Btn_Capture_Main", () =>
        {
            if (UIManager.Instance != null)
                UIManager.Instance.OnCaptureButtonClickedPublic();
        });

        Bind("Btn_Refresh", () =>
        {
            if (UIManager.Instance != null)
                UIManager.Instance.OnRefreshButtonClickedPublic();
        });

        Bind("Btn_Gallery_Open", OpenGallery);
        Bind("Bottom_Bar_Panel", OpenGallery);

        // Week 3: FlowerAR 기능 비활성화 (캐릭터 피벗으로 대체)
        // Bind("Btn_AR", () =>
        // {
        //     if (FlowerARDisplayManager.Instance != null)
        //         FlowerARDisplayManager.Instance.ToggleARFlower();
        // });
        
        Bind("Btn_AR", () =>
        {
            if (CharacterChatController.Instance != null)
            {
                AppScreenFlow.OpenChat();
                Debug.Log($"[UI] 챗봇 버튼(Btn_AR) 클릭 → 챗봇 {(CharacterChatController.Instance.IsChatbotOpen ? "표시" : "숨김")}");
            }
        });

        GameObject btnArObj = SceneObjectFinder.Find("Btn_AR");
        if (btnArObj != null)
        {
            Image btnImg = btnArObj.GetComponent<Image>();
            if (btnImg != null)
            {
                Sprite chatbotIcon = Resources.Load<Sprite>("icon_chatbot");
                if (chatbotIcon != null)
                {
                    btnImg.sprite = chatbotIcon;
                    btnImg.preserveAspect = true;
                }
            }
        }
    }

    private static void BindInfoCard()
    {
        Bind("Btn_ClosePopup", () => AppScreenFlow.ClosePlantInfoCard());
        Bind("Close_Card_Button", () => AppScreenFlow.ClosePlantInfoCard());
    }

    private static void BindVoiceAndTts()
    {
        Bind("STT_Trigger_Button", () =>
        {
            if (STTManager.Instance != null)
                STTManager.Instance.ToggleSpeechRecognition();
        });

        Bind("Btn_Speaker", () =>
        {
            if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.PlantDetail)
                TTSManager.Instance?.Speak(NatureScreens.DetailSpeech(AppScreenFlow.SelectedDetail));
            else if (CharacterDirector.Instance != null && !string.IsNullOrWhiteSpace(CharacterDirector.Instance.LastDialogue))
                CharacterDirector.Instance.ReplayLastDialogue();
            else if (GeminiManager.Instance != null)
                GeminiManager.Instance.PlayTTS();
        });
    }

    private static void BindFeaturePlaceholders()
    {
        Bind("Btn_SeasonalChange", () => Debug.Log("[UI] 계절 변경 버튼 — 준비 중"));
        Bind("Btn_TellStory", () => Debug.Log("[UI] 이야기 들려주기 버튼 — 준비 중"));
    }

    private static void OpenGallery()
    {
        if (GalleryManager.Instance != null)
            GalleryManager.Instance.OpenGallery();
    }

    public static void Bind(string buttonName, UnityEngine.Events.UnityAction onClick)
    {
        Button button = SceneObjectFinder.FindComponent<Button>(buttonName);
        if (button == null)
        {
            Debug.LogWarning($"[UiButtonBinder] 버튼을 찾지 못했습니다: {buttonName}");
            return;
        }

        for (int i = 0; i < button.onClick.GetPersistentEventCount(); i++)
            button.onClick.SetPersistentListenerState(i, UnityEngine.Events.UnityEventCallState.Off);
        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(onClick);
    }
}
