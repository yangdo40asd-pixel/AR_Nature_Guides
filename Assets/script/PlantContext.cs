using UnityEngine;

/// <summary>
/// 현재 감지된 식물 정보를 전역적으로 관리하는 간단한 상태 홀더.
/// YOLO 인식 결과와 STT, Gemini 호출 사이의 연결고리 역할을 한다.
/// </summary>
public static class PlantContext
{
    /// <summary>
    /// 현재 인식된 식물 이름 (예: "튤립", "진달래")
    /// </summary>
    public static string CurrentPlantName { get; private set; }

    /// <summary>
    /// 마지막으로 업데이트된 인식 신뢰도 (0.0 ~ 1.0)
    /// </summary>
    public static float LastConfidence { get; private set; }

    /// <summary>
    /// 현재 감지된 식물이 있는지 여부
    /// </summary>
    public static bool HasCurrentPlant => !string.IsNullOrEmpty(CurrentPlantName);

    /// <summary>
    /// YOLO 등에서 식물을 인식했을 때 호출
    /// </summary>
    public static void SetCurrentPlant(string plantName, float confidence = 0f)
    {
        if (string.IsNullOrEmpty(plantName))
            return;

        CurrentPlantName = plantName;
        LastConfidence = confidence;

        Debug.Log($"[PlantContext] 현재 식물 업데이트 → {plantName} (신뢰도: {(confidence * 100f):F0}%)");
    }

    /// <summary>
    /// 현재 식물 상태를 초기화한다.
    /// </summary>
    public static void Clear()
    {
        CurrentPlantName = null;
        LastConfidence = 0f;
        Debug.Log("[PlantContext] 현재 식물 상태가 초기화되었습니다.");
    }
}
