using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.Management;

/// <summary>Owns explicit XR startup. Screen navigation and recognition remain independent.</summary>
[DefaultExecutionOrder(-100)]
public sealed class AppStartupController : MonoBehaviour
{
    public static AppStartupController Instance { get; private set; }
    private readonly NatureStartupPolicy policy = new NatureStartupPolicy();
    private const string DefaultNotice = "꽃이나 잎을 비추고 아래 촬영 버튼을 눌러 주세요.";
    private string notice = DefaultNotice;
    private PermissionCallbacks permissionCallbacks;
    private XRManagerSettings xrManager;
    private bool ownsLoader, paused, permissionBlocked;
    private NatureStartupDeadline cameraDeadline;
    private UnityEngine.UI.Button captureButton;
    public bool HasEntered => policy.HasEntered;
    public bool CanCapture => policy.State == NatureStartupState.Ready;
    public static string ExplorationNotice => Instance != null ? Instance.notice : DefaultNotice;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;
    public static AppStartupController Ensure()
    {
        if (Instance == null)
        {
            Instance = FindAnyObjectByType<AppStartupController>(FindObjectsInactive.Include);
            if (Instance != null)
            {
                Instance.StopAllCoroutines(); Instance.policy.Cancel(); Instance.StopAR();
                Instance.permissionCallbacks = null; Instance.permissionBlocked = false;
                Instance.paused = false; Instance.notice = DefaultNotice;
            }
            else new GameObject("App_Startup").AddComponent<AppStartupController>();
        }
        return Instance;
    }
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        SetARComponents(false);
    }
    public void StartExploration()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Title) return;
        Begin();
    }
    public void RetryCamera()
    {
        if (policy.State == NatureStartupState.Limited && AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore) Begin();
    }
    private void Begin()
    {
        int id = policy.Begin();
        if (id < 0) return;
        SetNotice("카메라를 준비하고 있어요. 사진 선택과 탐험 기록도 이용할 수 있어요.");
        TitleScreenView.Instance?.SetBusy(true, "탐험을 준비하고 있어요…");
        try
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!Permission.HasUserAuthorizedPermission(Permission.Camera))
            {
                if (permissionBlocked) { PermissionResult(id, false); return; }
                permissionCallbacks = new PermissionCallbacks();
                permissionCallbacks.PermissionGranted += _ => PermissionResult(id, true);
                permissionCallbacks.PermissionDenied += _ => PermissionResult(id, false);
                permissionCallbacks.PermissionDeniedAndDontAskAgain += _ => { permissionBlocked = true; PermissionResult(id, false); };
                Permission.RequestUserPermission(Permission.Camera, permissionCallbacks);
                return;
            }
#endif
            PermissionResult(id, true);
        }
        catch (Exception ex) { StartupError(ex); }
    }
    private void PermissionResult(int id, bool granted)
    {
        if (this == null || !isActiveAndEnabled || !policy.Permission(id, granted)) return;
        permissionCallbacks = null;
        if (!granted)
        {
            SetNotice("카메라 권한이 필요해요. 사진 선택·탐험 기록·질문하기는 사용할 수 있어요. 설정에서 카메라를 허용한 뒤 ‘다시 탐험’을 눌러 주세요.");
            EnterExplore(); return;
        }
        StartCoroutine(InitializeXR(id));
    }
    private IEnumerator InitializeXR(int id)
    {
        // XRManager.InitializeLoader yields null between loaders in the installed package.
        // Pump it here so exceptions and a deadline cannot strand the title button.
        yield return null;
        xrManager = XRGeneralSettings.Instance != null ? XRGeneralSettings.Instance.Manager : null;
        string failure = null;
        IEnumerator load = null;
        if (xrManager == null || xrManager.activeLoaders.Count == 0) failure = "이 환경에서는 AR 카메라를 사용할 수 없어요.";
        else if (xrManager.activeLoader == null)
        {
            try { load = xrManager.InitializeLoader(); ownsLoader = true; }
            catch (Exception ex) { failure = ex.Message; }
        }
        var loaderDeadline = new NatureStartupDeadline(15);
        while (failure == null && load != null && policy.Accept(id, NatureStartupState.Loader))
        {
            if (paused) { yield return null; continue; }
            bool more = false;
            try { more = load.MoveNext(); }
            catch (Exception ex) { failure = ex.Message; }
            if (!more || failure != null) break;
            if (loaderDeadline.Tick(Time.unscaledDeltaTime, paused)) { failure = "AR 준비 시간이 초과됐어요."; break; }
            yield return null;
        }
        (load as IDisposable)?.Dispose();
        if (!policy.Accept(id, NatureStartupState.Loader)) yield break;
        bool ready = failure == null && xrManager != null && xrManager.activeLoader != null;
        if (ready)
        {
            try
            {
                // ARFoundation managers start their own subsystems. Do not also StartSubsystems here.
                SetARComponents(true);
                ready = FindAnyObjectByType<ARSession>(FindObjectsInactive.Include) != null &&
                    FindAnyObjectByType<ARCameraManager>(FindObjectsInactive.Include) != null;
            }
            catch (Exception ex) { failure = ex.Message; ready = false; }
        }
        policy.Loader(id, ready);
        cameraDeadline = new NatureStartupDeadline(20);
        if (!ready)
        {
            StopAR();
            SetNotice("AR 카메라를 준비하지 못했어요. 사진 선택·탐험 기록·질문하기는 사용할 수 있어요. ‘다시 탐험’으로 재시도해 주세요.");
            Debug.LogWarning("[Startup] " + (failure ?? "AR loader unavailable"));
        }
        EnterExplore();
    }
    private void Update()
    {
        if (paused) return;
        if (policy.State == NatureStartupState.Camera)
        {
            if (ARFrameProvider.Instance != null && ARFrameProvider.Instance.HasRecentFrame)
            {
                policy.Camera(policy.Generation, true); SetNotice(DefaultNotice);
            }
            else
            {
                // Let the system's AR software installation prompt finish without timing out the user's decision.
                bool expired = cameraDeadline.Tick(Time.unscaledDeltaTime, paused, ARSession.state == ARSessionState.Installing);
                if (ARSession.state == ARSessionState.Unsupported || expired)
                {
                    policy.Camera(policy.Generation, false); StopAR();
                    SetNotice("카메라 연결을 확인해 주세요. 사진으로도 탐험할 수 있어요. 권한이나 AR 지원을 확인한 뒤 ‘다시 탐험’을 눌러 주세요.");
                }
            }
        }
        if (captureButton == null) captureButton = SceneObjectFinder.Find("Btn_Capture_Main")?.GetComponent<UnityEngine.UI.Button>();
        if (captureButton != null) captureButton.interactable = CanCapture && ARFrameProvider.Instance != null && ARFrameProvider.Instance.HasRecentFrame;
    }
    private void EnterExplore()
    {
        try
        {
            TitleScreenView.Instance?.SetBusy(false, "");
            if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Title) AppScreenFlow.StartExploration();
            else if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore) NatureScreens.Instance?.Show(AppScreenFlow.CurrentScreen);
        }
        catch (Exception ex) { StartupError(ex); }
    }
    private void StartupError(Exception ex)
    {
        policy.Error(); StopAR();
        Debug.LogWarning("[Startup] " + ex.Message);
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Title)
            TitleScreenView.Instance?.SetBusy(false, "준비하지 못했어요. 시작 버튼을 다시 눌러 주세요.");
        else
        {
            int id = policy.Begin(); policy.Permission(id, false);
            SetNotice("카메라를 준비하지 못했어요. ‘다시 탐험’으로 재시도하거나 사진을 선택해 주세요.");
            TitleScreenView.Instance?.Hide();
        }
    }
    private void SetNotice(string value)
    {
        notice = value;
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore && !ObservationSession.Current.Active)
            NatureScreens.Instance?.Show(AppScreenFlow.CurrentScreen);
    }
    private static void Enable<T>(bool enabled) where T : Behaviour
    {
        foreach (var component in FindObjectsByType<T>(FindObjectsInactive.Include, FindObjectsSortMode.None)) component.enabled = enabled;
    }
    private static void SetARComponents(bool enabled)
    {
        Enable<ARSession>(enabled); Enable<ARInputManager>(enabled);
        Enable<ARCameraManager>(enabled); Enable<ARCameraBackground>(enabled);
        Enable<ARPlaneManager>(enabled); Enable<ARRaycastManager>(enabled); Enable<ARAnchorManager>(enabled);
    }
    private void StopAR()
    {
        SetARComponents(false);
        if (ownsLoader && xrManager != null)
        {
            if (xrManager.isInitializationComplete) xrManager.DeinitializeLoader();
            ownsLoader = false;
        }
    }
    private void OnApplicationPause(bool value)
    {
        paused = value;
#if UNITY_ANDROID && !UNITY_EDITOR
        if (!value && policy.State == NatureStartupState.Permission && Permission.HasUserAuthorizedPermission(Permission.Camera))
            PermissionResult(policy.Generation, true);
        if (!value && policy.State == NatureStartupState.Ready && !Permission.HasUserAuthorizedPermission(Permission.Camera))
        {
            policy.Error(); int id = policy.Begin(); policy.Permission(id, false); StopAR();
            SetNotice("카메라 권한이 꺼져 있어요. 설정에서 허용한 뒤 ‘다시 탐험’을 눌러 주세요. 사진 선택은 계속 사용할 수 있어요.");
        }
#endif
    }
    private void OnDestroy()
    {
        if (Instance != this) return;
        policy.Cancel(); permissionCallbacks = null; StopAllCoroutines(); StopAR(); Instance = null;
    }
}
