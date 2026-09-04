using UnityEngine;
using System.Collections.Generic;
using YOLOParsing;

/// <summary>
/// Week 3: YOLO 감지 결과에 따라 캐릭터 표시, 말풍선, 채팅 패널을 통합 제어
/// </summary>
[DefaultExecutionOrder(100)]
public class CharacterDirector : MonoBehaviour
{
    public static CharacterDirector Instance { get; private set; }

    [Header("Detection Settings")]
    [SerializeField] private float successConfidenceThreshold = 0.5f;
    [SerializeField] private float detectionTimeoutSeconds = 3f;

    [Header("Dummy Korean Messages")]
    [SerializeField] private string[] successMessages = new string[]
    {
        "🌸 찾았어!",
        "우와, 예쁜 꽃이다!",
        "이 식물 알아!",
        "신기하다 🌿"
    };

    [SerializeField] private string[] failMessages = new string[]
    {
        "잘 안 보여. 다시 비춰볼래?",
        "어디 있지? 🔍",
        "가까이 가볼까?",
        "빛이 부족한가봐 💡"
    };

    private float lastDetectionTime = 0f;
    private bool isCurrentlyDetecting = false;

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

    private void Update()
    {
        // YOLO 타임아웃 감지
        if (isCurrentlyDetecting && Time.time - lastDetectionTime > detectionTimeoutSeconds)
        {
            OnDetectFail();
            isCurrentlyDetecting = false;
        }
    }

    /// <summary>
    /// YOLO 감지 성공 시 호출
    /// </summary>
    public void OnDetectSuccess(string plantName, float confidence)
    {
        lastDetectionTime = Time.time;
        isCurrentlyDetecting = true;

        // 캐릭터 표시
        if (CharacterARPresenter.Instance != null)
            CharacterARPresenter.Instance.ShowSuccess();

        // 더미 메시지 선택
        string message = GetRandomMessage(successMessages);
        string fullMessage = $"[{plantName}] {message}";

        // 말풍선 표시 (현재는 SpeechBubbleView가 없으므로 스킵하거나 나중에 추가)
        // if (SpeechBubbleView.Instance != null)
        //     SpeechBubbleView.Instance.ShowWithText(message);

        // 채팅 패널에 추가
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.AppendLine(fullMessage);

        Debug.Log($"[CharacterDirector] 감지 성공: {fullMessage}");
    }

    /// <summary>
    /// YOLO 감지 실패 또는 타임아웃 시 호출
    /// </summary>
    public void OnDetectFail()
    {
        lastDetectionTime = Time.time;
        isCurrentlyDetecting = false;

        // 캐릭터 표시
        if (CharacterARPresenter.Instance != null)
            CharacterARPresenter.Instance.ShowFail();

        // 더미 메시지 선택
        string message = GetRandomMessage(failMessages);

        // 말풍선 표시
        // if (SpeechBubbleView.Instance != null)
        //     SpeechBubbleView.Instance.ShowWithText(message);

        // 채팅 패널에 추가
        if (CharacterChatController.Instance != null)
            CharacterChatController.Instance.AppendLine($"[안내] {message}");

        Debug.Log($"[CharacterDirector] 감지 실패: {message}");
    }

    /// <summary>
    /// YOLO 결과를 받아서 성공/실패 판정
    /// </summary>
    public void ProcessYOLOResults(List<BoundingBoxPrediction> predictions)
    {
        if (predictions == null || predictions.Count == 0)
        {
            // 감지 실패 - 타임아웃으로 처리
            if (!isCurrentlyDetecting)
            {
                isCurrentlyDetecting = true;
                lastDetectionTime = Time.time;
            }
            return;
        }

        // 최고 신뢰도 찾기
        BoundingBoxPrediction best = predictions[0];
        foreach (var pred in predictions)
        {
            if (pred.confidence > best.confidence)
                best = pred;
        }

        // 신뢰도 기준 판정
        if (best.confidence >= successConfidenceThreshold)
        {
            string plantName = GetPlantName(best.classIndex);
            OnDetectSuccess(plantName, best.confidence);
        }
        else
        {
            // 낮은 신뢰도는 실패로 처리
            if (!isCurrentlyDetecting)
            {
                isCurrentlyDetecting = true;
                lastDetectionTime = Time.time;
            }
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
            return "";
        return messages[Random.Range(0, messages.Length)];
    }

    /// <summary>
    /// Editor 테스트용: 감지 성공 시뮬레이션
    /// </summary>
    [ContextMenu("Test Success Detection")]
    private void TestSuccessDetection()
    {
        OnDetectSuccess("튤립", 0.95f);
    }

    /// <summary>
    /// Editor 테스트용: 감지 실패 시뮬레이션
    /// </summary>
    [ContextMenu("Test Fail Detection")]
    private void TestFailDetection()
    {
        OnDetectFail();
    }
}
