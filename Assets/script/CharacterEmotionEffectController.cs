using UnityEngine;

public enum CharacterEffect { None, Thinking, Listening, Celebrate, Encourage }

/// <summary>썸네일/월드 Canvas 공용. 도형 5개를 재사용하며 상태와 1회 효과를 구분한다.</summary>
public class CharacterEmotionEffectController : MonoBehaviour
{
    private readonly CharacterEffectGraphic[] symbols = new CharacterEffectGraphic[5];
    private RectTransform area;
    private CharacterEffect baseEffect;
    private CharacterEffect burst;
    private float elapsed;
    private float remaining;
    private Vector2 origin;
    private bool suppressed;

    public CharacterEffect ActiveEffect => suppressed ? CharacterEffect.None : burst != CharacterEffect.None ? burst : baseEffect;
    public int ElementCount { get; private set; }

    public void Initialize(RectTransform target)
    {
        area = target;
        if (ElementCount != 0) return;
        for (int i = 0; i < symbols.Length; i++)
        {
            GameObject go = new GameObject("Effect_" + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(CharacterEffectGraphic));
            go.transform.SetParent(area, false);
            CharacterEffectGraphic graphic = go.GetComponent<CharacterEffectGraphic>();
            graphic.raycastTarget = false;
            graphic.rectTransform.anchorMin = graphic.rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            graphic.rectTransform.sizeDelta = new Vector2(12f, 12f);
            symbols[i] = graphic;
            ElementCount++;
            go.SetActive(false);
        }
        origin = new Vector2(0f, area.rect.height * 0.35f);
    }

    public void SetBaseEffect(CharacterEffect effect)
    {
        baseEffect = effect;
        if (effect == CharacterEffect.Thinking || effect == CharacterEffect.Listening)
        {
            burst = CharacterEffect.None;
            remaining = 0f;
        }
        elapsed = 0f;
        Render();
    }

    public void PlayOnce(CharacterEffect effect)
    {
        if (effect != CharacterEffect.Celebrate && effect != CharacterEffect.Encourage) return;
        burst = effect;
        remaining = 0.9f;
        elapsed = 0f;
        Render();
    }

    public void SetSuppressed(bool value)
    {
        suppressed = value;
        Render();
    }

    public void StopEffects()
    {
        baseEffect = burst = CharacterEffect.None;
        remaining = elapsed = 0f;
        Render();
    }

    private void Update()
    {
        elapsed += Time.unscaledDeltaTime;
        if (remaining > 0f)
        {
            remaining -= Time.unscaledDeltaTime;
            if (remaining <= 0f) burst = CharacterEffect.None;
        }
        Render();
    }

    private void Render()
    {
        CharacterEffect effect = ActiveEffect;
        int count = effect == CharacterEffect.Thinking ? 3 : effect == CharacterEffect.Listening ? 1 : effect == CharacterEffect.None ? 0 : 5;
        for (int i = 0; i < ElementCount; i++)
        {
            CharacterEffectGraphic graphic = symbols[i];
            if (graphic == null) continue; // 씬 종료 시 자식 도형이 먼저 파괴될 수 있다.
            bool visible = i < count;
            graphic.gameObject.SetActive(visible);
            if (!visible) continue;
            float wave = 0.5f + 0.5f * Mathf.Sin(elapsed * 6f - i * 0.8f);
            Vector2 offset = Vector2.zero;
            Color tint;
            if (effect == CharacterEffect.Thinking)
            {
                graphic.Symbol = CharacterEffectGraphic.Shape.Dot;
                offset = new Vector2((i - 1) * 15f, wave * 4f);
                tint = new Color(0.25f, 0.5f, 0.35f, 0.35f + wave * 0.65f);
            }
            else if (effect == CharacterEffect.Listening)
            {
                graphic.Symbol = CharacterEffectGraphic.Shape.Wave;
                tint = new Color(0.2f, 0.55f, 0.95f, 0.6f + wave * 0.4f);
            }
            else
            {
                graphic.Symbol = CharacterEffectGraphic.Shape.Star;
                float t = Mathf.Clamp01(elapsed / 0.9f);
                float angle = (30f + i * 30f) * Mathf.Deg2Rad;
                offset = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (12f + t * 28f);
                tint = effect == CharacterEffect.Celebrate ? new Color(1f, 0.7f, 0.08f, 1f - t) : new Color(0.3f, 0.75f, 0.55f, 1f - t);
            }
            graphic.rectTransform.anchoredPosition = origin + offset;
            graphic.rectTransform.localScale = Vector3.one * (effect == CharacterEffect.Listening ? 1f + wave * 0.3f : 0.75f + wave * 0.25f);
            graphic.color = tint;
            graphic.SetVerticesDirty();
        }
    }

    private void OnDisable() { StopEffects(); }
}
