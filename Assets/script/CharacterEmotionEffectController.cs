using UnityEngine;

/// <summary>썸네일/월드 Canvas 공용. 도형 5개를 재사용하며 상태와 1회 효과를 구분한다.</summary>
public class CharacterEmotionEffectController : MonoBehaviour
{
    private readonly CharacterEffectGraphic[] symbols = new CharacterEffectGraphic[5];
    private RectTransform area;
    private readonly NatureEffectTimeline timeline = new NatureEffectTimeline();
    private bool suppressed;

    public CharacterEffect ActiveEffect => suppressed ? CharacterEffect.None : timeline.Active;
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
    }

    public void SetBaseEffect(CharacterEffect effect)
    {
        timeline.SetBase(effect);
        Render();
    }

    public void PlayOnce(CharacterEffect effect)
    {
        timeline.Play(effect);
        Render();
    }

    public void SetSuppressed(bool value)
    {
        suppressed = value;
        Render();
    }

    public void StopEffects()
    {
        timeline.Stop();
        Render();
    }

    private void Update()
    {
        if(timeline.Active==CharacterEffect.None)return;
        timeline.Tick(Time.unscaledDeltaTime);
        Render();
    }

    private void Render()
    {
        CharacterEffect effect = ActiveEffect;
        for (int i = 0; i < ElementCount; i++)
        {
            CharacterEffectGraphic graphic = symbols[i];
            if (graphic == null) continue; // 씬 종료 시 자식 도형이 먼저 파괴될 수 있다.
            var frame=NatureEffectPolicy.Frame(effect,timeline.Time,i,area.rect.width,area.rect.height);
            bool visible = frame.Visible;
            graphic.gameObject.SetActive(visible);
            if (!visible) continue;
            graphic.Symbol=(CharacterEffectGraphic.Shape)frame.Shape;
            Color tint=effect==CharacterEffect.Listening?new Color(.2f,.55f,.95f):effect==CharacterEffect.Celebrate?new Color(1,.74f,.15f):
                effect==CharacterEffect.NotFound?new Color(.67f,.48f,.24f):new Color(.25f,.65f,.4f);
            tint.a=frame.Alpha;
            float size=Mathf.Clamp(area.rect.width*.085f,10,22);
            graphic.rectTransform.sizeDelta=Vector2.one*size;
            graphic.rectTransform.anchoredPosition=new Vector2(frame.X,frame.Y);
            graphic.rectTransform.localScale=Vector3.one*frame.Scale;
            graphic.rectTransform.localRotation=Quaternion.Euler(0,0,frame.Angle);
            graphic.color = tint;
            graphic.SetVerticesDirty();
        }
    }

    private void OnDisable() { StopEffects(); }
    private void OnApplicationPause(bool paused) { if(paused)StopEffects(); }
}
