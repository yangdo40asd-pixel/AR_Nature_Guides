using Newtonsoft.Json.Linq;

internal static class GeminiPromptChecks
{
    public static void Run()
    {
        int passed = 0;
        void Check(bool result, string label)
        {
            if (!result) throw new InvalidOperationException("FAIL prompt: " + label);
            passed++;
        }
        string Build(GeminiRequestType type, List<string> saved, bool already, string question = "왜 꽃이 피어?") =>
            GeminiPromptBuilder.BuildPlantPrompt("장미", question, .62f, type, null, saved, already);

        var saved = new List<string> { "장미(10.21 발견)", "민들레(10.22 발견)" };
        string recognition = Build(GeminiRequestType.Recognition, saved, true);
        Check(recognition.Contains("10.21 발견") && recognition.Contains("전에 이미 발견해서"), "recognition can acknowledge real dictionary history");
        string question = Build(GeminiRequestType.Question, saved, true);
        Check(question.Contains("재회 인사를 언급하지 말고") && question.Contains("[질문 대상]: 장미"), "follow-up answers stay on selected plant without reunion");
        Check(question.Contains("사진이 없으면 사진을 본 것처럼 말하지 말고"), "named questions do not invent visual evidence");
        Check(Build(GeminiRequestType.Recognition, new List<string>(), false).Contains("[저장된 도감 식물]: 없음"), "empty records never imply a prior discovery");
        Check(Build(GeminiRequestType.Recognition, null, true).Contains("[저장된 도감 식물]") == false, "missing store is different from an empty or saved store");
        Check(saved.SequenceEqual(new[] { "장미(10.21 발견)", "민들레(10.22 발견)" }), "prompt construction leaves saved records untouched");
        string unusual = Build(GeminiRequestType.Question, null, false, "\"꽃\"과 잎\n차이\\가 뭐야?");
        var encoded = JObject.Parse("{\"text\":\"" + NatureChatPolicy.Escape(unusual) + "\"}");
        Check((string)encoded["text"] == unusual, "quotes newlines and backslashes survive the request JSON boundary");
        Console.WriteLine($"GEMINI PROMPT RESULT: {passed} production prompt checks passed; no API calls.");
    }
}
