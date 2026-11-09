using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class ChatChecks
{
    public static void Run(string root)
    {
        int count = 0;
        void Check(bool ok, string label) { if (!ok) throw new InvalidOperationException("FAIL chat: " + label); count++; }
        var c = new NatureChatSession();
        Check(c.Synchronize(1, ObservationSource.General, ObservationOutcome.Empty, null) && c.Entry == NatureChatEntry.General, "general entry");
        c.MarkGreeted(); c.RecordQuestion("왜?", NatureChatIntent.Deepen); c.RecordAnswer("설명");
        int token = c.Version;
        Check(!c.Synchronize(1, ObservationSource.General, ObservationOutcome.Empty, null) && c.Greeted && c.LastAnswer == "설명", "return preserves dialogue");
        Check(c.Synchronize(2, ObservationSource.Camera, ObservationOutcome.Analyzing, "장미") && c.Plant == null && c.Entry == NatureChatEntry.Analyzing, "analysis does not confirm stale plant");
        Check(!c.Accepts(token, 1) && !c.Greeted && c.LastQuestion == null, "new observation invalidates old work");
        c.Synchronize(2, ObservationSource.Camera, ObservationOutcome.Candidate, "장미"); c.RecordAnswer("후보");
        token = c.Version;
        Check(!c.Synchronize(2, ObservationSource.Camera, ObservationOutcome.Recognized, "장미") && c.Version == token && c.LastAnswer == "후보", "candidate resolution preserves same plant");
        Check(c.Synchronize(2, ObservationSource.Camera, ObservationOutcome.Recognized, "민들레") && !c.Accepts(token, 2), "renamed plant invalidates dialogue");
        c.Synchronize(3, ObservationSource.Saved, ObservationOutcome.Recognized, "장미");
        Check(c.Entry == NatureChatEntry.Saved && c.Plant == "장미", "saved entry");
        c.Synchronize(4, ObservationSource.Camera, ObservationOutcome.NotFound, "장미");
        Check(c.Entry == NatureChatEntry.NotFound && c.Plant == null, "not found does not inherit plant");
        c.Synchronize(5, ObservationSource.Camera, ObservationOutcome.Error, "장미");
        Check(c.Entry == NatureChatEntry.Error && c.Plant == null, "network error separate from not found");
        token = c.Version; c.Reset(); Check(!c.Accepts(token, 5) && c.LastAnswer == null, "reset invalidates token");
        string source = File.ReadAllText(Path.Combine(root, "Assets/script/CharacterChatController.cs"));
        var tree = CSharpSyntaxTree.ParseText(source).GetRoot();
        string sync = tree.DescendantNodes().OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == "SynchronizeConversation").ToString();
        Check(sync.Contains("CancelPendingQuestion") && sync.Contains("geminiHistory.Clear()") && !sync.Contains("RequestPlantInfo") && !sync.Contains("RequestTeacherConversation"), "sync invalidates history without requests");
        foreach (var size in new[] { (1080f,1920f), (1080f,2400f), (760f,1400f), (1600f,2400f), (2400f,1600f) })
        foreach (float keyboard in new[] { 0f, 400f, 900f })
        {
            var l = NatureChatLayout.Measure(size.Item1, size.Item2, keyboard);
            Check(l.Lift >= 0 && l.ScrollBottom + 325 + 120 <= size.Item2 && l.RecommendationHeight >= 76, "chat layout reserves readable space");
        }
        Check(NatureChatLayout.Measure(760, 1400, 0).StackRecommendations && !NatureChatLayout.Measure(1080,1920,0).StackRecommendations, "narrow recommendations stack");
        Check(NatureChatLayout.BodySize == 40 && !NatureChatLayout.FollowNewMessage(false,.8f) && NatureChatLayout.FollowNewMessage(true,.8f), "large body and reading position policy");
        NatureChatLayout.SplitMessage("<color=#1B5E20><b>[나]</b></color> 왜 <잎>이라고 해?", out var author, out var body, out bool user);
        Check(user && author == "나" && body == "왜 <잎>이라고 해?", "presentation preserves literal child text");
        NatureChatLayout.SplitMessage("[새싹 요정] 첫 문단\n\n둘째 문단", out author, out body, out user);
        Check(!user && body.Contains("\n\n") && author == "새싹 요정", "paragraphs and author separate");
        Check(NatureChatPolicy.Classify("왜?",false)==NatureChatIntent.Clarify && NatureChatPolicy.Classify("왜?",true)==NatureChatIntent.Deepen, "unbound references clarify; bound references deepen");
        Check(NatureChatPolicy.Classify("광합성 원리를 자세히",false)==NatureChatIntent.Deepen && NatureChatPolicy.Classify("솜털을 찾았어",true)==NatureChatIntent.Observe, "specific depth and observation intents");
        string instructions=NatureChatPolicy.Instructions(c,"광합성 원리를 자세히");
        Check(instructions.Contains("200~320자") && instructions.Contains("종은 확인되지") && instructions.Contains("원리"), "bounded depth preserves unknown identity");
        foreach (string question in new[] { "식물은 왜 꽃을 피우는 거야?", "씨앗은 어떻게 퍼져?", "꽃에 향기가 나는 이유는?" })
            Check(NatureChatPolicy.Classify(question, true) == NatureChatIntent.Explain, "ordinary why/how stays concise");
        foreach (string question in new[] { "쉽게 설명해 줘", "너무 어려워", "짧게 다시 알려줘" })
            Check(NatureChatPolicy.Classify(question, true) == NatureChatIntent.Simplify && NatureChatPolicy.Instructions(c, question).Contains("1~2문장"), "simplification is not expansion");
        Check(NatureChatPolicy.Instructions(c,"씨앗은 어떻게 퍼져?").Contains("100~180자") && !NatureChatPolicy.Instructions(c,"씨앗은 어떻게 퍼져?").Contains("200~320자"), "ordinary response budget");
        Check(NatureChatPolicy.Classify("씨앗이 퍼지는 과정을 예시로 알려줘",false)==NatureChatIntent.Deepen, "explicit process/example depth on first question");
        Check(NatureChatPolicy.Classify("광합성 원리를 쉽게 자세히 알려줘",true)==NatureChatIntent.Deepen &&
            NatureChatPolicy.Classify("광합성 원리를 짧게 알려줘",true)==NatureChatIntent.Simplify,"easy vocabulary does not cancel explicit depth; explicit brevity still wins");
        var history=new List<GeminiChatMessage>{new("model","잘린 답"),new("user","왜 하얘?"),new("model","씨앗이야\n\"솜털\""),new("user","더 자세히")};
        string h=NatureChatPolicy.HistoryJson(history,"더 자세히");
        using(var doc=System.Text.Json.JsonDocument.Parse("["+h+"{\"role\":\"user\",\"parts\":[{\"text\":\"현재 질문\"}]}]"))
        {Check(doc.RootElement.GetArrayLength()==3 && doc.RootElement[0].GetProperty("role").GetString()=="user" && doc.RootElement[1].GetProperty("parts")[0].GetProperty("text").GetString()=="씨앗이야\n\"솜털\"", "history drops leading model and duplicate current question; preserves text");}
        string original="따옴표\" 역슬래시\\ 탭\t 개행\n 제어\u0001";
        Check(System.Text.Json.JsonSerializer.Deserialize<string>("\""+NatureChatPolicy.Escape(original)+"\"")==original,"all JSON controls round trip");
        for(int i=0;i<12;i++)history.Add(new GeminiChatMessage(i%2==0?"user":"model","턴"+i));
        h=NatureChatPolicy.HistoryJson(history,"새 질문");
        using(var doc=System.Text.Json.JsonDocument.Parse("["+h+"{\"role\":\"user\",\"parts\":[]} ]"))Check(doc.RootElement.GetArrayLength()<=9,"bounded history");
        string gemini=File.ReadAllText(Path.Combine(root,"Assets/script/GeminiManager.cs"));
        string director=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterDirector.cs"));
        Check(gemini.Split("NatureChatPolicy.Instructions(").Length==3 && source.Contains("text.enableAutoSizing = false") && source.Contains("text.paragraphSpacing = 14"),"both request paths use budget without shrinking or truncating text");
        Check(gemini.Split("BuildConversationHistoryJson(userQuestion)").Length==3 && !gemini.Contains("AddGeminiAssistantMessage") && director.Contains("AddGeminiAssistantMessage(LastDialogue)"),"both API paths share history; answer recorded once centrally");
        c.Synchronize(7,ObservationSource.Saved,ObservationOutcome.Recognized,"장미");
        Check(NatureChatPolicy.Greeting(c).Contains("도감") && NatureChatPolicy.Suggestions(c)[0].Question.Contains("장미"),"saved entry greeting and selected plant suggestion");
        c.RecordQuestion("향기는 왜 나?",NatureChatIntent.Explain);c.RecordAnswer("꽃향기는 곤충을 불러 모아.");
        var suggestions=NatureChatPolicy.Suggestions(c);
        Check(suggestions.Length==2 && suggestions[0].Question.Contains("꽃가루") && suggestions[1].Question.Contains("관찰"),"topic-based followups");
        c.Synchronize(8,ObservationSource.Camera,ObservationOutcome.NotFound,null);
        Check(NatureChatPolicy.Suggestions(c)[0].Label.Contains("찍는") && !NatureChatPolicy.Greeting(c).Contains("장미"),"new unknown observation replaces old suggestions");
        c.Synchronize(9,ObservationSource.General,ObservationOutcome.Empty,null);c.RecordAnswer("식물은 햇빛으로 광합성을 해.");
        Check(NatureChatPolicy.Suggestions(c)[1].Question.Contains("밤"),"general chat topic suggestions");
        Check(source.Contains("button.interactable = !pending && !listening") && source.Contains("SubmitUserQuestion(recommendations[slot].Question, QuestionSource.QuickButton)"),"recommendations use common gate and locks");
        string typography=File.ReadAllText(Path.Combine(root,"Assets/TextMesh Pro/Resources/TMP Settings.asset"));
        Check(typography.Contains("m_UseModernHangulLineBreakingRules: 1") &&
            source.Contains("NatureChatLayout.BodySize") && !source.Contains("<nobr>") &&
            File.ReadAllText(Path.Combine(root,"Assets/script/NatureUiTheme.cs")).Contains("tmp.richText = false"),
            "source: native Korean word wrapping enabled without rewriting child text, shrinking font or interpreting markup");
        string tmpFolder=Directory.EnumerateDirectories(Path.Combine(root,"Library/PackageCache"),"com.unity.ugui@*")
            .Select(p=>Path.Combine(p,"Runtime/TMP")).First(Directory.Exists);
        string mesh=File.ReadAllText(Path.Combine(tmpFolder,"TextMeshProUGUI.cs"));
        string measure=File.ReadAllText(Path.Combine(tmpFolder,"TMP_Text.cs"));
        Check(mesh.Contains("TMP_Settings.useModernHangulLineBreakingRules == false") &&
            measure.Contains("TMP_Settings.useModernHangulLineBreakingRules == false") &&
            mesh.Contains("else if (isFirstWordOfLine)") && measure.Contains("else if (isFirstWordOfLine)"),
            "dependency source: preferred size and mesh share Korean policy and retain first-word character fallback for oversized unspaced input");
        Console.WriteLine($"CHAT RESULT: {count} production policy/source checks passed. No Unity/API/device execution.");
    }
}
