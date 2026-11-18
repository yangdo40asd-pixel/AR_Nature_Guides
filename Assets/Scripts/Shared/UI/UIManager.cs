using UnityEngine;
using UnityEngine.UI;
using TMPro;

[DefaultExecutionOrder(-10)]
public class UIManager : MonoBehaviour
{
    private static UIManager _instance;
    public static UIManager Instance => _instance;

    [Header("제어할 UI 패널 및 버튼")]
    [SerializeField] private GameObject voiceSearchPanel;
    [SerializeField] private GameObject statusFeedbackPanel;
    [SerializeField] private TextMeshProUGUI statusMessageText;

    public enum AppState
    {
        Idle,
        Listening,
        Processing
    }

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);

        ResolveUIReferences();
    }

    private void Start()
    {
        UiButtonBinder.BindAll();
        AppScreenFlow.InitializeForLaunch();
    }

    public void OnCaptureButtonClickedPublic() => OnCaptureButtonClicked();

    public void OnRefreshButtonClickedPublic() => OnRefreshButtonClicked();

    public void SetUIState(AppState state)
    {
        if (TeacherProfilePanelManager.IsVisible)
            return;

        if (statusMessageText != null) statusMessageText.text = string.Empty;

        // 구 UI(Status_Feedback_Panel, Voice_Search_Panel)는 캐릭터 및 챗봇으로 통합되어 영구 비활성화
        if (voiceSearchPanel != null && voiceSearchPanel.activeSelf) voiceSearchPanel.SetActive(false);
        if (statusFeedbackPanel != null && statusFeedbackPanel.activeSelf) statusFeedbackPanel.SetActive(false);

        switch (state)
        {
            case AppState.Idle:
                break;

            case AppState.Listening:
                GameObject bottomNotice = SceneObjectFinder.Find("Bottom_Notice_Panel");
                if (bottomNotice != null && bottomNotice.activeSelf) bottomNotice.SetActive(false);
                break;

            case AppState.Processing:
                break;
        }
    }

    private void OnCaptureButtonClicked()
    {
        Debug.Log("[UIManager] 카메라 캡처 버튼 클릭됨.");

        if (ARFrameProvider.Instance != null)
            ARFrameProvider.Instance.CaptureCurrentFrame();

        SetUIState(AppState.Idle);
    }

    private void OnRefreshButtonClicked()
    {
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Title) return;
        Debug.Log("[UIManager] 새로고침 버튼 클릭됨 -> 컨텍스트 초기화 및 갤러리 이미지 제거");

        if (FlowerARDisplayManager.Instance != null)
            FlowerARDisplayManager.Instance.ClearActiveModel();

        PlantContext.Clear(true);

        if (ARFrameProvider.Instance != null)
            ARFrameProvider.Instance.ResumeCamera();

        CharacterDirector.Instance?.ResetToExplorer();

        AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
        AppStartupController.Instance?.RetryCamera();
    }

    public void ChangeTabToHome() => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);

    public void ChangeTabToDictionary() => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.Dictionary);

    public void OnProfileButtonClicked() => AppScreenFlow.NavigateTo(AppScreenFlow.Screen.TeacherProfile);

    private void ResolveUIReferences()
    {
        if (statusFeedbackPanel == null)
        {
            GameObject panelObj = SceneObjectFinder.Find("Status_Feedback_Panel");
            if (panelObj != null)
                statusFeedbackPanel = panelObj;
        }

        if (statusFeedbackPanel != null)
            statusFeedbackPanel.SetActive(false);

        if (statusMessageText == null)
        {
            GameObject textObj = SceneObjectFinder.Find("Status_Message_Text");
            if (textObj != null)
                statusMessageText = textObj.GetComponent<TextMeshProUGUI>();
        }

        if (statusMessageText == null && statusFeedbackPanel != null)
            statusMessageText = statusFeedbackPanel.GetComponentInChildren<TextMeshProUGUI>(true);

        if (voiceSearchPanel == null)
        {
            GameObject voiceObj = SceneObjectFinder.Find("Voice_Search_Panel");
            if (voiceObj != null)
                voiceSearchPanel = voiceObj;
        }

        if (voiceSearchPanel != null)
        {
            voiceSearchPanel.SetActive(false);
            Image panelImage = voiceSearchPanel.GetComponent<Image>();
            if (panelImage != null)
                panelImage.raycastTarget = false;
        }
    }

    public void UpdateListeningText(string partialText)
    {
        if (statusMessageText != null)
        {
            statusMessageText.text = "주변 식물이나 사진에 대해 무엇이든 질문해 보세요!\n" +
                                     "<color=#FF5555>● 녹음 중...</color>\n\n" +
                                     $"<color=#FFFF00>\"{partialText}\"</color>";
        }
    }
}
