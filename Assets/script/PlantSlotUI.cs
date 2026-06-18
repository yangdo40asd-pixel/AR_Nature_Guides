using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class PlantSlotUI : MonoBehaviour
{
    [Header("슬롯 내 UI 텍스트 컴포넌트")]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI discoveredDateText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("시각 피드백 설정을 위한 캔버스 그룹")]
    [SerializeField] private CanvasGroup canvasGroup;

    private string m_PlantName;
    private PlantSaveEntry m_CurrentEntry;

    private void Start()
    {
        Button slotButton = GetComponent<Button>();
        if (slotButton != null)
        {
            slotButton.onClick.AddListener(OnSlotClicked);
        }
    }

    public void Setup(string defaultName, PlantSaveEntry entry, TMP_FontAsset customFont)
    {
        m_PlantName = defaultName;
        m_CurrentEntry = entry;

        ApplyFont(customFont);

        if (entry != null)
        {
            m_PlantName = entry.plantName;
            if (plantNameText != null) plantNameText.text = entry.plantName;
            if (discoveredDateText != null) discoveredDateText.text = $"{entry.discoveredDate} 발견 ({entry.discoveryCount}회)";
            if (descriptionText != null) descriptionText.text = entry.description;
            if (canvasGroup != null) canvasGroup.alpha = 1.0f;
        }
        else
        {
            if (plantNameText != null) plantNameText.text = defaultName;
            if (discoveredDateText != null) discoveredDateText.text = "미발견 고유 기록";
            if (descriptionText != null) descriptionText.text = "카메라 탐험을 통해 이 식물의 도장을 깨보세요!";
            if (canvasGroup != null) canvasGroup.alpha = 0.4f;
        }

        // ================== [코드 강제 제한 방어 로직 추가] ==================
        if (discoveredDateText != null)
        {
            discoveredDateText.textWrappingMode = TextWrappingModes.NoWrap; // 1. 어떤 순간에도 자동 줄바꿈 원천 차단 (No Wrap)
            discoveredDateText.enableAutoSizing = true;     // 2. 글자가 박스보다 크면 자동으로 폰트 크기 축소 활성화
            discoveredDateText.fontSizeMin = 18;           // 3. 축소될 최소 폰트 크기 제한 지정
            discoveredDateText.fontSizeMax = 30;           // 4. 최대 폰트 크기 고정
        }
        // ===================================================================
    }

    private void OnSlotClicked()
    {
        Debug.Log($"[PlantSlotUI] {gameObject.name} 클릭 신호 수신됨. 내부 데이터 상태: {(m_CurrentEntry != null ? "정상 데이터 있음" : "데이터 없음(Null)")}");

        if (GeminiManager.Instance == null)
        {
            Debug.LogError("[PlantSlotUI] 씬 내에서 GeminiManager 인스턴스를 찾을 수 없습니다.");
            return;
        }

        if (m_CurrentEntry == null)
        {
            PlantSaveEntry dummyEntry = new PlantSaveEntry();
            dummyEntry.plantName = m_PlantName;
            dummyEntry.discoveredDate = "";
            dummyEntry.discoveryCount = 0;
            dummyEntry.description = "미발견 식물 정보";

            GeminiManager.Instance.DisplayCachedPlantInfo(dummyEntry);
        }
        else
        {
            GeminiManager.Instance.DisplayCachedPlantInfo(m_CurrentEntry);
        }
    }

    private void ApplyFont(TMP_FontAsset font)
    {
        if (font == null) return;
        if (plantNameText != null) plantNameText.font = font;
        if (discoveredDateText != null) discoveredDateText.font = font;
        if (descriptionText != null) descriptionText.font = font;
    }
}