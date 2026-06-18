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
                if (statusMessageText != null) statusMessageText.text = "주변 식물에 대해 자유롭게 질문해 보세요...\n<color=#FF5555>● 녹음 중</color>";
                break;

            case AppState.Processing:
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);
                if (statusMessageText != null) statusMessageText.text = "AI 선생님이 답변을 준비하고 있습니다.\n잠시만 기다려 주세요...";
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

        SetUIState(AppState.Idle);
    }

    public void ChangeTabToDictionary()
    {
        if (plantDictionaryPanel != null)
        {
            plantDictionaryPanel.SetActive(true);
            Debug.Log("[UIManager] 도감 탭 전환 완료: 도감 패널 활성화");

            PlantDictionaryUI dictUI = plantDictionaryPanel.GetComponent<PlantDictionaryUI>();
            if (dictUI != null) dictUI.RefreshDictionary();
        }
    }
}