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
        AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
    }

    public void OnCaptureButtonClickedPublic() => OnCaptureButtonClicked();

    public void OnRefreshButtonClickedPublic() => OnRefreshButtonClicked();

    public void SetUIState(AppState state)
    {
        if (TeacherProfilePanelManager.IsVisible)
            return;

        if (statusMessageText != null) statusMessageText.text = string.Empty;

        switch (state)
        {
            case AppState.Idle:
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(true);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);
                break;

            case AppState.Listening:
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);

                GameObject bottomNotice = SceneObjectFinder.Find("Bottom_Notice_Panel");
                if (bottomNotice != null) bottomNotice.SetActive(false);

                string listeningMessage = "주변 식물에 대해 자유롭게 질문해 보세요...\n<color=#FF5555>● 녹음 중</color>";

                if (PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물")
                {
                    listeningMessage = $"<color=#55FF55>{PlantContext.CurrentPlantName}</color> 에 대해 질문해 보세요!\n" +
                                       "<color=#FF5555>● 녹음 중</color>";
                }
                else
                {
                    listeningMessage = "주변 식물이나 사진에 대해 무엇이든 질문해 보세요!\n" +
                                       "<color=#FF5555>● 녹음 중</color>";
                }

                if (statusMessageText != null) statusMessageText.text = listeningMessage;
                break;

            case AppState.Processing:
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);

                string processingMessage = "AI 선생님이 답변을 준비하고 있습니다.\n잠시만 기다려 주세요...";

                if (PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물")
                {
                    processingMessage = $"{PlantContext.CurrentPlantName}에 대해 AI 선생님이 생각 중이에요...\n잠시만 기다려 주세요...";
                }

                if (statusMessageText != null) statusMessageText.text = processingMessage;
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
        Debug.Log("[UIManager] 새로고침 버튼 클릭됨 -> 컨텍스트 초기화 및 갤러리 이미지 제거");

        if (FlowerARDisplayManager.Instance != null)
            FlowerARDisplayManager.Instance.ClearActiveModel();

        PlantContext.Clear(true);

        if (ARFrameProvider.Instance != null)
            ARFrameProvider.Instance.ResumeCamera();

        AppScreenFlow.NavigateTo(AppScreenFlow.Screen.MainExplore);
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