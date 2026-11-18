using UnityEngine;
using UnityEngine.UI;

public class GalleryManager : MonoBehaviour
{
    private static GalleryManager _instance;
    public static GalleryManager Instance => _instance;

    private RawImage previewImageInstance;
    private Texture2D ownedPreviewTexture;
    private GameObject previewCanvas;
    private int pickerGeneration;
    private readonly Vector3[] previewCorners = new Vector3[4];

    public bool IsViewingGallery => previewImageInstance != null;

    public bool TryGetPreviewScreenRect(out Rect bounds)
    {
        bounds = default;
        if (previewImageInstance == null || !previewImageInstance.gameObject.activeInHierarchy) return false;
        previewImageInstance.rectTransform.GetWorldCorners(previewCorners);
        Vector2 min = RectTransformUtility.WorldToScreenPoint(null, previewCorners[0]);
        Vector2 max = RectTransformUtility.WorldToScreenPoint(null, previewCorners[2]);
        bounds = Rect.MinMaxRect(min.x, min.y, max.x, max.y);
        return bounds.width > 0 && bounds.height > 0;
    }

    public void SetPreviewVisible(bool visible)
    {
        if (previewCanvas != null) previewCanvas.SetActive(visible);
    }

    private void Awake()
    {
        if (_instance == null) _instance = this;
        else Destroy(gameObject);
    }

    public void OpenGallery()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore) return;
        Debug.Log("[Gallery] 앨범 열기 버튼 클릭됨");
        OpenMobileGallery(++pickerGeneration);
    }

    private void OpenMobileGallery(int generation)
    {
#if UNITY_EDITOR
        Debug.Log("[Gallery] 유니티 에디터 환경에서는 앨범을 열 수 없습니다.");
#elif UNITY_ANDROID
        Debug.Log("[Gallery] 안드로이드 갤러리 피커 호출 실행 시작...");
        
        // 올바른 API로 안드로이드 13+ 권한 명시적 체크 (1.9.3 버전은 bool 반환)
        bool isPermissionGranted = NativeGallery.CheckPermission(NativeGallery.PermissionType.Read, NativeGallery.MediaType.Image);
        
        if (!isPermissionGranted)
        {
            Debug.Log("[Gallery] 사용자에게 갤러리 접근 권한을 요청합니다.");
            // 비동기로 권한 요청 후 콜백에서 갤러리 열기
            NativeGallery.RequestPermissionAsync((perm) => 
            {
                if (!IsCurrentPicker(generation)) return;
                if (perm == NativeGallery.Permission.Granted)
                {
                    ExecuteGalleryPicker(generation);
                }
                else
                {
                    Debug.LogWarning($"[Gallery] 갤러리 권한 요청 거부됨: {perm}");
                }
            }, NativeGallery.PermissionType.Read, NativeGallery.MediaType.Image);
        }
        else
        {
            // 이미 권한이 있는 경우 바로 실행
            ExecuteGalleryPicker(generation);
        }
#endif
    }

    private bool IsCurrentPicker(int generation) => this != null && generation == pickerGeneration &&
        AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore;

    private void ExecuteGalleryPicker(int generation)
    {
        NativeGallery.GetImageFromGallery((path) =>
        {
            if (!IsCurrentPicker(generation)) return;
            if (path != null)
            {
                Debug.Log($"[Gallery] 이미지 경로 수신 완료: {path}");
                // Sentis (YOLO)가 텐서로 변환할 수 있도록 읽기/쓰기 가능 상태(false)로 텍스처 로드
                Texture2D pickedTexture = NativeGallery.LoadImageAtPath(path, 1024, false);
                
                if (pickedTexture != null)
                {
                    Debug.Log($"[Gallery] 텍스처 변환 성공: {pickedTexture.width}x{pickedTexture.height}");
                    DisplayImagePreview(pickedTexture);
                    SendImageToAI(pickedTexture);
                }
                else
                {
                    Debug.LogError("[Gallery] 이미지 파일의 텍스처 변환에 실패했습니다.");
                }
            }
            else
            {
                Debug.Log("[Gallery] 이미지 선택이 취소되었습니다.");
            }
        }, "분석할 식물 사진 선택", "image/*");
    }

    public void DisplayImagePreview(Texture2D texture)
    {
        if (texture == null) return;
        STTManager.Instance?.StopSpeechRecognition();
        GeminiManager.Instance?.CancelPendingConversationRequests();
        CharacterDirector.Instance?.ResetToExplorer();
        CharacterARPresenter.Instance?.HideWorld();
        PlantContext.Clear();
        ARFrameProvider.Instance?.ResumeCamera();
        foreach (YOLOVisualizer visualizer in FindObjectsByType<YOLOVisualizer>())
            visualizer.ClearObservationVisuals();
        ClearGalleryPreview();
        ObservationSession.Current.Begin(ObservationSource.Gallery);
        ARPlacementController.Instance?.ResetPlacement();
        // AR의 World Space Canvas가 아닌 전용 배경 Canvas를 사용한다.
        previewCanvas = new GameObject("Gallery_Background_Canvas", typeof(Canvas));
        Canvas canvas = previewCanvas.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = -100;
        // Aspect-fit margins belong to the selected photo, not the live camera behind it.
        var backdrop = NatureUiTheme.Panel("Gallery_Letterbox_Background", canvas.transform,
            new Color(.08f, .12f, .1f), false);
        NatureUiTheme.Stretch(backdrop);
        backdrop.GetComponent<Graphic>().raycastTarget = false;
        if (canvas != null)
        {
            ownedPreviewTexture = texture;

            // 갤러리 이미지를 화면 전체 비율에 맞게 표시하되 찌그러지지 않도록 AspectRatioFitter 추가 (원본 상태 롤백)
            GameObject go = new GameObject("GalleryPreviewImage", typeof(RectTransform), typeof(CanvasRenderer), typeof(RawImage), typeof(AspectRatioFitter));
            go.transform.SetParent(canvas.transform, false);

            RectTransform rect = go.GetComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.sizeDelta = Vector2.zero;
            rect.anchoredPosition = Vector2.zero;

            AspectRatioFitter fitter = go.GetComponent<AspectRatioFitter>();
            fitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            fitter.aspectRatio = (float)texture.width / texture.height;

            previewImageInstance = go.GetComponent<RawImage>();
            previewImageInstance.texture = texture;
            previewImageInstance.raycastTarget = false; // 다른 UI 조작이 가능하도록 클릭(레이캐스트) 통과

            // 다른 UI 버튼/안내창들의 아래에 위치하게 정렬 순서를 가장 아래(배경 레이어)로 조정
            go.transform.SetAsLastSibling();

            if (UIManager.Instance != null)
            {
                UIManager.Instance.SetUIState(UIManager.AppState.Idle);
            }

            Debug.Log("[Gallery] 선택된 앨범 사진을 화면 배경으로 로드했습니다.");
        }
    }

    /// <summary>
    /// 화면에 표시 중인 갤러리 텍스처 프리뷰 객체를 제거하고 라이브 카메라 화면으로 환원
    /// </summary>
    public void ClearGalleryPreview()
    {
        ++pickerGeneration;
        if (previewImageInstance != null)
        {
            Destroy(previewImageInstance.gameObject);
            previewImageInstance = null;
            Debug.Log("[Gallery] 화면의 갤러리 이미지 프리뷰를 제거했습니다.");
        }
        if (previewCanvas != null) Destroy(previewCanvas);
        previewCanvas = null;
        if (ownedPreviewTexture != null)
        {
            if (PlantContext.LastTextureReference == ownedPreviewTexture) PlantContext.Clear();
            Destroy(ownedPreviewTexture);
            ownedPreviewTexture = null;
        }
    }

    private void SendImageToAI(Texture2D texture)
    {
        // 씬 내에 가동 중인 SimpleYOLLOInference 컴포넌트 탐색 (L이 두 개 들어간 스펠링 적용)
        SimpleYOLLOInference yoloEngine = FindAnyObjectByType<SimpleYOLLOInference>();

        if (yoloEngine != null)
        {
            Debug.Log("[Gallery] SimpleYOLLOInference 엔진을 발견했습니다. 이미지 분석을 요청합니다.");

            // 검증된 ExecuteInference 함수 호출을 통해 이미지 데이터 주입
            yoloEngine.ExecuteInference(texture);
        }
        else
        {
            Debug.LogError("[Gallery] 씬 내에서 SimpleYOLLOInference 컴포넌트를 찾을 수 없습니다.");
            ObservationSession.Current.Fail("사진 분석 기능을 준비하지 못했어요. 다시 시작해 주세요.", true);
        }
    }

    private void OnDestroy()
    {
        ClearGalleryPreview();
        if (_instance == this) _instance = null;
    }
}
