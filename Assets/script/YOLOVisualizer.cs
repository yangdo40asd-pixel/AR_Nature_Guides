using UnityEngine;
using System.Collections.Generic;
using YOLOParsing;
using TMPro; // TextMeshPro 제어를 위한 네임스페이스 추가
using UnityEngine.XR.ARFoundation; // ARRaycast용

public class YOLOVisualizer : MonoBehaviour
{
    [Header("식물 라벨 데이터베이스")]
    [SerializeField] private string[] plantLabels = new string[] { "데이지", "민들레", "장미", "해바라기", "튤립" };

    [Header("UI 렌더링 설정")]
    [SerializeField] private Canvas arUiCanvas;
    [SerializeField] private GameObject boxPrefab;
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private TMP_FontAsset maplestoryBoldFont;

    private List<GameObject> m_ActiveInstantiatedUI = new List<GameObject>();
    private List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();

    private GameObject plantStatusBubble;
    private GameObject bottomNoticePanel;
    private GameObject plantDictionaryPanel;
    private GameObject plantInfoCardPanel;
    
    private string lastSpokenPlantName = ""; // 자동 TTS 중복 발화 방지용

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
            Debug.LogError("[YOLOVisualizer] ARRaycastManager를 찾을 수 없습니다. XR Origin에 ARRaycastManager를 추가했는지 확인하세요.");
        }
        if (boxPrefab == null)
        {
            Debug.LogError("[YOLOVisualizer] boxPrefab이 비어있습니다. Inspector에서 YOLO_Box_Instance 프리팹을 드래그해서 연결해주세요. (Btn_Capture_Main 버튼 오브젝트가 아니라, YOLOVisualizer 스크립트가 붙은 오브젝트의 Inspector에서 설정하는 거예요)");
        }
    }

    /// <summary>
    /// YOLO 결과를 실제 AR 공간에 배치 (World Space)
    /// </summary>
    public void UpdateARVisuals(List<BoundingBoxPrediction> predictions)
    {
        ClearActiveUI();

        // Week 3: CharacterDirector에 결과 전달
        if (CharacterDirector.Instance != null)
        {
            CharacterDirector.Instance.ProcessYOLOResults(predictions);
        }

        if (predictions == null || predictions.Count == 0)
        {
            // YOLO 미검출이어도 캡처/갤러리 텍스처가 있으면 Gemini·빠른 질문 파이프라인 유지
            bool keepContext = PlantContext.LastTextureReference != null ||
                               (GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery);

            if (keepContext)
                PlantContext.SetCurrentPlant("알 수 없는 식물", 0f);
            else
                PlantContext.Clear();
            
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

        if (hasBest && arRaycastManager != null &&
            !(GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery))
        {
            float bestCenterX = (best.rect.x + best.rect.width * 0.5f) * scaleX;
            float bestCenterY = (640f - (best.rect.y + best.rect.height * 0.5f)) * scaleY;
            Vector2 bestScreenPos = new Vector2(bestCenterX, bestCenterY);

            if (arRaycastManager.Raycast(bestScreenPos, raycastHits, UnityEngine.XR.ARSubsystems.TrackableType.PlaneWithinPolygon) &&
                raycastHits.Count > 0)
            {
                PlantContext.SetARPlacementPose(raycastHits[0].pose);
            }
        }

        // 현재 감지된 식물 업데이트 (struct라 null 불가)
        if (hasBest)
        {
            if (best.classIndex >= 0 && best.classIndex < plantLabels.Length)
            {
                string plantName = plantLabels[best.classIndex];
                float confidence = best.confidence;
                
                // [자동 TTS] 이전에 말한 식물과 다른 새 식물이 인식되었을 때만 한 번 발화
                if (plantName != lastSpokenPlantName && TTSManager.Instance != null)
                {
                    lastSpokenPlantName = plantName;
                    TTSManager.Instance.Speak($"{plantName}를 발견했어요!");
                }
                
                PlantContext.SetCurrentPlant(plantName, confidence, best.rect);
                YoloAccuracyReport.SetLiveDetection(plantName, confidence);
                UpdateAccuracyLabel();

                KeepNoticePanelsInactive();
            }
        }

        foreach (var pred in predictions)
        {
            if (pred.classIndex >= plantLabels.Length || pred.classIndex < 0) continue;

            string plantName = plantLabels[pred.classIndex];

            // 갤러리 이미지 열람 중이면 AR 공간 평면이 없으므로 AR Raycast 및 3D UI 생성을 생략합니다.
            if (GalleryManager.Instance != null && GalleryManager.Instance.IsViewingGallery)
            {
                continue;
            }

            // 검출 박스 중심의 화면 좌표 계산
            float centerX = (pred.rect.x + pred.rect.width * 0.5f) * scaleX;
            float centerY = (640f - (pred.rect.y + pred.rect.height * 0.5f)) * scaleY; // Y축 반전 보정
            Vector2 screenPos = new Vector2(centerX, centerY);

            if (TryGetARRaycastPose(screenPos, out Pose placementPose))
            {
                SpawnDetectionBox(placementPose, plantName, pred, scaleX, scaleY);
            }
            else
            {
                SpawnDetectionBox(GetCameraFallbackPose(), plantName, pred, scaleX, scaleY);
                Debug.LogWarning("[AR] Raycast 실패 → 카메라 전방 fallback 배치");
            }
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
        for (int i = m_ActiveInstantiatedUI.Count - 1; i >= 0; i--)
        {
            if (m_ActiveInstantiatedUI[i] != null)
            {
                Destroy(m_ActiveInstantiatedUI[i]);
            }
        }
        m_ActiveInstantiatedUI.Clear();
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
        KeepNoticePanelsInactive();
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