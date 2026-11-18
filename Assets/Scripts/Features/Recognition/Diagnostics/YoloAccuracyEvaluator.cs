using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using YOLOParsing;

[Serializable]
public class YoloBenchmarkCase
{
    [Tooltip("Resources/BenchmarkImages/ 아래 파일명 (확장자 제외)")]
    public string resourceName;
    [Tooltip("비워두면 정답 비교 없이 검출 여부만 집계")]
    public string expectedPlant;
}

/// <summary>
/// Resources/BenchmarkImages 테스트 이미지로 YOLO 정확도를 측정하고 UI에 표시한다.
/// </summary>
public class YoloAccuracyEvaluator : MonoBehaviour
{
    [Header("벤치마크 설정")]
    [SerializeField] private YoloBenchmarkCase[] benchmarkCases = new YoloBenchmarkCase[]
    {
        new YoloBenchmarkCase { resourceName = "35341_51124_340", expectedPlant = "" },
        new YoloBenchmarkCase { resourceName = "5d1824b", expectedPlant = "" },
    };

    [SerializeField] private bool runOnStart = false;
    [SerializeField] private bool runOnlyInEditor = true;
    [SerializeField] private float startDelaySeconds = 3f;

    [Header("연결 컴포넌트")]
    [SerializeField] private SimpleYOLLOInference inference;
    [SerializeField] private TextMeshProUGUI accuracyText;

    [Header("식물 라벨 (YOLOVisualizer와 동일 순서)")]
    [SerializeField] private string[] plantLabels = { "데이지", "민들레", "장미", "해바라기", "튤립" };

    private void Start()
    {
        if (inference == null)
            inference = FindAnyObjectByType<SimpleYOLLOInference>(FindObjectsInactive.Include);

        if (accuracyText == null)
        {
            GameObject labelObj = SceneObjectFinder.Find("Text_Accuracy");
            if (labelObj != null)
                accuracyText = labelObj.GetComponent<TextMeshProUGUI>();
        }

        if (runOnStart && ShouldRunBenchmark())
            StartCoroutine(RunBenchmarkAfterDelay());
        else if (!ShouldRunBenchmark())
            UpdateAccuracyUI();
    }

    private bool ShouldRunBenchmark()
    {
        if (runOnlyInEditor && !Application.isEditor)
            return false;

        return true;
    }

    public void RunBenchmarkNow()
    {
        StartCoroutine(RunBenchmarkCoroutine());
    }

    private IEnumerator RunBenchmarkAfterDelay()
    {
        yield return new WaitForSeconds(startDelaySeconds);
        yield return RunBenchmarkCoroutine();
    }

    private IEnumerator RunBenchmarkCoroutine()
    {
        if (inference == null)
        {
            Debug.LogError("[YoloAccuracy] SimpleYOLLOInference를 찾을 수 없습니다.");
            yield break;
        }

        int total = 0;
        int labeled = 0;
        int correct = 0;
        int detected = 0;
        float confidenceSum = 0f;

        foreach (YoloBenchmarkCase testCase in benchmarkCases)
        {
            if (string.IsNullOrEmpty(testCase.resourceName))
                continue;

            Texture2D tex = Resources.Load<Texture2D>($"BenchmarkImages/{testCase.resourceName}");
            if (tex == null)
            {
                Debug.LogWarning($"[YoloAccuracy] 이미지 로드 실패: BenchmarkImages/{testCase.resourceName}");
                continue;
            }

            total++;
            List<BoundingBoxPrediction> results = inference.RunInferenceForBenchmark(tex);
            yield return null;

            if (results == null || results.Count == 0)
            {
                Debug.Log($"[YoloAccuracy] {testCase.resourceName}: 미검출");
                continue;
            }

            detected++;
            BoundingBoxPrediction best = GetBestPrediction(results);
            confidenceSum += best.confidence;

            string predicted = GetPlantLabel(best.classIndex);
            bool hasExpected = !string.IsNullOrWhiteSpace(testCase.expectedPlant);

            if (hasExpected)
            {
                labeled++;
                if (predicted == testCase.expectedPlant)
                    correct++;
            }

            Debug.Log($"[YoloAccuracy] {testCase.resourceName}: 예측={predicted} ({best.confidence * 100f:F0}%)" +
                      (hasExpected ? $" / 정답={testCase.expectedPlant}" : ""));
        }

        float avgConfidence = detected > 0 ? confidenceSum / detected : 0f;
        YoloAccuracyReport.SetResult(total, labeled, correct, detected, avgConfidence);
        UpdateAccuracyUI();

        Debug.Log($"[YoloAccuracy] 완료 → {YoloAccuracyReport.SummaryLine}");
    }

    private void UpdateAccuracyUI()
    {
        if (accuracyText != null)
            accuracyText.text = YoloAccuracyReport.SummaryLine;
    }

    private static BoundingBoxPrediction GetBestPrediction(List<BoundingBoxPrediction> results)
    {
        BoundingBoxPrediction best = results[0];
        for (int i = 1; i < results.Count; i++)
        {
            if (results[i].confidence > best.confidence)
                best = results[i];
        }
        return best;
    }

    private string GetPlantLabel(int classIndex)
    {
        if (classIndex >= 0 && classIndex < plantLabels.Length)
            return plantLabels[classIndex];
        return "알 수 없는 식물";
    }
}
