using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Week 3: 캐릭터 AR/채팅 전용 Screen Space Overlay Canvas.
/// 기존 AR_UI_Canvas(HUD·World Space 혼재 가능)와 분리한다.
/// </summary>
public static class CharacterUiCanvas
{
    public const string CanvasName = "Character_Overlay_Canvas";
    public const string ClusterName = "Week3_Center_Cluster";

    public static Canvas Ensure()
    {
        GameObject existing = GameObject.Find(CanvasName);
        if (existing != null)
        {
            Canvas found = existing.GetComponent<Canvas>();
            if (found != null)
                return found;
        }

        GameObject go = new GameObject(
            CanvasName,
            typeof(RectTransform),
            typeof(Canvas),
            typeof(CanvasScaler),
            typeof(GraphicRaycaster));

        Canvas canvas = go.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        canvas.additionalShaderChannels =
            AdditionalCanvasShaderChannels.TexCoord1 |
            AdditionalCanvasShaderChannels.Normal |
            AdditionalCanvasShaderChannels.Tangent;

        CanvasScaler scaler = go.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080f, 1920f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        scaler.matchWidthOrHeight = 1f;
        scaler.referencePixelsPerUnit = 100f;

        return canvas;
    }

    /// <summary>
    /// 화면 중앙: 캐릭터 + 채팅 + (에디터) 테스트 버튼을 한 덩어리로 묶는다.
    /// </summary>
    public static RectTransform EnsureCluster()
    {
        Canvas canvas = Ensure();
        Transform existing = canvas.transform.Find(ClusterName);
        if (existing != null)
            return existing.GetComponent<RectTransform>();

        GameObject go = new GameObject(ClusterName, typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = new Vector2(760f, 460f);
        return rt;
    }
}
