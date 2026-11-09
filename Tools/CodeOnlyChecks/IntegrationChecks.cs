using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

internal static class IntegrationChecks
{
    public static void Run(string root)
    {
        int count=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException("FAIL integration: "+label);count++;}
        var observation=new ObservationSession();var chat=new NatureChatSession();var effects=new NatureObservationEffects();var nav=new NatureNavigation();
        int id=observation.Begin(ObservationSource.Gallery);observation.Detect("민들레",.8f);
        chat.Synchronize(id,observation.Source,observation.Outcome,observation.PlantName);
        Check(chat.Entry==NatureChatEntry.Candidate&&effects.TryPlay(id,CharacterEffect.Celebrate),"photo candidate starts one success visual with provisional context");
        observation.Resolve(id,new PlantSaveEntry{plantName="민들레",isFilled=true});observation.SetSaved(ObservationSaveState.Saved);
        chat.Synchronize(id,observation.Source,observation.Outcome,observation.PlantName);
        Check(chat.Entry==NatureChatEntry.Recognized&&!effects.TryPlay(id,CharacterEffect.Saved),"description/save completes without duplicate reward");
        nav.Root(NatureScreen.MainExplore);nav.Open(NatureScreen.Chat);
        chat.MarkGreeted();chat.RecordQuestion("왜 솜털이 생겨?",NatureChatIntent.Explain);chat.RecordAnswer("솜털은 씨앗이 바람에 이동하도록 도와줘.");
        var next=NatureChatPolicy.Suggestions(chat)[0];chat.RecordQuestion(next.Question,NatureChatIntent.Deepen);chat.RecordAnswer("씨앗이 천천히 떨어지는 원리야.");
        Check(NatureChatPolicy.Suggestions(chat).All(x=>x.Question!=chat.LastQuestion),"answered suggestion is not immediately repeated");
        int version=chat.Version;nav.Back();nav.Open(NatureScreen.Chat);
        Check(!chat.Synchronize(id,observation.Source,observation.Outcome,observation.PlantName)&&chat.Greeted&&chat.Accepts(version,id),"back and return preserve same inquiry");
        id=observation.Begin(ObservationSource.Saved);observation.Resolve(id,new PlantSaveEntry{plantName="장미",isFilled=true});
        Check(chat.Synchronize(id,observation.Source,observation.Outcome,observation.PlantName)&&chat.LastAnswer==null&&!chat.Accepts(version,id-1),"new saved plant cannot inherit old question or late work");
        id=observation.Begin(ObservationSource.Camera);observation.Reject();chat.Synchronize(id,observation.Source,observation.Outcome,"장미");
        Check(chat.Plant==null&&effects.TryPlay(id,CharacterEffect.NotFound)&&NatureChatPolicy.Suggestions(chat)[0].Question.Contains("사진"),"failure directs photography without pretending old plant is present");
        chat.RecordQuestion("광합성은 어떻게 해?",NatureChatIntent.Deepen);chat.RecordAnswer("식물은 햇빛으로 광합성을 해.");
        Check(NatureChatPolicy.Suggestions(chat)[1].Question.Contains("밤"),"general inquiry continues after failed recognition");
        string Method(string file,string method)=>CSharpSyntaxTree.ParseText(File.ReadAllText(Path.Combine(root,"Assets/script",file+".cs"))).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Single(x=>x.Identifier.ValueText==method).ToString();
        Check(Method("AppScreenFlow","PauseInput").Contains("CancelPendingQuestion")&&Method("AppScreenFlow","PrepareScreenTransition").Contains("CharacterChatController.Instance?.Clear()"),"actual navigation cancels pending question and clears root context");
        Check(Method("CharacterDirector","ApplyCharacterResponse").Contains("AddGeminiAssistantMessage(LastDialogue)")&&Method("GeminiManager","HandleParsedResponse").Contains("GeminiRequestPolicy.ShouldSaveToDictionary"),"answer recording and discovery-only save policies connected");
        Check(Method("NatureScreens","Awake").Contains("NatureUiTheme.Rect(\"Saved_Leaves\", result)") &&
            !Method("NatureScreens","BuildResult").Contains("Shared.TryPlay") &&
            Method("NatureScreens","RefreshSavedEffect").Contains("visible && savedEffects.CanPlay"),
            "source: saved effect lifetime belongs to persistent result, not rebuilt content; visibility precedes reward claim");
        string late=Method("NatureScreens","LateUpdate");
        Check(late.IndexOf("RefreshGalleryCharacter()",StringComparison.Ordinal)<late.IndexOf("RefreshSavedEffect()",StringComparison.Ordinal) &&
            Method("NatureScreens","RefreshSavedEffect").Contains("savedFeedbackObservation=session.Id"),
            "source: gallery success precedes simultaneous save, hidden saves are not queued for reopen");
        Check(NatureChatPolicy.Classify("꽃은 어떻게 피어?",false)==NatureChatIntent.Explain &&
            NatureChatPolicy.Classify("그 원리를 쉽게 자세히 알려줘",true)==NatureChatIntent.Deepen &&
            NatureChatPolicy.Classify("좀 짧게 다시 설명해줘",true)==NatureChatIntent.Simplify,
            "inquiry flow keeps ordinary answers concise while supporting explicit depth and simpler restatement");
        Console.WriteLine($"INTEGRATION RESULT: {count} production flow/source checks passed. No app clicks, API calls, or hardware tests.");
    }
}
