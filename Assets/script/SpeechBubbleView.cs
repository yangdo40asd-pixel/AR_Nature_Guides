using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Week 3: 캐릭터의 말풍선 UI 표시/숨김 및 텍스트 업데이트를 담당
/// </summary>
public class SpeechBubbleView : MonoBehaviour
{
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
        if (bubbleRoot == null)
            bubbleRoot = gameObject;
            
        if (bubbleText == null)
            bubbleText = GetComponentInChildren<TextMeshProUGUI>();
            
        Hide();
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
    /// 말풍선에 텍스트를 설정하고 표시
    /// </summary>
    public void SetText(string text)
    {
        if (bubbleText != null)
            bubbleText.text = text;
    }

    /// <summary>
    /// 말풍선 표시 (자동 숨김 타이머 시작)
    /// </summary>
    public void Show()
    {
        if (bubbleRoot != null)
            bubbleRoot.SetActive(true);
            
        isVisible = true;
        
        if (autoHide)
            hideTimer = autoHideDuration;
    }

    /// <summary>
    /// 텍스트 설정과 동시에 표시
    /// </summary>
    public void ShowWithText(string text)
    {
        SetText(text);
        Show();
    }

    /// <summary>
    /// 말풍선 숨김
    /// </summary>
    public void Hide()
    {
        if (bubbleRoot != null)
            bubbleRoot.SetActive(false);
            
        isVisible = false;
        hideTimer = 0f;
    }

    /// <summary>
    /// 자동 숨김 기능 설정
    /// </summary>
    public void SetAutoHide(bool enabled, float duration = 3f)
    {
        autoHide = enabled;
        autoHideDuration = duration;
    }
}
