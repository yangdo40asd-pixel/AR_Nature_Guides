using UnityEngine;
using TMPro;

public class PlantSlotUI : MonoBehaviour
{
    [Header("슬롯 내 UI 텍스트 컴포넌트")]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI discoveredDateText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("시각 피드백 설정을 위한 캔버스 그룹")]
    [SerializeField] private CanvasGroup canvasGroup; // 슬롯 전체의 투명도를 제어할 컴포넌트

    /// <summary>
    /// 로컬 DB 장부 기록 여부에 따라 해금/잠금 레이아웃을 다르게 매핑하는 함수 (매개변수 3개 규격)
    /// </summary>
    public void Setup(string defaultName, PlantSaveEntry entry, TMP_FontAsset customFont)
    {
        // 폰트 에셋 일괄 적용
        ApplyFont(customFont);

        if (entry != null)
        {
            // [해금 상태]: 발견된 식물 데이터 바인딩
            if (plantNameText != null) plantNameText.text = entry.plantName;
            if (discoveredDateText != null) discoveredDateText.text = $"{entry.discoveredDate} 발견 ({entry.discoveryCount}회)";
            if (descriptionText != null) descriptionText.text = entry.description;

            // 슬롯의 불을 켬 (투명도 100%)
            if (canvasGroup != null) canvasGroup.alpha = 1.0f;
        }
        else
        {
            // [잠금 상태]: 미발견 레이아웃 출력
            if (plantNameText != null) plantNameText.text = defaultName;
            if (discoveredDateText != null) discoveredDateText.text = "미발견 고유 기록";
            if (descriptionText != null) descriptionText.text = "카메라 탐험을 통해 이 식물의 도장을 깨보세요!";

            // 슬롯을 어둡게 처리 (투명도 40%)하여 잠금 상태임을 직관적으로 명시
            if (canvasGroup != null) canvasGroup.alpha = 0.4f;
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