using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using System.Text.RegularExpressions;
using System.Xml.Linq;

// Plan T01-T30. Real policies are linked; source contracts do not simulate Unity rendering or OS prompts.
internal static class TitleScreenChecks
{
    public static void Run(string root)
    {
        int passed = 0;
        string FileText(string path) => File.ReadAllText(Path.Combine(root, path));
        string Source(string file) => FileText("Assets/script/" + file + ".cs");
        string Method(string file, string name) => CSharpSyntaxTree.ParseText(Source(file),
            new CSharpParseOptions(preprocessorSymbols: new[] { "UNITY_ANDROID" })).GetRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == name).ToString();
        void Assert(bool value, string message) { if (!value) throw new Exception("FAIL [title] " + message); }
        void Test(string id, string kind, Action body) { body(); passed++; Console.WriteLine("PASS [title " + kind + "] " + id); }
        NatureStartupPolicy AtLoader(out int id)
        {
            var p = new NatureStartupPolicy(); id = p.Begin(); p.Permission(id, true); return p;
        }
        var sizes = new[] { (1080f, 1920f), (1080f, 2400f), (375f, 667f), (320f, 568f),
            (1920f, 1080f), (1536f, 2048f), (624f, 387f) };
        TitleBox[] Boxes(TitleLayout l) => new[] { l.Characters, l.Title, l.Subtitle, l.Button, l.Status };
        bool Fits(TitleBox b, float w, float h) => b.X >= 0 && b.Y >= 0 && b.X + b.Width <= w + .01f && b.Top <= h + .01f;

        Test("T01 enum mapping", "logic+source", () => {
            var members = CSharpSyntaxTree.ParseText(Source("AppScreenFlow")).GetRoot().DescendantNodes().OfType<EnumDeclarationSyntax>().Single().Members;
            Assert(members.Count == 6, "six screen values");
            for (int i = 0; i < 6; i++) Assert(int.Parse(members[i].EqualsValue.Value.ToString()) == i && (int)Enum.GetValues<NatureScreen>()[i] == i, "stable enum " + i);
        });
        Test("T02 title/start/one owner", "logic+source", () => {
            var nav = new NatureNavigation(); var p = new NatureStartupPolicy();
            Assert(nav.Current == NatureScreen.Title, "initial title");
            int id = p.Begin(); Assert(id > 0 && p.Begin() == -1, "single acquire");
            p.Permission(id, true); p.Loader(id, true); Assert(p.HasEntered, "can enter after loader, before plane tracking");
            nav.Root(NatureScreen.MainExplore); Assert(nav.Current == NatureScreen.MainExplore, "explore root");
            Assert(Method("AppScreenFlow", "InitializeForLaunch").Contains("if (launchInitialized) return"), "idempotent initialization");
        });
        Test("T03 child back excludes title", "logic", () => {
            var n = new NatureNavigation(); n.Open(NatureScreen.Chat); n.Back(); Assert(n.Current == NatureScreen.Title, "no prestart navigation");
            foreach (var origin in new[] { NatureScreen.MainExplore, NatureScreen.Dictionary, NatureScreen.Profile }) {
                n.Root(origin); n.Open(NatureScreen.Detail); n.Open(NatureScreen.Chat); n.Back(); Assert(n.Current == NatureScreen.Detail, "detail parent");
                n.Back(); Assert(n.Current == origin, "original parent"); n.Back(); Assert(n.Current == NatureScreen.MainExplore, "no title stack"); }
        });
        Test("T04 launch UI branches", "source", () => {
            Assert(Method("UIManager", "Start").Contains("InitializeForLaunch") && !Method("UIManager", "Start").Contains("MainExplore"), "no automatic explore");
            string show = Method("NatureScreens", "Show");
            Assert(show.IndexOf("Screen.Title") < show.IndexOf("BuildProfile") && show.Contains("return;"), "title excluded from profile");
            Assert(Method("DemoFeatureBootstrap", "Awake").IndexOf("InitializeForLaunch") < Method("DemoFeatureBootstrap", "Awake").IndexOf("EnsureWeek3"), "early title");
            Assert(Method("NatureScreens", "Awake").Contains("actionDock.gameObject.SetActive(false)"), "initial dock hidden");
            Assert(Source("AppScreenFlow").Contains("SubsystemRegistration") && Source("AppStartupController").Contains("SubsystemRegistration") &&
                Method("AppStartupController", "Ensure").Contains("FindObjectsInactive.Include") && Method("TitleScreenView", "Ensure").Contains("FindObjectsInactive.Include"), "reload-disabled reuse/reset");
            Assert(Method("DemoFeatureBootstrap", "EnsureAccuracyLabel").Contains("SceneObjectFinder.Find"), "hidden diagnostic label not duplicated");
        });
        Test("T05 explicit explore regression fixtures", "source", () => {
            foreach (string f in new[] { "ExploreUiChecks.cs", "PlanChecks.cs" }) Assert(FileText("Tools/CodeOnlyChecks/" + f).Contains("Root(NatureScreen.MainExplore)"), "explore precondition " + f);
        });
        Test("T06 assets/font resources", "asset", () => {
            foreach (string p in new[] { "Title/title_background.png", "Character/char_idle.png", "Character/char_success.png", "Character/char_fail.png", "MaplestoryBoldSDF.asset" }) {
                Assert(File.Exists(Path.Combine(root, "Assets/Resources", p)), p);
                Assert(File.Exists(Path.Combine(root, "Assets/Resources", p + ".meta")), p + " meta"); }
            string font = FileText("Assets/Resources/MaplestoryBoldSDF.asset");
            var glyphs = Regex.Matches(font, @"m_Unicode: (\d+)").Select(m => int.Parse(m.Groups[1].Value)).ToHashSet();
            var missing = "AR 자연도감자연 친구들과 함께하는 식물 탐험탐험 시작하기".Where(c => !glyphs.Contains(c)).Distinct().ToArray();
            Assert(missing.Length == 0, "all title/subtitle/button glyphs already in font table");
        });
        Test("T07 missing decoration keeps interaction", "source", () => {
            Assert(Method("TitleScreenView", "CreateCharacters").Contains("if (source == null) continue"), "missing character skipped");
            Assert(Method("TitleScreenView", "Awake").Contains("background.enabled = background.texture != null") && Method("TitleScreenView", "Awake").Contains("NatureUiTheme.Button"), "fallback plus independent start");
        });
        Test("T08 sprite ownership", "source", () => {
            Assert(Method("TitleScreenView", "CreateCharacters").Contains("ownedSprites.Add(sprite)"), "owned crops tracked");
            string destroy = Method("TitleScreenView", "OnDestroy");
            Assert(destroy.Contains("ownedSprites") && !destroy.Contains("texture") && !destroy.Contains("Resources"), "shared textures untouched");
        });
        Test("T09 graphics/input ownership", "source", () => {
            Assert(!Source("TitleScreenView").Contains("AddComponent<EventSystem>") && !Source("TitleScreenView").Contains("AddComponent<InputSystemUIInputModule>"), "reuse scene input system");
            string panel = Method("NatureUiTheme", "Panel"); Assert(panel.IndexOf("CanvasRenderer") < panel.IndexOf("NatureRoundedPanel"), "renderer before custom graphic");
            Assert(Source("TitleScreenView").Contains("sortingOrder = 100"), "above existing screens");
        });
        Test("T10 viewport bounds", "logic", () => {
            foreach (var (w, h) in sizes) { var l = new TitleLayout(w, h); Assert(Boxes(l).All(b => Fits(b, w, h)), "viewport " + (w, h)); }
        });
        Test("T11 safe area and touch bounds", "logic", () => {
            foreach (var (w, h) in sizes) {
                float safeW = w * .9f, safeH = h * .88f; var l = new TitleLayout(safeW, safeH);
                Assert(Boxes(l).All(b => Fits(b, safeW, safeH)), "inset bounds " + (w, h));
                Assert(l.Button.Height >= 44 && l.Button.Width >= 190, "small-screen touch target " + (w, h)); }
        });
        Test("T12 bounded crop/motion spacing", "logic+asset", () => {
            for (int i = 0; i < 3; i++) {
                var b = TitleLayout.Character(i); double rotationPad = b.Width / 2 * Math.Sin(Math.PI / 60);
                Assert(b.Y - 22 - rotationPad > 0 && b.Top * 1.018 + rotationPad < 720, "motion inside team height " + i); }
            foreach (var (w, h) in sizes) { var l = new TitleLayout(w, h);
                bool teamSeparate = l.Landscape ? l.Characters.X + l.Characters.Width < l.Title.X : l.Title.Top < l.Characters.Y;
                Assert(teamSeparate && l.Subtitle.Top < l.Title.Y && l.Button.Top < l.Subtitle.Y && l.Status.Top < l.Button.Y, "four areas separated"); }
            foreach (var (file, x, y, w, h) in new[] { ("char_idle", 269, 90, 788, 1095), ("char_success", 538, 58, 633, 814), ("char_fail", 480, 21, 792, 876) }) {
                var bytes = File.ReadAllBytes(Path.Combine(root, "Assets/Resources/Character/" + file + ".png"));
                int width = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(16, 4));
                int height = System.Buffers.Binary.BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(20, 4));
                Assert(x >= 0 && y >= 0 && x + w <= width && y + h <= height, "crop bounds " + file); }
        });
        Test("T13 resize recalculation", "logic+source", () => {
            var a = new TitleLayout(1080, 2100); var b = new TitleLayout(2100, 950);
            Assert(a.Scale != b.Scale && b.Button.Top < b.Subtitle.Y, "rotation recomputes all areas");
            Assert(Method("TitleScreenView", "Layout").Contains("Screen.safeArea") && Method("TitleScreenView", "Update").Contains("Layout(false)"), "resize connected");
        });
        Test("T14 animation cleanup", "source", () => {
            Assert(Method("TitleCharacterMotion", "OnDisable").Contains("ResetPose") && Method("TitleCharacterMotion", "OnEnable").Contains("elapsed = 0"), "reset/restart");
            Assert(Method("TitleScreenView", "OnDisable").Contains("StopAllCoroutines"), "fade cancelled");
        });
        Test("T15 start during animation", "logic+source", () => {
            var p = new NatureStartupPolicy(); Assert(p.Begin() > 0 && p.Begin() < 0, "only one transition");
            Assert(!Source("TitleCharacterMotion").Contains("SetActive(true)") && !Source("TitleCharacterMotion").Contains("onClick"), "no animation reentry callback");
        });
        Test("T16 no decoration side effects", "source", () => {
            foreach (string f in new[] { "TitleScreenView", "TitleCharacterMotion" }) foreach (string forbidden in new[] { "CharacterDirector.", "GeminiManager.", "TTSManager.", "ObservationSession.", "LocalDBManager." }) Assert(!Source(f).Contains(forbidden), "no " + forbidden + " in " + f);
        });
        Test("T17 permission outcomes", "logic", () => {
            foreach (bool granted in new[] { true, false }) { var p = new NatureStartupPolicy(); int id = p.Begin();
                Assert(p.Permission(id, granted), "permission accepted"); Assert(p.State == (granted ? NatureStartupState.Loader : NatureStartupState.Limited), "granted/denied"); }
            var cancelled = new NatureStartupPolicy(); int old = cancelled.Begin(); cancelled.Cancel(); Assert(!cancelled.Permission(old, true), "cancelled permission ignored");
            string begin = Method("AppStartupController", "Begin");
            Assert(begin.Contains("PermissionDeniedAndDontAskAgain") && begin.Contains("if (permissionBlocked)") && begin.IndexOf("HasUserAuthorizedPermission") < begin.IndexOf("RequestUserPermission"), "permanent denial and already-authorized native branches");
        });
        Test("T18 duplicate/stale/retry callbacks", "logic", () => {
            var p = new NatureStartupPolicy(); int old = p.Begin(); p.Permission(old, false); int id = p.Begin();
            Assert(id > old && !p.Permission(old, true) && p.Permission(id, true) && !p.Permission(id, true), "single current permission");
            Assert(p.Loader(id, true) && !p.Loader(id, true) && p.Camera(id, true) && !p.Camera(id, true) && p.Begin() < 0, "complete once");
        });
        Test("T19 loader/frame failure and deadlines", "logic", () => {
            foreach (string outcome in new[] { "loader-failed", "unsupported", "timeout", "camera-no-frame", "ready" }) {
                var p = AtLoader(out int id); bool loader = outcome == "ready" || outcome == "camera-no-frame"; p.Loader(id, loader);
                if (loader) p.Camera(id, outcome == "ready");
                Assert(p.HasEntered && !p.Busy && p.State == (outcome == "ready" ? NatureStartupState.Ready : NatureStartupState.Limited), outcome); }
            var deadline = new NatureStartupDeadline(15); bool expired = false; for (int i = 0; i < 60; i++) expired = deadline.Tick(.25f, false);
            Assert(expired, "finite loader deadline");
            var noModel = AtLoader(out int token); noModel.Loader(token, true); Assert(noModel.HasEntered, "entry independent of model readiness");
        });
        Test("T20 limited exploration remains usable", "logic+source", () => {
            var p = new NatureStartupPolicy(); int id = p.Begin(); p.Permission(id, false); var n = new NatureNavigation();
            Assert(p.HasEntered, "limited enters"); n.Root(NatureScreen.MainExplore); n.Open(NatureScreen.Chat); Assert(n.Current == NatureScreen.Chat, "chat usable");
            n.Root(NatureScreen.Dictionary); Assert(n.Current == NatureScreen.Dictionary, "records usable");
            Assert(Method("GalleryManager", "OpenGallery").Contains("Screen.MainExplore"), "gallery remains normal route");
        });
        Test("T21 serialized AR gates and manifest", "asset+logic", () => {
            string xr = FileText("Assets/XR/XRGeneralSettingsPerBuildTarget.asset");
            var android = Regex.Match(xr, @"m_Name: Android Settings(?:(?!---).)*", RegexOptions.Singleline).Value;
            Assert(android.Contains("m_InitManagerOnStart: 0"), "Android early XR disabled");
            var ar = Regex.Matches(FileText("Assets/Scenes/SampleScene.unity"), @"(?ms)^--- !u!114 &.*?(?=^--- !u!|\z)")
                .Where(m => Regex.IsMatch(m.Value, @"m_EditorClassIdentifier: Unity.XR.ARFoundation::UnityEngine.XR.ARFoundation.(ARInputManager|ARSession|ARCameraManager|ARCameraBackground|ARPlaneManager|ARRaycastManager)\s"));
            Assert(ar.Count() == 6 && ar.All(m => m.Value.Contains("m_Enabled: 0")), "six managers delayed individually");
            var doc = XDocument.Parse("<manifest xmlns:android='http://schemas.android.com/apk/res/android'><uses-permission android:name='android.permission.INTERNET'/><application><activity android:name='existing.Activity'/></application></manifest>");
            NatureAndroidManifest.Configure(doc); NatureAndroidManifest.Configure(doc);
            XNamespace ns = "http://schemas.android.com/apk/res/android";
            Assert(doc.Root.Elements("uses-permission").Count() == 3 && doc.Descendants("activity").Single().Attribute(ns + "name").Value == "existing.Activity", "idempotent manifest preserves activity/other permissions");
            Assert(doc.Descendants("meta-data").Single().Attribute(ns + "value").Value == "true", "no Unity launch prompt");
        });
        Test("T22 no launch permission requests", "source", () => {
            foreach (string f in new[] { "ARFrameProvider", "STTManager" }) {
                var methods = CSharpSyntaxTree.ParseText(Source(f)).GetRoot().DescendantNodes().OfType<MethodDeclarationSyntax>().Where(m => m.Identifier.ValueText == "Start");
                Assert(!methods.Any(m => m.ToString().Contains("Permission") || m.ToString().Contains("Microphone")), "no start request in " + f); }
            Assert(!Source("STTManager").Contains("Microphone.devices"), "no implicit mic trigger");
        });
        Test("T23 stale microphone permission", "logic+source", () => {
            var r = new NaturePermissionRequest(); int first = r.Begin(); Assert(r.Begin() < 0, "duplicate pending rejected"); r.Cancel();
            Assert(!r.Complete(first, true), "cancel then grant cannot record"); int second = r.Begin(); Assert(!r.Complete(second, false), "left chat cannot record");
            int third = r.Begin(); Assert(!r.Complete(first, true) && r.Complete(third, true) && !r.Complete(third, true), "new request only once");
            Assert(Method("STTManager", "StopSpeechRecognition").Contains("microphoneRequest.Cancel()") && Method("STTManager", "FinishMicrophonePreparation").Contains("Screen.Chat"), "guards wired");
        });
        Test("T24 pause/resume and cancellation", "logic+source", () => {
            var p = AtLoader(out int id); var timer = new NatureStartupDeadline(15);
            for (int i = 0; i < 1000; i++) Assert(!timer.Tick(100, true) && !timer.Tick(100, false, true), "pause/user prompt no deadline");
            Assert(p.Accept(id, NatureStartupState.Loader), "resume keeps same request"); p.Cancel(); int next = p.Begin();
            Assert(!p.Loader(id, true) && next > id, "cancel invalidates callback");
            Assert(!Method("AppStartupController", "OnApplicationPause").Contains("InitializeForLaunch"), "resume never resets screen");
        });
        Test("T25 hidden input blocked", "logic+source", () => {
            Assert(Method("ARFrameProvider", "CaptureCurrentFrame").Contains("Screen.MainExplore") && Method("GalleryManager", "OpenGallery").Contains("Screen.MainExplore"), "camera/gallery gates");
            Assert(Method("STTManager", "StartSpeechRecognition").Contains("Screen.Chat") && Method("AppScreenFlow", "OpenChat").Contains("Screen.Title"), "voice/chat gates");
            Assert(Method("CharacterChatController", "SubmitUserQuestion").Contains("Screen.Chat"), "text restricted to chat");
        });
        Test("T26 fade releases input", "source", () => {
            string fade = Method("TitleScreenView", "FadeOut"); Assert(fade.Contains("blocksRaycasts = false") && fade.Contains("gameObject.SetActive(false)"), "transparent blocker disabled");
            Assert(Method("TitleScreenView", "Hide").Contains("group.interactable = false"), "no second tap during fade");
        });
        Test("T27 observation/gallery/AR unaffected", "logic", () => {
            var s = new ObservationSession(); s.Begin(ObservationSource.Camera); s.Detect("민들레", .9f); s.SetPlacement(true);
            var p = AtLoader(out int id); p.Loader(id, true); p.Camera(id, true);
            Assert(s.HasPlant && s.CanPlace && s.PlacementValid, "startup not observation owner");
            s.Begin(ObservationSource.Gallery); s.Detect("민들레", .9f); Assert(NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, s, true) && !NatureGalleryCharacterPolicy.CanShow(NatureScreen.Title, s, true) && !s.CanPlace, "gallery vs title vs world");
        });
        Test("T28 no fabricated observation/save", "source", () => {
            foreach (string forbidden in new[] { "LocalDBManager", "ObservationSession.Current.Begin", "ObservationSession.Current.Fail", "RequestPlantInfo", "PlayerPrefs.Delete" }) Assert(!Source("AppStartupController").Contains(forbidden), "no " + forbidden);
            Assert(Method("NatureScreens", "BuildResult").Contains("AppStartupController.ExplorationNotice"), "startup notices without fake capture");
        });
        Test("T29 single escape owner", "source", () => {
            string update = Method("NatureScreens", "Update"); Assert(update.IndexOf("Screen.Title") < update.IndexOf("escapeKey"), "old handler exits before escape");
            Assert(Method("TitleScreenView", "Update").Contains("Screen.Title"), "title-only exit");
        });
        Test("T30 simulations and legacy hiding preserved", "source", () => {
            Assert(Source("CharacterDirector").Contains("editorTestButtons.SetActive(AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.MainExplore)"), "simulations still available after start");
            Assert(Method("CharacterChatController", "RefreshVisibility").Contains("HideLegacyPanels") && Method("AppScreenFlow", "RefreshOverlayUi").Contains("RefreshVisibility"), "legacy ghost remains suppressed");
        });
        Test("BGM01 title-only playback and independent source", "source", () => {
            string play = Method("TitleScreenView", "PlayTitleMusic");
            Assert(play.Contains("Screen.Title") && play.Contains("!isActiveAndEnabled") && play.Contains("appPaused || !appFocused"), "title/visibility/focus gate");
            Assert(play.Contains("titleMusic == null") && play.Contains("playOnAwake = false") && play.Contains("loop = true") && play.Contains("spatialBlend = 0"), "one non-autoplay 2D loop");
            Assert(Method("TitleScreenView", "Show").Contains("PlayTitleMusic()"), "shown title starts music");
        });
        Test("BGM02 stop before fade and pause safety", "source", () => {
            string hide = Method("TitleScreenView", "Hide");
            Assert(hide.IndexOf("StopTitleMusic()") < hide.IndexOf("StartCoroutine"), "stop before exploration fade");
            foreach (string method in new[] { "OnDisable", "OnDestroy" }) Assert(Method("TitleScreenView", method).Contains("StopTitleMusic()"), method + " stops audio");
            Assert(Method("TitleScreenView", "StopTitleMusic").Contains("titleMusic.Stop()") && Method("TitleScreenView", "RefreshMusicFocus").Contains("titleMusic.Pause()"), "owned source only");
            Assert(Method("TitleScreenView", "OnApplicationPause").Contains("RefreshMusicFocus") && Method("TitleScreenView", "OnApplicationFocus").Contains("RefreshMusicFocus"), "pause and focus events connected");
        });
        Test("BGM03 packaged audio and scene listener", "asset", () => {
            Assert(File.Exists(Path.Combine(root, "Assets/Resources/Title/title_bgm.mp3")), "audio packaged");
            Assert(FileText("Assets/Resources/Title/title_bgm.mp3.meta").Contains("loadType: 2"), "streaming import");
            var listeners = Regex.Matches(FileText("Assets/Scenes/SampleScene.unity"), @"(?ms)^--- !u!81 &.*?(?=^--- !u!|\z)");
            Assert(listeners.Count == 1 && listeners[0].Value.Contains("m_Enabled: 1"), "existing enabled listener reused");
        });
        Console.WriteLine($"TITLE RESULT: {passed}/33 logic/source/asset checks passed. No Unity rendering, audio playback, OS prompts, AR hardware or device tests.");
    }
}
