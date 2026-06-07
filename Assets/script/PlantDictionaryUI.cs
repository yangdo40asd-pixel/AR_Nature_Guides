using UnityEngine;
using System.Collections.Generic;
using TMPro;

public class PlantDictionaryUI : MonoBehaviour
{
    [Header("스크롤 뷰 하이어라키 레퍼런스")]
    [SerializeField] private Transform contentTransform; // ScrollRect의 Content 오브젝트 위치
    [SerializeField] private GameObject slotPrefab;       // 식물 정보가 표시될 개별 슬롯 프리팹

    [Header("글꼴 서포트")]
    [SerializeField] private TMP_FontAsset customFont;     // 앞서 생성한 메이플스토리 한글 폰트 에셋

    private List<GameObject> spawnedSlots = new List<GameObject>();

    private void OnEnable()
    {
        // 도감 패널이 활성화될 때마다 최신 로컬 DB 데이터를 읽어와 리스트 갱신
        RefreshDictionary();
    }

    public void RefreshDictionary()
    {
        // 1. 기존에 생성되어 있던 가상 슬롯 UI 오브젝트 풀 청소 (중복 생성 방지)
        foreach (GameObject slot in spawnedSlots)
        {
            Destroy(slot);
        }
        spawnedSlots.Clear();

        if (LocalDBManager.Instance == null || slotPrefab == null || contentTransform == null) return;

        // 2. LocalDBManager로부터 직렬화 복원된 데이터 세트 취득
        PlantDatabase db = LocalDBManager.Instance.GetDatabase();

        // 3. 수집된 데이터 개수만큼 스크롤 뷰 내부에 슬롯 동적 생성 및 바인딩
        foreach (PlantSaveEntry entry in db.collectedPlants)
        {
            GameObject go = Instantiate(slotPrefab, contentTransform);
            spawnedSlots.Add(go);

            PlantSlotUI slotScript = go.GetComponent<PlantSlotUI>();
            if (slotScript != null)
            {
                slotScript.Setup(entry, customFont);
            }
        }
    }
}