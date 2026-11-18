using UnityEngine;

/// <summary>Decorative title-only motion; no Director, speech or observation callbacks.</summary>
public sealed class TitleCharacterMotion : MonoBehaviour
{
    private RectTransform target;
    private CanvasGroup opacity;
    private Vector2 position;
    private Quaternion rotation;
    private Vector3 scale;
    private float elapsed;
    private int index;
    private void Awake()
    {
        target = (RectTransform)transform; position = target.anchoredPosition;
        rotation = target.localRotation; scale = target.localScale;
        opacity = gameObject.AddComponent<CanvasGroup>(); opacity.blocksRaycasts = false;
    }
    public void Configure(int value) => index = value;
    public void Restart() { elapsed = 0; ResetPose(); }
    private void OnEnable() { elapsed = 0; ResetPose(); }
    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        float intro = Mathf.SmoothStep(0, 1, Mathf.Clamp01((elapsed - index * .12f) / .65f));
        float phase = elapsed * 1.65f + index * 1.8f;
        // One member greets at a time in separate three-second slots.
        float turn = elapsed % 12f - index * 3f;
        float wave = turn > 1 && turn < 2.5f ? Mathf.Sin((turn - 1) / 1.5f * Mathf.PI * 2) * 3 : 0;
        target.anchoredPosition = position + new Vector2(0, Mathf.Sin(phase) * 6 + (intro - 1) * 16);
        target.localScale = scale * ((.96f + .04f * intro) * (1 + .012f * Mathf.Sin(phase)));
        target.localRotation = rotation * Quaternion.Euler(0, 0, wave);
        opacity.alpha = intro;
    }
    private void ResetPose()
    {
        if (target == null) return;
        target.anchoredPosition = position; target.localRotation = rotation; target.localScale = scale;
        if (opacity != null) opacity.alpha = 1;
    }
    private void OnDisable() { elapsed = 0; ResetPose(); }
}
