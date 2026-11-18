using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class PlantDictionaryUI : MonoBehaviour
{
    [Header("스크롤 뷰 하이어라키 레퍼런스")]
    [SerializeField] private Transform contentTransform;
    [SerializeField] private GameObject slotPrefab;

    [Header("1. Card_Summary_Panel 레퍼런스")]
    [SerializeField] private TextMeshProUGUI totalDiscoveredText;
    [SerializeField] private TextMeshProUGUI completionRateText;
    [SerializeField] private TextMeshProUGUI remainingTargetText;

    [Header("2. Card_Badge_Panel 레퍼런스")]
    [SerializeField] private TextMeshProUGUI badgeTitleText;
    [SerializeField] private TextMeshProUGUI badgeDescriptionText;

    [Header("글꼴 서포트")]
    [SerializeField] private TMP_FontAsset customFont;

    private readonly List<GameObject> spawnedSlots = new List<GameObject>();

    private void OnEnable()
    {
        if (LocalDBManager.Instance == null) return;
        RefreshDictionary();
    }

    private void Start()
    {
        RefreshDictionary();
    }

    public void RefreshDictionary()
    {
        if (contentTransform == null)
            return;

        ClearSpawnedSlots();

        if (slotPrefab == null || LocalDBManager.Instance == null)
            return;

        int discoveredCount = LocalDBManager.Instance.GetFilledSlotCount();
        int totalTargetCount = PlantDictionaryConfig.MaxCardSlots;
        int remainingCount = totalTargetCount - discoveredCount;

        UpdateSummaryPanel(discoveredCount, totalTargetCount, remainingCount);
        UpdateBadgePanel(discoveredCount);

        for (int slotIndex = 0; slotIndex < PlantDictionaryConfig.MaxCardSlots; slotIndex++)
        {
            GameObject cardObject = Instantiate(slotPrefab, contentTransform);
            if (cardObject == null)
                continue;

            spawnedSlots.Add(cardObject);
            cardObject.transform.localScale = Vector3.one;
            cardObject.transform.localPosition = Vector3.zero;

            PlantSlotUI slotScript = cardObject.GetComponent<PlantSlotUI>();
            if (slotScript == null)
                continue;

            PlantSaveEntry entry = LocalDBManager.Instance.GetSlotEntry(slotIndex);
            slotScript.Setup(entry, customFont);
        }
    }

    private void ClearSpawnedSlots()
    {
        for (int i = contentTransform.childCount - 1; i >= 0; i--)
            Destroy(contentTransform.GetChild(i).gameObject);

        spawnedSlots.Clear();
    }

    private void UpdateSummaryPanel(int discoveredCount, int totalTargetCount, int remainingCount)
    {
        if (totalDiscoveredText != null)
            totalDiscoveredText.text = $"발견 {discoveredCount}종";

        if (completionRateText != null)
        {
            float rate = totalTargetCount > 0 ? ((float)discoveredCount / totalTargetCount) * 100f : 0f;
            completionRateText.text = $"완료 {(int)rate}%";
        }

        if (remainingTargetText != null)
        {
            if (remainingCount <= 0)
                remainingTargetText.text = "🎉 모든 목표 달성 완료!";
            else
                remainingTargetText.text = $"남은 목표량: {remainingCount}종";
        }
    }

    private void UpdateBadgePanel(int discoveredCount)
    {
        if (badgeTitleText == null || badgeDescriptionText == null)
            return;

        if (discoveredCount >= PlantDictionaryConfig.MaxCardSlots)
        {
            badgeTitleText.text = "🏆 전설의 식물학자";
            badgeDescriptionText.text = "모든 식물을 찾아냈어! 넌 최고의 자연 탐험가야!";
        }
        else if (discoveredCount >= 2)
        {
            badgeTitleText.text = "🌿 프로 수집가";
            badgeDescriptionText.text = "자연과 점점 더 친해지고 있네! 조금만 더 힘내봐!";
        }
        else
        {
            badgeTitleText.text = "🌱 새싹 탐험가";
            badgeDescriptionText.text = "식물 도장을 깨기 위한 첫걸음을 내딛었어! 환영해!";
        }
    }
}