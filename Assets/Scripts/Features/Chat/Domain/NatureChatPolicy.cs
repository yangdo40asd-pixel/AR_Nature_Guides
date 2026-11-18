using System;

using System.Collections.Generic;


public enum NatureChatEntry { General, Analyzing, Candidate, Recognized, Saved, NotFound, Error }
public enum NatureChatIntent { Explain, Deepen, Observe, Clarify, Simplify }

public readonly struct NatureChatSuggestion
{
    public readonly string Label, Question;
    public NatureChatSuggestion(string label, string question) { Label = label; Question = question; }
}

public static class NatureChatPolicy
{
    public static string Greeting(NatureChatSession c)
    {
        switch (c.Entry)
        {
            case NatureChatEntry.Saved: return "도감에 모은 " + c.Plant + "네! 어떤 점이 궁금해?";
            case NatureChatEntry.Recognized: return c.Plant + "를 만났네! 궁금한 걸 함께 알아보자.";
            case NatureChatEntry.Candidate: return c.Plant + "로 보여. 아직 확인 중이야.";
            case NatureChatEntry.Analyzing: return "사진을 살펴보고 있어. 잠깐 기다려 줄래?";
            case NatureChatEntry.NotFound: return "아직 식물을 못 찾았어. 자연에 대해 물어봐도 좋아!";
            case NatureChatEntry.Error: return "이번 사진은 확인하지 못했어. 궁금한 자연 이야기를 나눠볼까?";
            default: return "안녕! 자연과 식물에 대해 어떤 점이 궁금해?";
        }
    }

    public static NatureChatSuggestion[] Suggestions(NatureChatSession c)
    {
        var suggestions=BuildSuggestions(c);
        for(int i=0;i<suggestions.Length;i++)
            if(suggestions[i].Question==c.LastQuestion)
                suggestions[i]=i==0?new NatureChatSuggestion("쉬운 예시로 알아보기","방금 답변의 내용을 다른 쉬운 예시로 설명해줘."):
                    new NatureChatSuggestion("다른 모습과 비교하기","방금 이야기한 내용과 다른 식물의 모습을 비교해 알려줘.");
        return suggestions;
    }

    private static NatureChatSuggestion[] BuildSuggestions(NatureChatSession c)
    {
        if (!string.IsNullOrWhiteSpace(c.LastAnswer))
        {
            string topic = (c.LastAnsweredQuestion ?? "") + " " + c.LastAnswer;
            if (topic.Contains("솜털") || topic.Contains("씨앗")) return new[] {
                new NatureChatSuggestion("어떻게 퍼질까?", "방금 이야기한 씨앗은 어떤 방법으로 다른 곳으로 이동해?"),
                new NatureChatSuggestion("직접 살펴보기", "방금 설명한 씨앗과 관련해 주변에서 무엇을 관찰하면 좋을까?") };
            if (topic.Contains("광합성") || topic.Contains("햇빛")) return new[] {
                new NatureChatSuggestion("더 자세히 알아보기", "방금 설명한 햇빛과 식물의 관계를 원리와 쉬운 예시로 더 자세히 설명해줘."),
                new NatureChatSuggestion("밤에는 어떨까?", "방금 설명한 식물은 햇빛이 없는 밤에는 어떻게 살아?") };
            if (topic.Contains("향기") || topic.Contains("곤충") || topic.Contains("꽃가루")) return new[] {
                new NatureChatSuggestion("꽃가루는 왜 옮길까?", "방금 설명한 꽃가루를 옮기는 일이 식물에게 왜 중요한지 더 자세히 알려줘."),
                new NatureChatSuggestion("곤충 관찰하기", "방금 설명한 꽃과 곤충의 관계를 관찰하려면 무엇을 살펴보면 좋을까?") };
            return new[] {
                new NatureChatSuggestion("더 자세히 알아보기", "방금 답변한 주제의 이유와 원리를 쉬운 예시와 함께 더 자세히 알려줘."),
                new NatureChatSuggestion("직접 살펴보기", "방금 이야기한 내용을 주변 자연에서 관찰하거나 비교하는 방법을 알려줘.") };
        }
        if (c.Plant != null) return new[] {
            new NatureChatSuggestion("어떤 특징이 있어?", c.Plant + "는 어떤 특징이 있어?"),
            new NatureChatSuggestion("계절마다 어떨까?", c.Plant + "는 계절에 따라 어떤 모습으로 달라져?") };
        if (c.Entry == NatureChatEntry.NotFound || c.Entry == NatureChatEntry.Error) return new[] {
            new NatureChatSuggestion("잘 찍는 방법", "꽃이나 잎을 사진에 어떻게 담으면 식물을 확인하기 쉬울까?"),
            new NatureChatSuggestion("햇빛은 왜 필요해?", "식물은 왜 햇빛이 필요해?") };
        return new[] {
            new NatureChatSuggestion("꽃은 왜 필까?", "식물은 왜 꽃을 피우는 거야?"),
            new NatureChatSuggestion("햇빛은 왜 필요해?", "식물은 왜 햇빛이 필요해?") };
    }

    public static NatureChatIntent Classify(string question, bool hasPreviousAnswer)
    {
        string q = (question ?? "").Trim().Replace(" ", "").TrimEnd('?', '!', '.', '？');
        bool explicitDepth = q.Contains("자세히") || q.Contains("원리") || q.Contains("더알려") || q.Contains("예시") || q.Contains("과정");
        bool simplify = q.Contains("어려워") || q.Contains("짧게") || q.Contains("간단히") || (q.Contains("쉽게") && !explicitDepth);
        if (simplify) return NatureChatIntent.Simplify;
        bool reference = q == "왜" || q == "왜그래" || q == "왜그런거야" || q == "더자세히" || q == "더알려줘";
        if (reference) return hasPreviousAnswer ? NatureChatIntent.Deepen : NatureChatIntent.Clarify;
        if (q.Contains("관찰") || q.Contains("찾았어") || q.Contains("안보여") || q.Contains("비교")) return NatureChatIntent.Observe;
        if (explicitDepth) return NatureChatIntent.Deepen;
        return NatureChatIntent.Explain;
    }

    public static string Instructions(NatureChatSession context, string question)
    {
        var intent = Classify(question, context != null && context.LastAnswer != null);
        string rule = "초등학생이 큰 글자로 읽는 답변이야. 답부터 말하고 쉬운 이유를 하나 덧붙여. " +
            "기본 답변은 2~3문장, 약 100~180자를 목표로 하고 새로운 개념을 한꺼번에 늘어놓지 마. 더 짧아도 뜻이 충분하면 늘리지 마. " +
            "새 용어는 바로 쉬운 말로 풀어줘. 인사·발견 축하·이미 했던 설명을 반복하지 마. " +
            "현재 질문의 요구를 충족하고 설명을 일부러 끊어 추가 버튼을 누르도록 강요하지 마. 선택한 식물과 다른 자연 주제 질문에도 답하되 선택 식물을 임의로 바꾸지 마. " +
            "사진이 없으면 본 것처럼 말하지 말고 사진으로 알 수 없는 사실·날짜·저장 여부는 지어내지 마. 관찰·퀴즈는 강요하지 마. ";
        if (context == null || context.Plant == null) rule += "현재 특정 식물의 종은 확인되지 않았으니 종을 단정하지 마. ";
        else if (context.Entry == NatureChatEntry.Candidate) rule += "현재 식물명은 잠정 후보야. 확정됐다고 말하지 마. ";
        if (intent == NatureChatIntent.Clarify) rule += "무엇을 가리키는지 알 수 있는 이전 대화가 없으므로 먼저 어떤 것이 궁금한지 짧게 확인해. ";
        else if (intent == NatureChatIntent.Simplify) rule += "쉽거나 짧은 재설명을 원해. 직전 주제를 가리키면 그 문맥을 유지하고 1~2문장으로 풀어줘. 새 질문 대상을 명시했다면 그 대상을 우선하고, 가리킬 문맥도 대상도 없으면 짧게 확인해. ";
        else if (intent == NatureChatIntent.Deepen) rule += "이번 심화 답변은 기본 분량 대신 3~5문장, 약 200~320자와 짧은 문단 2개 이내를 목표로 해. 문단 사이는 빈 줄로 구분해. 직전 주제의 원리와 쉬운 예시 하나를 설명하되 명시한 새 주제를 우선해. ";
        else if (intent == NatureChatIntent.Observe) rule += "아이가 말한 관찰 결과를 받아 이유나 차이를 설명하고 필요한 경우 관찰 제안을 선택사항으로 하나만 해. ";
        return rule;
    }

    public static string Escape(string value)
    {
        var b = new System.Text.StringBuilder();
        foreach (char ch in value ?? "")
        {
            if (ch == '"') b.Append("\\\"");
            else if (ch == '\\') b.Append("\\\\");
            else if (ch < 32) b.Append("\\u").Append(((int)ch).ToString("x4"));
            else b.Append(ch);
        }
        return b.ToString();
    }

    public static string HistoryJson(List<GeminiChatMessage> messages, string currentQuestion)
    {
        var turns = new List<GeminiChatMessage>();
        for (int i = Math.Max(0, messages.Count - 8); i < messages.Count; i++)
        {
            var m = messages[i];
            if (m == null || string.IsNullOrWhiteSpace(m.text) || (m.role != "user" && m.role != "model")) continue;
            if (i == messages.Count - 1 && m.role == "user" && m.text == currentQuestion) continue;
            if (turns.Count == 0 && m.role == "model") continue;
            if (turns.Count > 0 && turns[turns.Count - 1].role == m.role) turns[turns.Count - 1].text += "\n\n" + m.text;
            else turns.Add(new GeminiChatMessage(m.role, m.text));
        }
        var json = new List<string>();
        foreach (var m in turns) json.Add("{\"role\":\"" + m.role + "\",\"parts\":[{\"text\":\"" + Escape(m.text) + "\"}]}");
        return json.Count == 0 ? "" : string.Join(",", json) + ",";
    }
}
