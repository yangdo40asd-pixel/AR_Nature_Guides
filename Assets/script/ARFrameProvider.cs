using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;
using UnityEngine.Android;

public class ARFrameProvider : MonoBehaviour
{
    [Header("AR Components")]
    [SerializeField] private ARCameraManager cameraManager;

    [Header("AI Inference Component")]
    [SerializeField] private SimpleYOLLOInference yoloInference;

    private Texture2D m_CameraTexture;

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
        if (cameraManager != null)
        {
            // AR 카메라의 프레임이 갱신될 때마다 실행될 이벤트 연결
            cameraManager.frameReceived += OnCameraFrameReceived;
        }
    }

    void OnDisable()
    {
        if (cameraManager != null)
        {
            cameraManager.frameReceived -= OnCameraFrameReceived;
        }
    }

    /// <summary>
    /// 매 프레임 카메라 이미지를 취득하여 Texture2D로 변환 후 YOLO 추론으로 전달
    /// </summary>
    private void OnCameraFrameReceived(ARCameraFrameEventArgs args)
    {
        if (yoloInference == null || cameraManager == null) return;

        // 갤러리 이미지 확인 중일 때는 라이브 카메라 프레임 추론을 중단하여 결과 덮어쓰기 방지
        if (GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery)
        {
            return;
        }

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

            // 데이터 정합성이 확보된 Texture2D를 Inference Engine 추론 메서드로 패스
            yoloInference.ExecuteInference(m_CameraTexture);
        }
        catch (System.Exception e)
        {
            Debug.LogError($"[ARFrameProvider] 프레임 변환 중 논리 오류 발생: {e.Message}");
        }
        finally
        {
            // 하드웨어 락을 해제하기 위해 어떤 상황에서도 원본 CPU 이미지는 해제되어야 함
            image.Dispose();
        }
    }

    private void OnDestroy()
    {
        if (m_CameraTexture != null)
        {
            Destroy(m_CameraTexture);
        }
    }
}