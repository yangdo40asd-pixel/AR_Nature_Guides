using UnityEngine;

/// <summary>
/// Panel_Bottom_Nav 표시 규칙:
/// - 메인 탐험 화면(Btn_Capture_Main, Btn_Refresh, Btn_AR, Btn_Menu_Leaf 등 HUD)에서는 숨김
/// - Plant_Dictionary_Panel(도감) 또는 프로필(선생님) 화면에서만 표시
/// - Plant_Info_Card_Panel(식물 상세 카드)에서는 숨김
/// </summary>
[DefaultExecutionOrder(100)]
public class BottomNavVisibilityManager : MonoBehaviour
{
    public static BottomNavVisibilityManager Instance { get; private set; }

    [SerializeField] private GameObject bottomNavigationPanel;
    [SerializeField] private GameObject plantDictionaryPanel;
    [SerializeField] private GameObject plantInfoCardPanel;

    private bool m_LastVisible;

    private void Awake()
    {
        if (Instance == null)
            Instance = this;
        else
        {
            Destroy(this);
            return;
        }

        ResolveReferences();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Start()
    {
        RefreshVisibility();
    }

    public void RefreshVisibility()
    {
        SetBottomNavVisible(ShouldShowBottomNav());
    }

    public void SetBottomNavVisible(bool visible)
    {
        if (bottomNavigationPanel == null)
            ResolveReferences();

        if (bottomNavigationPanel == null)
            return;

        if (m_LastVisible == visible)
            return;

        m_LastVisible = visible;
        bottomNavigationPanel.SetActive(visible);

        if (visible)
            bottomNavigationPanel.transform.SetAsLastSibling();
    }

    private bool ShouldShowBottomNav()
    {
        if (NatureScreens.Instance != null) return false;
        if (IsPlantInfoCardOpen())
            return false;

        return AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Dictionary
            || AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.TeacherProfile;
    }

    private bool IsPlantInfoCardOpen()
    {
        if (plantInfoCardPanel == null)
            ResolveReferences();

        return plantInfoCardPanel != null && plantInfoCardPanel.activeInHierarchy;
    }

    private void ResolveReferences()
    {
        if (bottomNavigationPanel == null)
        {
            GameObject navObj = SceneObjectFinder.Find("Panel_Bottom_Nav");
            if (navObj != null)
                bottomNavigationPanel = navObj;
        }

        if (plantDictionaryPanel == null)
        {
            GameObject dictionaryObj = SceneObjectFinder.Find("Plant_Dictionary_Panel");
            if (dictionaryObj != null)
                plantDictionaryPanel = dictionaryObj;
        }

        if (plantInfoCardPanel == null)
        {
            GameObject cardObj = SceneObjectFinder.Find("Plant_Info_Card_Panel");
            if (cardObj != null)
                plantInfoCardPanel = cardObj;
        }
    }
}
