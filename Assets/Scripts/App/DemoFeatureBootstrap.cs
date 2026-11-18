using UnityEngine;
using UnityEngine.UI;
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
        {
            // Also covers Play Mode with both scene/domain reload disabled.
            AppScreenFlow.InitializeForLaunch();
            return;
        }

        SimpleYOLLOInference inference = FindAnyObjectByType<SimpleYOLLOInference>(FindObjectsInactive.Include);
        GameObject host = inference != null ? inference.gameObject : new GameObject("DemoFeatureBootstrap");

        if (inference == null)
            DontDestroyOnLoad(host);

        host.AddComponent<DemoFeatureBootstrap>();
    }

    private void Awake()
    {
        AppScreenFlow.InitializeForLaunch();
        // Week 3: 캐릭터 시스템 우선 부착 (최우선 실행)
        try { EnsureWeek3CharacterSystem(); } catch (System.Exception ex) { Debug.LogError($"[DemoFeatureBootstrap] 캐릭터 시스템 부착 오류: {ex}"); }

        try { EnsureComponent<QuickPlantAskManager>(); } catch (System.Exception ex) { Debug.LogError($"[DemoFeatureBootstrap] QuickPlantAskManager 부착 오류: {ex}"); }
        try { EnsureComponent<BottomNavVisibilityManager>(); } catch (System.Exception ex) { Debug.LogError($"[DemoFeatureBootstrap] BottomNavVisibilityManager 부착 오류: {ex}"); }
        NatureScreens.Ensure();
        ARPlacementController.Ensure();
        try { EnsureAccuracyEvaluator(); } catch (System.Exception ex) { Debug.LogError($"[DemoFeatureBootstrap] AccuracyEvaluator 부착 오류: {ex}"); }
        try { EnsureAccuracyLabel(); } catch (System.Exception ex) { Debug.LogError($"[DemoFeatureBootstrap] AccuracyLabel 부착 오류: {ex}"); }
        AppScreenFlow.RefreshOverlayUi();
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
        if (SceneObjectFinder.Find("Text_Accuracy") != null)
            return;

        // Keep diagnostics out of the title canvas (which is disabled after starting).
        Canvas canvas = SceneObjectFinder.Find("AR_UI_Canvas")?.GetComponent<Canvas>();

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
        if (tmp != null)
        {
            TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
            if (font != null)
                tmp.font = font;
            tmp.fontSize = 16f;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = new Color(0.17f, 0.37f, 0.18f, 1f);
            tmp.raycastTarget = false;
            tmp.text = Application.isEditor
                ? "YOLO 벤치마크 준비 중..."
                : "YOLO 대기 중 (촬영 후 표시)";
        }
    }
}
