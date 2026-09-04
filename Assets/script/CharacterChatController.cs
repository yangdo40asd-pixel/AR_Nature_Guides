using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Week 3: 화면 중앙 채팅창. 왼쪽 캐릭터 + 오른쪽 대사 (캐릭터 : 답변).
/// </summary>
public class CharacterChatController : MonoBehaviour
{
    public static CharacterChatController Instance { get; private set; }

    public const string PanelName = "Panel_Character_Chat";
    public const string IdleGreeting = "안녕! 카메라를 식물에 비춰봐. 내가 찾아줄게!";
    private const string LayoutMarkerName = "LayoutVersion_6";

    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TextMeshProUGUI chatText;
    [SerializeField] private Image thumbnailImage;
    [SerializeField] private int maxLines = 6;

    private ScrollRect scrollRect;
    private readonly List<string> chatHistory = new List<string>();
    private Sprite idleSprite;
    private Sprite successSprite;
    private Sprite failSprite;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        LoadPortraits();
        CreateChatPanelUI();
    }

    private void Start()
    {
        if (chatPanel == null || chatText == null)
            CreateChatPanelUI();

        RefreshVisibility();
        SetPortraitIdle();

        if (chatHistory.Count == 0)
            AppendLine(IdleGreeting);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void LoadPortraits()
    {
        idleSprite = LoadSprite("Character/char_idle");
        successSprite = LoadSprite("Character/char_success");
        failSprite = LoadSprite("Character/char_fail");
    }

    private static Sprite LoadSprite(string resourcePath)
    {
        Sprite sprite = Resources.Load<Sprite>(resourcePath);
        if (sprite != null)
            return sprite;

        Texture2D texture = Resources.Load<Texture2D>(resourcePath);
        if (texture == null)
            return null;

        return Sprite.Create(texture, new Rect(0f, 0f, texture.width, texture.height), new Vector2(0.5f, 0.5f), 100f);
    }

    private void CreateChatPanelUI()
    {
        RectTransform cluster = CharacterUiCanvas.EnsureCluster();
        if (cluster == null)
        {
            Debug.LogError("[CharacterChatController] 중앙 클러스터를 만들 수 없습니다.");
            return;
        }

        DestroyNamed(cluster.parent, PanelName);
        DestroyNamed(cluster, CharacterARPresenter.AnchorName);

        Transform existing = cluster.Find(PanelName);
        if (existing != null && existing.Find(LayoutMarkerName) == null)
        {
            DestroyNamed(cluster, PanelName);
            existing = null;
        }

        if (existing != null)
        {
            chatPanel = existing.gameObject;
            chatText = existing.GetComponentInChildren<TextMeshProUGUI>(true);
            scrollRect = existing.GetComponentInChildren<ScrollRect>(true);
            Transform thumb = existing.Find("CharacterThumbnail");
            if (thumb != null)
                thumbnailImage = thumb.GetComponent<Image>();
            ApplyPanelLayout(chatPanel.GetComponent<RectTransform>());
            return;
        }

        GameObject panelObj = new GameObject(PanelName, typeof(RectTransform), typeof(Image));
        panelObj.transform.SetParent(cluster, false);
        chatPanel = panelObj;

        Image panelImage = panelObj.GetComponent<Image>();
        panelImage.color = new Color(1f, 1f, 1f, 0.92f);

        ApplyPanelLayout(panelObj.GetComponent<RectTransform>());
        new GameObject(LayoutMarkerName, typeof(RectTransform)).transform.SetParent(panelObj.transform, false);

        GameObject thumbObj = new GameObject("CharacterThumbnail", typeof(RectTransform), typeof(Image));
        thumbObj.transform.SetParent(panelObj.transform, false);
        thumbnailImage = thumbObj.GetComponent<Image>();

        RectTransform thumbRect = thumbObj.GetComponent<RectTransform>();
        thumbRect.anchorMin = new Vector2(0f, 0.5f);
        thumbRect.anchorMax = new Vector2(0f, 0.5f);
        thumbRect.pivot = new Vector2(0f, 0.5f);
        thumbRect.anchoredPosition = new Vector2(16f, 8f);
        thumbRect.sizeDelta = new Vector2(120f, 140f);

        thumbnailImage.preserveAspect = true;
        thumbnailImage.raycastTarget = false;
        SetPortraitIdle();

        GameObject scrollObj = new GameObject("Chat_Scroll", typeof(RectTransform), typeof(Image), typeof(ScrollRect));
        scrollObj.transform.SetParent(panelObj.transform, false);

        RectTransform scrollRt = scrollObj.GetComponent<RectTransform>();
        scrollRt.anchorMin = Vector2.zero;
        scrollRt.anchorMax = Vector2.one;
        scrollRt.offsetMin = new Vector2(148f, 12f);
        scrollRt.offsetMax = new Vector2(-12f, -12f);

        Image scrollBg = scrollObj.GetComponent<Image>();
        scrollBg.color = new Color(0.96f, 0.98f, 0.94f, 0.95f);

        scrollRect = scrollObj.GetComponent<ScrollRect>();
        scrollRect.horizontal = false;
        scrollRect.movementType = ScrollRect.MovementType.Clamped;
        scrollRect.scrollSensitivity = 24f;

        GameObject viewportObj = new GameObject("Chat_Viewport", typeof(RectTransform), typeof(RectMask2D));
        viewportObj.transform.SetParent(scrollObj.transform, false);
        RectTransform viewportRect = viewportObj.GetComponent<RectTransform>();
        viewportRect.anchorMin = Vector2.zero;
        viewportRect.anchorMax = Vector2.one;
        viewportRect.offsetMin = Vector2.zero;
        viewportRect.offsetMax = Vector2.zero;

        GameObject contentObj = new GameObject("Chat_Content", typeof(RectTransform), typeof(ContentSizeFitter));
        contentObj.transform.SetParent(viewportObj.transform, false);
        RectTransform contentRect = contentObj.GetComponent<RectTransform>();
        contentRect.anchorMin = new Vector2(0f, 1f);
        contentRect.anchorMax = new Vector2(1f, 1f);
        contentRect.pivot = new Vector2(0.5f, 1f);
        contentRect.anchoredPosition = Vector2.zero;
        contentRect.sizeDelta = Vector2.zero;

        ContentSizeFitter fitter = contentObj.GetComponent<ContentSizeFitter>();
        fitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        GameObject textObj = new GameObject("Chat_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(contentObj.transform, false);
        chatText = textObj.GetComponent<TextMeshProUGUI>();

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = new Vector2(0f, 1f);
        textRect.anchorMax = new Vector2(1f, 1f);
        textRect.pivot = new Vector2(0.5f, 1f);
        textRect.offsetMin = new Vector2(8f, 0f);
        textRect.offsetMax = new Vector2(-8f, 0f);

        chatText.fontSize = 22f;
        chatText.alignment = TextAlignmentOptions.TopLeft;
        chatText.color = new Color(0.12f, 0.16f, 0.2f, 1f);
        chatText.enableWordWrapping = true;
        chatText.raycastTarget = false;

        ContentSizeFitter textFitter = textObj.AddComponent<ContentSizeFitter>();
        textFitter.horizontalFit = ContentSizeFitter.FitMode.Unconstrained;
        textFitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        if (font != null)
            chatText.font = font;

        scrollRect.content = contentRect;
        scrollRect.viewport = viewportRect;
    }

    private static void ApplyPanelLayout(RectTransform panelRect)
    {
        if (panelRect == null)
            return;

        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = new Vector2(0f, -20f);
        panelRect.sizeDelta = new Vector2(620f, 200f);
    }

    private static void DestroyNamed(Transform parent, string objectName)
    {
        if (parent == null)
            return;

        Transform found = parent.Find(objectName);
        if (found == null)
            return;

        found.name = objectName + "_old";
        found.gameObject.SetActive(false);
        if (Application.isPlaying)
            Object.Destroy(found.gameObject);
        else
            Object.DestroyImmediate(found.gameObject);
    }

    public void SetPortraitIdle()
    {
        ApplyPortrait(idleSprite, new Color(0.55f, 0.85f, 0.55f, 1f));
    }

    public void SetPortraitSuccess()
    {
        ApplyPortrait(successSprite, new Color(1f, 0.85f, 0.2f, 1f));
    }

    public void SetPortraitFail()
    {
        ApplyPortrait(failSprite, new Color(1f, 0.55f, 0.7f, 1f));
    }

    private void ApplyPortrait(Sprite sprite, Color fallback)
    {
        if (thumbnailImage == null)
            return;

        thumbnailImage.sprite = sprite;
        thumbnailImage.color = sprite != null ? Color.white : fallback;
        thumbnailImage.enabled = true;
    }

    public void AppendLine(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;

        if (chatPanel == null || chatText == null)
            CreateChatPanelUI();

        chatHistory.Add(message);
        while (chatHistory.Count > maxLines)
            chatHistory.RemoveAt(0);

        RefreshDisplay();
    }

    public void Clear()
    {
        chatHistory.Clear();
        RefreshDisplay();
    }

    private void RefreshDisplay()
    {
        if (chatText == null)
            return;

        chatText.text = string.Join("\n", chatHistory);
        Canvas.ForceUpdateCanvases();
        if (scrollRect != null)
            scrollRect.verticalNormalizedPosition = 0f;
    }

    public void SetVisible(bool visible)
    {
        if (chatPanel == null)
            CreateChatPanelUI();

        if (chatPanel != null)
            chatPanel.SetActive(visible);
    }

    public void RefreshVisibility()
    {
        bool shouldShow = AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore ||
                          AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Dictionary;
        SetVisible(shouldShow);
    }
}
