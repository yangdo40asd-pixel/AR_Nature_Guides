using System;
using System.Collections.Generic;

/// <summary>
/// 피그마 시안 텍스트 필드와 1:1로 대응하는 확장 식물 기록 엔트리 구조체
/// </summary>
[Serializable]
public class PlantSaveEntry
{
    public string plantName;         // 식물 이름 (예: 튤립)
    public string scientificName;    // 학명 (예: Tulipa gesneriana (백합과))
    public string bloomSeason;       // 개화시기 (예: 4월 ~ 5월 (봄철))
    public string description;       // 특징 (예: 컵 모양의 꽃잎이 특징이며...)
    public string ecologyInfo;       // 생태 정보 (예: 중앙아시아가 원산지이며...)
    public string discoveredDate;    // 발견 날짜 (MM.dd 포맷 반영)
    public int discoveryCount;       // 발견 횟수 (피그마 '3회 발견' UI 카운팅용)

    // [추가] 정적 계절 정보 출력을 위한 4대 계절 필드
    public string springInfo;        // 봄철 변화나 상태 설명
    public string summerInfo;        // 여름철 변화나 상태 설명
    public string autumnInfo;        // 가을철 변화나 상태 설명
    public string winterInfo;        // 겨울철 변화나 상태 설명
}

/// <summary>
/// JsonUtility 직렬화 바인딩을 위한 전체 데이터베이스 루트 객체
/// </summary>
[Serializable]
public class PlantDatabase
{
    public List<PlantSaveEntry> collectedPlants = new List<PlantSaveEntry>();
}