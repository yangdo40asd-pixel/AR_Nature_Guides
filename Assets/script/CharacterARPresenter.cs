using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Week 3: 고정된 화면 위치(Screen Space)에 캐릭터 스프라이트를 표시하고 상태에 따라 교체
/// </summary>
public class CharacterARPresenter : MonoBehaviour
{
    public static CharacterARPresenter Instance { get; private set; }

    [Header("Character Position")]
    [SerializeField] private RectTransform characterAnchor;
    [SerializeField] private Vector2 screenPosition = new Vector2(0.8f, 0.2f); // normalized screen position (bottom-right)

    [Header("Character Display")]
    [SerializeField] private Image characterImage;
    [SerializeField] private float characterScale = 1f;

    [Header("Sprite Resources")]
    private Sprite idleSprite;
    private Sprite successSprite;
    private Sprite failSprite;

    private enum CharacterState { Hidden, Idle, Success, Fail }
    private CharacterState currentState = CharacterState.Hidden;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(gameObject);
            return;
        }

        LoadSprites();
        SetupUI();
    }

    private void LoadSprites()
    {
        idleSprite = Resources.Load<Sprite>("Character/char_idle");
        successSprite = Resources.Load<Sprite>("Character/char_success");
        failSprite = Resources.Load<Sprite>("Character/char_fail");

        if (idleSprite == null || successSprite == null || failSprite == null)
        {
            Debug.LogWarning("[CharacterARPresenter] 캐릭터 스프라이트를 로드하지 못했습니다. Assets/Resources/Character/ 폴더를 확인하세요.");
        }
    }

    private void SetupUI()
    {
        // Canvas 찾기 또는 생성
        Canvas canvas = FindScreenSpaceCanvas();
        if (canvas == null)
        {
            Debug.LogError("[CharacterARPresenter] Screen Space Canvas를 찾을 수 없습니다.");
            return;
        }

        // 캐릭터 앵커 생성
        if (characterAnchor == null)
        {
            GameObject anchorObj = new GameObject("CharacterAnchor", typeof(RectTransform));
            anchorObj.transform.SetParent(canvas.transform, false);
            characterAnchor = anchorObj.GetComponent<RectTransform>();
        }

        // 화면 위치 설정 (normalized → anchored position)
        characterAnchor.anchorMin = screenPosition;
        characterAnchor.anchorMax = screenPosition;
        characterAnchor.pivot = new Vector2(0.5f, 0f);
        characterAnchor.anchoredPosition = Vector2.zero;
        characterAnchor.sizeDelta = new Vector2(200f, 200f);

        // Image 컴포넌트 생성
        if (characterImage == null)
        {
            GameObject imageObj = new GameObject("CharacterImage", typeof(RectTransform), typeof(Image));
            imageObj.transform.SetParent(characterAnchor, false);
            characterImage = imageObj.GetComponent<Image>();
            
            RectTransform imageRect = imageObj.GetComponent<RectTransform>();
            imageRect.anchorMin = Vector2.zero;
            imageRect.anchorMax = Vector2.one;
            imageRect.offsetMin = Vector2.zero;
            imageRect.offsetMax = Vector2.zero;
            imageRect.localScale = Vector3.one * characterScale;
        }

        characterImage.preserveAspect = true;
        Hide();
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
    /// 성공 상태 캐릭터 표시
    /// </summary>
    public void ShowSuccess()
    {
        if (successSprite != null && characterImage != null)
        {
            characterImage.sprite = successSprite;
            characterImage.enabled = true;
            currentState = CharacterState.Success;
            Debug.Log("[CharacterARPresenter] Success 캐릭터 표시");
        }
    }

    /// <summary>
    /// 실패 상태 캐릭터 표시
    /// </summary>
    public void ShowFail()
    {
        if (failSprite != null && characterImage != null)
        {
            characterImage.sprite = failSprite;
            characterImage.enabled = true;
            currentState = CharacterState.Fail;
            Debug.Log("[CharacterARPresenter] Fail 캐릭터 표시");
        }
    }

    /// <summary>
    /// 대기 상태 캐릭터 표시
    /// </summary>
    public void ShowIdle()
    {
        if (idleSprite != null && characterImage != null)
        {
            characterImage.sprite = idleSprite;
            characterImage.enabled = true;
            currentState = CharacterState.Idle;
            Debug.Log("[CharacterARPresenter] Idle 캐릭터 표시");
        }
    }

    /// <summary>
    /// 캐릭터 숨김
    /// </summary>
    public void Hide()
    {
        if (characterImage != null)
        {
            characterImage.enabled = false;
            currentState = CharacterState.Hidden;
        }
    }

    /// <summary>
    /// 현재 화면에 따라 캐릭터 표시/숨김
    /// </summary>
    public void RefreshVisibility()
    {
        bool shouldShowOnMainExplore = AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore;
        
        if (!shouldShowOnMainExplore)
            Hide();
        // MainExplore에서는 YOLO 결과에 따라 표시되므로 여기서는 숨기기만 처리
    }
}
