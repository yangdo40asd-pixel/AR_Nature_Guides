using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

// Executes production geometry/dismissal rules, not Unity rendering or touch dispatch.
internal static class ExploreUiChecks
{
    public static void Run(string root)
    {
        int count = 0;
        void Check(bool value, string name)
        {
            if (!value) throw new InvalidOperationException("FAIL [Explore UI] " + name);
            count++; Console.WriteLine("PASS [Explore UI] " + name);
        }

        // CanvasScaler.Expand's virtual dimensions, including notch/home-indicator insets.
        foreach (var viewport in new[] { (1080f, 1920f), (1080f, 2400f), (1920f, 1080f),
            (624f, 387f), (375f, 667f), (320f, 568f), (1536f, 2048f) })
        {
            float scale = Math.Min(viewport.Item1 / 1080, viewport.Item2 / 1920);
            float width = viewport.Item1 / scale, height = (viewport.Item2 - viewport.Item2 * .08f) / scale;
            foreach (float body in new[] { 180f, 300f, 600f, 6000f })
            {
                var layout = NatureExploreLayout.Measure(width, height, body);
                if (layout.Width > width - 2 * NatureExploreLayout.Margin || layout.CardHeight <= 0 ||
                    NatureExploreLayout.ResultBottom + layout.CardHeight > height - NatureExploreLayout.Margin ||
                    NatureExploreLayout.ResultBottom < NatureExploreLayout.Margin + NatureExploreLayout.DockHeight + NatureExploreLayout.Gap)
                    throw new InvalidOperationException("unsafe card/dock bounds at " + viewport);
                // 5 buttons, 8-unit inset on each side, with 136-unit touch targets.
                if (layout.Width / 5 - 16 < 136) throw new InvalidOperationException("overlapping dock buttons");
            }
            Check(true, "card and five controls fit without overlap: " + viewport);
        }
        var compact = NatureExploreLayout.Measure(1080, 1800, 190);
        var longText = NatureExploreLayout.Measure(1080, 1800, 6000);
        Check(compact.CardHeight < longText.CardHeight && longText.CardHeight <= 520,
            "short introduction shrinks; long text stays in capped scroll area");
        Check(NatureExploreLayout.ResultBottom + NatureExploreLayout.ReopenHeight <
            NatureExploreLayout.ResultBottom + longText.CardHeight,
            "collapsed result returns space to camera");
        foreach (bool open in new[] { true, false })
        {
            bool fits = NatureBubbleLayout.Place(540, 0, 490, 125, 20, longText.BubbleBottom(open),
                1060, 1800, out _, out float y);
            Check(fits && y - 62.5f >= longText.BubbleBottom(open), "AR dialogue clears visible result/reopen control: " + open);
        }

        var session = new ObservationSession();
        var visibility = new NatureResultVisibility();
        Check(visibility.IsOpen(session.Id), "first-use guide is visible");
        visibility.Dismiss(session.Id);
        Check(!visibility.IsOpen(session.Id), "X dismisses initial guide");
        session.Begin(ObservationSource.Camera);
        Check(visibility.IsOpen(session.Id), "new capture reveals progress after closed guide");
        session.Detect("민들레", .9f);
        visibility.Dismiss(session.Id);
        session.Resolve(session.Id, new PlantSaveEntry { plantName = "민들레", isFilled = true });
        session.SetSaved(ObservationSaveState.Saved); session.SetPlacement(true);
        Check(!visibility.IsOpen(session.Id) && session.Detail != null && session.PlacementValid &&
            session.SaveState == ObservationSaveState.Saved, "late response/save/AR placement do not reopen or erase dismissed result");
        var navigation = new NatureNavigation(); navigation.Root(NatureScreen.MainExplore); navigation.Open(NatureScreen.Chat); navigation.Back();
        Check(!visibility.IsOpen(session.Id) && navigation.Current == NatureScreen.MainExplore, "child screen return preserves dismissed result");
        visibility.Reopen();
        Check(visibility.IsOpen(session.Id) && session.Detail.plantName == "민들레", "reopen retains plant details");
        visibility.Dismiss(session.Id); session.Begin(ObservationSource.Gallery); session.Reject();
        Check(visibility.IsOpen(session.Id) && session.Outcome == ObservationOutcome.NotFound, "next gallery failure opens its own result");

        string Method(string file, string name) => CSharpSyntaxTree.ParseText(File.ReadAllText(
            Path.Combine(root, "Assets", "script", file + ".cs"))).GetRoot().DescendantNodes()
            .OfType<MethodDeclarationSyntax>().Single(m => m.Identifier.ValueText == name).ToString();
        string setter = Method("QuickPlantAskManager", "SetButtonsVisible");
        Check(!setter.Contains("return;") && setter.Contains("btnAskDandelion.gameObject.SetActive(visible)") &&
            setter.Contains("btnAskRose.gameObject.SetActive(visible)"),
            "source: hide reapplied to buttons created after an early hide request");
        string creation = Method("NatureScreens", "CreateActionDock");
        Check(creation.Contains("rect.SetParent(slot, false)") && !creation.Contains("RemoveAllListeners") &&
            !creation.Contains("Destroy("), "source: existing HUD button references/listeners survive dock migration");
        string icons = Method("NatureScreens", "ConfigureActionIcon");
        Check(creation.Contains("ConfigureActionIcon(names[i], image)") &&
            icons.Contains("\"Btn_Gallery_Open\"") && icons.Contains("\"Bottom_Bar_Panel\"") &&
            icons.Contains("image.sprite = original.sprite") && icons.Contains("image.color = Color.white") &&
            icons.Contains("image.type = Image.Type.Simple"),
            "source: gallery restores the original parent sprite on its formerly transparent button");
        Check(icons.Contains("\"Btn_Refresh\"") && icons.Contains("image.color = NatureUiTheme.Ink"),
            "source: refresh arrow uses the dark theme tint without changing other dock buttons");
        var photoSession = new ObservationSession();
        photoSession.Begin(ObservationSource.Gallery);
        Check(!NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, photoSession, true), "gallery analysis has no premature success character");
        photoSession.Detect("민들레", .9f);
        Check(NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, photoSession, true), "accepted gallery recognition shows success character without AR plane");
        photoSession.Resolve(photoSession.Id, new PlantSaveEntry { plantName = "민들레", isFilled = true });
        photoSession.Fail("network unavailable");
        Check(NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, photoSession, true), "gallery character survives description error after detection");
        Check(!NatureGalleryCharacterPolicy.CanShow(NatureScreen.Chat, photoSession, true) &&
            !NatureGalleryCharacterPolicy.CanShow(NatureScreen.Dictionary, photoSession, true) &&
            !NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, photoSession, false), "gallery character hidden outside photo view");
        photoSession.Reject();
        Check(!NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, photoSession, true), "no success character for unrecognized photo");
        photoSession.Begin(ObservationSource.Camera); photoSession.Detect("민들레", .9f);
        Check(!NatureGalleryCharacterPolicy.CanShow(NatureScreen.MainExplore, photoSession, true), "camera retains its existing world AR path without duplicate photo character");
        string scene = File.ReadAllText(Path.Combine(root, "Assets", "Scenes", "SampleScene.unity"));
        var legacy = System.Text.RegularExpressions.Regex.Match(scene,
            @"m_Name: Panel_Character_Chat\r?\n(?:(?!---).)*?m_IsActive: (\d)", System.Text.RegularExpressions.RegexOptions.Singleline);
        Check(legacy.Success && legacy.Groups[1].Value == "0", "serialized test chat panel starts inactive");
        Check(Method("CharacterChatController", "HideLegacyPanels").Contains("rect.gameObject != chatPanel") &&
            Method("CharacterChatController", "CreateChatPanelUI").Contains("HideLegacyPanels()") &&
            Method("CharacterChatController", "RefreshVisibility").Contains("HideLegacyPanels()"), "source: orphan chat hidden at creation and navigation while owned chat is preserved");
        Check(Method("CharacterChatController", "OnDestroy").Contains("ReleaseOwnedPanel()") &&
            Method("CharacterChatController", "ReleaseOwnedPanel").Contains("if (ownsChatPanel)") &&
            Method("CharacterChatController", "SetVisible").Contains("visible && AppScreenFlow.CurrentScreen == AppScreenFlow.Screen.Chat"),
            "source: chat ownership cleanup and main-screen visibility guard");
        Check(Method("NatureScreens", "RefreshGalleryCharacter").Contains("NatureGalleryCharacterPolicy.CanShow") &&
            Method("NatureScreens", "RefreshGalleryCharacter").Contains("TryGetPreviewScreenRect") &&
            Method("NatureScreens", "EnsureGalleryCharacter").Contains("image.raycastTarget = false"),
            "source: photo character uses live bounds and does not block touches");
        foreach(float distance in new[]{.2f,.4f,1f,3f,10f})
        foreach(float fov in new[]{30f,60f,100f})
        {
            float scale=NatureCharacterLayout.Scale(distance,fov,.92f);
            double projectedHeight=.15*scale/(2*distance*Math.Tan(fov*Math.PI/360));
            Check(scale>0 && projectedHeight<=.18*.92+.0001,"world character projected size capped without moving anchor");
        }
        Check(NatureCharacterLayout.Scale(float.NaN,60,1)==0,"invalid world scale input rejected");
        Check(NatureCharacterLayout.Place(50,20,150,250,0,300,1080,1700,out float cx,out float cy)&&cx>=75&&cy==300,"visual canvas clears dock/card and side bounds");
        Check(!NatureCharacterLayout.Place(50,20,150,250,0,300,1080,400,out _,out _),"insufficient character area hides safely");
        foreach (var reaction in Enum.GetValues<CharacterReaction>().Where(value => value != CharacterReaction.None))
        {
            float duration = NatureWorldReaction.Duration(reaction);
            for (int i = 0; i <= 120; i++)
            {
                var pose = NatureWorldReaction.Sample(reaction, duration * i / 120);
                double radians = pose.Degrees * Math.PI / 180;
                double cosine = Math.Cos(radians), sine = Math.Sin(radians);
                foreach (float cornerX in new[] { -NatureWorldReaction.PortraitWidth / 2, NatureWorldReaction.PortraitWidth / 2 })
                foreach (float cornerY in new[] { 0f, NatureWorldReaction.PortraitHeight })
                {
                    double x = pose.X + cornerX * pose.ScaleX * cosine - cornerY * pose.ScaleY * sine;
                    double y = pose.Y + cornerX * pose.ScaleX * sine + cornerY * pose.ScaleY * cosine;
                    if (!double.IsFinite(x) || !double.IsFinite(y) || Math.Abs(x) > NatureWorldReaction.ReservedWidth / 2 + .001 ||
                        y < -NatureWorldReaction.ReservedBelow - .001 || y > NatureWorldReaction.ReservedTop + .001)
                        throw new InvalidOperationException($"world reaction {reaction} exceeds its screen envelope at sample {i}");
                }
            }
            var settled = NatureWorldReaction.Sample(reaction, duration);
            Check(Math.Abs(settled.X) < .001 && Math.Abs(settled.Y) < .001 && Math.Abs(settled.Degrees) < .001 &&
                Math.Abs(settled.ScaleX - 1) < .001 && Math.Abs(settled.ScaleY - 1) < .001,
                "world motion stays within its rotated portrait bounds and settles: " + reaction);
        }
        var intro = NatureWorldReaction.Sample(CharacterReaction.Appear, 0);
        Check(intro.ScaleX > 0 && intro.ScaleX < 1 && intro.ScaleY > 0 && intro.ScaleY < 1,
            "world appearance starts smaller and grows to neutral");
        Check(NatureWorldReaction.Sample(CharacterReaction.Celebrate, .26f).Y >
            NatureWorldReaction.Sample(CharacterReaction.Celebrate, .61f).Y &&
            NatureWorldReaction.Sample(CharacterReaction.Celebrate, .61f).Y > 0 &&
            Math.Abs(NatureWorldReaction.Sample(CharacterReaction.Celebrate, NatureWorldReaction.EffectCue(CharacterReaction.Celebrate) + .1f).Y) < .001,
            "world success has two distinct hops and the first star coincides with landing");
        var searchFirst = NatureWorldReaction.Sample(CharacterReaction.FailShake, NatureWorldReaction.EffectCue(CharacterReaction.FailShake));
        var searchOther = NatureWorldReaction.Sample(CharacterReaction.FailShake, .59f);
        Check(searchFirst.Degrees > 0 && searchFirst.X < 0 && searchOther.Degrees < 0 && searchOther.X > 0 &&
            NatureWorldReaction.Sample(CharacterReaction.FailShake, .89f).Y < 0,
            "world failure raises the question on the first lean, then looks back and nods");
        float worldWidth = NatureWorldReaction.ReservedWidth;
        float worldHeight = NatureWorldReaction.ReservedTop + NatureWorldReaction.ReservedBelow;
        foreach (float startX in new[] { 0f, 1080f })
        {
            bool fits = NatureCharacterLayout.Place(startX, 20 - NatureWorldReaction.ReservedBelow,
                worldWidth, worldHeight, 0, 300, 1080, 1700, out float x, out float bottom);
            Check(fits && x - worldWidth / 2 >= 0 && x + worldWidth / 2 <= 1080 && bottom >= 300 &&
                bottom + worldHeight <= 1700, "peak world motion envelope clears card and screen edge: " + startX);
        }
        session.Begin(ObservationSource.Camera);session.Reject();
        Check(NatureExplorePresentation.Status(session)!=session.Bubble&&NatureExplorePresentation.Status(session).Contains("촬영"),"not-found card guides action without duplicate dialogue");
        session.Begin(ObservationSource.Camera);session.Detect("장미",1);session.Fail("설명 연결 실패");
        Check(NatureExplorePresentation.Status(session)=="설명 연결 실패"&&session.HasPlant,"network notice retains valid observation");
        string resultBody=Method("NatureScreens","BuildResult");
        Check(!resultBody.Contains("\"질문하기\"")&&resultBody.Contains("\"설명 재시도\"")&&resultBody.Contains("session.HasPlant && photo"),"single dock question, retry retained, no irrelevant failed-photo thumbnail");
        Check(Method("NatureScreens","Awake").Contains("new Vector2(-24, 92)")&&resultBody.Contains("actions ? 104 : 16"),"footer reserves full minimum button height without overflow");
        string Compact(string body) => string.Concat(body.Where(c => !char.IsWhiteSpace(c)));
        string worldLayout = Compact(Method("CharacterARPresenter", "LateUpdate"));
        Check(worldLayout.Contains("worldCanvas.transform.position=camera.ScreenToWorldPoint") &&
            worldLayout.Contains("worldRoot.transform.position") &&
            !worldLayout.Contains("WorldToScreenPoint(worldCanvas.transform.position)") &&
            !worldLayout.Contains("worldRoot.transform.position="), "source: visual clamping reprojects from a fresh world baseline and preserves its anchor");
        Check(worldLayout.Contains("NatureWorldReaction.ReservedWidth") && worldLayout.Contains("NatureWorldReaction.ReservedTop") &&
            worldLayout.Contains("NatureWorldReaction.ReservedBelow"), "source: world placement reserves the full motion envelope");
        Check(Compact(Method("CharacterARPresenter", "EnsureWorldVisuals")).Contains("portraitObject.AddComponent<CharacterWorldMotionController>()") &&
            Compact(Method("CharacterARPresenter", "BeginObservation")).Contains("worldMotion.PrepareAppearance()"),
            "source: staged arrival animates the portrait independently of its canvas");
        string worldReaction = Compact(Method("CharacterWorldMotionController", "TryPlayReaction"));
        Check(worldReaction.Contains("reaction!=CharacterReaction.None") && worldReaction.Contains("returnfalse;") &&
            Compact(Method("ARPlacementController", "RefreshRole")).Contains("if(presenter.PlayWorldReaction("),
            "source: occupied reaction lane defers the placement outcome before recording it");
        string awake=Method("NatureScreens","Awake"), show=Method("NatureScreens","Show"), slider=Method("NatureScreens","VoiceSlider");
        Check(awake.Contains("\"Page_Backdrop\", transform") &&
            awake.Contains("pageBackdrop.GetComponent<Graphic>().raycastTarget = false") && show.Contains("pageBackdrop.gameObject.SetActive"),
            "source: full-screen noninteractive page backdrop independent from safe content");
        Check(awake.Contains("resultHeading.GetComponent<HorizontalLayoutGroup>().childForceExpandWidth = false") &&
            resultBody.Contains("headingLayout.flexibleWidth = 1") && resultBody.Contains("layout.flexibleWidth = 0"),
            "source: fixed result thumbnail and flexible title do not compete for surplus width");
        Check(slider.Contains("\"Thumb\",handleArea") && slider.Contains("handleArea.sizeDelta=new Vector2(0,54)") &&
            slider.Contains("thumb.sizeDelta=new Vector2(54,0)"),"source: slider cross-axis anchors add zero height to fixed 54-unit handle area");
        Check(Method("NatureScreens","BuildProfile").Contains("owner.Sprite = Sprite.Create") &&
            Method("NatureScreens","BuildProfile").Contains("portraitLayout.flexibleWidth = 0"),"source: compact profile owns crop sprite without owning Resources texture");
        Console.WriteLine($"EXPLORE UI RESULT: {count} checks passed. Unity rendering/touch NOT executed.");
    }
}
