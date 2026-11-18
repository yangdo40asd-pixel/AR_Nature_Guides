using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

/// <summary>Placement belongs to a capture, never to a chat request. Only tracked plane hits are used.</summary>
public class ARPlacementController : MonoBehaviour
{
    public static ARPlacementController Instance { get; private set; }
    private ARRaycastManager raycaster;
    private ARPlaneManager planes;
    private ARAnchorManager anchors;
    private ARPlane plane;
    private ARAnchor anchor;
    private readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();
    private readonly List<RaycastResult> uiHits = new List<RaycastResult>();
    private int owner = -1, attempts;
    private Vector2 point;
    private Vector3 capturePosition;
    private Quaternion captureRotation;
    private float nextAttempt;
    private string shownRole;
    public static ARPlacementController Ensure()
    {
        if (Instance == null) new GameObject("AR_Placement_Controller").AddComponent<ARPlacementController>();
        return Instance;
    }
    private void Awake() { Instance = this; }
    public void Begin(Vector2 screenPoint)
    {
        ResetPlacement();
        var session = ObservationSession.Current;
        if (!session.CanPlace || Camera.main == null) return;
        owner = session.Id; point = screenPoint;
        capturePosition = Camera.main.transform.position; captureRotation = Camera.main.transform.rotation;
        TryPlace(point); nextAttempt = Time.unscaledTime + 0.6f;
    }
    private void ResolveManagers()
    {
        if (raycaster == null) raycaster = FindAnyObjectByType<ARRaycastManager>(FindObjectsInactive.Include);
        if (planes == null) planes = FindAnyObjectByType<ARPlaneManager>(FindObjectsInactive.Include);
        if (anchors == null) anchors = FindAnyObjectByType<ARAnchorManager>(FindObjectsInactive.Include);
    }
    private bool TryPlace(Vector2 position)
    {
        attempts++;
        ResolveManagers();
        if (owner != ObservationSession.Current.Id || !ObservationSession.Current.CanPlace || raycaster == null || planes == null) return false;
        if (!raycaster.Raycast(position, hits, TrackableType.PlaneWithinPolygon) || hits.Count == 0) return false;
        ARPlane hitPlane = planes.GetPlane(hits[0].trackableId);
        if (hitPlane == null || hitPlane.trackingState != TrackingState.Tracking) return false;
        plane = hitPlane;
        if (anchors != null && anchors.subsystem != null && anchors.subsystem.subsystemDescriptor.supportsTrackableAttachments)
        {
            try { anchor = anchors.AttachAnchor(plane, hits[0].pose); }
            catch (System.Exception) { anchor = null; } // Plane transform remains the tracked reference.
        }
        PlantContext.SetARPlacementPose(hits[0].pose, ObservationSession.Current.PlantName);
        bool visible = CharacterARPresenter.Instance != null && CharacterARPresenter.Instance.BeginObservation(
            owner, ObservationSession.Current.PlantName, hits[0].pose, false);
        if (!visible)
        {
            if (anchor != null && anchors != null) anchors.TryRemoveAnchor(anchor);
            anchor = null; plane = null; PlantContext.ClearARPlacementPose(); return false;
        }
        CharacterARPresenter.Instance.AttachTo(anchor != null ? anchor.transform : plane.transform);
        ObservationSession.Current.SetPlacement(true);
        shownRole = null; RefreshRole(); return true;
    }
    public void RefreshRole()
    {
        var session = ObservationSession.Current;
        if (owner != session.Id || plane == null || !session.PlacementValid) return;
        var presenter = CharacterARPresenter.Instance;
        if (presenter == null) return;
        var role = session.Role == "Detective" ? CharacterDirector.CrewRole.Detective : CharacterDirector.CrewRole.Sprout;
        presenter.SetWorldRole(role);
        if (shownRole != session.Role)
        {
            if (presenter.PlayWorldReaction(role == CharacterDirector.CrewRole.Sprout ? CharacterReaction.Celebrate : CharacterReaction.FailShake,
                placementResult: true))
                shownRole = session.Role;
        }
    }
    private void Update()
    {
        var session = ObservationSession.Current;
        if (owner < 0) return;
        if (owner != session.Id || !session.CanPlace) { ResetPlacement(); return; }
        if ((session.PlacementValid && (plane == null || CharacterARPresenter.Instance == null || !CharacterARPresenter.Instance.HasWorldPlacement)) || (plane != null && (!session.PlacementValid || plane.trackingState != TrackingState.Tracking ||
            (anchor != null && anchor.trackingState != TrackingState.Tracking))))
        {
            ResetPlacement(); owner = session.Id; attempts = 4;
        }
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore) return;
        if (plane != null) { RefreshRole(); return; }
        var camera = Camera.main;
        if (camera != null && attempts < 4 && Time.unscaledTime >= nextAttempt)
        {
            // A moved camera must not reuse the old photo's pixel as a new plant location.
            if (Vector3.Distance(capturePosition, camera.transform.position) > 0.025f ||
                Quaternion.Angle(captureRotation, camera.transform.rotation) > 2f) attempts = 4;
            else if (NaturePlacementPolicy.CanRetry(owner, session, attempts, Time.unscaledTime, nextAttempt,
                Vector3.Distance(capturePosition, camera.transform.position), Quaternion.Angle(captureRotation, camera.transform.rotation)))
            { TryPlace(point); nextAttempt = Time.unscaledTime + 0.6f; }
        }
        bool pressed = false; Vector2 tap = default;
        if (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame)
        { pressed = true; tap = Touchscreen.current.primaryTouch.position.ReadValue(); }
        else if (Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame)
        { pressed = true; tap = Mouse.current.position.ReadValue(); }
        if (!pressed) return;
        if (EventSystem.current != null)
        {
            uiHits.Clear();
            EventSystem.current.RaycastAll(new PointerEventData(EventSystem.current) { position = tap }, uiHits);
            foreach (var hit in uiHits)
                if (hit.gameObject.GetComponentInParent<Selectable>() != null ||
                    hit.gameObject.GetComponentInParent<ScrollRect>() != null ||
                    hit.gameObject.GetComponentInParent<NatureScreens>() != null) return;
        }
        TryPlace(tap);
    }
    public void ResetPlacement()
    {
        CharacterARPresenter.Instance?.AttachTo(null);
        CharacterARPresenter.Instance?.HideWorld();
        if (anchor != null)
        {
            if (anchors != null) anchors.TryRemoveAnchor(anchor);
            else Destroy(anchor.gameObject);
        }
        anchor = null; plane = null; owner = -1; attempts = 0; shownRole = null;
        ObservationSession.Current.SetPlacement(false);
        PlantContext.ClearARPlacementPose();
    }
    private void OnDestroy() { ResetPlacement(); if (Instance == this) Instance = null; }
}
