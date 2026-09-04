using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections.Generic;
using YOLOParsing;

/// <summary>
/// Week 3: YOLO 성공/실패 → AR 캐릭터 · 말풍선 · 채팅 패널 라우팅 허브.
/// </summary>
[DefaultExecutionOrder(100)]
public class CharacterDirector : MonoBehaviour
{
    public static CharacterDirector Instance { get; private set; }

    [Header("Detection Settings")]
    [SerializeField] private float successConfidenceThreshold = 0.4f;
    [SerializeField] private float detectionTimeoutSeconds = 3f;
    [SerializeField] private float reannounceSeconds = 8f;

    [Header("Dummy Korean Messages")]
    [SerializeField] private string[] successMessages = new string[]
    {
        "찾았어!",
        "우와, 예쁜 꽃이다!",
        "이 식물 알아!",
        "신기하다"
    };

    [SerializeField] private string[] failMessages = new string[]
    {
        "잘 안 보여. 다시 비춰볼래?",
        "어디 있지?",
        "가까이 가볼까?",
        "빛이 부족한가봐"
    };

    private float lastDetectionTime;
    private bool isWatchingForTimeout;
    private string lastAnnouncedPlant = string.Empty;
    private bool lastAnnounceWasFail;
    private float lastAnnounceTime = -999f;
    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void Start()
    {
        if (Application.isEditor)
            CreateEditorTestButtons();
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Update()
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore)
            return;

        if (isWatchingForTimeout && Time.time - lastDetectionTime > detectionTimeoutSeconds)
        {
            isWatchingForTimeout = false;
            OnDetectFail();
        }
    }

    /// <summary>
    /// YOLO 감지 성공 시 호출.
    /// </summary>
    public void OnDetectSuccess(string plantName, float confidence)
    {
        lastDetectionTime = Time.time;
        isWatchingForTimeout = false;

        if (CharacterARPresenter.Instance != null)
            CharacterARPresenter.Instance.ShowSuccess();

        string message = GetRandomMessage(successMessages);
        bool shouldAnnounce = lastAnnounceWasFail ||
                              plantName != lastAnnouncedPlant ||
                              Time.time - lastAnnounceTime >= reannounceSeconds;

        if (!shouldAnnounce)
            return;

        lastAnnouncedPlant = plantName;
        lastAnnounceWasFail = false;
        lastAnnounceTime = Time.time;

        string fullMessage = $"[{plantName}] {message}";

        if (SpeechBubbleView.Instance != null)
            SpeechBubbleView.Instance.ShowWithText(message);

        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.AppendLine(fullMessage);

        Debug.Log($"[CharacterDirector] 감지 성공: {fullMessage} (conf={confidence:F2})");
    }

    /// <summary>
    /// YOLO 감지 실패 또는 타임아웃 시 호출.
    /// </summary>
    public void OnDetectFail()
    {
        lastDetectionTime = Time.time;
        isWatchingForTimeout = false;

        if (CharacterARPresenter.Instance != null)
            CharacterARPresenter.Instance.ShowFail();

        bool shouldAnnounce = !lastAnnounceWasFail || Time.time - lastAnnounceTime >= reannounceSeconds;
        if (!shouldAnnounce)
            return;

        lastAnnouncedPlant = string.Empty;
        lastAnnounceWasFail = true;
        lastAnnounceTime = Time.time;

        string message = GetRandomMessage(failMessages);

        if (SpeechBubbleView.Instance != null)
            SpeechBubbleView.Instance.ShowWithText(message);

        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.AppendLine($"[안내] {message}");

        Debug.Log($"[CharacterDirector] 감지 실패: {message}");
    }

    /// <summary>
    /// YOLO 결과를 받아서 성공/실패 판정.
    /// </summary>
    public void ProcessYOLOResults(List<BoundingBoxPrediction> predictions)
    {
        if (AppScreenFlow.CurrentScreen != AppScreenFlow.Screen.MainExplore)
            return;

        if (predictions == null || predictions.Count == 0)
        {
            BeginTimeoutWatch();
            return;
        }

        BoundingBoxPrediction best = predictions[0];
        for (int i = 1; i < predictions.Count; i++)
        {
            if (predictions[i].confidence > best.confidence)
                best = predictions[i];
        }

        if (best.confidence >= successConfidenceThreshold)
        {
            OnDetectSuccess(GetPlantName(best.classIndex), best.confidence);
            return;
        }

        BeginTimeoutWatch();
    }

    /// <summary>
    /// 홈/새로고침: AR 캐릭터 Hide, 채팅은 Idle 유지(이력 삭제하지 않음).
    /// </summary>
    public void ResetForHome()
    {
        isWatchingForTimeout = false;
        lastAnnouncedPlant = string.Empty;
        lastAnnounceWasFail = false;
        lastAnnounceTime = -999f;

        if (CharacterARPresenter.Instance != null)
            CharacterARPresenter.Instance.Hide();

        if (SpeechBubbleView.Instance != null)
            SpeechBubbleView.Instance.Hide();
    }

    private void BeginTimeoutWatch()
    {
        if (!isWatchingForTimeout)
        {
            isWatchingForTimeout = true;
            lastDetectionTime = Time.time;
        }
    }

    private string GetPlantName(int classIndex)
    {
        string[] plantLabels = new string[] { "데이지", "민들레", "장미", "해바라기", "튤립" };
        if (classIndex >= 0 && classIndex < plantLabels.Length)
            return plantLabels[classIndex];
        return "알 수 없는 식물";
    }

    private string GetRandomMessage(string[] messages)
    {
        if (messages == null || messages.Length == 0)
            return string.Empty;
        return messages[Random.Range(0, messages.Length)];
    }

    [ContextMenu("Test Success Detection")]
    public void TestSuccessDetection()
    {
        OnDetectSuccess("튤립", 0.95f);
    }

    [ContextMenu("Test Fail Detection")]
    public void TestFailDetection()
    {
        OnDetectFail();
    }

    private void CreateEditorTestButtons()
    {
        RectTransform cluster = CharacterUiCanvas.EnsureCluster();
        if (cluster == null)
            return;

        Transform old = cluster.Find("Week3_Editor_Test_Buttons");
        if (old != null)
            Object.Destroy(old.gameObject);

        GameObject root = new GameObject("Week3_Editor_Test_Buttons", typeof(RectTransform));
        root.transform.SetParent(cluster, false);

        RectTransform rootRect = root.GetComponent<RectTransform>();
        rootRect.anchorMin = new Vector2(0.5f, 0.5f);
        rootRect.anchorMax = new Vector2(0.5f, 0.5f);
        rootRect.pivot = new Vector2(0.5f, 0.5f);
        rootRect.anchoredPosition = new Vector2(0f, 160f);
        rootRect.sizeDelta = new Vector2(260f, 130f);

        CreateTestButton(root.transform, "Btn_Test_Success", "찾았어! 테스트", new Vector2(0f, 32f), TestSuccessDetection);
        CreateTestButton(root.transform, "Btn_Test_Fail", "실패 테스트", new Vector2(0f, -32f), TestFailDetection);
    }

    private static void CreateTestButton(Transform parent, string objectName, string label, Vector2 anchoredPos, UnityEngine.Events.UnityAction onClick)
    {
        GameObject buttonObj = new GameObject(objectName, typeof(RectTransform), typeof(Image), typeof(Button));
        buttonObj.transform.SetParent(parent, false);

        RectTransform rect = buttonObj.GetComponent<RectTransform>();
        rect.anchorMin = new Vector2(0.5f, 0.5f);
        rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPos;
        rect.sizeDelta = new Vector2(240f, 52f);

        Image image = buttonObj.GetComponent<Image>();
        image.color = new Color(0.18f, 0.55f, 0.32f, 0.92f);

        Button button = buttonObj.GetComponent<Button>();
        button.onClick.AddListener(onClick);

        GameObject textObj = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
        textObj.transform.SetParent(buttonObj.transform, false);
        TextMeshProUGUI tmp = textObj.GetComponent<TextMeshProUGUI>();

        RectTransform textRect = textObj.GetComponent<RectTransform>();
        textRect.anchorMin = Vector2.zero;
        textRect.anchorMax = Vector2.one;
        textRect.offsetMin = Vector2.zero;
        textRect.offsetMax = Vector2.zero;

        tmp.text = label;
        tmp.fontSize = 22f;
        tmp.alignment = TextAlignmentOptions.Center;
        tmp.color = Color.white;
        tmp.raycastTarget = false;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>("MaplestoryBoldSDF");
        if (font != null)
            tmp.font = font;
    }
}
