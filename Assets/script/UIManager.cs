using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UIManager : MonoBehaviour
{
    private static UIManager _instance;
    public static UIManager Instance => _instance;

    [Header("제어할 UI 패널 및 버튼")]
    [SerializeField] private GameObject voiceSearchPanel;
    [SerializeField] private GameObject statusFeedbackPanel;
    [SerializeField] private TextMeshProUGUI statusMessageText;

    [Header("메인 조작 버튼 (자동 전환 방지용)")]
    [SerializeField] private Button btnCaptureMain;

    [Header("메인 네비게이션 패널 레퍼런스")]
    [SerializeField] private GameObject plantDictionaryPanel;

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
    }

    private void Start()
    {
        if (btnCaptureMain != null)
        {
            btnCaptureMain.onClick.RemoveAllListeners();
            btnCaptureMain.onClick.AddListener(OnCaptureButtonClicked);
        }

        // Btn_Refresh 버튼을 동적으로 찾아 클릭 이벤트 바인딩
        GameObject refreshObj = GameObject.Find("Btn_Refresh");
        if (refreshObj != null)
        {
            Button btnRefresh = refreshObj.GetComponent<Button>();
            if (btnRefresh != null)
            {
                btnRefresh.onClick.RemoveAllListeners();
                btnRefresh.onClick.AddListener(() =>
                {
                    Debug.Log("[UIManager] 새로고침 버튼 클릭됨 -> 컨텍스트 초기화 및 갤러리 이미지 제거");
                    PlantContext.Clear(true);
                    SetUIState(AppState.Idle);
                });
            }
        }
    }

    public void SetUIState(AppState state)
    {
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

                string listeningMessage = "주변 식물에 대해 자유롭게 질문해 보세요...\n<color=#FF5555>● 녹음 중</color>";

                // 현재 인식된 식물이 있으면 더 구체적으로 안내
                if (PlantContext.HasCurrentPlant)
                {
                    listeningMessage = $"<color=#55FF55>{PlantContext.CurrentPlantName}</color> 에 대해 질문해 보세요!\n" +
                                       "<color=#FF5555>● 녹음 중</color>";
                }
                else
                {
                    listeningMessage = "먼저 카메라로 식물을 비춰서 인식시켜 주세요!\n" +
                                       "그 다음에 질문하면 더 정확하게 답해줄 수 있어요.\n" +
                                       "<color=#FF5555>● 녹음 중</color>";
                }

                if (statusMessageText != null) statusMessageText.text = listeningMessage;
                break;

            case AppState.Processing:
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);

                string processingMessage = "AI 선생님이 답변을 준비하고 있습니다.\n잠시만 기다려 주세요...";

                if (PlantContext.HasCurrentPlant)
                {
                    processingMessage = $"{PlantContext.CurrentPlantName}에 대해 AI 선생님이 생각 중이에요...\n잠시만 기다려 주세요...";
                }

                if (statusMessageText != null) statusMessageText.text = processingMessage;
                break;
        }
    }

    private void OnCaptureButtonClicked()
    {
        Debug.Log("[UIManager] 카메라 캡처 버튼 클릭됨. (인스펙터 자동 전환 무력화 상태)");
    }

    public void ChangeTabToHome()
    {
        if (plantDictionaryPanel != null)
        {
            plantDictionaryPanel.SetActive(false);
            Debug.Log("[UIManager] 홈 탭 전환 완료: 도감 패널 비활성화");
        }

        // 홈으로 돌아오면 음성 컨텍스트 및 갤러리 이미지 초기화
        PlantContext.Clear(true);

        SetUIState(AppState.Idle);
    }

    public void ChangeTabToDictionary()
    {
        if (plantDictionaryPanel != null)
        {
            plantDictionaryPanel.SetActive(true);
            Debug.Log("[UIManager] 도감 탭 전환 완료: 도감 패널 활성화");

            // 도감을 열면 현재 음성 질문 컨텍스트 및 갤러리 이미지 초기화
            PlantContext.Clear(true);

            PlantDictionaryUI dictUI = plantDictionaryPanel.GetComponent<PlantDictionaryUI>();
            if (dictUI != null) dictUI.RefreshDictionary();
        }
    }
}