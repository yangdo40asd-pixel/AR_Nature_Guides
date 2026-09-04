using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class FlowerARDisplayManager : MonoBehaviour
{
    public static FlowerARDisplayManager Instance { get; private set; }

    [Header("AR 배치 설정")]
    [SerializeField] private ARRaycastManager arRaycastManager;
    [SerializeField] private Vector2 screenCenter = new Vector2(0.5f, 0.5f);

    [Header("카메라 기준 배치 (씬에서 맞춘 Transform 값)")]
    [SerializeField] private Vector3 cameraLocalPosition = new Vector3(0f, 0f, 0.6f);
    [SerializeField] private Vector3 cameraLocalEuler = new Vector3(-85f, 184f, 84f);

    [Header("식물별 3D 모델 (Resources 경로, 확장자 제외)")]
    [SerializeField] private string defaultFlowerResourcePath = "ARFlowers/Flower";
    [SerializeField] private string roseResourcePath = "ARFlowers/rose";
    [SerializeField] private float arButtonScale = 5f;
    [SerializeField] private string arButtonDisplayName = "꽃";
    [SerializeField] private Vector3 modelEulerOffset = Vector3.zero;

    [Header("배치 방식")]
    [Tooltip("true: 카메라 전방 고정 배치 (꽃이 눕지 않도록 씬에서 맞춘 값 사용)")]
    [SerializeField] private bool preferCameraFrontPlacement = true;

    private const bool Week3DisablePlantAr = true;

    private readonly List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();
    private GameObject activeFlowerModel;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (arRaycastManager == null)
            arRaycastManager = FindAnyObjectByType<ARRaycastManager>(FindObjectsInactive.Include);
    }

    public void ToggleARFlower()
    {
        if (Week3DisablePlantAr)
        {
            Debug.Log("[Week3] FlowerAR Toggle 차단. 캐릭터가 YOLO 결과에 반응합니다.");
            return;
        }

        if (activeFlowerModel != null)
        {
            ClearActiveModel();
            SetVoiceSearchPanelVisible(true);
            Debug.Log("[FlowerAR] AR 모델 숨김.");
            return;
        }

        ShowARFlowerForCurrentPlant();
        if (activeFlowerModel != null)
            SetVoiceSearchPanelVisible(false);
    }

    public void ShowARFlowerForCurrentPlant()
    {
        if (Week3DisablePlantAr)
        {
            Debug.Log("[Week3] ShowARFlowerForCurrentPlant 차단.");
            return;
        }

        string resourcePath = ResolveModelResourcePath();
        GameObject sourceModel = Resources.Load<GameObject>(resourcePath);
        if (sourceModel == null)
        {
            Debug.LogError($"[FlowerAR] Resources.Load 실패: {resourcePath}");
            return;
        }

        if (activeFlowerModel != null)
            return;

        string displayName = GetDisplayName();
        Pose placementPose = GetPlacementPose();

        activeFlowerModel = Instantiate(sourceModel);
        activeFlowerModel.name = $"AR_{displayName}";
        activeFlowerModel.transform.SetPositionAndRotation(
            placementPose.position,
            placementPose.rotation);
        activeFlowerModel.transform.localScale = Vector3.one * arButtonScale;

        Debug.Log($"[FlowerAR] '{displayName}' AR 모델 배치 완료 ({resourcePath})");

        if (TTSManager.Instance != null)
            TTSManager.Instance.Speak($"{displayName} AR을 보여줄게!");
    }

    private string GetDisplayName()
    {
        if (PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName != "알 수 없는 식물")
            return PlantContext.CurrentPlantName;

        return arButtonDisplayName;
    }

    public void ClearActiveModel()
    {
        if (activeFlowerModel != null)
        {
            Destroy(activeFlowerModel);
            activeFlowerModel = null;
        }
    }

    private Pose GetPlacementPose()
    {
        if (preferCameraFrontPlacement)
            return GetCameraFrontPose();

        if (PlantContext.HasARPlacementPose)
            return PlantContext.LastARPlacementPose.Value;

        if (arRaycastManager != null)
        {
            Vector2 screenPos = new Vector2(Screen.width * screenCenter.x, Screen.height * screenCenter.y);
            if (arRaycastManager.Raycast(screenPos, raycastHits, TrackableType.PlaneWithinPolygon) && raycastHits.Count > 0)
                return raycastHits[0].pose;
        }

        return GetCameraFrontPose();
    }

    private string ResolveModelResourcePath()
    {
        if (PlantContext.HasCurrentPlant && PlantContext.CurrentPlantName.Contains("장미"))
            return roseResourcePath;

        return defaultFlowerResourcePath;
    }

    private Pose GetCameraFrontPose()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return Pose.identity;

        Transform camTransform = cam.transform;
        Vector3 position = camTransform.TransformPoint(cameraLocalPosition);
        Quaternion rotation = camTransform.rotation * Quaternion.Euler(cameraLocalEuler + modelEulerOffset);
        return new Pose(position, rotation);
    }

    private Quaternion GetUprightFacingCameraRotation(Vector3 worldPosition)
    {
        Camera cam = Camera.main;
        if (cam == null)
            return Quaternion.Euler(modelEulerOffset);

        Vector3 toCamera = cam.transform.position - worldPosition;
        toCamera.y = 0f;
        if (toCamera.sqrMagnitude < 0.0001f)
            toCamera = cam.transform.forward;

        return Quaternion.LookRotation(toCamera.normalized, Vector3.up) * Quaternion.Euler(modelEulerOffset);
    }

    private static void SetVoiceSearchPanelVisible(bool visible)
    {
        GameObject voicePanel = SceneObjectFinder.Find("Voice_Search_Panel");
        if (voicePanel != null)
            voicePanel.SetActive(visible);
    }

    private void OnDisable()
    {
        ClearActiveModel();
    }
}