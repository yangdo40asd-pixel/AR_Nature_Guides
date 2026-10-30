using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 채팅창 초상화와, 유효한 AR 평면 위치가 있을 때의 공간 캐릭터 표시.
/// </summary>
[DefaultExecutionOrder(-5)]
public class CharacterARPresenter : MonoBehaviour
{
    public static CharacterARPresenter Instance { get; private set; }

    public const string AnchorName = "Character_AR_Anchor";
    private GameObject worldRoot;
    private Image worldPortrait;
    private Canvas worldCanvas;
    private CharacterWorldMotionController worldMotion;
    private CharacterEmotionEffectController worldEffects;
    private readonly Sprite[] portraits = new Sprite[3];
    private int observationId = -1;
    private CharacterDirector.CrewRole currentRole;
    public bool IsWorldVisible => worldRoot != null && worldRoot.activeInHierarchy && worldCanvas != null && worldCanvas.enabled;
    public bool HasWorldPlacement => worldRoot != null && observationId >= 0;
    public int ObservationId => observationId;
    public CharacterEffect WorldEffect => worldEffects != null ? worldEffects.ActiveEffect : CharacterEffect.None;
    public CharacterDirector.CrewRole WorldRole => currentRole;

    public static bool CanShowWorld(AppScreenFlow.Screen screen, bool isGallery, bool hasMatchingPose)
    {
        return NaturePlacementPolicy.CanDisplay((NatureScreen)screen, isGallery, hasMatchingPose);
    }

    public bool BeginObservation(int id, string plantName, Pose? pose, bool isGallery)
    {
        HideWorld();
        observationId = id;
        bool validPose = pose.HasValue && NaturePlacementPolicy.ValidPoint(
            pose.Value.position.x, pose.Value.position.y, pose.Value.position.z);
        if (!CanShowWorld(AppScreenFlow.CurrentScreen, isGallery, validPose) || Camera.main == null)
            return false;
        EnsureWorldVisuals();
        if (worldRoot == null) return false;
        Vector3 right = Vector3.ProjectOnPlane(Camera.main.transform.right, Vector3.up).normalized;
        float distance = Vector3.Distance(Camera.main.transform.position, pose.Value.position);
        bool placeLeft = Camera.main.WorldToViewportPoint(pose.Value.position).x > 0.6f;
        worldRoot.transform.position = pose.Value.position + right * Mathf.Clamp(distance * 0.16f, 0.08f, 0.2f) * (placeLeft ? -1f : 1f);
        worldRoot.SetActive(true);
        worldCanvas.enabled = true;
        SetWorldRole(ObservationSession.Current.Role == "Detective" ? CharacterDirector.CrewRole.Detective : CharacterDirector.CrewRole.Sprout);
        worldMotion.SetBaseMotion(CharacterBaseMotion.Idle);
        worldMotion.PlayReaction(CharacterReaction.Appear);
        worldEffects.SetBaseEffect(CharacterEffect.None);
        CharacterChatController.Instance?.SuppressEffects(true);
        return true;
    }

    public Vector3 BubblePosition => worldCanvas != null ? worldCanvas.transform.TransformPoint(new Vector3(0,230,0)) : Vector3.zero;
    public void AttachTo(Transform support) { if (worldRoot != null) worldRoot.transform.SetParent(support, true); }

    public bool AcceptsObservation(int id) => observationId == id;

    public void SetWorldRole(CharacterDirector.CrewRole role)
    {
        currentRole = role;
        if (worldPortrait != null) worldPortrait.sprite = portraits[(int)role];
    }

    public void SetWorldState(CharacterBaseMotion motion)
    {
        if (!IsWorldVisible) return;
        worldMotion.SetBaseMotion(motion);
        CharacterEffect effect = motion == CharacterBaseMotion.Thinking ? CharacterEffect.Thinking :
            motion == CharacterBaseMotion.Listening ? CharacterEffect.Listening : CharacterEffect.None;
        worldEffects.SetBaseEffect(effect);
    }

    public void PlayWorldReaction(CharacterReaction reaction)
    {
        if (!IsWorldVisible) return;
        CharacterEffect effect=reaction==CharacterReaction.Celebrate?CharacterEffect.Celebrate:
            reaction==CharacterReaction.FailShake&&ObservationSession.Current.Outcome==ObservationOutcome.NotFound?CharacterEffect.NotFound:CharacterEffect.None;
        if(effect!=CharacterEffect.None&&!NatureObservationEffects.Shared.TryPlay(observationId,effect))return;
        worldMotion.PlayReaction(reaction);
        if (effect != CharacterEffect.None) worldEffects.PlayOnce(effect);
        if (reaction == CharacterReaction.Encourage) worldEffects.PlayOnce(CharacterEffect.Encourage);
    }

    public void CancelDeparture()
    {
        if (worldMotion != null) worldMotion.CancelDeparture();
    }

    public void ScheduleDeparture(int id)
    {
        if (!ObservationSession.Current.Active && IsWorldVisible && AcceptsObservation(id)) worldMotion.ScheduleDeparture(1.2f);
    }

    public void HideWorld()
    {
        if (worldMotion != null) worldMotion.StopMotion();
        if (worldEffects != null) worldEffects.StopEffects();
        if (worldRoot != null) worldRoot.SetActive(false);
        observationId = -1;
        CharacterChatController.Instance?.SuppressEffects(false);
    }

    private void EnsureWorldVisuals()
    {
        if (worldRoot != null) return;
        worldRoot = new GameObject("Character_World_Root");
        worldRoot.SetActive(false);
        GameObject canvasObject = new GameObject("Character_World_Canvas", typeof(RectTransform), typeof(Canvas));
        canvasObject.transform.SetParent(worldRoot.transform, false);
        RectTransform rect = canvasObject.GetComponent<RectTransform>();
        rect.sizeDelta = new Vector2(180f, 240f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.localScale = Vector3.one * (0.18f / 240f);
        worldCanvas = canvasObject.GetComponent<Canvas>();
        worldCanvas.renderMode = RenderMode.WorldSpace;
        worldCanvas.sortingOrder = 20;
        GameObject portraitObject = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
        portraitObject.transform.SetParent(rect, false);
        worldPortrait = portraitObject.GetComponent<Image>();
        worldPortrait.raycastTarget = false;
        worldPortrait.preserveAspect = true;
        RectTransform imageRect = worldPortrait.rectTransform;
        imageRect.anchorMin = imageRect.anchorMax = new Vector2(0.5f, 0f);
        imageRect.pivot = new Vector2(0.5f, 0f);
        imageRect.sizeDelta = new Vector2(180f, 200f);
        imageRect.anchoredPosition = Vector2.zero;
        string[] paths = { "Character/char_idle", "Character/char_success", "Character/char_fail" };
        // 배경 여백을 제외한 UV 사각형. 원본 PNG는 수정하지 않는다.
        Rect[] uv = { new Rect(0.215f, 0.07f, 0.63f, 0.875f), new Rect(0.316f, 0.063f, 0.375f, 0.88f), new Rect(0.28f, 0.023f, 0.473f, 0.943f) };
        for (int i = 0; i < paths.Length; i++)
        {
            Sprite source = Resources.Load<Sprite>(paths[i]);
            if (source == null) continue;
            Rect crop = new Rect(uv[i].x * source.texture.width, uv[i].y * source.texture.height,
                uv[i].width * source.texture.width, uv[i].height * source.texture.height);
            portraits[i] = Sprite.Create(source.texture, crop, new Vector2(0.5f, 0f), 100f);
        }
        GameObject effectsObject = new GameObject("Effects", typeof(RectTransform), typeof(CharacterEmotionEffectController));
        effectsObject.transform.SetParent(rect, false);
        RectTransform effectsRect = effectsObject.GetComponent<RectTransform>();
        effectsRect.anchorMin = effectsRect.anchorMax = new Vector2(0.5f, 0f);
        effectsRect.pivot = new Vector2(0.5f, 0f);
        effectsRect.sizeDelta = new Vector2(190f, 54f);
        effectsRect.anchoredPosition = new Vector2(0f, 180f);
        worldEffects = effectsObject.GetComponent<CharacterEmotionEffectController>();
        worldEffects.Initialize(effectsRect);
        worldMotion = canvasObject.AddComponent<CharacterWorldMotionController>();
        worldMotion.Initialize();
        worldMotion.OnDeparted = HideWorld;
    }

    private void LateUpdate()
    {
        if (worldRoot == null || observationId < 0) return;
        var session = ObservationSession.Current;
        if (observationId != session.Id) { HideWorld(); return; }
        bool show = CanShowWorld(AppScreenFlow.CurrentScreen, session.Source == ObservationSource.Gallery, session.PlacementValid);
        worldRoot.SetActive(show);
        CharacterChatController.Instance?.SuppressEffects(show);
        if (!show) return;
        Camera camera = Camera.main;
        if (camera == null) { worldCanvas.enabled = false; return; }
        float distance = Vector3.Distance(camera.transform.position, worldRoot.transform.position);
        worldRoot.transform.rotation = Quaternion.LookRotation(worldRoot.transform.position - camera.transform.position, Vector3.up);
        worldRoot.transform.localScale = Vector3.one * NatureCharacterLayout.Scale(distance,camera.fieldOfView,Screen.safeArea.height/Mathf.Max(1,camera.pixelHeight));
        Vector3 point=camera.WorldToScreenPoint(worldCanvas.transform.position);
        worldCanvas.enabled = distance >= 0.2f && point.z > 0 && point.x>=0&&point.x<=Screen.width&&point.y>=0&&point.y<=Screen.height;
        if(!worldCanvas.enabled)return;
        if(NatureScreens.Instance!=null && NatureScreens.Instance.TryGetCharacterScreenArea(out Rect area))
        {
            float pixelsPerWorld=camera.pixelHeight/(2*Mathf.Max(.2f,point.z)*Mathf.Tan(camera.fieldOfView*Mathf.Deg2Rad*.5f));
            float height=.15f*worldRoot.transform.localScale.x*pixelsPerWorld;
            if(NatureCharacterLayout.Place(point.x,point.y,height*.9f,height,area.xMin,area.yMin,area.xMax,area.yMax,out float x,out float y))
                worldCanvas.transform.position=camera.ScreenToWorldPoint(new Vector3(x,y,point.z));
            else worldCanvas.enabled=false;
        }
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void OnDestroy()
    {
        HideWorld();
        if (worldRoot != null) Destroy(worldRoot);
        foreach (Sprite portrait in portraits) if (portrait != null) Destroy(portrait);
        if (Instance == this)
            Instance = null;
    }

    private void OnDisable() { HideWorld(); }

    public void ShowExplorer()
    {
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.SetPortraitExplorer();
    }

    public void ShowSprout()
    {
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.SetPortraitSprout();
    }

    public void ShowDetective()
    {
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.SetPortraitDetective();
    }

    public void ShowSuccess() => ShowSprout();
    public void ShowFail() => ShowDetective();
    public void ShowIdle() => ShowExplorer();

    public void Hide()
    {
        HideWorld();
        if (SpeechBubbleView.Instance != null)
            SpeechBubbleView.Instance.Hide();
    }

    public void RefreshVisibility()
    {
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore &&
            (CharacterDirector.Instance == null || CharacterDirector.Instance.CurrentState == CharacterDirector.CharacterState.Hidden))
        {
            ShowIdle();
        }
    }
}
