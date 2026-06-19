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
    /// 최근 추론에 사용된 텍스트/이미지 원본 텍스트 레퍼런스
    /// </summary>
    public static Texture2D LastTextureReference { get; set; }

    /// <summary>
    /// 음성 질문 시작 시점에 캡처된 JPG 바이트 데이터 (멀티모달 전송용)
    /// </summary>
    public static byte[] LastCapturedJpgBytes { get; set; }

    /// <summary>
    /// 현재 탐색 중인 화면의 프레임을 JPG 바이트 배열로 인코딩하여 캡처
    /// </summary>
    public static void CaptureCurrentFrame()
    {
        if (LastTextureReference != null)
        {
            try
            {
                // 실시간 메모리 및 대역폭 최적화를 위해 75% 화질로 압축 캡처
                LastCapturedJpgBytes = LastTextureReference.EncodeToJPG(75);
                Debug.Log($"[PlantContext] 실시간 화면 캡처 완료 (크기: {LastCapturedJpgBytes.Length} 바이트)");
            }
            catch (System.Exception e)
            {
                Debug.LogError($"[PlantContext] 화면 인코딩 중 오류 발생: {e.Message}");
                LastCapturedJpgBytes = null;
            }
        }
        else
        {
            LastCapturedJpgBytes = null;
        }
    }

    /// <summary>
    /// 현재 식물 상태 및 캡처된 이미지를 초기화한다.
    /// </summary>
    public static void Clear(bool clearGallery = false)
    {
        CurrentPlantName = null;
        LastConfidence = 0f;
        LastTextureReference = null;
        LastCapturedJpgBytes = null;
        if (clearGallery && GalleryManager.Instance != null)
        {
            GalleryManager.Instance.ClearGalleryPreview();
        }
        Debug.Log("[PlantContext] 현재 식물 상태 및 캡처 데이터가 초기화되었습니다.");
    }
}
