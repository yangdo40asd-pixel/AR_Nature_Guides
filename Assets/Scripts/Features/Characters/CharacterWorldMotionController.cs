using UnityEngine;

/// <summary>Animates the portrait around its feet while the world canvas stays anchored.</summary>
public class CharacterWorldMotionController : MonoBehaviour
{
    private RectTransform portrait;
    private Vector2 position;
    private Vector3 scale;
    private Quaternion rotation;
    private float elapsed;
    private float reactionTime;
    private float departureTime = -1f;
    private bool departureScheduled;
    private bool visible;
    private CharacterBaseMotion baseMotion;
    private CharacterReaction reaction;
    public bool IsDetective { get; set; }
    public bool ResultCueReached => reaction == CharacterReaction.None ||
        reactionTime >= NatureWorldReaction.EffectCue(reaction);
    public System.Action OnDeparted;

    public void Initialize()
    {
        portrait = (RectTransform)transform;
        position = portrait.anchoredPosition;
        scale = portrait.localScale;
        rotation = portrait.localRotation;
    }

    public void SetBaseMotion(CharacterBaseMotion motion)
    {
        if (baseMotion == motion) return;
        baseMotion = motion;
        elapsed = 0f;
        if (motion == CharacterBaseMotion.Hidden) StopMotion();
    }

    public void SetVisible(bool value) => visible = value;

    public void PrepareAppearance()
    {
        StopMotion();
        reaction = CharacterReaction.Appear;
        Apply(NatureWorldReaction.Sample(reaction, 0f));
    }

    public bool TryPlayReaction(CharacterReaction value)
    {
        if (!visible || value == CharacterReaction.None || reaction != CharacterReaction.None) return false;
        reaction = value;
        reactionTime = 0f;
        CancelDeparture();
        return true;
    }

    public void ScheduleDeparture(float delay)
    {
        departureTime = Mathf.Max(0f, delay);
        departureScheduled = true;
    }

    public void CancelDeparture()
    {
        departureTime = -1f;
        departureScheduled = false;
    }

    public void StopMotion()
    {
        reaction = CharacterReaction.None;
        reactionTime = elapsed = 0f;
        visible = false;
        CancelDeparture();
        if (portrait != null) Apply(NatureWorldReaction.Rest);
    }

    private void Apply(NatureWorldPose pose)
    {
        portrait.anchoredPosition = position + new Vector2(pose.X, pose.Y);
        portrait.localScale = Vector3.Scale(scale, new Vector3(pose.ScaleX, pose.ScaleY, 1f));
        portrait.localRotation = rotation * Quaternion.Euler(0f, 0f, pose.Degrees);
    }

    private void Update()
    {
        if (!visible || portrait == null || baseMotion == CharacterBaseMotion.Hidden) return;
        float dt = Time.unscaledDeltaTime;
        if (reaction != CharacterReaction.None)
        {
            reactionTime += dt;
            Apply(NatureWorldReaction.Sample(reaction, reactionTime));
            if (reactionTime >= NatureWorldReaction.Duration(reaction))
            {
                reaction = CharacterReaction.None;
                elapsed = 0f;
            }
        }
        else
        {
            elapsed += dt;
            bool speaking = baseMotion == CharacterBaseMotion.Speaking;
            float wave = Mathf.Sin(elapsed * (speaking ? 9f : IsDetective ? 1.8f : 2.5f));
            bool leaning = baseMotion == CharacterBaseMotion.Thinking || baseMotion == CharacterBaseMotion.Listening;
            float tilt = wave * (leaning ? 4.5f : IsDetective && !speaking ? 1.5f : 0f);
            float stretch = speaking ? Mathf.Max(0f, wave) * .04f : 0f;
            Apply(new NatureWorldPose(y: wave * (speaking ? 8f : 4f), degrees: tilt,
                scaleX: 1f - stretch * .5f, scaleY: 1f + stretch));
        }
        if (departureScheduled)
        {
            departureTime -= dt;
            if (departureTime < 0f)
            {
                float fade = Mathf.Clamp01(-departureTime / 0.4f);
                portrait.localScale *= 1f - fade;
                if (fade >= 1f)
                {
                    StopMotion();
                    OnDeparted?.Invoke();
                }
            }
        }
    }

    private void OnDisable() { SetVisible(false); }
}
