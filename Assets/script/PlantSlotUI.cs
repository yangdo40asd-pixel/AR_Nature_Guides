using UnityEngine;
using TMPro;

public class PlantSlotUI : MonoBehaviour
{
    [Header("슬롯 내 UI 텍스트 컴포넌트")]
    [SerializeField] private TextMeshProUGUI plantNameText;
    [SerializeField] private TextMeshProUGUI discoveredDateText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    /// <summary>
    /// 로컬 DB에서 읽어온 데이터를 UI 요소에 매핑하는 함수
    /// </summary>
    public void Setup(PlantSaveEntry entry, TMP_FontAsset customFont)
    {
        if (plantNameText != null)
        {
            plantNameText.text = entry.plantName;
            if (customFont != null) plantNameText.font = customFont;
        }

        if (discoveredDateText != null)
        {
            discoveredDateText.text = entry.discoveredDate;
            if (customFont != null) discoveredDateText.font = customFont;
        }

        if (descriptionText != null)
        {
            descriptionText.text = entry.description;
            if (customFont != null) descriptionText.font = customFont;
        }
    }
}