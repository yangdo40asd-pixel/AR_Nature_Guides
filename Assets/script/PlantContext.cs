using UnityEngine;

/// <summary>
/// 현재 감지된 식물 정보를 전역적으로 관리하는 간단한 상태 홀더.
/// YOLO 인식 결과와 STT, Gemini 호출 사이의 연결고리 역할을 한다.
/// </summary>
public static class PlantContext
{
    private const int YoloInputSize = 640;
    private const int JpgQuality = 88;
    private const float CropPaddingRatio = 0.18f;

    /// <summary>
    /// 현재 인식된 식물 이름 (예: "튤립", "진달래")
    /// </summary>
    public static string CurrentPlantName { get; private set; }

    /// <summary>
    /// 마지막으로 업데이트된 인식 신뢰도 (0.0 ~ 1.0)
    /// </summary>
    public static float LastConfidence { get; private set; }

    /// <summary>
    /// YOLO 640x640 좌표계 기준 최고 신뢰도 바운딩 박스
    /// </summary>
    public static Rect? LastBoundingBox640 { get; private set; }

    /// <summary>
    /// YOLO 검출 시 ARRaycast로 얻은 월드 배치 좌표
    /// </summary>
    public static Pose? LastARPlacementPose { get; private set; }

    public static bool HasARPlacementPose => LastARPlacementPose.HasValue;
    public static string ARPlacementPlantName { get; private set; }

    /// <summary>
    /// 현재 감지된 식물이 있는지 여부
    /// </summary>
    public static bool HasCurrentPlant => !string.IsNullOrEmpty(CurrentPlantName);

    /// <summary>
    /// 최근 추론에 사용된 텍스트/이미지 원본 텍스트 레퍼런스
    /// </summary>
    public static Texture2D LastTextureReference { get; set; }

    /// <summary>
    /// 음성 질문 시작 시점에 캡처된 JPG 바이트 데이터 (멀티모달 전송용)
    /// </summary>
    public static byte[] LastCapturedJpgBytes { get; set; }

    /// <summary>
    /// YOLO 등에서 식물을 인식했을 때 호출
    /// </summary>
    public static void SetCurrentPlant(string plantName, float confidence = 0f, Rect? boundingBox640 = null)
    {
        if (string.IsNullOrEmpty(plantName))
            return;

        CurrentPlantName = plantName;
        LastConfidence = confidence;
        LastBoundingBox640 = boundingBox640;

        Debug.Log($"[PlantContext] 현재 식물 업데이트 → {plantName} (신뢰도: {(confidence * 100f):F0}%)");

        CaptureCurrentFrame();
    }

    public static void SetARPlacementPose(Pose pose, string plantName = null)
    {
        LastARPlacementPose = pose;
        ARPlacementPlantName = plantName ?? CurrentPlantName;
    }

    public static void ClearARPlacementPose()
    {
        LastARPlacementPose = null;
        ARPlacementPlantName = null;
    }

    /// <summary>
    /// Gemini 최종 판별 후 식물명을 동기화한다.
    /// </summary>
    public static void UpdateResolvedPlantName(string plantName, float confidence = -1f)
    {
        if (string.IsNullOrEmpty(plantName))
            return;

        if (CurrentPlantName != plantName) ClearARPlacementPose();
        CurrentPlantName = plantName;
        if (confidence >= 0f)
            LastConfidence = confidence;

        Debug.Log($"[PlantContext] 최종 식물명 동기화 → {plantName}");
    }

    /// <summary>
    /// 현재 탐색 중인 화면의 프레임을 JPG 바이트 배열로 인코딩하여 캡처
    /// </summary>
    public static void CaptureCurrentFrame()
    {
        if (LastTextureReference == null)
        {
            // 도감 사진은 Texture2D 없이 저장된 JPEG 바이트로 유지한다.
            return;
        }

        try
        {
            LastCapturedJpgBytes = EncodePlantImage(LastTextureReference, LastBoundingBox640);
            string cropInfo = LastBoundingBox640.HasValue ? "꽃 영역 크롭" : "전체 화면";
            Debug.Log($"[PlantContext] Gemini 전송용 이미지 캡처 완료 ({cropInfo}, 크기: {LastCapturedJpgBytes.Length} 바이트)");
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[PlantContext] 화면 인코딩 중 오류 발생: {e.Message}");
            LastCapturedJpgBytes = null;
        }
    }

    /// <summary>도감/명시적 식물 질문은 이전 카메라 사진과 공간 위치를 상속하지 않는다.</summary>
    public static void SelectNamedPlant(string plantName, string savedPhotoBase64 = null)
    {
        Clear();
        UpdateResolvedPlantName(plantName, 1f);
        if (string.IsNullOrWhiteSpace(savedPhotoBase64)) return;
        try { LastCapturedJpgBytes = System.Convert.FromBase64String(savedPhotoBase64); }
        catch (System.FormatException)
        {
            Debug.LogWarning("[PlantContext] 도감 사진을 읽을 수 없어 식물 이름으로 질문합니다.");
        }
    }

    private static byte[] EncodePlantImage(Texture2D source, Rect? boundingBox640)
    {
        Texture2D cropped = null;

        try
        {
            if (boundingBox640.HasValue && boundingBox640.Value.width > 1f && boundingBox640.Value.height > 1f)
            {
                cropped = CropTextureFromYoloBox(source, boundingBox640.Value, CropPaddingRatio);
            }

            Texture2D target = cropped != null ? cropped : source;
            return target.EncodeToJPG(JpgQuality);
        }
        finally
        {
            if (cropped != null)
                Object.Destroy(cropped);
        }
    }

    private static Texture2D CropTextureFromYoloBox(Texture2D source, Rect bbox640, float paddingRatio)
    {
        float scaleX = (float)source.width / YoloInputSize;
        float scaleY = (float)source.height / YoloInputSize;

        float x = bbox640.x * scaleX;
        float width = bbox640.width * scaleX;
        float height = bbox640.height * scaleY;
        float yTop = bbox640.y * scaleY;

        float padX = width * paddingRatio;
        float padY = height * paddingRatio;

        x -= padX;
        width += padX * 2f;
        height += padY * 2f;
        yTop -= padY;

        int texX = Mathf.Clamp(Mathf.FloorToInt(x), 0, source.width - 1);
        int texW = Mathf.Clamp(Mathf.CeilToInt(width), 1, source.width - texX);
        int texH = Mathf.Clamp(Mathf.CeilToInt(height), 1, source.height);
        int texY = Mathf.Clamp(source.height - Mathf.CeilToInt(yTop + height), 0, source.height - texH);

        return ExtractTextureRegion(source, texX, texY, texW, texH);
    }

    private static Texture2D ExtractTextureRegion(Texture2D source, int x, int y, int width, int height)
    {
        RenderTexture rt = RenderTexture.GetTemporary(source.width, source.height, 0, RenderTextureFormat.ARGB32);
        Graphics.Blit(source, rt);

        RenderTexture previous = RenderTexture.active;
        RenderTexture.active = rt;

        Texture2D readable = new Texture2D(source.width, source.height, TextureFormat.RGB24, false);
        readable.ReadPixels(new Rect(0, 0, source.width, source.height), 0, 0);
        readable.Apply();

        RenderTexture.active = previous;
        RenderTexture.ReleaseTemporary(rt);

        Color[] pixels = readable.GetPixels(x, y, width, height);
        Object.Destroy(readable);

        Texture2D cropped = new Texture2D(width, height, TextureFormat.RGB24, false);
        cropped.SetPixels(pixels);
        cropped.Apply();
        return cropped;
    }

    /// <summary>
    /// 현재 식물 상태 및 캡처된 이미지를 초기화한다.
    /// </summary>
    public static void Clear(bool clearGallery = false)
    {
        CurrentPlantName = null;
        LastConfidence = 0f;
        LastBoundingBox640 = null;
        ClearARPlacementPose();
        LastTextureReference = null;
        LastCapturedJpgBytes = null;
        if (clearGallery && GalleryManager.Instance != null)
        {
            GalleryManager.Instance.ClearGalleryPreview();
        }
        Debug.Log("[PlantContext] 현재 식물 상태 및 캡처 데이터가 초기화되었습니다.");
    }
}
