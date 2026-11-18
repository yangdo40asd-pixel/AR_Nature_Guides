using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>A separate full-screen title in SampleScene. Never owns exploration data.</summary>
public sealed class TitleScreenView : MonoBehaviour
{
    public static TitleScreenView Instance { get; private set; }
    private RectTransform safe, characters;
    private TextMeshProUGUI title, subtitle, status, buttonLabel;
    private Button start;
    private CanvasGroup group;
    private RawImage background;
    private readonly List<Sprite> ownedSprites = new List<Sprite>();
    private readonly RectTransform[] slots = new RectTransform[3];
    private Vector2 lastSize;
    private Rect lastSafe;
    private Coroutine fade;
    private AudioSource titleMusic;
    private bool musicPaused, appPaused, appFocused = true;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatic() => Instance = null;
    public static TitleScreenView Ensure()
    {
        if (Instance == null) Instance = FindAnyObjectByType<TitleScreenView>(FindObjectsInactive.Include);
        if (Instance == null) new GameObject("Title_Screen", typeof(RectTransform)).AddComponent<TitleScreenView>();
        return Instance;
    }
    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        var canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 100;
        var scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1080, 1920); scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();
        group = gameObject.AddComponent<CanvasGroup>();
        var cover = NatureUiTheme.Panel("OpaqueInputCover", transform, new Color(1, .972f, .88f), false);
        NatureUiTheme.Stretch(cover); cover.GetComponent<Graphic>().raycastTarget = true;
        var backdrop = NatureUiTheme.Rect("MeadowBackground", transform); NatureUiTheme.Stretch(backdrop);
        background = backdrop.gameObject.AddComponent<RawImage>(); background.raycastTarget = false;
        background.texture = Resources.Load<Texture2D>("Title/title_background");
        background.enabled = background.texture != null;
        safe = NatureUiTheme.Rect("TitleSafeArea", transform);
        characters = NatureUiTheme.Rect("CharacterTeam", safe);
        CreateCharacters();
        title = Label("Title", "AR 자연도감", new Color(.12f, .30f, .14f));
        title.outlineColor = new Color(1, .99f, .89f); title.outlineWidth = .18f;
        subtitle = Label("Subtitle", "자연 친구들과 함께하는 식물 탐험", new Color(.18f, .32f, .15f));
        start = NatureUiTheme.Button(safe, "탐험 시작하기", () => AppStartupController.Ensure().StartExploration());
        start.name = "Btn_StartExploration";
        start.targetGraphic.color = new Color(.12f, .37f, .19f);
        buttonLabel = start.GetComponentInChildren<TextMeshProUGUI>();
        status = Label("StartupStatus", "", NatureUiTheme.Ink);
        Layout(true);
    }
    private TextMeshProUGUI Label(string name, string text, Color color)
    {
        var label = NatureUiTheme.Text(name, safe, text, 40, color);
        label.alignment = TextAlignmentOptions.Center; label.enableAutoSizing = true;
        label.overflowMode = TextOverflowModes.Ellipsis; label.maxVisibleLines = name == "StartupStatus" ? 2 : 1;
        return label;
    }
    private void CreateCharacters()
    {
        string[] names = { "char_idle", "char_success", "char_fail" };
        // Measured PNG alpha > 20, expanded by 4 pixels. Separate from world/chat crops.
        Rect[] crops = { new Rect(269, 90, 788, 1095), new Rect(538, 58, 633, 814), new Rect(480, 21, 792, 876) };
        Vector2[] original = { new Vector2(1254, 1254), new Vector2(1698, 926), new Vector2(1697, 927) };
        for (int i = 0; i < names.Length; i++)
        {
            slots[i] = NatureUiTheme.Rect(names[i] + "_Slot", characters);
            var source = Resources.Load<Sprite>("Character/" + names[i]);
            if (source == null) continue; // Missing decoration must not prevent starting.
            var texture = source.texture;
            Rect crop = crops[i];
            crop = new Rect(crop.x * texture.width / original[i].x, crop.y * texture.height / original[i].y,
                crop.width * texture.width / original[i].x, crop.height * texture.height / original[i].y);
            var sprite = Sprite.Create(texture, crop, new Vector2(.5f, 0), 100);
            ownedSprites.Add(sprite);
            var portrait = NatureUiTheme.Rect("Portrait", slots[i]);
            portrait.anchorMin = portrait.anchorMax = new Vector2(.5f, 0); portrait.pivot = new Vector2(.5f, 0);
            var slot = TitleLayout.Character(i);
            float fit = Mathf.Min(slot.Width / crop.width, slot.Height / crop.height);
            portrait.sizeDelta = new Vector2(crop.width * fit, crop.height * fit);
            var image = portrait.gameObject.AddComponent<Image>(); image.sprite = sprite; image.raycastTarget = false;
            portrait.gameObject.AddComponent<TitleCharacterMotion>().Configure(i);
        }
    }
    public void Show()
    {
        gameObject.SetActive(true);
        if (fade != null) { StopCoroutine(fade); fade = null; }
        group.alpha = 1; group.blocksRaycasts = true; group.interactable = true;
        foreach (var motion in GetComponentsInChildren<TitleCharacterMotion>(true)) motion.Restart();
        SetBusy(false, ""); Layout(true);
        PlayTitleMusic();
    }
    private void PlayTitleMusic()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Title || !isActiveAndEnabled || appPaused || !appFocused) return;
        if (titleMusic == null)
        {
            titleMusic = gameObject.AddComponent<AudioSource>();
            titleMusic.playOnAwake = false;
            titleMusic.loop = true;
            titleMusic.spatialBlend = 0;
            titleMusic.volume = .35f;
            titleMusic.clip = Resources.Load<AudioClip>("Title/title_bgm");
        }
        if (titleMusic.clip == null) return;
        if (musicPaused) { titleMusic.UnPause(); musicPaused = false; }
        else if (!titleMusic.isPlaying) titleMusic.Play();
    }
    private void StopTitleMusic()
    {
        if (titleMusic != null) titleMusic.Stop();
        musicPaused = false;
    }
    private void RefreshMusicFocus()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.Title || !isActiveAndEnabled)
        { StopTitleMusic(); return; }
        if (appPaused || !appFocused)
        {
            if (titleMusic != null && titleMusic.isPlaying) { titleMusic.Pause(); musicPaused = true; }
            else if (!musicPaused) StopTitleMusic(); // Cancel a play request still waiting for background clip loading.
        }
        else PlayTitleMusic();
    }
    private void OnApplicationPause(bool paused) { appPaused = paused; RefreshMusicFocus(); }
    private void OnApplicationFocus(bool focused) { appFocused = focused; RefreshMusicFocus(); }
    public void SetBusy(bool busy, string message)
    {
        if (start == null) return;
        start.interactable = !busy; buttonLabel.text = busy ? "준비 중…" : "탐험 시작하기";
        status.text = message;
    }
    public void Hide()
    {
        // Stop immediately at exploration entry, not after the visual fade.
        StopTitleMusic();
        if (!gameObject.activeSelf || fade != null) return;
        group.interactable = false;
        fade = StartCoroutine(FadeOut());
    }
    private IEnumerator FadeOut()
    {
        float elapsed = 0;
        while (elapsed < .25f)
        {
            elapsed += Time.unscaledDeltaTime; group.alpha = 1 - Mathf.Clamp01(elapsed / .25f);
            yield return null;
        }
        group.alpha = 0; group.blocksRaycasts = false;
        fade = null; gameObject.SetActive(false);
    }
    private void Update()
    {
        Layout(false);
        if (AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Title && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
#if !UNITY_EDITOR
            Application.Quit();
#endif
        }
    }
    private void Layout(bool force)
    {
        if (safe == null || Screen.width <= 0 || Screen.height <= 0) return;
        var canvasRect = (RectTransform)transform;
        Vector2 size = canvasRect.rect.size; Rect area = Screen.safeArea;
        if (!force && size == lastSize && area == lastSafe) return;
        if (size.x <= 0 || size.y <= 0) return;
        lastSize = size; lastSafe = area;
        safe.anchorMin = new Vector2(area.xMin / Screen.width, area.yMin / Screen.height);
        safe.anchorMax = new Vector2(area.xMax / Screen.width, area.yMax / Screen.height);
        safe.offsetMin = safe.offsetMax = Vector2.zero;
        var layout = new TitleLayout(size.x * area.width / Screen.width, size.y * area.height / Screen.height);
        Place(characters, layout.Characters);
        // The group is laid out in design units; its children and motion scale together.
        characters.sizeDelta = new Vector2(940, 720); characters.localScale = Vector3.one * layout.CharacterScale;
        for (int i = 0; i < slots.Length; i++) Place(slots[i], TitleLayout.Character(i));
        Place(title.rectTransform, layout.Title); Place(subtitle.rectTransform, layout.Subtitle);
        Place((RectTransform)start.transform, layout.Button); Place(status.rectTransform, layout.Status);
        SetFont(title, 112 * layout.Scale, 88 * layout.Scale);
        SetFont(subtitle, 36 * layout.Scale, 28 * layout.Scale);
        SetFont(buttonLabel, 48 * layout.Scale, 36 * layout.Scale);
        SetFont(status, 25 * layout.Scale, 20 * layout.Scale);
        if (background.texture != null)
        {
            float imageAspect = (float)background.texture.width / background.texture.height;
            float aspect = size.x / size.y;
            background.uvRect = aspect > imageAspect ? new Rect(0, (1 - imageAspect / aspect) / 2, 1, imageAspect / aspect) :
                new Rect((1 - aspect / imageAspect) / 2, 0, aspect / imageAspect, 1);
        }
    }
    private static void SetFont(TextMeshProUGUI label, float max, float min)
    {
        label.enableAutoSizing = true; label.fontSizeMax = max; label.fontSizeMin = min; label.fontSize = max;
        label.enableWordWrapping = label.maxVisibleLines > 1;
    }
    private static void Place(RectTransform rect, TitleBox box)
    {
        rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.zero;
        rect.anchoredPosition = new Vector2(box.X, box.Y); rect.sizeDelta = new Vector2(box.Width, box.Height);
    }
    private void OnDisable()
    {
        StopTitleMusic();
        StopAllCoroutines(); fade = null;
        if (group != null) { group.blocksRaycasts = false; group.interactable = false; }
    }
    private void OnDestroy()
    {
        StopTitleMusic();
        foreach (var sprite in ownedSprites) if (sprite != null) Destroy(sprite);
        if (Instance == this) Instance = null;
    }
}
