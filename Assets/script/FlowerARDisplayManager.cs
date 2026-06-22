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
    [SerializeField] private Vector3 cameraLocalPosition = new Vector3(0f, -0.0356f, 0.7353f);
    [SerializeField] private Vector3 cameraLocalEuler = new Vector3(-98.919f, 180f, 86.788f);

    [Header("AR 버튼 전용 모델 (Btn_AR 누를 때 항상 이 모델 표시)")]
    [SerializeField] private string arButtonResourcePath = "ARFlowers/Flower";
    [SerializeField] private float arButtonScale = 5f;
    [SerializeField] private string arButtonDisplayName = "꽃";

    [Header("배치 방식")]
    [Tooltip("true면 카메라 바로 앞에 띄움 (평면 인식 기다리지 않음)")]
    [SerializeField] private bool preferCameraFrontPlacement = true;

    private readonly List<ARRaycastHit> raycastHits = new List<ARRaycastHit>();
    private GameObject activeFlowerModel;

    private void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if (arRaycastManager == null)
            arRaycastManager = FindAnyObjectByType<ARRaycastManager>(FindObjectsInactive.Include);
    }

    private void Start()
    {
        BindARButtonIfPresent();
    }

    private void BindARButtonIfPresent()
    {
        GameObject arButton = GameObject.Find("Btn_AR");
        if (arButton == null)
        {
            Debug.LogWarning("[FlowerAR] Btn_AR가 없습니다. Hierarchy에서 Btn_AR를 직접 추가해 주세요.");
            return;
        }

        BindARButton(arButton);
    }

    private void BindARButton(GameObject arButton)
    {
        Button button = arButton.GetComponent<Button>();
        if (button == null)
        {
            Debug.LogWarning("[FlowerAR] Btn_AR에 Button 컴포넌트가 없습니다.");
            return;
        }

        button.onClick.RemoveListener(ToggleARFlower);
        button.onClick.AddListener(ToggleARFlower);
        Debug.Log("[FlowerAR] Btn_AR 토글 연결 완료.");
    }

    public void ToggleARFlower()
    {
        if (activeFlowerModel != null)
        {
            ClearActiveModel();
            Debug.Log("[FlowerAR] AR 모델 숨김.");
            return;
        }

        ShowARFlowerForCurrentPlant();
    }

    public void ShowARFlowerForCurrentPlant()
    {
        GameObject sourceModel = Resources.Load<GameObject>(arButtonResourcePath);
        if (sourceModel == null)
        {
            Debug.LogError($"[FlowerAR] Resources.Load 실패: {arButtonResourcePath}");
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

        Debug.Log($"[FlowerAR] '{displayName}' AR 모델 배치 완료 ({arButtonResourcePath})");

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
        if (!preferCameraFrontPlacement && PlantContext.HasARPlacementPose)
            return PlantContext.LastARPlacementPose.Value;

        if (!preferCameraFrontPlacement && arRaycastManager != null)
        {
            Vector2 screenPos = new Vector2(Screen.width * screenCenter.x, Screen.height * screenCenter.y);
            if (arRaycastManager.Raycast(screenPos, raycastHits, TrackableType.PlaneWithinPolygon) && raycastHits.Count > 0)
                return raycastHits[0].pose;
        }

        return GetCameraFrontPose();
    }

    private Pose GetCameraFrontPose()
    {
        Camera cam = Camera.main;
        if (cam == null)
            return Pose.identity;

        Transform camTransform = cam.transform;
        Vector3 position = camTransform.TransformPoint(cameraLocalPosition);
        Quaternion rotation = camTransform.rotation * Quaternion.Euler(cameraLocalEuler);
        return new Pose(position, rotation);
    }

    private void OnDisable()
    {
        ClearActiveModel();
    }
}