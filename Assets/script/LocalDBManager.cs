using UnityEngine;
using System;

public class LocalDBManager : MonoBehaviour
{
    private static LocalDBManager _instance;
    public static LocalDBManager Instance => _instance;

    private const string DB_KEY = "ArNature_Plant_DB";
    private PlantDatabase database = new PlantDatabase();

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            LoadDatabase(); // 게임 시작 시 기존 저장된 도감 데이터 로드
        }
        else
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    /// 피그마 UI 항목에 맞게 확장된 식물 데이터 엔트리를 수신하여 JSON 직렬화 및 영구 저장
    /// </summary>
    public void SaveExpandedPlant(PlantSaveEntry newEntry)
    {
        if (database == null) database = new PlantDatabase();

        // 중복 발견 예외 처리: 이미 도감에 등록된 식물인지 이름으로 조회
        PlantSaveEntry existingEntry = database.collectedPlants.Find(x => x.plantName == newEntry.plantName);

        if (existingEntry != null)
        {
            // 이미 발견한 식물이라면 누적 발견 횟수(discoveryCount) 증가 및 날짜 갱신
            existingEntry.discoveryCount++;
            existingEntry.discoveredDate = DateTime.Now.ToString("MM.dd");
            Debug.Log($"[로컬 DB 갱신]: {newEntry.plantName}을(를) 다시 발견했습니다! (총 {existingEntry.discoveryCount}회 발견)");
        }
        else
        {
            // 처음 발견한 식물이라면 카운트를 1로 세팅하고 장부에 새 행으로 추가
            newEntry.discoveryCount = 1;
            database.collectedPlants.Add(newEntry);
            Debug.Log($"[로컬 DB 신규 저장 완료]: 새 식물 {newEntry.plantName}이(가) 도감에 추가되었습니다.");
        }

        // 구조체 전체를 JSON 문자열로 변환 후 영구 저장
        string json = JsonUtility.ToJson(database);
        PlayerPrefs.SetString(DB_KEY, json);
        PlayerPrefs.Save();
    }

    /// <summary>
    /// uGUI 내장 도감 스크립트(PlantDictionaryUI)에서 캐싱된 전체 데이터 구조체에 접근하기 위한 인터페이스
    /// </summary>
    public PlantDatabase GetDatabase()
    {
        return database;
    }

    /// <summary>
    /// 저장된 전체 데이터베이스를 JSON 문자열 형태로 반환
    /// </summary>
    public string GetRawJsonDatabase()
    {
        return PlayerPrefs.GetString(DB_KEY, "{\"collectedPlants\":[]}");
    }

    private void LoadDatabase()
    {
        if (PlayerPrefs.HasKey(DB_KEY))
        {
            string json = PlayerPrefs.GetString(DB_KEY);
            database = JsonUtility.FromJson<PlantDatabase>(json);
            Debug.Log($"[로컬 DB 로드 완료] 총 {database.collectedPlants.Count}개의 식물 기록이 존재합니다.");
        }
    }
}