using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class PlantDictionaryUI : MonoBehaviour
{
    [Header("스크롤 뷰 하이어라키 레퍼런스")]
    [SerializeField] private Transform contentTransform;
    [SerializeField] private GameObject slotPrefab;

    [Header("1. Card_Summary_Panel 레퍼런스")]
    [SerializeField] private TextMeshProUGUI totalDiscoveredText; // "발견 n종" 텍스트 연결
    [SerializeField] private TextMeshProUGUI completionRateText;  // "완료 n%" 텍스트 연결
    [SerializeField] private TextMeshProUGUI remainingTargetText; // [추가] "남은 목표량" 텍스트 연결용

    [Header("2. Card_Badge_Panel 레퍼런스")]
    [SerializeField] private TextMeshProUGUI badgeTitleText;
    [SerializeField] private TextMeshProUGUI badgeDescriptionText;

    [Header("글꼴 서포트")]
    [SerializeField] private TMP_FontAsset customFont;

    private readonly string[] targetPlants = { "데이지", "민들레", "장미", "해바라기" };
    private List<GameObject> spawnedSlots = new List<GameObject>();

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
        if (contentTransform != null)
        {
            for (int i = contentTransform.childCount - 1; i >= 0; i--)
            {
                Destroy(contentTransform.GetChild(i).gameObject);
            }
        }
        else return;

        spawnedSlots.Clear();

        if (slotPrefab == null || LocalDBManager.Instance == null) return;

        PlantDatabase db = LocalDBManager.Instance.GetDatabase();
        if (db == null || db.collectedPlants == null) return;

        // ================== [사용자 데이터 동적 연동 공정] ==================
        int discoveredCount = db.collectedPlants.Count;
        int totalTargetCount = targetPlants.Length;
        int remainingCount = totalTargetCount - discoveredCount; // [추가] 남은 목표 식물 개수 연산

        // 가. Card_Summary_Panel 동적 계산 및 적용
        if (totalDiscoveredText != null)
        {
            totalDiscoveredText.text = $"발견 {discoveredCount}종";
        }

        if (completionRateText != null)
        {
            float rate = totalTargetCount > 0 ? ((float)discoveredCount / totalTargetCount) * 100f : 0f;
            completionRateText.text = $"완료 {(int)rate}%";
        }

        if (remainingTargetText != null)
        {
            // [추가] 0개 이하일 때와 남았을 때의 아동용 맞춤 메시지 분기 처리
            if (remainingCount <= 0)
            {
                remainingTargetText.text = "🎉 모든 목표 달성 완료!";
            }
            else
            {
                remainingTargetText.text = $"남은 목표량: {remainingCount}종";
            }
        }

        // 나. Card_Badge_Panel 동적 등급 매핑
        if (badgeTitleText != null && badgeDescriptionText != null)
        {
            if (discoveredCount >= 4)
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
        // ===================================================================

        foreach (string plantName in targetPlants)
        {
            GameObject go = Instantiate(slotPrefab, contentTransform);
            if (go == null) continue;

            spawnedSlots.Add(go);
            go.transform.localScale = Vector3.one;
            go.transform.localPosition = Vector3.zero;

            PlantSlotUI slotScript = go.GetComponent<PlantSlotUI>();
            if (slotScript != null)
            {
                PlantSaveEntry entry = db.collectedPlants.Find(x => x.plantName == plantName);
                slotScript.Setup(plantName, entry, customFont);
            }
        }
    }
}