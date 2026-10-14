using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// 민들레/장미 등 원탭 질문 버튼 → Gemini 텍스트 질의 (STT 없이).
/// Hierarchy에 Btn_Ask_Dandelion, Btn_Ask_Rose가 없으면 런타임에 간단히 생성한다.
/// </summary>
public class QuickPlantAskManager : MonoBehaviour
{
    public static QuickPlantAskManager Instance { get; private set; }

    private const float QuickButtonAnchoredY = 500f;

    [Header("질문 버튼 (비어 있으면 자동 탐색/생성)")]
    [SerializeField] private Button btnAskDandelion;
    [SerializeField] private Button btnAskRose;

    [SerializeField] private bool createButtonsIfMissing = true;

    [Header("폰트")]
    [SerializeField] private TMP_FontAsset maplestoryBoldFont;

    private GameObject plantDictionaryPanel;
    private GameObject plantInfoCardPanel;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
            Destroy(this);
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        TMP_FontAsset font = ResolveMaplestoryBoldFont();
        ResolveButtons(font);
        ApplyFont(btnAskDandelion, font);
        ApplyFont(btnAskRose, font);
        BindButton(btnAskDandelion, "민들레", "민들레에 대해 쉽게 알려줘");
        BindButton(btnAskRose, "장미", "장미에 대해 쉽게 알려줘");
        ResolveOverlayPanels();
        RefreshVisibility();
    }

    public void RefreshVisibility()
    {
        SetButtonsVisible(false); // Suggestions are part of the dedicated Chat screen.
    }

    private void ResolveOverlayPanels()
    {
        if (plantDictionaryPanel == null)
            plantDictionaryPanel = SceneObjectFinder.Find("Plant_Dictionary_Panel");
        if (plantInfoCardPanel == null)
            plantInfoCardPanel = SceneObjectFinder.Find("Plant_Info_Card_Panel");
    }

    private bool IsMainExploreScreen()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore)
            return false;

        if (plantInfoCardPanel == null)
            ResolveOverlayPanels();

        return plantInfoCardPanel == null || !plantInfoCardPanel.activeInHierarchy;
    }

    public void SetButtonsVisible(bool visible)
    {
        // Apply even if the requested value is unchanged: Start may resolve/create the
        // actual buttons after AppScreenFlow has already requested hidden state.
        if (btnAskDandelion != null)
            btnAskDandelion.gameObject.SetActive(visible);
        if (btnAskRose != null)
            btnAskRose.gameObject.SetActive(visible);

        if (visible)
            BringQuickButtonsToFront();
    }

    private TMP_FontAsset ResolveMaplestoryBoldFont()
    {
        if (maplestoryBoldFont != null)
            return maplestoryBoldFont;

        maplestoryBoldFont = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        if (maplestoryBoldFont != null)
            return maplestoryBoldFont;

        foreach (TextMeshProUGUI tmp in FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include))
        {
            if (tmp.font != null && tmp.font.name.Contains("Maplestory Bold"))
            {
                maplestoryBoldFont = tmp.font;
                return maplestoryBoldFont;
            }
        }

        Debug.LogWarning("[QuickPlantAsk] Maplestory Bold SDF 폰트를 찾지 못했습니다.");
        return null;
    }

    private static void ApplyFont(Button button, TMP_FontAsset font)
    {
        if (button == null || font == null)
            return;

        TextMeshProUGUI tmp = button.GetComponentInChildren<TextMeshProUGUI>(true);
        if (tmp != null)
            tmp.font = font;
    }

    private void ResolveButtons(TMP_FontAsset font)
    {
        if (btnAskDandelion == null)
        {
            GameObject obj = SceneObjectFinder.Find("Btn_Ask_Dandelion");
            if (obj != null) btnAskDandelion = obj.GetComponent<Button>();
        }

        if (btnAskRose == null)
        {
            GameObject obj = SceneObjectFinder.Find("Btn_Ask_Rose");
            if (obj != null) btnAskRose = obj.GetComponent<Button>();
        }

        if (!createButtonsIfMissing)
            return;

        Canvas canvas = FindMainCanvas();
        if (canvas == null)
            return;

        if (btnAskDandelion == null)
            btnAskDandelion = CreateQuickButton(canvas.transform, "Btn_Ask_Dandelion", "민들레 알려줘", new Vector2(-120f, QuickButtonAnchoredY), font);

        if (btnAskRose == null)
            btnAskRose = CreateQuickButton(canvas.transform, "Btn_Ask_Rose", "장미 알려줘", new Vector2(120f, QuickButtonAnchoredY), font);

        ApplyButtonLayout(btnAskDandelion, new Vector2(-120f, QuickButtonAnchoredY));
        ApplyButtonLayout(btnAskRose, new Vector2(120f, QuickButtonAnchoredY));
        BringQuickButtonsToFront();
    }

    private static void ApplyButtonLayout(Button button, Vector2 anchoredPos)
    {
        if (button == null)
            return;

        RectTransform rt = button.GetComponent<RectTransform>();
        if (rt == null)
            return;

        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = anchoredPos;
    }

    private static Canvas FindMainCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in canvases)
        {
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy)
                return c;
        }
        return canvases.Length > 0 ? canvases[0] : null;
    }

    private static Button CreateQuickButton(Transform parent, string objectName, string label, Vector2 anchoredPos, TMP_FontAsset font)
    {
        GameObject root = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        root.transform.SetParent(parent, false);

        RectTransform rt = root.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 0f);
        rt.anchorMax = new Vector2(0.5f, 0f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.sizeDelta = new Vector2(200f, 48f);
        rt.anchoredPosition = anchoredPos;

        Image img = root.GetComponent<Image>();
        img.color = new Color(0.17f, 0.37f, 0.18f, 0.92f);

        GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(root.transform, false);
        RectTransform textRt = textObj.GetComponent<RectTransform>();
        textRt.anchorMin = Vector2.zero;
        textRt.anchorMax = Vector2.one;
        textRt.offsetMin = Vector2.zero;
        textRt.offsetMax = Vector2.zero;

        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();
        tmp.text = label;
        tmp.fontSize = 20f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        if (font != null)
            tmp.font = font;

        return root.GetComponent<Button>();
    }

    private void BringQuickButtonsToFront()
    {
        if (btnAskDandelion != null)
            btnAskDandelion.transform.SetAsLastSibling();
        if (btnAskRose != null)
            btnAskRose.transform.SetAsLastSibling();
    }

    private void BindButton(Button button, string plantName, string question)
    {
        if (button == null)
            return;

        button.onClick.RemoveAllListeners();
        button.onClick.AddListener(() => AskPlant(plantName, question));
    }

    public void AskPlant(string plantName, string question)
    {
        if (GeminiManager.Instance == null)
        {
            Debug.LogError("[QuickPlantAsk] GeminiManager를 찾을 수 없습니다.");
            return;
        }

        Debug.Log($"[QuickPlantAsk] '{plantName}' 빠른 질문: {question}");

        if (UIManager.Instance != null)
            UIManager.Instance.SetUIState(UIManager.AppState.Processing);

        if (CharacterChatController.Instance != null)
        {
            CharacterChatController.Instance.SubmitUserQuestion(question, QuestionSource.QuickButton, plantName);
            RefreshVisibility();
        }
        else
        {
            GeminiManager.Instance.AskPlantQuick(plantName, question);
        }
    }
}
