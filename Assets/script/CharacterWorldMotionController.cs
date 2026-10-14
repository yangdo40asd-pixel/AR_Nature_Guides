using UnityEngine;

/// <summary>월드 Canvas 전용 모션. 기본 루프와 반응, 퇴장 예약을 한 수명주기로 관리.</summary>
public class CharacterWorldMotionController : MonoBehaviour
{
    private Vector3 position;
    private Vector3 scale;
    private float elapsed;
    private float reactionTime;
    private float departureTime = -1f;
    private bool departureScheduled;
    private CharacterBaseMotion baseMotion;
    private CharacterReaction reaction;
    public bool IsDeparting => departureScheduled;
    public CharacterReaction CurrentReaction => reaction;
    public System.Action OnDeparted;

    public void Initialize()
    {
        position = transform.localPosition;
        scale = transform.localScale;
    }

    public void SetBaseMotion(CharacterBaseMotion motion)
    {
        bool changed = baseMotion != motion;
        baseMotion = motion;
        elapsed = 0f;
        if (changed && (motion == CharacterBaseMotion.Thinking || motion == CharacterBaseMotion.Listening || motion == CharacterBaseMotion.Hidden))
            reaction = CharacterReaction.None;
        if (motion == CharacterBaseMotion.Hidden) StopMotion();
    }

    public void PlayReaction(CharacterReaction value)
    {
        reaction = value;
        reactionTime = 0f;
        CancelDeparture();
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
        Restore();
    }

    public void StopMotion()
    {
        reaction = CharacterReaction.None;
        departureTime = -1f;
        departureScheduled = false;
        Restore();
    }

    private void Restore()
    {
        transform.localPosition = position;
        transform.localScale = scale;
        transform.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        float dt = Time.unscaledDeltaTime;
        elapsed += dt;
        Restore();
        if (baseMotion == CharacterBaseMotion.Hidden) return;
        float wave = Mathf.Sin(elapsed * (baseMotion == CharacterBaseMotion.Speaking ? 9f : 2.5f));
        transform.localPosition = position + Vector3.up * (baseMotion == CharacterBaseMotion.Speaking ? 0.004f : 0.002f) * wave;
        if (baseMotion == CharacterBaseMotion.Thinking || baseMotion == CharacterBaseMotion.Listening)
            transform.localRotation = Quaternion.Euler(0f, 0f, wave * 3f);
        if (reaction != CharacterReaction.None)
        {
            reactionTime += dt;
            float t = Mathf.Clamp01(reactionTime / 0.85f);
            float bounce = Mathf.Sin(t * Mathf.PI);
            if (reaction == CharacterReaction.Appear)
                transform.localScale = scale * Mathf.Lerp(0.55f, 1f, Mathf.SmoothStep(0f, 1f, t));
            else if (reaction == CharacterReaction.Celebrate)
            {
                transform.localPosition = position + Vector3.up * Mathf.Max(0f, Mathf.Sin(t * Mathf.PI * 4f)) * 0.012f;
                transform.localScale = Vector3.Scale(scale, new Vector3(1f - bounce * 0.04f, 1f + bounce * 0.06f, 1f));
            }
            else if (reaction == CharacterReaction.Nod)
                transform.localPosition = position - Vector3.up * Mathf.Abs(Mathf.Sin(t * Mathf.PI * 2f)) * 0.005f;
            else if (reaction == CharacterReaction.Encourage)
                transform.localScale = scale * (1f + bounce * 0.035f);
            else
                transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * Mathf.PI * 4f) * 4f);
            if (t >= 1f) reaction = CharacterReaction.None;
        }
        if (departureScheduled)
        {
            departureTime -= dt;
            if (departureTime < 0f)
            {
                float fade = Mathf.Clamp01(-departureTime / 0.4f);
                transform.localScale = scale * (1f - fade);
                if (fade >= 1f)
                {
                    StopMotion();
                    OnDeparted?.Invoke();
                }
            }
        }
    }

    private void OnDisable() { StopMotion(); }
}
