using System;

using System.Collections.Generic;


/// <summary>One safe-area coordinate system for the camera controls and result card.</summary>
public readonly struct NatureExploreLayout
{
    public const float Margin = 24, Gap = 20, DockHeight = 176, ReopenHeight = 72;
    public const float ResultBottom = Margin + DockHeight + Gap;
    public readonly float Width, CardHeight;
    private NatureExploreLayout(float width, float height) { Width = width; CardHeight = height; }
    public static NatureExploreLayout Measure(float safeWidth, float safeHeight, float contentHeight)
    {
        if(float.IsNaN(safeWidth)||float.IsInfinity(safeWidth))safeWidth=1080;
        if(float.IsNaN(safeHeight)||float.IsInfinity(safeHeight))safeHeight=1920;
        if(float.IsNaN(contentHeight)||float.IsInfinity(contentHeight))contentHeight=160;
        float width = Math.Max(0, Math.Min(1040, safeWidth - Margin * 2));
        float available = Math.Max(0, safeHeight - ResultBottom - Margin);
        float limit = Math.Min(available, Math.Min(360, Math.Max(240, safeHeight * .22f)));
        return new NatureExploreLayout(width, Math.Min(limit, Math.Max(160, contentHeight)));
    }
    public float BubbleBottom(bool cardOpen) => ResultBottom + (cardOpen ? CardHeight : ReopenHeight) + Gap;
}

public static class NatureExplorePresentation
{
    public static string Status(ObservationSession session)
    {
        if (!string.IsNullOrEmpty(session.Notice)) return session.Notice;
        if (session.Outcome == ObservationOutcome.NotFound) return "촬영 버튼으로 다시 살펴봐요.";
        if (session.Outcome == ObservationOutcome.Analyzing || session.DescriptionPending) return "꽃과 잎의 정보를 확인하고 있어요…";
        if (session.Outcome == ObservationOutcome.Error) return "촬영 버튼으로 다시 시작할 수 있어요.";
        return "자세히 보거나 아래에서 궁금한 것을 질문해 보세요.";
    }
}

/// <summary>Closing is presentation-only; late replies cannot reopen the same observation.</summary>
public sealed class NatureResultVisibility
{
    private int? dismissedObservation;
    public bool IsOpen(int observationId) => dismissedObservation != observationId;
    public void Dismiss(int observationId) => dismissedObservation = observationId;
    public void Reopen() => dismissedObservation = null;
}

public static class NatureGalleryCharacterPolicy
{
    public static bool CanShow(NatureScreen screen, ObservationSession session, bool previewVisible) =>
        screen == NatureScreen.MainExplore && previewVisible && session.Source == ObservationSource.Gallery && session.HasPlant;
}
