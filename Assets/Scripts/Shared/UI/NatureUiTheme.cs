using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public static class NatureUiTheme
{
    public static readonly Color Background = new Color(0.965f, 0.975f, 0.94f);
    public static readonly Color Ink = new Color(0.12f, 0.23f, 0.19f);
    public static readonly Color Green = new Color(0.2f, 0.43f, 0.3f);
    public static readonly Color Pale = new Color(0.89f, 0.94f, 0.86f);
    public static readonly Color Muted = new Color(0.38f, 0.47f, 0.42f);
    public static TMP_FontAsset Font => Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
    public static RectTransform Rect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform)); obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }
    public static void Stretch(RectTransform rect, float left = 0, float bottom = 0, float right = 0, float top = 0)
    {
        rect.anchorMin = Vector2.zero; rect.anchorMax = Vector2.one;
        rect.offsetMin = new Vector2(left, bottom); rect.offsetMax = new Vector2(-right, -top);
    }
    public static RectTransform Panel(string name, Transform parent, Color color, bool rounded = true)
    {
        var rect = Rect(name, parent);
        // Establish the dependency before Graphic/RectMask2D callbacks can run.
        rect.gameObject.AddComponent<CanvasRenderer>();
        Graphic graphic = rounded ? (Graphic)rect.gameObject.AddComponent<NatureRoundedPanel>() : rect.gameObject.AddComponent<Image>();
        graphic.color = color; return rect;
    }
    public static TextMeshProUGUI Text(string name, Transform parent, string value, float size = 30, Color? color = null)
    {
        var rect = Rect(name, parent); var tmp = rect.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.font = Font; tmp.text = value ?? ""; tmp.fontSize = size; tmp.color = color ?? Ink;
        tmp.enableWordWrapping = true; tmp.richText = false; tmp.raycastTarget = false;
        tmp.overflowMode = TextOverflowModes.Overflow;
        return tmp;
    }
    public static LayoutElement Height(Component component, float height)
    {
        var layout = component.GetComponent<LayoutElement>() ?? component.gameObject.AddComponent<LayoutElement>();
        layout.minHeight = layout.preferredHeight = height; return layout;
    }
    public static void Vertical(RectTransform rect, int padding = 24, float spacing = 18)
    {
        var layout = rect.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.padding = new RectOffset(padding, padding, padding, padding); layout.spacing = spacing;
        layout.childControlWidth = true; layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = false;
    }
    public static RectTransform Row(Transform parent, float height = 80)
    {
        var row = Rect("Actions", parent); Height(row, height);
        var layout = row.gameObject.AddComponent<HorizontalLayoutGroup>(); layout.spacing = 14;
        layout.childControlWidth = layout.childControlHeight = true;
        layout.childForceExpandWidth = true; layout.childForceExpandHeight = true;
        return row;
    }
    public static Button Button(Transform parent, string label, UnityAction action, bool primary = true)
    {
        var rect = Panel("Btn_" + label, parent, primary ? Green : Pale);
        var button = rect.gameObject.AddComponent<Button>(); button.targetGraphic = rect.GetComponent<Graphic>();
        var colors = button.colors; colors.disabledColor = new Color(0.65f, 0.7f, 0.65f); colors.pressedColor = new Color(0.77f, 0.85f, 0.78f); button.colors = colors;
        var text = Text("Label", rect, label, 28, primary ? Color.white : Ink);
        Stretch(text.rectTransform, 12, 8, 12, 8); text.alignment = TextAlignmentOptions.Center;
        text.enableAutoSizing = true; text.fontSizeMin = 22; text.fontSizeMax = 28;
        Height(rect, 80).flexibleWidth = 1;
        if (action != null) button.onClick.AddListener(action); return button;
    }
    public static RectTransform Scroll(Transform parent, float top, float bottom, out ScrollRect scroll)
    {
        var rect = Rect("Scroll", parent); Stretch(rect, 32, bottom, 32, top);
        var hit = rect.gameObject.AddComponent<Image>(); hit.color = new Color(1, 1, 1, 0.001f);
        scroll = rect.gameObject.AddComponent<ScrollRect>(); scroll.horizontal = false;
        scroll.movementType = ScrollRect.MovementType.Clamped; scroll.scrollSensitivity = 35;
        var viewport = Rect("Viewport", rect); Stretch(viewport); viewport.gameObject.AddComponent<RectMask2D>();
        var content = Rect("Content", viewport); content.anchorMin = new Vector2(0, 1); content.anchorMax = Vector2.one;
        content.pivot = new Vector2(0.5f, 1); content.sizeDelta = Vector2.zero;
        Vertical(content, 8, 24);
        content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
        scroll.viewport = viewport; scroll.content = content; return content;
    }
    public static void Clear(Transform parent)
    {
        for (int i = parent.childCount - 1; i >= 0; i--) { var child = parent.GetChild(i).gameObject; child.SetActive(false); Object.Destroy(child); }
    }
    public static Image Photo(Transform parent, string base64, float height = 300, bool squarePreview = false)
    {
        var rect = Panel("PlantPhoto", parent, Pale);
        if (squarePreview)
        {
            rect.GetComponent<Graphic>().raycastTarget = false;
            var frame = rect.gameObject.AddComponent<AspectRatioFitter>();
            frame.aspectRatio = 1;
            frame.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
        }
        else Height(rect, height);
        var inner = Rect("Photo", rect);
        float inset = squarePreview ? 0 : 8;
        Stretch(inner, inset, inset, inset, inset);
        var image = inner.gameObject.AddComponent<Image>(); image.preserveAspect = true; image.raycastTarget = false;
        image.color = new Color(1, 1, 1, 0);
        if (!string.IsNullOrEmpty(base64))
        {
            Texture2D texture = null;
            try
            {
                texture = new Texture2D(2, 2);
                if (!texture.LoadImage(System.Convert.FromBase64String(base64))) throw new System.FormatException("Invalid photo");
                var owner = inner.gameObject.AddComponent<NaturePhotoOwner>(); owner.Texture = texture;
                owner.Sprite = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(0.5f, 0.5f));
                image.sprite = owner.Sprite; image.color = Color.white;
            }
            catch (System.Exception) { if (texture != null) Object.Destroy(texture); }
        }
        if (image.sprite == null)
        {
            var text = Text("NoPhoto", rect, "관찰 사진", 28, Muted); Stretch(text.rectTransform); text.alignment = TextAlignmentOptions.Center;
        }
        else if (squarePreview)
        {
            // Fill the rounded square by cropping the center, without stretching the photo.
            rect.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            var fitter = inner.gameObject.AddComponent<AspectRatioFitter>();
            fitter.aspectRatio = image.sprite.rect.width / image.sprite.rect.height;
            fitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        }
        return image;
    }
}

[RequireComponent(typeof(CanvasRenderer))]
public class NatureRoundedPanel : MaskableGraphic
{
    protected override void OnPopulateMesh(VertexHelper mesh)
    {
        mesh.Clear(); Rect rect = rectTransform.rect; float radius = Mathf.Min(26, Mathf.Min(rect.width, rect.height) * 0.2f);
        mesh.AddVert(rect.center, color, Vector2.zero);
        const int steps = 8; int count = 0;
        for (int corner = 0; corner < 4; corner++)
        {
            Vector2 center = new Vector2(corner == 0 || corner == 3 ? rect.xMax - radius : rect.xMin + radius,
                corner < 2 ? rect.yMax - radius : rect.yMin + radius);
            for (int i = 0; i <= steps; i++)
            {
                float angle = (corner * 90 + i * 90f / steps) * Mathf.Deg2Rad;
                mesh.AddVert(center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius, color, Vector2.zero); count++;
            }
        }
        for (int i = 1; i <= count; i++) mesh.AddTriangle(0, i, i == count ? 1 : i + 1);
    }
}
public class NaturePhotoOwner : MonoBehaviour
{
    public Texture2D Texture; public Sprite Sprite;
    private void OnDestroy() { if (Sprite != null) Destroy(Sprite); if (Texture != null) Destroy(Texture); }
}
public class SafeAreaLayout : MonoBehaviour
{
    private Rect last; private int width, height;
    private void Update()
    {
        Rect safe = Screen.safeArea;
        if (safe == last && width == Screen.width && height == Screen.height) return;
        last = safe; width = Screen.width; height = Screen.height;
        if (width == 0 || height == 0) return;
        var rect = (RectTransform)transform;
        rect.anchorMin = new Vector2(safe.xMin / width, safe.yMin / height);
        rect.anchorMax = new Vector2(safe.xMax / width, safe.yMax / height);
        rect.offsetMin = rect.offsetMax = Vector2.zero;
    }
}

public static class ExplorerPreferences
{
    private const string VoiceKey = "Nature_AutoVoice";
    private static float voiceSaveAt = -1;
    private static readonly NatureVoicePreferenceStore voice = new NatureVoicePreferenceStore(
        (key,fallback)=>PlayerPrefs.GetFloat(key,fallback),key=>PlayerPrefs.GetString(key,""),
        (key,value)=>PlayerPrefs.SetFloat(key,value),(key,value)=>PlayerPrefs.SetString(key,value),key=>PlayerPrefs.DeleteKey(key));
    public static float VoicePitch { get => voice.Pitch; set { voice.Pitch=value; QueueVoiceSave(); } }
    public static float VoiceRate { get => voice.Rate; set { voice.Rate=value; QueueVoiceSave(); } }
    public static string VoiceId => voice.Id;
    public static string VoiceEngine => voice.Engine;
    // Cloud selection is separate from the phone engine's opaque voice ID.
    public static bool UseCloudVoice => PlayerPrefs.GetString("Nature_SpeechProvider", GeminiSpeechPolicy.Engine) != "phone";
    public static string CloudVoiceId => GeminiSpeechPolicy.Find(PlayerPrefs.GetString("Nature_CloudVoice", "")).Id;
    public static void SelectCloudVoice(string id)
    {
        PlayerPrefs.SetString("Nature_SpeechProvider", GeminiSpeechPolicy.Engine);
        PlayerPrefs.SetString("Nature_CloudVoice", GeminiSpeechPolicy.Find(id).Id);
        QueueVoiceSave(); FlushVoiceSave(true);
    }
    public static void SelectPhoneVoice()
    { PlayerPrefs.SetString("Nature_SpeechProvider", "phone"); QueueVoiceSave(); FlushVoiceSave(true); }
    public static void SelectVoice(string engine, string id)
    { voice.Select(engine,id); QueueVoiceSave(); }
    private static void QueueVoiceSave() { voiceSaveAt = Time.unscaledTime + .4f; }
    public static void FlushVoiceSave(bool force = false)
    { if (voiceSaveAt >= 0 && (force || Time.unscaledTime >= voiceSaveAt)) { PlayerPrefs.Save(); voiceSaveAt = -1; } }
    public static void ResetVoiceOptions()
    {
        voice.Reset();
        PlayerPrefs.DeleteKey("Nature_SpeechProvider");
        PlayerPrefs.DeleteKey("Nature_CloudVoice");
        QueueVoiceSave(); FlushVoiceSave(true);
    }
    private static readonly NatureVoiceSettings settings = new NatureVoiceSettings(
        () => PlayerPrefs.GetInt(VoiceKey, 1),
        value => { PlayerPrefs.SetInt(VoiceKey, value); PlayerPrefs.Save(); });
    public static bool AutoVoice { get => settings.AutoVoice; set => settings.AutoVoice = value; }
    public static void SpeakManual(string text) =>
        NatureVoiceSettings.Dispatch(text, AutoVoice, true, value => TTSManager.Instance?.Speak(value));
}
