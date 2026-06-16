using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class PlantDictionaryUI : MonoBehaviour
{
    [Header("스크롤 뷰 하이어라키 레퍼런스")]
    [SerializeField] private Transform contentTransform; // ScrollRect의 Content 오브젝트 위치
    [SerializeField] private GameObject slotPrefab;       // 식물 정보가 표시될 개별 슬롯 프리팹

    [Header("글꼴 서포트")]
    [SerializeField] private TMP_FontAsset customFont;     // 메이플스토리 한글 폰트 에셋

    // 우리 프로젝트의 고정 탐험 대상 식물 5종 라벨 목록
    private readonly string[] targetPlants = { "데이지", "민들레", "장미", "해바라기", "튤립" };
    private List<GameObject> spawnedSlots = new List<GameObject>();

    private void OnEnable()
    {
        RefreshDictionary();
    }

    public void RefreshDictionary()
    {
        // 1. 기존 생성된 슬롯 오브젝트 청소
        foreach (GameObject slot in spawnedSlots)
        {
            Destroy(slot);
        }
        spawnedSlots.Clear();

        if (LocalDBManager.Instance == null || slotPrefab == null || contentTransform == null) return;

        // 2. LocalDBManager로부터 세이브 장부 취득
        PlantDatabase db = LocalDBManager.Instance.GetDatabase();

        // 3. 고정 5종 식물을 순회하며 도감 슬롯 생성 및 상태 부여
        foreach (string plantName in targetPlants)
        {
            GameObject go = Instantiate(slotPrefab, contentTransform);
            spawnedSlots.Add(go);

            PlantSlotUI slotScript = go.GetComponent<PlantSlotUI>();
            if (slotScript != null)
            {
                // 로컬 DB 장부에서 현재 순회 중인 식물 이름이 있는지 검색
                PlantSaveEntry entry = db.collectedPlants.Find(x => x.plantName == plantName);

                // 검색 결과(entry가 null이면 미해금, 데이터가 존재하면 해금)를 슬롯에 전달
                slotScript.Setup(plantName, entry, customFont);
            }
        }
    }
}