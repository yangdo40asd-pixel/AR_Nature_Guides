using UnityEngine;
using System;
using System.Collections.Generic;

public class LocalDBManager : MonoBehaviour
{
    private static LocalDBManager _instance;
    public static LocalDBManager Instance => _instance;

    private const string DB_KEY = "ArNature_Plant_DB";
    private PlantDatabase database = new PlantDatabase();

    [Serializable]
    private class LegacyPlantDatabase
    {
        public List<PlantSaveEntry> collectedPlants = new List<PlantSaveEntry>();
    }

    private void Awake()
    {
        if (_instance == null)
        {
            _instance = this;
            LoadDatabase();
        }
        else
        {
            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }
    }

    /// <summary>
    /// 다음 빈 슬롯(0~3)에 식물 데이터를 순서대로 저장한다. 4칸이 다 차면 false.
    /// </summary>
    public bool SaveExpandedPlant(PlantSaveEntry newEntry)
    {
        if (newEntry == null) return false;
        if (database == null) database = new PlantDatabase();

        database.EnsureSlotCapacity();

        int targetSlot = FindFirstEmptySlotIndex();
        if (targetSlot < 0)
        {
            Debug.LogWarning("[로컬 DB] 도감 카드 4칸이 모두 찼습니다. 더 이상 저장하지 않습니다.");
            return false;
        }

        newEntry.isFilled = true;
        newEntry.slotIndex = targetSlot;
        newEntry.discoveryCount = Mathf.Max(1, newEntry.discoveryCount);
        if (string.IsNullOrEmpty(newEntry.discoveredDate))
            newEntry.discoveredDate = DateTime.Now.ToString("MM.dd");

        database.cardSlots[targetSlot] = newEntry;

        PersistDatabase();
        Debug.Log($"[로컬 DB] 슬롯 {targetSlot + 1}번 카드에 '{newEntry.plantName}' 저장 완료.");
        return true;
    }

    public PlantSaveEntry GetSlotEntry(int slotIndex)
    {
        database.EnsureSlotCapacity();
        if (slotIndex < 0 || slotIndex >= PlantDictionaryConfig.MaxCardSlots)
            return PlantSaveEntry.CreateEmpty(slotIndex);

        return database.cardSlots[slotIndex] ?? PlantSaveEntry.CreateEmpty(slotIndex);
    }

    public int GetFilledSlotCount()
    {
        database.EnsureSlotCapacity();
        int count = 0;
        for (int i = 0; i < PlantDictionaryConfig.MaxCardSlots; i++)
        {
            PlantSaveEntry entry = database.cardSlots[i];
            if (entry != null && entry.isFilled)
                count++;
        }
        return count;
    }

    public bool ContainsPlant(string plantName)
    {
        if (string.IsNullOrWhiteSpace(plantName))
            return false;

        database.EnsureSlotCapacity();
        for (int i = 0; i < PlantDictionaryConfig.MaxCardSlots; i++)
        {
            PlantSaveEntry entry = database.cardSlots[i];
            if (entry != null && entry.isFilled &&
                string.Equals(entry.plantName, plantName, StringComparison.Ordinal))
                return true;
        }

        return false;
    }

    public List<string> GetDiscoveredPlantSummaryList()
    {
        database.EnsureSlotCapacity();
        List<string> list = new List<string>();
        for (int i = 0; i < PlantDictionaryConfig.MaxCardSlots; i++)
        {
            PlantSaveEntry entry = database.cardSlots[i];
            if (entry != null && entry.isFilled && !string.IsNullOrWhiteSpace(entry.plantName))
            {
                string dateInfo = string.IsNullOrEmpty(entry.discoveredDate) ? "" : $"({entry.discoveredDate} 발견)";
                list.Add($"{entry.plantName}{dateInfo}");
            }
        }
        return list;
    }

    public PlantDatabase GetDatabase()
    {
        database.EnsureSlotCapacity();
        return database;
    }

    public string GetRawJsonDatabase()
    {
        database.EnsureSlotCapacity();
        return JsonUtility.ToJson(database);
    }

    private int FindFirstEmptySlotIndex()
    {
        for (int i = 0; i < PlantDictionaryConfig.MaxCardSlots; i++)
        {
            PlantSaveEntry entry = database.cardSlots[i];
            if (entry == null || !entry.isFilled)
                return i;
        }
        return -1;
    }

    private void PersistDatabase()
    {
        string json = JsonUtility.ToJson(database);
        PlayerPrefs.SetString(DB_KEY, json);
        PlayerPrefs.Save();
    }

    private void LoadDatabase()
    {
        if (!PlayerPrefs.HasKey(DB_KEY))
        {
            database = new PlantDatabase();
            database.EnsureSlotCapacity();
            return;
        }

        string json = PlayerPrefs.GetString(DB_KEY);
        database = JsonUtility.FromJson<PlantDatabase>(json) ?? new PlantDatabase();
        database.EnsureSlotCapacity();

        if (GetFilledSlotCount() == 0 && json.Contains("collectedPlants"))
            MigrateLegacyDatabase(json);

        Debug.Log($"[로컬 DB 로드 완료] 채워진 카드 슬롯: {GetFilledSlotCount()}/{PlantDictionaryConfig.MaxCardSlots}");
    }

    private void MigrateLegacyDatabase(string json)
    {
        LegacyPlantDatabase legacy = JsonUtility.FromJson<LegacyPlantDatabase>(json);
        if (legacy?.collectedPlants == null || legacy.collectedPlants.Count == 0)
            return;

        int slot = 0;
        foreach (PlantSaveEntry legacyEntry in legacy.collectedPlants)
        {
            if (slot >= PlantDictionaryConfig.MaxCardSlots)
                break;

            legacyEntry.isFilled = true;
            legacyEntry.slotIndex = slot;
            database.cardSlots[slot] = legacyEntry;
            slot++;
        }

        PersistDatabase();
        Debug.Log($"[로컬 DB] 구버전 데이터 {slot}건을 슬롯 방식으로 마이그레이션했습니다.");
    }
}