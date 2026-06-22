using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.Android;

public class ARFrameProvider : MonoBehaviour
{
    public static ARFrameProvider Instance { get; private set; }

    [Header("AR Components")]
    [SerializeField] private ARCameraManager cameraManager;

    [Header("AI Inference Component")]
    [SerializeField] private SimpleYOLLOInference yoloInference;

    private Texture2D m_CameraTexture;
    private bool m_IsCameraFrozen = false;

    [Header("성능")]
    [Tooltip("카메라 텍스처 갱신 최소 간격(초). 낮을수록 부드럽지만 CPU 부하 증가")]
    [SerializeField] private float textureUpdateIntervalSeconds = 0.15f;

    private float m_LastTextureUpdateTime = -999f;
    private float m_LastFrameErrorLogTime = -999f;
    private const float FrameErrorLogIntervalSeconds = 5f;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            DestroyImmediate(this);
            return;
        }

        Instance = this;
    }

    void Start()
    {
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            Permission.RequestUserPermission(Permission.Camera);
        }
#endif
    }

    void OnEnable()
    {
        if (Instance != this)
            return;

        if (cameraManager != null)
            cameraManager.frameReceived += OnCameraFrameReceived;
    }

    void OnDisable()
    {
        if (cameraManager != null)
            cameraManager.frameReceived -= OnCameraFrameReceived;
    }

    /// <summary>
    /// 매 프레임 카메라 이미지를 취득하여 Texture2D로 변환. 추론은 여기서 하지 않음.
    /// </summary>
    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        if (yoloInference == null || cameraManager == null) return;

        // 갤러리 이미지 확인 중이거나 캡처되어 화면이 정지된 상태라면 프레임 업데이트 중단
        if ((GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery) || m_IsCameraFrozen)
        {
            return;
        }

        if (Time.unscaledTime - m_LastTextureUpdateTime < textureUpdateIntervalSeconds)
            return;

        // AR 하드웨어로부터 최신 CPU 이미지 획득 시도
        if (!cameraManager.TryAcquireLatestCpuImage(out XRCpuImage image))
        {
            return;
        }

        // 정확성 및 자원 관리: 메모리 누수 방지를 위해 최상위 구조에서 반드시 Dispose 되도록 보장
        try
        {
            // 변환할 이미지 포맷 및 차원 설정 (YOLO 입력 데이터의 정합성을 위해 포맷 고정)
            var conversionParams = new XRCpuImage.ConversionParams
            {
                inputRect = new RectInt(0, 0, image.width, image.height),
                outputDimensions = new Vector2Int(image.width, image.height),
                outputFormat = TextureFormat.RGBA32, // 표준 32비트 포맷 지정
                transformation = XRCpuImage.Transformation.None
            };

            // Texture2D 인스턴스가 없거나 크기가 변경된 경우 재생성
            if (m_CameraTexture == null || m_CameraTexture.width != image.width || m_CameraTexture.height != image.height)
            {
                m_CameraTexture = new Texture2D(image.width, image.height, TextureFormat.RGBA32, false);
            }

            // CPU 이미지를 RAW 가상 메모리 버퍼로 변환하여 Texture2D에 고속 복사
            var rawTextureData = m_CameraTexture.GetRawTextureData<byte>();
            image.Convert(conversionParams, rawTextureData);
            m_CameraTexture.Apply();
            m_LastTextureUpdateTime = Time.unscaledTime;

            // 여기서 ExecuteInference를 호출하던 코드를 제거함 (연속 추론 방지)
        }
        catch (System.Exception e)
        {
            if (Time.unscaledTime - m_LastFrameErrorLogTime >= FrameErrorLogIntervalSeconds)
            {
                m_LastFrameErrorLogTime = Time.unscaledTime;
                Debug.LogError($"[ARFrameProvider] 프레임 변환 중 논리 오류 발생: {e.Message} (동일 오류는 {FrameErrorLogIntervalSeconds:F0}초에 1회만 표시)");
            }
        }
        finally
        {
            // 하드웨어 락을 해제하기 위해 어떤 상황에서도 원본 CPU 이미지는 해제되어야 함
            image.Dispose();
        }
    }

    /// <summary>
    /// 사용자가 촬영 버튼을 눌렀을 때 호출. 현재 카메라 텍스처를 캡처하여 추론하고 화면을 정지함.
    /// </summary>
    public void CaptureCurrentFrame()
    {
        if (m_CameraTexture == null || yoloInference == null)
        {
            Debug.LogWarning("[ARFrameProvider] 카메라 텍스처가 아직 준비되지 않았거나 추론 엔진이 없습니다.");
            return;
        }

        Debug.Log("[ARFrameProvider] 수동 촬영 실행: 현재 프레임을 캡처하고 추론을 시작합니다.");

        // 카메라 업데이트 정지 (찰칵 효과)
        m_IsCameraFrozen = true;

        // 캡처한 이미지를 화면에 갤러리 프리뷰처럼 띄워서 정지 화면 구현
        if (GalleryManager.Instance != null)
        {
            // 복사본을 만들어 원본 텍스처 덮어쓰기 방지
            Texture2D capturedPhoto = new Texture2D(m_CameraTexture.width, m_CameraTexture.height, TextureFormat.RGBA32, false);
            Graphics.CopyTexture(m_CameraTexture, capturedPhoto);
            
            GalleryManager.Instance.DisplayImagePreview(capturedPhoto);
        }

        // 1회 추론 실행
        yoloInference.ExecuteInference(m_CameraTexture);
    }

    /// <summary>
    /// 새로고침 버튼 등을 눌렀을 때 호출. 정지된 화면을 해제하고 다시 라이브 AR 카메라로 복귀.
    /// </summary>
    public void ResumeCamera()
    {
        Debug.Log("[ARFrameProvider] 카메라 업데이트 재개");
        m_IsCameraFrozen = false;
        
        if (GalleryManager.Instance != null)
        {
            GalleryManager.Instance.ClearGalleryPreview();
        }
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (m_CameraTexture != null)
        {
            Destroy(m_CameraTexture);
            m_CameraTexture = null;
        }
    }
}