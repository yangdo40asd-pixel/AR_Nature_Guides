/// <summary>
/// YOLO 벤치마크 결과를 앱 전역에서 참조하기 위한 정적 리포트.
/// </summary>
public static class YoloAccuracyReport
{
    public static bool HasResult { get; private set; }
    public static int TotalCases { get; private set; }
    public static int LabeledCases { get; private set; }
    public static int CorrectCases { get; private set; }
    public static int DetectedCases { get; private set; }
    public static float Top1AccuracyPercent { get; private set; }
    public static float DetectionRatePercent { get; private set; }
    public static float AverageConfidencePercent { get; private set; }
    public static string SummaryLine { get; private set; } = "YOLO 대기 중 (촬영 후 표시)";

    public static void SetLiveDetection(string plantName, float confidence)
    {
        if (string.IsNullOrEmpty(plantName))
            return;

        HasResult = true;
        DetectedCases = 1;
        TotalCases = 1;
        AverageConfidencePercent = confidence * 100f;
        SummaryLine = $"YOLO 실시간: {plantName} {AverageConfidencePercent:F0}%";
    }

    public static void SetResult(
        int total,
        int labeled,
        int correct,
        int detected,
        float avgConfidence)
    {
        TotalCases = total;
        LabeledCases = labeled;
        CorrectCases = correct;
        DetectedCases = detected;
        AverageConfidencePercent = avgConfidence * 100f;
        Top1AccuracyPercent = labeled > 0 ? (float)correct / labeled * 100f : 0f;
        DetectionRatePercent = total > 0 ? (float)detected / total * 100f : 0f;
        HasResult = total > 0;

        if (labeled > 0)
        {
            SummaryLine = $"YOLO Top-1 {Top1AccuracyPercent:F0}% ({correct}/{labeled}) · 검출 {DetectionRatePercent:F0}% · 평균 신뢰도 {AverageConfidencePercent:F0}%";
        }
        else
        {
            SummaryLine = $"YOLO 검출률 {DetectionRatePercent:F0}% ({detected}/{total}) · 평균 신뢰도 {AverageConfidencePercent:F0}%";
        }
    }
}