using System;

using System.Collections.Generic;


public readonly struct NatureChatLayout
{
    public const float BodySize = 40;
    public readonly float Lift, RecommendationHeight, ScrollBottom;
    public readonly bool StackRecommendations;
    private NatureChatLayout(float lift, bool stack)
    { Lift = lift; StackRecommendations = stack; RecommendationHeight = stack ? 172 : 80; ScrollBottom = lift + 220 + RecommendationHeight; }
    public static NatureChatLayout Measure(float width, float height, float keyboard)
    {
        width = float.IsNaN(width) || float.IsInfinity(width) ? 1080 : Math.Max(1, width);
        height = float.IsNaN(height) || float.IsInfinity(height) ? 1920 : Math.Max(1, height);
        keyboard = float.IsNaN(keyboard) || float.IsInfinity(keyboard) ? 0 : Math.Max(0, keyboard);
        bool stack = width < 820;
        float controls = 220 + (stack ? 172 : 80);
        return new NatureChatLayout(Math.Min(keyboard, Math.Max(0, height - 325 - controls - 120)), stack);
    }
    public static bool FollowNewMessage(bool userSubmitted, float normalizedPosition) => userSubmitted || normalizedPosition <= .05f;
    public static void SplitMessage(string message, out string author, out string body, out bool user)
    {
        string value = message ?? string.Empty;
        const string userPrefix = "<color=#1B5E20><b>[나]</b></color> ";
        if (value.StartsWith(userPrefix, StringComparison.Ordinal)) value = "[나] " + value.Substring(userPrefix.Length);
        author = "자연 친구"; body = value; user = value.StartsWith("[나]", StringComparison.Ordinal);
        int end = value.IndexOf(']');
        if (value.StartsWith("[", StringComparison.Ordinal) && end > 0 && end < 24)
        { author = value.Substring(1, end - 1); body = value.Substring(end + 1).TrimStart(); }
    }
}
