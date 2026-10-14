using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.ARFoundation;
using UnityEngine.Android;

/// <summary>촬영 시 카메라 배경만 복사한다. AR 카메라는 멈추지 않으며 분석 사진은 다음 촬영까지 보관한다.</summary>
public class ARFrameProvider : MonoBehaviour
{
    public static ARFrameProvider Instance { get; private set; }
    [SerializeField] private ARCameraManager cameraManager;
    [SerializeField] private SimpleYOLLOInference yoloInference;
    private Texture2D observationTexture;
    private float lastFrameTime = -999f;
    private float lastCaptureTime = -999f;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(this); return; }
        Instance = this;
        if (cameraManager == null) cameraManager = FindAnyObjectByType<ARCameraManager>();
        if (yoloInference == null) yoloInference = FindAnyObjectByType<SimpleYOLLOInference>();
    }

    private void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            Permission.RequestUserPermission(Permission.Camera);
#endif
    }

    private void OnEnable()
    {
        if (Instance == this && cameraManager != null)
            cameraManager.frameReceived += OnCameraFrameReceived;
    }

    private void OnDisable()
    {
        if (cameraManager != null) cameraManager.frameReceived -= OnCameraFrameReceived;
        lastFrameTime = -999f;
    }

    private void OnCameraFrameReceived(ARCameraFrameEventArgs args) => lastFrameTime = Time.unscaledTime;

    public void CaptureCurrentFrame()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore ||
            Time.unscaledTime - lastCaptureTime < 0.75f) return;
        ARCameraBackground background = cameraManager != null ? cameraManager.GetComponent<ARCameraBackground>() : null;
        if (yoloInference == null || !yoloInference.IsReady || background == null ||
            !background.backgroundRenderingEnabled || background.material == null ||
            Time.unscaledTime - lastFrameTime > 1f)
        {
            ShowCaptureNotice("카메라가 아직 준비되지 않았어. 카메라 권한을 확인하고 잠시 후 다시 찍어줄래?");
            return;
        }

        Texture2D captured = null;
        RenderTexture target = null;
        RenderTexture previous = RenderTexture.active;
        var previousColor = Graphics.activeColorBuffer;
        var previousDepth = Graphics.activeDepthBuffer;
        try
        {
            // AR Foundation의 배경 머티리얼이 화면 회전·크롭을 적용한다.
            // 화면과 같은 종횡비를 사용하므로 YOLO 좌표를 ARRaycast와 공유할 수 있다.
            float scale = Mathf.Min(1f, 1024f / Mathf.Max(Screen.width, Screen.height));
            int width = Mathf.Max(1, Mathf.RoundToInt(Screen.width * scale));
            int height = Mathf.Max(1, Mathf.RoundToInt(Screen.height * scale));
            target = RenderTexture.GetTemporary(width, height, 24, RenderTextureFormat.ARGB32);
            Graphics.SetRenderTarget(target);
            using (var commands = new CommandBuffer { name = "Nature observation capture" })
            {
                Material material = background.material;
                Texture texture = material.HasProperty("_MainTex") ? material.GetTexture("_MainTex") : null;
                commands.ClearRenderTarget(true, true, Color.clear);
                commands.Blit(texture, BuiltinRenderTextureType.CurrentActive, material);
                Graphics.ExecuteCommandBuffer(commands);
            }
            captured = new Texture2D(width, height, TextureFormat.RGB24, false);
            RenderTexture.active = target;
            captured.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            captured.Apply();
        }
        catch (System.Exception ex)
        {
            if (captured != null) Destroy(captured);
            Debug.LogWarning($"[ARFrameProvider] 촬영 실패: {ex.Message}");
            ShowCaptureNotice("사진을 가져오지 못했어. 잠시 후 다시 찍어줄래?");
            return;
        }
        finally
        {
            RenderTexture.active = previous;
            Graphics.SetRenderTarget(previousColor, previousDepth);
            if (target != null) RenderTexture.ReleaseTemporary(target);
        }

        STTManager.Instance?.StopSpeechRecognition();
        GeminiManager.Instance?.CancelPendingConversationRequests();
        CharacterDirector.Instance?.ResetToExplorer();
        PlantContext.Clear(true);
        GalleryManager.Instance?.ClearGalleryPreview();
        ReleaseObservation();
        observationTexture = captured;
        lastCaptureTime = Time.unscaledTime;
        yoloInference.ExecuteInference(observationTexture);
    }

    public void ResumeCamera()
    {
        GalleryManager.Instance?.ClearGalleryPreview();
        ReleaseObservation();
        lastCaptureTime = -999f;
    }

    private static void ShowCaptureNotice(string message)
    {
        GeminiManager.Instance?.CancelPendingConversationRequests();
        CharacterDirector.Instance?.ResetToExplorer();
        ARPlacementController.Instance?.ResetPlacement();
        PlantContext.Clear(true);
        GalleryManager.Instance?.ClearGalleryPreview();
        ObservationSession.Current.Fail(message, true);
    }

    private void ReleaseObservation()
    {
        if (observationTexture == null) return;
        if (PlantContext.LastTextureReference == observationTexture) PlantContext.Clear();
        Destroy(observationTexture);
        observationTexture = null;
    }

    private void OnDestroy()
    {
        ReleaseObservation();
        if (Instance == this) Instance = null;
    }
}
