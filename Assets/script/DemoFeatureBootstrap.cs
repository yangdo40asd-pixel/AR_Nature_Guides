using UnityEngine;
using TMPro;

/// <summary>
/// 씬에 수동 추가 없이 데모용 기능(정확도 벤치마크, 빠른 질문 버튼)을 자동 부착한다.
/// </summary>
[DefaultExecutionOrder(-50)]
public class DemoFeatureBootstrap : MonoBehaviour
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap()
    {
        if (FindAnyObjectByType<DemoFeatureBootstrap>(FindObjectsInactive.Include) != null)
            return;

        SimpleYOLLOInference inference = FindAnyObjectByType<SimpleYOLLOInference>(FindObjectsInactive.Include);
        GameObject host = inference != null ? inference.gameObject : new GameObject("DemoFeatureBootstrap");

        if (inference == null)
            DontDestroyOnLoad(host);

        host.AddComponent<DemoFeatureBootstrap>();
    }

    private void Awake()
    {
        EnsureComponent<QuickPlantAskManager>();
        EnsureComponent<BottomNavVisibilityManager>();
        EnsureComponent<TeacherProfilePanelManager>();
        EnsureAccuracyEvaluator();
        EnsureAccuracyLabel();
        
        // Week 3: 캐릭터 시스템 자동 부착
        EnsureWeek3CharacterSystem();
    }
    
    private void EnsureWeek3CharacterSystem()
    {
        CharacterUiCanvas.Ensure();
        EnsureComponent<CharacterARPresenter>();
        EnsureComponent<CharacterChatController>();
        EnsureComponent<CharacterDirector>();
    }

    private void EnsureComponent<T>() where T : Component
    {
        if (GetComponent<T>() == null)
            gameObject.AddComponent<T>();
    }

    private void EnsureAccuracyEvaluator()
    {
        if (GetComponent<YoloAccuracyEvaluator>() != null)
            return;

        YoloAccuracyEvaluator evaluator = gameObject.AddComponent<YoloAccuracyEvaluator>();
        SimpleYOLLOInference inference = GetComponent<SimpleYOLLOInference>();
        if (inference == null)
            inference = FindAnyObjectByType<SimpleYOLLOInference>(FindObjectsInactive.Include);

        // inference 참조는 Evaluator Start에서 자동 탐색
    }

    private void EnsureAccuracyLabel()
    {
        if (GameObject.Find("Text_Accuracy") != null)
            return;

        Canvas canvas = null;
        foreach (Canvas c in FindObjectsByType<Canvas>(FindObjectsSortMode.None))
        {
            if (c.renderMode == RenderMode.ScreenSpaceOverlay && c.gameObject.activeInHierarchy)
            {
                canvas = c;
                break;
            }
        }

        if (canvas == null)
            return;

        GameObject labelObj = new GameObject("Text_Accuracy", typeof(RectTransform), typeof(TextMeshProUGUI));
        labelObj.transform.SetParent(canvas.transform, false);

        RectTransform rt = labelObj.GetComponent<RectTransform>();
        rt.anchorMin = new Vector2(0.5f, 1f);
        rt.anchorMax = new Vector2(0.5f, 1f);
        rt.pivot = new Vector2(0.5f, 1f);
        rt.sizeDelta = new Vector2(900f, 36f);
        rt.anchoredPosition = new Vector2(0f, -12f);

        TextMeshProUGUI tmp = labelObj.GetComponent<TextMeshProUGUI>();
        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        if (font != null)
            tmp.font = font;
        tmp.fontSize = 16f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = new Color(0.17f, 0.37f, 0.18f, 1f);
        tmp.text = Application.isEditor
            ? "YOLO 벤치마크 준비 중..."
            : "YOLO 대기 중 (촬영 후 표시)";
    }
}