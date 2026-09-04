using UnityEngine;
using TMPro;
using System.Collections.Generic;

/// <summary>
/// Week 3: 화면 UI에 고정된 채팅 패널을 관리하고 캐릭터 대화 기록 표시
/// </summary>
public class CharacterChatController : MonoBehaviour
{
    public static CharacterChatController Instance { get; private set; }

    [Header("UI References")]
    [SerializeField] private GameObject chatPanel;
    [SerializeField] private TextMeshProUGUI chatText;
    [SerializeField] private int maxLines = 10;

    private List<string> chatHistory = new List<string>();

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        if (chatPanel == null || chatText == null)
            CreateChatPanelUI();
            
        if (chatPanel != null)
            chatPanel.SetActive(true);
            
        if (chatText != null)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
            if (font != null)
                chatText.font = font;
        }
    }
    
    /// <summary>
    /// 런타임에 채팅 패널 UI 생성
    /// </summary>
    private void CreateChatPanelUI()
    {
        // Canvas 찾기
        Canvas canvas = FindScreenSpaceCanvas();
        if (canvas == null)
        {
            Debug.LogError("[CharacterChatController] Screen Space Canvas를 찾을 수 없습니다.");
            return;
        }
        
        // 채팅 패널 생성
        GameObject panelObj = new GameObject("Character_Chat_Panel", typeof(RectTransform), typeof(UnityEngine.UI.Image));
        panelObj.transform.SetParent(canvas.transform, false);
        chatPanel = panelObj;
        
        RectTransform panelRect = panelObj.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0f, 0f);
        panelRect.anchorMax = new Vector2(1f, 0.25f);
        panelRect.pivot = new Vector2(0.5f, 0f);
        panelRect.offsetMin = new Vector2(10f, 220f); // left, bottom margin
        panelRect.offsetMax = new Vector2(-10f, -10f); // right, top margin
        
        UnityEngine.UI.Image panelImage = panelObj.GetComponent<UnityEngine.UI.Image>();
        panelImage.color = new Color(1f, 1f, 1f, 0.85f); // semi-transparent white
        
        // 텍스트 생성
        GameObject textObj = new GameObject("Chat_Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(panelObj.transform, false);
        chatText = textObj.GetComponent<TextMeshProUGUI>();
        
        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.pivot = new Vector2(0.5f, 0.5f);
        textRect.offsetMin = new Vector2(10f, 10f);
        textRect.offsetMax = new Vector2(-10f, -10f);
        
        chatText.fontSize = 14f;
        chatText.alignment = TextAlignmentOptions.TopLeft;
        chatText.color = new Color(0.1f, 0.1f, 0.1f, 1f);
        chatText.enableWordWrapping = true;
        chatText.text = "[캐릭터 채팅]\n";
        
        Debug.Log("[CharacterChatController] 채팅 패널 UI 런타임 생성 완료");
    }
    
    private Canvas FindScreenSpaceCanvas()
    {
        Canvas[] canvases = FindObjectsByType<Canvas>(FindObjectsSortMode.None);
        foreach (Canvas c in canvases)
        {
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy)
                return c;
        }
        return null;
    }

    /// <summary>
    /// 채팅 패널에 새 라인 추가
    /// </summary>
    public void AppendLine(string message)
    {
        if (string.IsNullOrEmpty(message))
            return;

        chatHistory.Add(message);

        // 최대 라인 수 제한
        while (chatHistory.Count > maxLines)
            chatHistory.RemoveAt(0);

        RefreshDisplay();
    }

    /// <summary>
    /// 채팅 기록 전체 삭제
    /// </summary>
    public void Clear()
    {
        chatHistory.Clear();
        RefreshDisplay();
    }

    /// <summary>
    /// 화면에 채팅 기록 갱신
    /// </summary>
    private void RefreshDisplay()
    {
        if (chatText == null)
            return;

        chatText.text = string.Join("\n", chatHistory);
    }

    /// <summary>
    /// 채팅 패널 표시/숨김
    /// </summary>
    public void SetVisible(bool visible)
    {
        if (chatPanel != null)
            chatPanel.SetActive(visible);
    }

    /// <summary>
    /// 현재 화면(MainExplore/Dictionary)에 따라 가시성 결정
    /// </summary>
    public void RefreshVisibility()
    {
        bool shouldShow = AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore ||
                          AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Dictionary;
        SetVisible(shouldShow);
    }
}
