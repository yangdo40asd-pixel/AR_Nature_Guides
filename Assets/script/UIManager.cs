using UnityEngine;
using TMPro;

public class UIManager : MonoBehaviour
{
    private static UIManager _instance;
    public static UIManager Instance => _instance;

    [Header("제어할 UI 패널 및 버튼")]
    [SerializeField] private GameObject voiceSearchPanel;       // 음성 질문 시작 버튼이 있는 패널
    [SerializeField] private GameObject statusFeedbackPanel;    // 상태 피드백 패널
    [SerializeField] private TextMeshProUGUI statusMessageText; // 상태 메시지 출력 텍스트

    public enum AppState
    {
        Idle,           // 기본 대기 상태 (YOLO 탐지 중)
        Listening,      // 음성 녹음 중 (STT 가동)
        Processing      // AI 응답 대기 중 (Gemini 통신 중)
    }

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);
    }

    /// <summary>
    /// 앱의 현재 상태에 따라 UI 컴포넌트들을 유기적으로 전환하는 메인 인터페이스
    /// </summary>
    public void SetUIState(AppState state)
    {
        switch (state)
        {
            case AppState.Idle:
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(true);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(false);
                break;

            case AppState.Listening:
                // 음성 인식 시작 시, 기존 버튼 패널을 숨기고 상태 패널을 활성화
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);
                if (statusMessageText != null) statusMessageText.text = "주변 식물에 대해 자유롭게 질문해 보세요...\n<color=#FF5555>● 녹음 중</color>";
                break;

            case AppState.Processing:
                // 음성 인식 종료 후 Gemini 통신 시작 시 메시지 변경
                if (voiceSearchPanel != null) voiceSearchPanel.SetActive(false);
                if (statusFeedbackPanel != null) statusFeedbackPanel.SetActive(true);
                if (statusMessageText != null) statusMessageText.text = "AI 선생님이 답변을 준비하고 있습니다.\n잠시만 기다려 주세요...";
                break;
        }
    }
}