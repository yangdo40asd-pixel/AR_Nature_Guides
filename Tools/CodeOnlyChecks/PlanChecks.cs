using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.Json;
using System.Text.RegularExpressions;

// Each ID declares its verification type. "source" never means a Unity runtime test.
internal static class PlanChecks
{
    public static void Run(string root)
    {
        int passed = 0;
        var failures = new List<string>();
        var cache = new Dictionary<string, SyntaxNode>();
        string FileText(string file) => SourceFiles.ReadAllText(Path.Combine(root, file));
        SyntaxNode Tree(string file)
        {
            if (!cache.ContainsKey(file))
            {
                var tree = CSharpSyntaxTree.ParseText(SourceFiles.Read(root, file),
                    new CSharpParseOptions(preprocessorSymbols: new[] { "UNITY_ANDROID" }));
                if (tree.GetDiagnostics().Any(x => x.Severity == DiagnosticSeverity.Error)) throw new Exception("syntax " + file);
                cache[file] = tree.GetRoot();
            }
            return cache[file];
        }
        string M(string file, string method) => Tree(file).DescendantNodes().OfType<MethodDeclarationSyntax>()
            .Single(x => x.Identifier.ValueText == method).ToString();
        bool Has(string file, string method, params string[] parts) => parts.All(p => M(file, method).Contains(p));
        bool Not(string file, string method, params string[] parts) => parts.All(p => !M(file, method).Contains(p));
        void E(bool value, string why) { if (!value) throw new Exception(why); }
        void Test(string id, string kind, string scenario, Action run)
        {
            try { run(); passed++; Console.WriteLine($"PASS [{kind}] {id}: {scenario}"); }
            catch (Exception e) { failures.Add(id + ": " + e.Message); Console.WriteLine($"FAIL {id}: {e.Message}"); }
        }
        PlantSaveEntry Entry(string name = "민들레") => new PlantSaveEntry { plantName = name, scientificName = name + "-Latin",
            isFilled = true, description = name + "-description", ecologyInfo = name + "-ecology", bloomSeason = "spring",
            springInfo = name + "-spring", summerInfo = name + "-summer", autumnInfo = name + "-autumn", winterInfo = name + "-winter",
            capturedPhotoBase64 = name + "-photo", discoveredDate = "10.14" };
        ObservationSession Candidate(ObservationSource source = ObservationSource.Camera)
        { var s = new ObservationSession(); s.Begin(source); s.Detect("민들레", .9f); return s; }
        void ReturnPath(NatureScreen origin)
        {
            var s = Candidate(origin == NatureScreen.Dictionary ? ObservationSource.Saved : ObservationSource.Camera);
            s.Resolve(s.Id, Entry()); var saved = s.Detail; int id = s.Id;
            var n = new NatureNavigation(); n.Root(origin); n.Open(NatureScreen.Detail); n.Open(NatureScreen.Chat);
            n.Back(); E(n.Current == NatureScreen.Detail, "return detail");
            n.Back(); E(n.Current == origin && s.Id == id && ReferenceEquals(saved, s.Detail), "return origin and preserve model");
        }

        Test("T01-01", "logic", "capture -> candidate -> detail -> saved", () => {
            var s = new ObservationSession(); int id = s.Begin(ObservationSource.Camera);
            E(s.Outcome == ObservationOutcome.Analyzing, "analyzing"); s.Detect("민들레", .9f);
            E(s.DescriptionPending && s.Outcome == ObservationOutcome.Candidate, "candidate");
            E(s.Resolve(id, Entry()) && !s.DescriptionPending, "resolved"); s.SetSaved(ObservationSaveState.Saved);
            E(s.Outcome == ObservationOutcome.Recognized && s.SaveNotice == "도감에 저장했어요", "saved notice"); });
        Test("T01-02", "logic+source", "threshold, unsupported, null output and inference exceptions", () => {
            foreach (float score in new[] { .399f, float.NaN, float.PositiveInfinity }) E(!ObservationSession.AcceptsDetection("민들레", score), "reject score");
            E(ObservationSession.AcceptsDetection("민들레", .4f) && !ObservationSession.AcceptsDetection("unknown", 1), "boundary/label");
            var s = Candidate(); s.Reject(); E(!s.HasPlant && !s.DescriptionPending && s.Detail == null, "no detection");
            s.Fail("analysis", true); E(s.Outcome == ObservationOutcome.Error && !s.CanPlace, "analysis not no-detection");
            E(Has("SimpleYOLLOInference", "ExecuteInference", "outputTensor != null", "ObservationSession.Current.Fail", "catch"), "error wiring"); });
        Test("T01-03", "logic+source", "failure/timeout clears pending without fake save", () => {
            foreach (string error in new[] { "network", "invalid JSON", "timeout" }) {
                var s = Candidate(); s.Fail(error); E(!s.DescriptionPending && s.SaveState == ObservationSaveState.None, error); }
            E(Has("CharacterDirector", "Update", "responseDeadline", "CancelPendingConversationRequests", "HandleLocalError"), "deadline path");
            E(Has("GeminiManager", "ParseAndDisplayResponse", "catch", "TriggerOfflineFallback"), "invalid response path"); });
        Test("T01-04", "logic+source", "write policy and actual failure rollback", () => {
            E(NatureRecordPolicy.BeforeWrite(false,false,0) == ObservationSaveState.Failed, "no DB");
            E(NatureRecordPolicy.BeforeWrite(true,true,4) == ObservationSaveState.AlreadySaved, "duplicate before full");
            E(NatureRecordPolicy.BeforeWrite(true,false,4) == ObservationSaveState.Full, "full");
            E(NatureRecordPolicy.BeforeWrite(true,false,3) == ObservationSaveState.None, "may write");
            var s = Candidate(); foreach (ObservationSaveState state in Enum.GetValues<ObservationSaveState>().Where(x=>x!=ObservationSaveState.None))
            { s.SetSaved(state); E(!string.IsNullOrEmpty(s.SaveNotice), state.ToString()); }
            E(Has("GeminiManager", "SaveToDictionary", "SaveExpandedPlant", "ObservationSaveState.Saved", "catch"), "actual return mapped");
            E(Has("LocalDBManager", "SaveExpandedPlant", "catch", "database.cardSlots[targetSlot] = previous"), "failed persistence rollback"); });
        Test("T01-05", "logic+source", "renamed response updates model and invalidates pose", () => {
            var s=Candidate(); s.SetPlacement(true); s.Resolve(s.Id,Entry("튤립")); E(s.PlantName=="튤립" && s.Detail.plantName=="튤립" && !s.PlacementValid,"rename");
            E(Has("GeminiManager","HandleParsedResponse","UpdateResolvedPlantName(resolvedPlantName)","SaveToDictionary(resolvedPlantName, parsedData)"),"shared resolved target"); });
        Test("T01-06", "logic+source", "child screens preserve; root ends photo owner", () => {
            ReturnPath(NatureScreen.MainExplore); E(Not("AppScreenFlow","OpenChat","PlantContext.Clear","ResumeCamera"),"chat preserve");
            E(Has("AppScreenFlow","PrepareScreenTransition","ResumeCamera","ObservationSession.Current.End"),"root end");
            E(Has("ARFrameProvider","CaptureCurrentFrame","ClearGalleryPreview","ExecuteInference"),"camera shot exits old gallery source");
            E(Has("GalleryManager","SetPreviewVisible","SetActive(visible)") && Not("GalleryManager","SetPreviewVisible","Destroy"),"gallery child hide only"); });
        Test("T01-07", "logic+source", "old response rejected after new capture and camera failure", () => {
            var s=Candidate(); int old=s.Id; s.Begin(ObservationSource.Camera); E(!s.Resolve(old,Entry()),"new capture"); old=s.Id;
            s.Fail("camera",true); E(!s.Resolve(old,Entry()) && s.Detail==null,"camera failure");
            E(Has("GeminiManager","SendGeminiPost","observation != ObservationSession.Current.Id","IsCurrentConversation","yield break"),"async guards"); });
        Test("T01-08", "source", "failure routes to result, never auto opens chat", () => {
            E(Has("ARFrameProvider","ShowCaptureNotice","ObservationSession.Current.Fail"),"capture notice");
            E(Has("YOLOVisualizer","UpdateARVisuals","ObservationSession.Current.Reject","OnDetectFail"),"no detection");
            E(!Tree("CharacterDirector").ToString().Contains("SetChatbotOpen(true)"),"automatic chat forbidden"); });

        Test("T02-01", "logic", "two world roles independent of network failure", () => {
            var s=Candidate(); E(s.Role=="Sprout","candidate"); s.Resolve(s.Id,Entry()); E(s.Role=="Sprout","success");
            s.Fail("network"); E(s.Role=="Sprout","network preserve"); s.Reject(); E(s.Role=="Detective","not found"); });
        Test("T02-02", "source", "chat thinking/listening never replace world role", () => {
            E(Not("CharacterDirector","SetRole","SetWorldRole") && Not("CharacterDirector","ShowThinking","SetWorldRole"),"role separation");
            E(Has("ARPlacementController","RefreshRole","session.Role","presenter.SetWorldRole"),"world role owner"); });
        Test("T02-03", "logic+source", "finite pose and camera/tracking gates", () => {
            E(NaturePlacementPolicy.ValidPoint(0,0,1) && !NaturePlacementPolicy.ValidPoint(0,float.NaN,1) &&
              !NaturePlacementPolicy.ValidPoint(float.PositiveInfinity,0,0),"finite");
            foreach(var screen in Enum.GetValues<NatureScreen>()) E(NaturePlacementPolicy.CanDisplay(screen,false,true)==(screen==NatureScreen.MainExplore),"screen");
            E(!NaturePlacementPolicy.CanDisplay(NatureScreen.MainExplore,true,true) && !NaturePlacementPolicy.CanDisplay(NatureScreen.MainExplore,false,false),"gallery/invalid");
            E(Has("ARPlacementController","TryPlace","TrackableType.PlaneWithinPolygon","TrackingState.Tracking"),"real tracking"); });
        Test("T02-04", "logic+source", "bounded retry, moved camera and stale owner", () => {
            var s=Candidate(); int id=s.Id, calls=0;
            for(int i=0;i<10;i++) if(NaturePlacementPolicy.CanRetry(id,s,calls,i*.6f,0,0,0)) calls++;
            E(calls==4 && !NaturePlacementPolicy.CanRetry(id,s,0,0,1,0,0),"attempt/time bounds");
            E(!NaturePlacementPolicy.CanRetry(id,s,0,5,0,.03f,0) && !NaturePlacementPolicy.CanRetry(id,s,0,5,0,0,3),"camera moved");
            s.Begin(ObservationSource.Camera); s.Detect("장미",.9f); E(!NaturePlacementPolicy.CanRetry(id,s,0,5,0,0,0),"stale");
            s.End(); E(!NaturePlacementPolicy.CanRetry(s.Id,s,0,5,0,0,0),"ended");
            E(Has("ARPlacementController","Update","NaturePlacementPolicy.CanRetry"),"production linked"); });
        Test("T02-05", "source", "speech completion/error is not observation departure", () => {
            foreach(var method in new[]{"CompleteSpeaking","StopListening","HandleLocalError"})
                E(Not("CharacterDirector",method,"ScheduleDeparture","HideWorld","ObservationSession.Current.End"),method);
            E(Has("AppScreenFlow","PrepareScreenTransition","ResetPlacement") && Has("SimpleYOLLOInference","ExecuteInference","ResetPlacement"),"explicit end/capture");
        });
        Test("T02-06", "logic+source", "return restores only matching valid observation", () => {
            var s=Candidate(); s.SetPlacement(true); E(NaturePlacementPolicy.CanDisplay(NatureScreen.MainExplore,false,s.PlacementValid),"return");
            s.SetPlacement(false); E(!NaturePlacementPolicy.CanDisplay(NatureScreen.MainExplore,false,s.PlacementValid),"lost");
            E(Has("CharacterARPresenter","LateUpdate","observationId != session.Id","HideWorld","CanShowWorld"),"owner guard");
            E(Has("ARPlacementController","Update","plane == null","TrackingState.Tracking","ResetPlacement"),"tracking reset"); });
        Test("T02-07", "source", "real planes only; controls excluded from floor taps", () => {
            E(Not("YOLOVisualizer","UpdateARVisuals","GetCameraFallbackPose") && Not("ARPlacementController","TryPlace","forward *"),"no fabricated depth");
            E(Has("ARPlacementController","Update","RaycastAll","GetComponentInParent<Selectable>","GetComponentInParent<NatureScreens>"),"UI hit filter"); });

        Test("T03-01", "logic", "short candidate/confirmed/not-found/network captions", () => {
            var s=Candidate(); E(s.Bubble.Contains("보여"),"candidate"); s.Resolve(s.Id,Entry()); E(s.Bubble.Contains("찾았어"),"confirmed");
            s.Fail(new string('X',1000)); E(s.Bubble.Length<80 && !s.Bubble.Contains("XXX"),"bounded error");
            s.Reject(); E(s.Bubble.Contains("못 찾았어"),"not found"); });
        Test("T03-02", "logic", "bubble above/below and all screen edges", () => {
            foreach(var p in new[]{(540f,900f),(540f,1900f),(540f,0f),(-20f,1000f),(1200f,1000f)}) {
                E(NatureBubbleLayout.Place(p.Item1,p.Item2,490,125,20,810,1060,1890,out float x,out float y),"fits");
                E(x-245>=20 && x+245<=1060 && y-62.5f>=810 && y+62.5f<=1890,"bounds");
                if(p.Item2==1900) E(y<p.Item2,"below"); if(p.Item2==900) E(y>p.Item2,"above");
            } });
        Test("T03-03", "logic", "no legal bubble area produces hide result", () => {
            E(!NatureBubbleLayout.Place(0,0,490,125,0,0,200,100,out _,out _),"too small");
            E(!NatureBubbleLayout.Place(float.NaN,0,490,125,0,0,1080,1920,out _,out _),"invalid point"); });
        Test("T03-04", "source", "offscreen/no-world/child hides bubble; result has placement hint", () => {
            E(Has("NatureScreens","LateUpdate","presenter.IsWorldVisible","target.z <= 0","target.x < 0","target.y > Screen.height","SetActive(false)"),"visibility");
            E(Has("NatureScreens","BuildResult","!session.PlacementValid","Placement_Save"),"fallback notice"); });
        Test("T03-05", "logic+source", "new capture owns caption and no old caption timer", () => {
            var s=Candidate(); int id=s.Id; s.Begin(ObservationSource.Camera); s.Reject(); string text=s.Bubble;
            E(!s.Resolve(id,Entry()) && s.Bubble==text,"old response");
            E(Has("NatureScreens","LateUpdate","ObservationSession.Current.Bubble") && Not("NatureScreens","LateUpdate","StartCoroutine"),"current model only"); });
        Test("T03-06", "source", "world follow target and no duplicate speech/central bubble", () => {
            E(Has("NatureScreens","LateUpdate","presenter.BubblePosition","WorldToScreenPoint") && Not("NatureScreens","LateUpdate","Speak("),"world projection");
            E(Has("SpeechBubbleView","ShowWithText","Show()") && Has("SpeechBubbleView","Show","NatureScreens.Instance","Hide()"),"legacy suppressed"); });

        Test("T04-01", "logic+source", "camera/gallery/saved/general chat return paths", () => {
            foreach(var source in Enum.GetValues<ObservationSource>()) {
                var s=Candidate(source); int id=s.Id; var nav=new NatureNavigation();
                nav.Root(source==ObservationSource.Saved?NatureScreen.Dictionary:NatureScreen.MainExplore); var origin=nav.Current;
                nav.Open(NatureScreen.Chat); nav.Back(); E(nav.Current==origin && s.Source==source && s.Id==id,"source preserved");
            }
            E(Has("CharacterChatController","Update","LastCapturedJpgBytes","Selected") || Has("CharacterChatController","CreateChatPanelUI","Selected_Plant_Photo"),"photo header");
            E(Has("AppScreenFlow","OpenDetail","entry.capturedPhotoBase64"),"saved photo"); });
        Test("T04-02", "source", "general questions have no fabricated image payload", () => {
            E(Has("CharacterChatController","SubmitUserQuestion","PlantCatalog.Normalize","RequestTeacherConversation"),"general route");
            E(Not("GeminiManager","SendTeacherConversationPost","inline_data","LastCapturedJpgBytes","EncodeToJPG"),"text-only request");
            E(Has("AppScreenFlow","PrepareScreenTransition","PlantContext.Clear(true)"),"old context clear"); });
        Test("T04-03", "logic+source", "text, speech, suggestion use one question gateway", () => {
            var gate=new NatureQuestionGate(); int calls=0;
            foreach(var source in new[]{"text","speech","suggestion"}) if(gate.TrySubmit(source,source=="speech",false,false,3)) calls++;
            E(calls==3,"fake receiver");
            E(Has("CharacterChatController","OnSendButtonClicked","SubmitUserQuestion") && Has("STTManager","OnNativeResults","SubmitUserQuestion(finalText, QuestionSource.Speech)") &&
              Has("CharacterChatController","CreateChatPanelUI","QuestionSource.QuickButton"),"all linked"); });
        Test("T04-04", "logic", "blank/pending/listening/duplicate and cooldown", () => {
            var q=new NatureQuestionGate(); E(!q.TrySubmit(" ",false,false,false,0) && !q.TrySubmit("a",false,false,true,0) && !q.TrySubmit("a",false,true,false,0),"reject");
            E(q.TrySubmit("a",false,false,false,0) && !q.TrySubmit(" a ",false,false,false,1) && q.TrySubmit("a",false,false,false,2),"cooldown"); });
        Test("T04-05", "logic+source", "cancel/moved-screen final speech callbacks rejected", () => {
            int calls=0; if(NatureQuestionGate.AcceptSpeech(false,1,2,3,3)) calls++;
            if(NatureQuestionGate.AcceptSpeech(true,1,2,3,3)) calls++;
            if(NatureQuestionGate.AcceptSpeech(true,2,2,0,3)) calls++;
            E(calls==0,"no request"); E(Has("STTManager","StopSpeechRecognition","++listeningSession") &&
              Has("STTManager","IsCurrentSession","NatureQuestionGate.AcceptSpeech"),"runtime guard"); });
        Test("T04-06", "logic+source", "same observation reply survives child return without auto navigation", () => {
            var s=Candidate(); int id=s.Id; var n=new NatureNavigation(); n.Root(NatureScreen.MainExplore); n.Open(NatureScreen.Chat); n.Back();
            E(s.Resolve(id,Entry()) && n.Current==NatureScreen.MainExplore,"child retained");
            E(Not("CharacterDirector","ApplyCharacterResponse","OpenChat","SetChatbotOpen(true)") &&
              Has("GeminiManager","IsCurrentScreenRequest","generation == screenRequestGeneration"),"no source screen lock"); });
        Test("T04-07", "logic", "questions never save discoveries", () => {
            foreach(var type in new[]{GeminiRequestType.Question,GeminiRequestType.Teacher})
                E(!GeminiRequestPolicy.ShouldSaveToDictionary(type,false,"민들레"),"no write"); });
        Test("T04-08", "source", "chat exclusive visibility and explicit back/input bindings", () => {
            E(Has("CharacterChatController","RefreshVisibility","CurrentScreen == AppScreenFlow.Screen.Chat","SetVisible(isChatbotOpen)"),"exclusive");
            E(Has("CharacterChatController","CreateChatPanelUI","AppScreenFlow.GoBack","OnSendButtonClicked","OnMicButtonClicked"),"buttons"); });

        Test("T05-01", "logic", "0/1/4 and sparse slot statistics", () => {
            foreach(int count in new[]{0,1,4}) { var list=Enumerable.Range(0,count).Select(_=>Entry()).ToArray();
                E(ExplorerProgress.Count(list)==count && ExplorerProgress.Percent(count)==count*25 && ExplorerProgress.Remaining(count)==4-count,"counts"); }
            E(ExplorerProgress.Count(new[]{null,Entry(),new PlantSaveEntry(),Entry()})==2,"sparse"); });
        Test("T05-02", "logic+source", "filled photo-less record remains a card", () => {
            var e=Entry(); e.capturedPhotoBase64=null; E(ExplorerProgress.Count(new[]{e})==1 && !e.HasPhoto,"record kept");
            E(Has("NatureScreens","BuildDictionary","!entry.isFilled","entry.capturedPhotoBase64","entry.plantName"),"card");
            E(Has("NatureUiTheme","Photo","NoPhoto","image.sprite == null"),"placeholder"); });
        Test("T05-03", "logic+source", "legacy fixture migration preserves name/date/photo and current data", () => {
            const string json="""[{"plantName":"민들레","discoveredDate":"09.18","capturedPhotoBase64":"fixture","isFilled":false},null]""";
            var entries=JsonSerializer.Deserialize<List<PlantSaveEntry>>(json,new JsonSerializerOptions { IncludeFields=true });
            var db=new PlantDatabase(); E(db.ImportLegacy(entries)==1,"one import");
            E(db.cardSlots[0].plantName=="민들레" && db.cardSlots[0].discoveredDate=="09.18" && db.cardSlots[0].capturedPhotoBase64=="fixture","preserved");
            E(db.ImportLegacy(new[]{Entry("튤립")})==0 && db.cardSlots[0].plantName=="민들레","not overwritten");
            E(Has("LocalDBManager","MigrateLegacyDatabase","database.ImportLegacy"),"production migration"); });
        Test("T05-04", "logic+source", "shared progress and title boundaries", () => {
            E(ExplorerProgress.Title(0)==ExplorerProgress.Title(1) && ExplorerProgress.Title(1)!=ExplorerProgress.Title(2) &&
              ExplorerProgress.Title(2)==ExplorerProgress.Title(3) && ExplorerProgress.Title(3)!=ExplorerProgress.Title(4),"boundaries");
            E(ExplorerProgress.Percent(8)==100 && ExplorerProgress.Remaining(8)==0,"max");
            E(Has("LocalDBManager","GetFilledSlotCount","ExplorerProgress.Count") && Has("NatureScreens","BuildProfile","GetFilledSlotCount"),"shared DB count"); });
        Test("T05-05", "source", "selected card passes its own record; empty state opens camera", () => {
            E(Has("NatureScreens","BuildDictionary","GetSlotEntry(i)","AppScreenFlow.OpenDetail(entry)","식물 찾으러 가기","AppScreenFlow.ShowMainExplore"),"card routing"); });
        Test("T05-06", "source", "card/photo cleanup ownership on rebuild and decode failure", () => {
            E(Has("NatureUiTheme","Clear","child.SetActive(false)","Object.Destroy(child)"),"deferred destruction");
            E(Has("NatureUiTheme","Photo","NaturePhotoOwner","Object.Destroy(texture)","catch"),"decode cleanup");
            var owner=Tree("NatureUiTheme").DescendantNodes().OfType<ClassDeclarationSyntax>().Single(c=>c.Identifier.ValueText=="NaturePhotoOwner").ToString();
            E(owner.Contains("Destroy(Sprite)") && owner.Contains("Destroy(Texture)"),"owner frees both");
            E(Has("NatureScreens","Show","NatureUiTheme.Clear(page)","ResetSeasonalImages"),"page cleanup"); });
        Test("T05-07", "source", "actual prefab GUID resolves, new cards use scroll not legacy fixtures", () => {
            string scene=FileText("Assets/Scenes/SampleScene.unity");
            string guid=Regex.Match(scene,@"slotPrefab: \{fileID: \d+, guid: ([a-f0-9]+)").Groups[1].Value;
            E(guid.Length==32,"slot guid"); var meta=Directory.EnumerateFiles(Path.Combine(root,"Assets"),"*.prefab.meta",SearchOption.AllDirectories)
                .Single(p=>SourceFiles.ReadAllText(p).Contains("guid: "+guid));
            E(File.Exists(meta[..^5]),"prefab exists");
            E(Has("AppScreenFlow","RefreshOverlayUi","Plant_Dictionary_Panel","old.SetActive(false)"),"legacy hidden");
            E(Has("NatureScreens","PageBody","NatureUiTheme.Scroll") && !M("NatureScreens","BuildDictionary").Contains("05.21"),"new scroll/live dates"); });

        Test("T06-01", "logic", "A/B/A field bundle and speech follow final selection", () => {
            var a=Entry(); var b=Entry("튤립");
            foreach(var original in new[]{a,b,a}) { var view=NatureDetailPresentation.From(original);
                E(view.plantName==original.plantName && view.scientificName==original.scientificName && view.springInfo==original.springInfo &&
                  view.summerInfo==original.summerInfo && view.autumnInfo==original.autumnInfo && view.winterInfo==original.winterInfo &&
                  view.capturedPhotoBase64==original.capturedPhotoBase64 && NatureDetailPresentation.Speech(view).Contains(original.description),"bundle"); } });
        Test("T06-02", "logic", "missing B fields/photo replace A, never stale", () => {
            NatureDetailPresentation.From(Entry()); var b=NatureDetailPresentation.From(new PlantSaveEntry{plantName="튤립"});
            E(b.capturedPhotoBase64==null && b.scientificName==NatureDetailPresentation.Text(null) &&
              b.winterInfo==NatureDetailPresentation.Text(null) && b.description==NatureDetailPresentation.Text(null),"defaults"); });
        Test("T06-03", "source", "all async image boundaries guarded and textures freed", () => {
            E(M("GeminiManager","SearchAndLoadSeasonImage").Split("generation != seasonImageGeneration").Length==4,"3 async guards");
            E(Has("GeminiManager","ResetSeasonalImages","seasonImageService?.Reset()") &&
              Has("GeminiManager","Reset","++seasonImageGeneration","Destroy(sprite.texture)","Destroy(sprite)"),"delegated invalidation and release");
            E(Has("NatureScreens","Show","ResetSeasonalImages","seasonImages.Clear"),"selection invalidates"); });
        Test("T06-04", "logic+source", "manual speech is current detail, not last chat", () => {
            E(NatureDetailPresentation.Speech(Entry("튤립")).Contains("튤립-description"),"text");
            E(Has("NatureScreens","BuildDetail","ExplorerPreferences.SpeakManual(DetailSpeech(entry))") &&
              Not("NatureScreens","BuildDetail","LastDialogue"),"selected speech"); });
        Test("T06-05", "logic", "camera and dictionary detail/chat back stack", () => {
            ReturnPath(NatureScreen.MainExplore); ReturnPath(NatureScreen.Dictionary); });
        Test("T06-06", "logic+source", "read/detail/image refresh never writes discovery", () => {
            E(!GeminiRequestPolicy.ShouldSaveToDictionary(GeminiRequestType.Detail,false,"민들레"),"detail no write");
            E(Not("NatureScreens","BuildDetail","SaveExpandedPlant","SaveToDictionary") && Not("GeminiManager","LoadSeasonalImages","SaveToDictionary"),"no save paths"); });
        Test("T06-07", "source", "single full field view and no old academic-name label", () => {
            E(Has("NatureScreens","BuildDetail","NatureDetailPresentation.From","entry.plantName","entry.scientificName","entry.description","entry.ecologyInfo",
                "entry.bloomSeason","entry.springInfo","entry.summerInfo","entry.autumnInfo","entry.winterInfo","PlantDetailGalleryView.Create","OpenChat") &&
                Has("PlantDetailGalleryView","BuildPhoto","entry.capturedPhotoBase64"),"fields and owned gallery photo");
            E(Has("AppScreenFlow","RefreshOverlayUi","Plant_Info_Card_Panel") && Has("NatureScreens","PageBody","NatureUiTheme.Scroll"),"single active view"); });

        Test("T07-01", "logic+source", "profile count/title/next goal from shared progress", () => {
            foreach(int count in new[]{0,1,2,3,4}) E(ExplorerProgress.Title(count).Length>0 && ExplorerProgress.Next(count).Length>0 && ExplorerProgress.Percent(count)==count*25,"profile data");
            E(Has("NatureScreens","BuildProfile","ExplorerProgress.Title(count)","ExplorerProgress.Next(count)","GetFilledSlotCount"),"profile linked"); });
        Test("T07-02", "logic+source", "default voice, off persist, reconstructed settings", () => {
            int stored=1; var pref=new NatureVoiceSettings(()=>stored,v=>stored=v); E(pref.AutoVoice,"initial");
            pref.AutoVoice=false; E(!new NatureVoiceSettings(()=>stored,v=>stored=v).AutoVoice,"recreated");
            var code=Tree("NatureUiTheme").ToString(); E(code.Contains("PlayerPrefs.GetInt(VoiceKey, 1)") && code.Contains("PlayerPrefs.Save()"),"native adapter"); });
        Test("T07-03", "logic", "automatic off 0, manual 1, automatic on 1", () => {
            int calls=0; NatureVoiceSettings.Dispatch("a",false,false,_=>calls++); E(calls==0,"off");
            NatureVoiceSettings.Dispatch("a",false,true,_=>calls++); E(calls==1,"manual");
            NatureVoiceSettings.Dispatch("a",true,false,_=>calls++); E(calls==2,"auto"); });
        Test("T07-04", "logic+source", "voice disabled/completed/error releases wait without ending AR", () => {
            E(!NatureVoiceSettings.Dispatch("a",false,false,_=>throw new Exception("unexpected audio")),"disabled");
            foreach(var method in new[]{"HandleSpeechCompleted","HandleSpeechError"}) E(Has("CharacterDirector",method,"awaitingCharacterSpeech = false","CompleteSpeaking"),method);
            E(Has("CharacterDirector","SpeakCharacterDialogue","NatureVoiceSettings.Dispatch","awaitingCharacterSpeech = false","CompleteSpeaking"),"disabled branch");
            E(Not("CharacterDirector","CompleteSpeaking","HideWorld","ScheduleDeparture","ObservationSession.Current.End"),"AR survives"); });
        Test("T07-05", "source", "profile has no teacher mic/greeting; general chat remains", () => {
            E(Not("NatureScreens","BuildProfile","Speak(","StartSpeechRecognition","RequestTeacherConversation"),"profile no chat");
            E(!Tree("DemoFeatureBootstrap").ToString().Contains("EnsureComponent<TeacherProfilePanelManager>"),"no old manager");
            E(Has("TeacherProfilePanelManager","Show","AppScreenFlow.ShowTeacherProfile") && Has("CharacterChatController","SubmitUserQuestion","RequestTeacherConversation"),"replacement path"); });
        Test("T07-06", "source", "profile/nav/bootstrap share singleton screens", () => {
            E(Has("NatureScreens","Ensure","Instance == null") && Has("DemoFeatureBootstrap","Awake","NatureScreens.Ensure"),"singleton");
            E(Has("NatureScreens","BottomNavigation","AppScreenFlow.ShowTeacherProfile") && Has("AppScreenFlow","RefreshOverlayUi","NatureScreens.Ensure().Show(CurrentScreen)"),"navigation"); });

        Test("TC-02", "logic", "successful observation -> detail -> chat -> camera retains record/role", () => {
            var s=Candidate(); s.SetPlacement(true); s.Resolve(s.Id,Entry()); s.SetSaved(ObservationSaveState.Saved);
            var n=new NatureNavigation(); n.Root(NatureScreen.MainExplore); n.Open(NatureScreen.Detail); n.Open(NatureScreen.Chat); n.Back(); n.Back();
            E(s.Role=="Sprout" && s.PlacementValid && s.SaveState==ObservationSaveState.Saved && n.Current==NatureScreen.MainExplore,"success chain"); });
        Test("TC-03", "logic", "not found -> new capture -> success excludes old result", () => {
            var s=Candidate(); s.Reject(); int old=s.Id; s.SetPlacement(true);
            s.Begin(ObservationSource.Camera); s.Detect("튤립",.8f); E(!s.PlacementValid && !s.Resolve(old,Entry()),"old pose/reply");
            E(s.Resolve(s.Id,Entry("튤립")) && s.Role=="Sprout" && !s.Bubble.Contains("못 찾"),"success replaced fail"); });
        Test("TC-04", "logic", "independent plane/network/gallery/full-record outcomes", () => {
            var s=Candidate(); s.Resolve(s.Id,Entry()); E(s.HasPlant && !s.PlacementValid,"description no plane");
            s.SetPlacement(true); s.Fail("network"); E(s.HasPlant && s.PlacementValid,"plane no network");
            var gallery=Candidate(ObservationSource.Gallery); gallery.Resolve(gallery.Id,Entry()); E(!gallery.CanPlace && gallery.HasPlant,"gallery");
            s.SetSaved(ObservationSaveState.Full); E(new NatureQuestionGate().TrySubmit("Q",false,false,s.DescriptionPending,1),"full can question"); });
        Test("TC-05", "logic", "20 rounds of child navigation and fresh capture ownership", () => {
            var s=new ObservationSession(); var n=new NatureNavigation(); n.Root(NatureScreen.MainExplore);
            for(int i=0;i<20;i++) { int old=s.Id; s.Begin(ObservationSource.Camera); s.Detect("민들레",.9f); int id=s.Id;
                n.Open(NatureScreen.Detail); n.Open(NatureScreen.Chat); n.Back(); n.Back();
                E(s.Resolve(id,Entry()) && !s.Resolve(old,Entry("튤립")) && n.Current==NatureScreen.MainExplore,"round "+i);
                s.End(); E(!s.Resolve(id,Entry()) && s.Detail==null,"ended "+i); } });
        Test("TC-06", "source", "scene input module/button references and non-destructive rebinding", () => {
            string scene=FileText("Assets/Scenes/SampleScene.unity");
            foreach(var name in new[]{"m_Name: EventSystem","InputSystemUIInputModule","m_Name: Btn_Capture_Main","m_Name: Btn_Menu_Leaf","m_Name: Btn_AR"})
                E(scene.Contains(name),name);
            E(Has("UiButtonBinder","Bind","SetPersistentListenerState","RemoveAllListeners","AddListener") &&
                Not("UiButtonBinder","Bind","Destroy(") && Not("UiButtonBinder","BindMainHud","Destroy("),"safe binding");
            E(Has("CharacterDirector","TestSuccessDetection","PrepareSimulation","ObservationSession.Current.Detect") &&
                Has("CharacterDirector","TestCharacterResponse","ObservationSession.Current.Resolve") &&
                Has("CharacterDirector","TestFailDetection","PrepareSimulation"),"editor buttons updated"); });
        Console.WriteLine($"PLAN RESULT: {passed}/54 ID checks passed (logic/source only); no Unity, real network, device, or user DB.");
        if(failures.Count>0) throw new Exception(string.Join("\n",failures));
    }
}
