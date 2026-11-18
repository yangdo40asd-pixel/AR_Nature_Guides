using UnityEngine;
using UnityEngine.UI;
using System.Collections.Generic;
using YOLOParsing;
using TMPro; // TextMeshPro 제어를 위한 네임스페이스 추가
using UnityEngine.XR.ARFoundation; // ARRaycast용

public class YOLOVisualizer : MonoBehaviour
{
    [Header("UI 렌더링 설정")]
    [SerializeField] private Canvas arUiCanvas;
    [SerializeField] private GameObject boxPrefab;
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private TMP_FontAsset maplestoryBoldFont;

    private List<GameObject> m_ActiveInstantiatedUI = new List<GameObject>();
    private List<GameObject> active2DBoxes = new List<GameObject>();
    private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();

    private GameObject plantStatusBubble;
    private GameObject bottomNoticePanel;
    private GameObject plantDictionaryPanel;
    private GameObject plantInfoCardPanel;
    private float boxesExpireAt;
    private Vector3 capturePosition;
    private Quaternion captureRotation;
    private List<BoundingBoxPrediction> displayedPredictions;
    private Rect lastPhotoBounds;
    private Vector2 lastBoxScreenSize;

    private void Update()
    {
        if (active2DBoxes.Count == 0 && displayedPredictions == null) return;
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore)
        {
            ClearActiveUI();
            return;
        }
        if (GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery)
        {
            if (TryGetPhotoBounds(out Rect bounds) &&
                (bounds != lastPhotoBounds || lastBoxScreenSize != new Vector2(Screen.width, Screen.height)))
                Rebuild2DBoxes(displayedPredictions);
            return;
        }
        Camera camera = Camera.main;
        // 단일 촬영의 박스를 실시간 추적 박스로 오인하지 않도록 이동/시간 경과 시 정리한다.
        if (Time.unscaledTime >= boxesExpireAt || camera == null ||
            Vector3.Distance(camera.transform.position, capturePosition) > 0.02f ||
            Quaternion.Angle(camera.transform.rotation, captureRotation) > 2f)
        {
            Clear2DBoxes();
            displayedPredictions = null;
        }
    }

    public void ClearObservationVisuals() => ClearActiveUI();
    
    private void Awake()
    {
        maplestoryBoldFont = ResolveMaplestoryBoldFont();

        // ARRaycastManager를 자동으로 찾아줌 (하이어라키에 추가만 하면 됨)
        if (arRaycastManager == null)
            arRaycastManager = FindAnyObjectByType<ARRaycastManager>(FindObjectsInactive.Include);

        // AR_UI_Canvas가 arUiCanvas 슬롯에 할당되어 있다면:
        // - AR_UI_Canvas를 AR 오버레이(박스, 말풍선) 전용으로 사용하세요.
        // - Inspector에서 AR_UI_Canvas의 Render Mode를 "World Space"로 수동 설정하세요.
        //
        // ★ 중요: 만약 AR_UI_Canvas에 메인 UI(버튼, Btn_Capture_Main 등)가 들어있다면
        // 절대 World Space로 두지 마세요. "Screen Space - Overlay"로 유지해야 화면에 보입니다.
        //
        // AR 박스들은 코드가 hitPose 위치에 직접 World Space로 생성하므로
        // 메인 UI Canvas는 Screen Space Overlay로 두는 게 맞습니다.
        if (arUiCanvas != null)
        {
            Debug.Log($"[YOLOVisualizer] arUiCanvas 할당됨: {arUiCanvas.name}, Render Mode: {arUiCanvas.renderMode}");
            if (arUiCanvas.renderMode == RenderMode.WorldSpace)
            {
                Debug.LogWarning("[YOLOVisualizer] AR_UI_Canvas가 World Space입니다. 메인 UI가 이 Canvas에 있다면 Inspector에서 'Screen Space - Overlay'로 바꾸세요.");
            }

            // 2D UI 형태의 관련 패널들을 자식 객체에서 검색 (동적 바인딩)
            Transform[] children = arUiCanvas.GetComponentsInChildren<Transform>(true);
            foreach (Transform child in children)
            {
                if (child.name == "Plant_Status_Bubble")
                {
                    plantStatusBubble = child.gameObject;
                }
                else if (child.name == "Bottom_Notice_Panel")
                {
                    bottomNoticePanel = child.gameObject;
                }
                else if (child.name == "Plant_Dictionary_Panel")
                {
                    plantDictionaryPanel = child.gameObject;
                }
                else if (child.name == "Plant_Info_Card_Panel")
                {
                    plantInfoCardPanel = child.gameObject;
                }
            }
        }
    }

    private void Start()
    {
        if (arRaycastManager == null)
        {
            Debug.LogWarning("[YOLOVisualizer] ARRaycastManager가 없습니다. Week3 Screen Space 캐릭터는 그대로 동작합니다.");
        }
        if (boxPrefab == null)
        {
            Debug.LogWarning("[YOLOVisualizer] boxPrefab 미할당. Week3는 캐릭터 오버레이를 쓰므로 박스 스폰은 생략합니다.");
        }
    }

    /// <summary>
    /// YOLO 결과를 실제 AR 공간에 배치 (World Space)
    /// </summary>
    public void UpdateARVisuals(List<BoundingBoxPrediction> predictions)
    {
        ClearActiveUI();
        PlantContext.ClearARPlacementPose();
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore)
            return;

        if (predictions == null || predictions.Count == 0)
        {
            // YOLO 미검출이어도 캡처/갤러리 텍스처가 있으면 Gemini·빠른 질문 파이프라인 유지
            bool keepContext = PlantContext.LastTextureReference != null ||
                               (GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery);

            if (keepContext)
                PlantContext.SetCurrentPlant("알 수 없는 식물", 0f);
            else
                PlantContext.Clear();

            ObservationSession.Current.Reject();
            ARPlacementController.Ensure().Begin(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            CharacterDirector.Instance?.OnDetectFail();
            
            KeepNoticePanelsInactive();
            return;
        }

        BoundingBoxPrediction best = default;
        bool hasBest = false;
        if (predictions.Count > 0)
        {
            best = predictions[0];
            for (int i = 1; i < predictions.Count; i++)
            {
                if (predictions[i].confidence > best.confidence)
                    best = predictions[i];
            }
            hasBest = true;
        }

        // 화면 해상도 기준 스케일 (YOLO 640x640 → 화면)
        float scaleX = (float)Screen.width / 640f;
        float scaleY = (float)Screen.height / 640f;

        // Week 4: 최고 결과 선택 → PlantContext/크롭 확정 → 캐릭터 알림 순서를 보장한다.
        if (hasBest && PlantCatalog.TryGetLabel(best.classIndex, out string bestPlantName))
        {
            float threshold = CharacterDirector.Instance != null ? CharacterDirector.Instance.DetectionThreshold : 0.4f;
            bool accepted = ObservationSession.AcceptsDetection(bestPlantName, best.confidence, threshold);
            if (accepted)
            {
                PlantContext.SetCurrentPlant(bestPlantName, best.confidence, best.rect);
                YoloAccuracyReport.SetLiveDetection(bestPlantName, best.confidence);
                UpdateAccuracyLabel();

                ObservationSession.Current.Detect(bestPlantName, best.confidence, threshold);
                Vector2 targetPoint = new Vector2((best.rect.x + best.rect.width * 0.5f) * scaleX,
                    (640f - best.rect.y - best.rect.height * 0.5f) * scaleY);
                ARPlacementController.Ensure().Begin(targetPoint);
                CharacterDirector.Instance?.OnDetectSuccess(bestPlantName, best.confidence);
                KeepNoticePanelsInactive();
            }
            else
            {
                PlantContext.SetCurrentPlant("알 수 없는 식물", best.confidence);
                ObservationSession.Current.Reject();
                ARPlacementController.Ensure().Begin(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
                CharacterDirector.Instance?.OnDetectFail();
            }
        }
        else
        {
            PlantContext.SetCurrentPlant("알 수 없는 식물", 0f);
            ObservationSession.Current.Reject();
            ARPlacementController.Ensure().Begin(new Vector2(Screen.width * 0.5f, Screen.height * 0.5f));
            CharacterDirector.Instance?.OnDetectFail();
        }

        boxesExpireAt = Time.unscaledTime + 1.5f;
        if (Camera.main != null)
        {
            capturePosition = Camera.main.transform.position;
            captureRotation = Camera.main.transform.rotation;
        }

        Rebuild2DBoxes(predictions);
    }

    private void Rebuild2DBoxes(List<BoundingBoxPrediction> predictions)
    {
        Clear2DBoxes();
        displayedPredictions = predictions;
        lastBoxScreenSize = new Vector2(Screen.width, Screen.height);
        if (!TryGetPhotoBounds(out lastPhotoBounds) || predictions == null) return;
        RectTransform container2D = Get2DBoxContainer();
        foreach (var pred in predictions)
        {
            if (!PlantCatalog.TryGetLabel(pred.classIndex, out string plantName))
                continue;
            if (!ObservationSession.AcceptsDetection(plantName, pred.confidence,
                CharacterDirector.Instance != null ? CharacterDirector.Instance.DetectionThreshold : 0.4f)) continue;

            // 2D 스크린 공간 바운딩 박스 & 뱃지 렌더링 (카메라 화면 직관적 시각화)
            if (container2D != null)
            {
                Spawn2DScreenBox(container2D, plantName, pred);
            }

            // 공간 표시는 유효한 평면을 얻은 CharacterARPresenter만 담당한다.
        }
    }

    private bool TryGetARRaycastPose(Vector2 screenPos, out Pose pose)
    {
        pose = default;

        if (arRaycastManager == null)
            return false;

        if (arRaycastManager.Raycast(screenPos, raycastHits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon) &&
            raycastHits.Count > 0)
        {
            pose = raycastHits[0].pose;
            return true;
        }

        return false;
    }

    private static Pose GetCameraFallbackPose()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return default;

        Vector3 position = cam.transform.position + cam.transform.forward * 1.2f;
        Quaternion rotation = Quaternion.LookRotation(cam.transform.forward, Vector3.up);
        return new Pose(position, rotation);
    }

    private void SpawnDetectionBox(Pose pose, string plantName, BoundingBoxPrediction pred, float scaleX, float scaleY)
    {
        if (boxPrefab == null)
            return;

        float boxWidth = pred.rect.width * scaleX * 0.0015f;
        float boxHeight = pred.rect.height * scaleY * 0.0015f;

        GameObject uiInstance = Instantiate(boxPrefab, pose.position + Vector3.up * 0.1f, Quaternion.identity);
        if (Camera.main != null)
            uiInstance.transform.rotation = Quaternion.LookRotation(uiInstance.transform.position - Camera.main.transform.position);
        uiInstance.transform.localScale = new Vector3(boxWidth, boxHeight, 1f);

        TextMeshProUGUI[] textComponents = uiInstance.GetComponentsInChildren<TextMeshProUGUI>();
        for (int i = 0; i < textComponents.Length; i++)
        {
            if (maplestoryBoldFont != null)
                textComponents[i].font = maplestoryBoldFont;
        }

        if (textComponents.Length >= 1)
            textComponents[0].text = $"🙂 {plantName}";
        if (textComponents.Length >= 2)
            textComponents[1].text = $"{(pred.confidence * 100f):F0}%";
        if (textComponents.Length >= 3)
            textComponents[2].text = $"↑ 우와, {plantName}이다! 조금만 더 가까이 가볼까?";

        m_ActiveInstantiatedUI.Add(uiInstance);
    }

    /// <summary>
    /// 가비지 컬렉션 부담을 최소화하며 기존 생성된 UI 자원을 해제
    /// </summary>
    private void ClearActiveUI()
    {
        displayedPredictions = null;
        for (int i = m_ActiveInstantiatedUI.Count - 1; i >= 0; i--)
        {
            if (m_ActiveInstantiatedUI[i] != null)
            {
                Destroy(m_ActiveInstantiatedUI[i]);
            }
        }
        m_ActiveInstantiatedUI.Clear();

        Clear2DBoxes();
    }

    private void Clear2DBoxes()
    {
        for (int i = active2DBoxes.Count - 1; i >= 0; i--)
        {
            if (active2DBoxes[i] != null)
            {
                active2DBoxes[i].SetActive(false);
                Destroy(active2DBoxes[i]);
            }
        }
        active2DBoxes.Clear();
    }

    private RectTransform Get2DBoxContainer()
    {
        Canvas canvas = CharacterUiCanvas.Ensure();
        if (canvas == null) return null;

        Transform container = canvas.transform.Find("YOLO_2D_Box_Container");
        if (container != null)
            return container.GetComponent<RectTransform>();

        GameObject go = new GameObject("YOLO_2D_Box_Container", typeof(RectTransform));
        go.transform.SetParent(canvas.transform, false);
        go.transform.SetAsFirstSibling(); // 캐릭터 채팅창 뒤에 배치하여 자연스럽게 오버레이

        RectTransform rt = go.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        return rt;
    }

    private void Spawn2DScreenBox(RectTransform container, string plantName, BoundingBoxPrediction pred)
    {
        if (container == null || Screen.width <= 0 || Screen.height <= 0 ||
            !TryGetPhotoBounds(out Rect photo) || !NatureDetectionPolicy.TryProject(pred.rect, photo, out Rect screenBox)) return;

        GameObject boxRoot = new GameObject($"Box_{plantName}", typeof(RectTransform));
        boxRoot.transform.SetParent(container, false);
        active2DBoxes.Add(boxRoot);

        RectTransform boxRt = boxRoot.GetComponent<RectTransform>();
        boxRt.anchorMin = new Vector2(screenBox.xMin / Screen.width, screenBox.yMin / Screen.height);
        boxRt.anchorMax = new Vector2(screenBox.xMax / Screen.width, screenBox.yMax / Screen.height);
        boxRt.offsetMin = Vector2.zero;
        boxRt.offsetMax = Vector2.zero;

        // 테두리 4선 (상, 하, 좌, 우)
        Color borderColor = new Color(0.2f, 0.88f, 0.38f, 0.92f); // 산뜻한 자연 연두색
        float borderThickness = 3f;

        CreateBorderEdge(boxRoot.transform, "BorderTop", new Vector2(0f, 1f), new Vector2(1f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, borderThickness), borderColor);
        CreateBorderEdge(boxRoot.transform, "BorderBottom", new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, borderThickness), borderColor);
        CreateBorderEdge(boxRoot.transform, "BorderLeft", new Vector2(0f, 0f), new Vector2(0f, 1f), new Vector2(0f, 0.5f), new Vector2(borderThickness, 0f), borderColor);
        CreateBorderEdge(boxRoot.transform, "BorderRight", new Vector2(1f, 0f), new Vector2(1f, 1f), new Vector2(1f, 0.5f), new Vector2(borderThickness, 0f), borderColor);

        float pixelsPerUnit = container.GetComponentInParent<Canvas>().scaleFactor;
        if (!NatureDetectionPolicy.TryBadge(screenBox, photo, pixelsPerUnit, out Rect badge)) return;

        // The label stays inside the actual photo, even at its top/right edge.
        GameObject badgeObj = new GameObject("Badge", typeof(RectTransform), typeof(Image));
        badgeObj.transform.SetParent(boxRoot.transform, false);
        Image badgeImg = badgeObj.GetComponent<Image>();
        badgeImg.color = new Color(0.12f, 0.18f, 0.22f, 0.88f);
        badgeImg.raycastTarget = false;

        RectTransform badgeRt = badgeObj.GetComponent<RectTransform>();
        badgeRt.anchorMin = new Vector2(0f, 1f);
        badgeRt.anchorMax = new Vector2(0f, 1f);
        badgeRt.pivot = new Vector2(0f, 0f);
        badgeRt.anchoredPosition = new Vector2((badge.x - screenBox.x) / pixelsPerUnit,
            (badge.y - screenBox.yMax) / pixelsPerUnit);
        badgeRt.sizeDelta = new Vector2(badge.width, badge.height) / pixelsPerUnit;

        GameObject badgeTextObj = new GameObject("BadgeText", typeof(RectTransform), typeof(TextMeshProUGUI));
        badgeTextObj.transform.SetParent(badgeObj.transform, false);
        TextMeshProUGUI badgeText = badgeTextObj.GetComponent<TextMeshProUGUI>();
        if (maplestoryBoldFont != null) badgeText.font = maplestoryBoldFont;
        badgeText.fontSize = 20f;
        badgeText.color = Color.white;
        badgeText.alignment = TextAlignmentOptions.Center;
        badgeText.text = $"{plantName} {(pred.confidence * 100f):F0}%";
        badgeText.textWrappingMode = TextWrappingModes.NoWrap;
        badgeText.overflowMode = TextOverflowModes.Ellipsis;
        badgeText.raycastTarget = false;

        RectTransform textRt = badgeTextObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = new Vector2(6f, 2f);
        textRt.offsetMax = new Vector2(-6f, -2f);
    }

    private bool TryGetPhotoBounds(out Rect photo)
    {
        if (GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery)
            return GalleryManager.Instance.TryGetPreviewScreenRect(out photo);
        photo = new Rect(0, 0, Screen.width, Screen.height);
        return NatureDetectionPolicy.Valid(photo);
    }

    private static void CreateBorderEdge(Transform parent, string name, Vector2 anchorMin, Vector2 anchorMax, Vector2 pivot, Vector2 sizeDelta, Color color)
    {
        GameObject edge = new GameObject(name, typeof(RectTransform), typeof(Image));
        edge.transform.SetParent(parent, false);
        Image img = edge.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;

        RectTransform rt = edge.GetComponent<RectTransform>();
        rt.anchorMin = anchorMin;
        rt.anchorMax = anchorMax;
        rt.pivot = pivot;
        rt.anchoredPosition = Vector2.zero;
        rt.sizeDelta = sizeDelta;
    }

    private void UpdateAccuracyLabel()
    {
        GameObject labelObj = GameObject.Find("Text_Accuracy");
        if (labelObj == null)
            return;

        TextMeshProUGUI tmp = labelObj.GetComponent<TextMeshProUGUI>();
        if (tmp == null)
            return;

        if (maplestoryBoldFont != null)
            tmp.font = maplestoryBoldFont;

        tmp.text = YoloAccuracyReport.SummaryLine;
    }

    private TMP_FontAsset ResolveMaplestoryBoldFont()
    {
        if (maplestoryBoldFont != null)
            return maplestoryBoldFont;

        maplestoryBoldFont = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        return maplestoryBoldFont;
    }

    private void OnDisable()
    {
        ClearActiveUI();
        if (plantStatusBubble != null)
            plantStatusBubble.SetActive(false);
        if (bottomNoticePanel != null)
            bottomNoticePanel.SetActive(false);
    }

    private void KeepNoticePanelsInactive()
    {
        if (plantStatusBubble != null)
            plantStatusBubble.SetActive(false);

        if (bottomNoticePanel != null)
            bottomNoticePanel.SetActive(false);

        MainScreenHudController.EnforceAlwaysInactivePanels();
    }
}
