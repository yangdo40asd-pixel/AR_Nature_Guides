using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Week 3: 캐릭터의 말풍선 UI 표시/숨김 및 텍스트 업데이트.
/// </summary>
public class SpeechBubbleView : MonoBehaviour
{
    public static SpeechBubbleView Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject bubbleRoot;
    [SerializeField] private TextMeshProUGUI bubbleText;

    [Header("Auto-hide Settings")]
    [SerializeField] private bool autoHide = true;
    [SerializeField] private float autoHideDuration = 3f;

    private float hideTimer = 0f;
    private bool isVisible = false;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;

        if (bubbleRoot == null)
            bubbleRoot = gameObject;

        if (bubbleText == null)
            bubbleText = GetComponentInChildren<TextMeshProUGUI>(true);

        Hide();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (isVisible && autoHide && hideTimer > 0f)
        {
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f)
                Hide();
        }
    }

    /// <summary>
    /// Character_AR_Anchor 아래에 말풍선 UI를 런타임 생성한다.
    /// </summary>
    public static SpeechBubbleView EnsureOnAnchor(RectTransform parent)
    {
        if (parent == null)
            return null;

        if (Instance != null)
        {
            if (Instance.transform.parent != parent)
                Instance.transform.SetParent(parent, false);
            ApplyBubbleLayout(Instance.GetComponent<RectTransform>());
            return Instance;
        }

        Transform existing = parent.Find("SpeechBubble");
        if (existing != null)
        {
            SpeechBubbleView view = existing.GetComponent<SpeechBubbleView>();
            if (view != null)
            {
                ApplyBubbleLayout(existing.GetComponent<RectTransform>());
                return view;
            }
        }

        GameObject root = new GameObject("SpeechBubble", typeof(RectTransform), typeof(Image), typeof(SpeechBubbleView));
        root.transform.SetParent(parent, false);

        RectTransform rect = root.GetComponent<RectTransform>();
        ApplyBubbleLayout(rect);

        Image bg = root.GetComponent<Image>();
        bg.color = new Color(1f, 1f, 1f, 0.94f);
        bg.raycastTarget = false;

        GameObject textObj = new GameObject("Bubble_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(root.transform, false);

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = new Vector2(14f, 10f);
        textRect.offsetMax = new Vector2(-14f, -10f);

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.12f, 0.16f, 0.2f, 1f);
        tmp.enableWordWrapping = true;
        tmp.raycastTarget = false;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        if (font != null)
            tmp.font = font;

        SpeechBubbleView created = root.GetComponent<SpeechBubbleView>();
        created.bubbleRoot = root;
        created.bubbleText = tmp;
        return created;
    }

    private static void ApplyBubbleLayout(RectTransform rect)
    {
        if (rect == null)
            return;

        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public void SetText(string text)
    {
        if (bubbleText != null)
            bubbleText.text = text ?? string.Empty;
    }

    public void Show()
    {
        if (NatureScreens.Instance != null) { Hide(); return; } // AR dialogue now follows the world character.
        if (bubbleRoot != null)
            bubbleRoot.SetActive(true);

        isVisible = true;

        if (autoHide)
            hideTimer = autoHideDuration;
    }

    public void ShowWithText(string text)
    {
        SetText(text);
        Show();
    }

    public void Hide()
    {
        if (bubbleRoot != null)
            bubbleRoot.SetActive(false);

        isVisible = false;
        hideTimer = 0f;
    }

    public void SetAutoHide(bool enabled, float duration = 3f)
    {
        autoHide = enabled;
        autoHideDuration = duration;
        hideTimer = enabled && isVisible ? autoHideDuration : 0f;
    }
}
