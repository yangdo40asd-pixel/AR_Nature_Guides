using System;
using System.Collections.Generic;

/// <summary>
/// 도감 카드 슬롯 상수
/// </summary>
public static class PlantDictionaryConfig
{
    public const int MaxCardSlots = 4;
}

/// <summary>
/// 피그마 시안 텍스트 필드와 1:1로 대응하는 확장 식물 기록 엔트리 구조체
/// </summary>
[Serializable]
public class PlantSaveEntry
{
    public bool isFilled;            // 이 슬롯에 데이터가 채워졌는지 여부
    public int slotIndex;            // 도감 카드 슬롯 번호 (0~3)

    public string plantName;         // 식물 이름 (예: 튤립)
    public string scientificName;    // 학명 (예: Tulipa gesneriana (백합과))
    public string bloomSeason;       // 개화시기 (예: 4월 ~ 5월 (봄철))
    public string primarySeason;     // 대표 계절 (봄/여름/가을/겨울)
    public string description;       // 특징 (예: 컵 모양의 꽃잎이 특징이며...)
    public string ecologyInfo;       // 생태 정보 (예: 중앙아시아가 원산지이며...)
    public string discoveredDate;    // 발견 날짜 (MM.dd 포맷 반영)
    public int discoveryCount;       // 발견 횟수

    public string capturedPhotoBase64; // 카드에 표시할 크롭 사진 (JPEG Base64)

    public string springInfo;        // 봄철 변화나 상태 설명
    public string summerInfo;        // 여름철 변화나 상태 설명
    public string autumnInfo;        // 가을철 변화나 상태 설명
    public string winterInfo;        // 겨울철 변화나 상태 설명

    public static PlantSaveEntry CreateEmpty(int slotIndex)
    {
        return new PlantSaveEntry
        {
            isFilled = false,
            slotIndex = slotIndex,
            discoveryCount = 0
        };
    }

    public bool HasPhoto => !string.IsNullOrEmpty(capturedPhotoBase64);
}

/// <summary>
/// JsonUtility 직렬화 바인딩을 위한 전체 데이터베이스 루트 객체
/// </summary>
[Serializable]
public class PlantDatabase
{
    public List<PlantSaveEntry> cardSlots = new List<PlantSaveEntry>();

    public void EnsureSlotCapacity()
    {
        if (cardSlots == null) cardSlots = new List<PlantSaveEntry>();
        while (cardSlots.Count < PlantDictionaryConfig.MaxCardSlots)
            cardSlots.Add(PlantSaveEntry.CreateEmpty(cardSlots.Count));
    }

    public int ImportLegacy(IEnumerable<PlantSaveEntry> entries)
    {
        EnsureSlotCapacity();
        if (ExplorerProgress.Count(cardSlots) > 0 || entries == null) return 0;
        int slot = 0;
        foreach (var entry in entries)
        {
            if (entry == null) continue;
            if (slot >= PlantDictionaryConfig.MaxCardSlots) break;
            entry.isFilled = true; entry.slotIndex = slot;
            cardSlots[slot++] = entry;
        }
        return slot;
    }
}
