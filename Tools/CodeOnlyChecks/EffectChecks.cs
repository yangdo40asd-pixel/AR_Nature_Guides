internal static class EffectChecks
{
    public static void Run(string root)
    {
        int count=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException("FAIL effect: "+label);count++;}
        var timeline=new NatureEffectTimeline();timeline.SetBase(CharacterEffect.Thinking);timeline.Play(CharacterEffect.Celebrate);
        timeline.Tick(.2f);Check(timeline.Active==CharacterEffect.Celebrate,"burst temporarily takes priority");
        timeline.SetBase(CharacterEffect.Listening);Check(timeline.Active==CharacterEffect.Listening&&timeline.Time==0,"listening interrupts celebration");
        timeline.SetBase(CharacterEffect.None);timeline.Play(CharacterEffect.NotFound);
        timeline.Tick(NatureEffectPolicy.Duration(CharacterEffect.NotFound)-.01f);
        Check(timeline.Active==CharacterEffect.NotFound,"failure remains visible until its full duration");timeline.Tick(.02f);
        Check(timeline.Active==CharacterEffect.None,"not-found expires at deadline");timeline.Play(CharacterEffect.Saved);timeline.Stop();
        Check(timeline.Active==CharacterEffect.None&&timeline.Time==0,"stop resets all effects");
        var gate=new NatureObservationEffects();
        Check(!gate.TryPlay(1,CharacterEffect.Celebrate,false) && gate.TryPlay(1,CharacterEffect.Celebrate,true),"hidden owner cannot consume visible owner's celebration");
        gate.Reset();
        Check(gate.TryPlay(1,CharacterEffect.Celebrate)&&!gate.TryPlay(1,CharacterEffect.Celebrate)&&!gate.TryPlay(1,CharacterEffect.Saved),"success deduplicated and simultaneous save suppressed");
        Check(gate.TryPlay(2,CharacterEffect.NotFound)&&!gate.TryPlay(2,CharacterEffect.NotFound)&&!gate.TryPlay(1,CharacterEffect.Celebrate),"new owner accepts, stale owner rejected");
        Check(gate.TryPlay(3,CharacterEffect.Saved)&&!gate.TryPlay(3,CharacterEffect.Saved),"save once per observation");
        Check(!gate.TryPlay(4,CharacterEffect.Saved,false) && gate.TryPlay(4,CharacterEffect.Saved,true),"hidden card leaves save effect available");
        Check(!gate.TryPlay(100,CharacterEffect.NotFound,false) && gate.TryPlay(5,CharacterEffect.NotFound,true),"hidden newer observation cannot advance gate ownership");
        foreach(var effect in new[]{CharacterEffect.Celebrate,CharacterEffect.NotFound,CharacterEffect.Saved})
        {
            timeline.Stop();timeline.Play(effect);timeline.Tick(NatureEffectPolicy.Duration(effect)-.05f);
            Check(timeline.Active==effect,"burst remains active shortly before deadline");timeline.Tick(.1f);
            Check(timeline.Active==CharacterEffect.None,"burst does not replay after deadline");
        }
        timeline.SetBase(CharacterEffect.Thinking);timeline.Play(CharacterEffect.Celebrate);
        timeline.Tick(NatureEffectPolicy.Duration(CharacterEffect.Celebrate)+.01f);
        Check(timeline.Active==CharacterEffect.Thinking,"finished burst restores current thinking baseline");
        timeline.SetBase(CharacterEffect.Listening);timeline.Play(CharacterEffect.NotFound);timeline.Stop();
        Check(timeline.Active==CharacterEffect.None,"new observation or disable leaves no stale baseline");
        Check(NatureEffectPolicy.Duration(CharacterEffect.Celebrate)==1.4f && NatureEffectPolicy.Duration(CharacterEffect.NotFound)==1.6f &&
            NatureEffectPolicy.Duration(CharacterEffect.Saved)==1.2f,"one-shot bursts remain finite unless a separate observation loop is requested");
        var looping=new NatureEffectTimeline();
        looping.SetLoop(CharacterEffect.Celebrate);
        float period=NatureEffectPolicy.LoopPeriod(CharacterEffect.Celebrate);
        looping.Tick(period*3+.4f);
        Check(looping.Active==CharacterEffect.Celebrate && Math.Abs(looping.Time-.4f)<.0001f,"camera result repeats after multiple cycles with bounded animation time");
        looping.SetLoop(CharacterEffect.Celebrate);looping.Play(CharacterEffect.Celebrate);
        Check(Math.Abs(looping.Time-.4f)<.0001f,"per-frame refresh and duplicate initial burst do not restart loop");
        looping.SetBase(CharacterEffect.Listening);looping.Tick(.2f);
        Check(looping.Active==CharacterEffect.Listening,"listening status takes priority over recognition decoration");
        looping.SetBase(CharacterEffect.None);
        Check(looping.Active==CharacterEffect.Celebrate && Math.Abs(looping.Time-.6f)<.0001f,"recognition loop resumes after live listening state ends");
        looping.Play(CharacterEffect.Encourage);looping.Tick(NatureEffectPolicy.Duration(CharacterEffect.Encourage)+.01f);
        Check(looping.Active==CharacterEffect.Celebrate,"finite encouragement does not erase visible observation loop");
        looping.SetLoop(CharacterEffect.None);
        Check(looping.Active==CharacterEffect.None && looping.Time==0,"hidden capture clears loop without queued replay");
        looping.SetLoop(CharacterEffect.NotFound);
        looping.Tick(NatureEffectPolicy.Duration(CharacterEffect.NotFound)+.1f);
        Check(!NatureEffectPolicy.Frame(looping.Active,looping.Time,0,190,80).Visible,"failure loop includes brief transparent gap between questions");
        looping.Tick(.45f);
        Check(looping.Active==CharacterEffect.NotFound && NatureEffectPolicy.Frame(looping.Active,looping.Time,0,190,80).Visible,"question returns in next cycle");
        looping.Tick(float.NaN);looping.Tick(float.PositiveInfinity);looping.Tick(-1);
        Check(!float.IsNaN(looping.Time) && !float.IsInfinity(looping.Time),"bad deltas cannot poison looping time");
        looping.Tick(float.MaxValue);
        Check(looping.Time>=0 && looping.Time<NatureEffectPolicy.LoopPeriod(CharacterEffect.NotFound),"loop clock stays bounded even for very large elapsed time");
        looping.Stop();looping.SetLoop(CharacterEffect.Saved);
        Check(looping.Active==CharacterEffect.None && looping.Loop==CharacterEffect.None,"disable/new observation reset and saved particles cannot become infinite");
        foreach(var effect in new[]{CharacterEffect.Celebrate,CharacterEffect.NotFound,CharacterEffect.Saved,CharacterEffect.Thinking,CharacterEffect.Listening})
        foreach(var size in new[]{(144f,64f),(190f,80f),(240f,80f),(90f,72f),(16f,16f)})
        foreach(float t in new[]{0f,.11f,.3f,.6f,.85f,1f,5f})
        {
            int visible=0;
            for(int i=0;i<6;i++)
            {
                var f=NatureEffectPolicy.Frame(effect,t,i,size.Item1,size.Item2);
                if(!f.Visible)continue;visible++;
                float radius=NatureEffectPolicy.SymbolSize(size.Item1,size.Item2)*f.Scale*.71f;
                if(f.Alpha<0||f.Alpha>1.00001f||Math.Abs(f.X)+radius>size.Item1/2+.001||Math.Abs(f.Y)+radius>size.Item2/2+.001)
                    throw new InvalidOperationException("effect exceeds reserved rectangle");
            }
            Check(visible<=5,"bounded elements/positions/alpha at fixed time");
        }
        foreach(var size in new[]{(144f,64f),(190f,80f),(240f,80f),(90f,72f),(16f,16f)})
        foreach(var effect in new[]{CharacterEffect.Celebrate,CharacterEffect.NotFound,CharacterEffect.Saved,CharacterEffect.Thinking,CharacterEffect.Listening})
            Check(NatureEffectPolicy.Frame(effect,.4f,0,size.Item1,size.Item2).Visible,"valid reserved area does not reject every symbol");
        Check(NatureEffectPolicy.SymbolSize(144,64)>20 && NatureEffectPolicy.SymbolSize(190,80)>=30 &&
            NatureEffectPolicy.SymbolSize(float.NaN,80)==0 && NatureEffectPolicy.SymbolSize(16,15)==0,"adaptive symbol size improves normal areas and rejects invalid ones");
        var question = NatureEffectPolicy.Frame(CharacterEffect.NotFound, .4f, 0, 190, 54);
        Check(question.Shape==NatureEffectShape.Question && question.Angle==0f && question.Alpha==1f &&
            NatureEffectPolicy.Frame(CharacterEffect.Saved,.4f,0,90,42).Shape==NatureEffectShape.Leaf,
            "question particle is fully opaque through the readable interval and does not rotate");
        string controller=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterEmotionEffectController.cs"));
        string screens=File.ReadAllText(Path.Combine(root,"Assets/script/NatureScreens.cs"));
        string presenter=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterARPresenter.cs"));
        Check(controller.Contains("NatureEffectPolicy.Frame")&&controller.Contains("timeline.Tick")&&controller.Contains("OnApplicationPause")&&controller.Contains("graphic.raycastTarget = false"),"runtime uses tested timing, cleanup and nonblocking graphics");
        Check(screens.Contains("galleryEffects.Initialize(effectRect)")&&screens.Contains("savedEffects.PlayOnce(CharacterEffect.Saved)")&&presenter.Contains("CharacterEffect.NotFound"),"gallery, saved-card and world failure effects connected");
        string placement=File.ReadAllText(Path.Combine(root,"Assets/script/ARPlacementController.cs"));
        string chat=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterChatController.cs"));
        Check(controller.Contains("public bool CanPlay") && controller.Contains("if (!CanPlay) return;") &&
            controller.Contains("NatureEffectPolicy.SymbolSize"),"source: runtime shares tested sizing and rejects hidden play requests");
        Check(presenter.Contains("public bool PlayWorldReaction") && placement.Contains("if (presenter.PlayWorldReaction(") &&
            presenter.Contains("worldCanvas.enabled = false; // First visibility/layout pass") && presenter.Contains("worldLayoutReady = worldCanvas.enabled"),
            "source: initial/offscreen placement waits for visible layout before marking role handled");
        Check(presenter.Contains("effect != CharacterEffect.None && NatureObservationEffects.Shared.TryPlay") &&
            !presenter.Contains("!NatureObservationEffects.Shared.TryPlay"),"source: duplicate particle does not early-return before character motion");
        Check(chat.Contains("!effectController.CanPlay") && screens.Contains("galleryEffects.CanPlay") &&
            screens.Contains("private void RefreshSavedEffect()"),"source: chat/gallery/card gate only displayed owners and preserve card effect outside rebuilt content");
        string state=presenter.Substring(presenter.IndexOf("public void SetWorldState",StringComparison.Ordinal));
        state=state.Substring(0,state.IndexOf("public bool PlayWorldReaction",StringComparison.Ordinal));
        Check(state.Contains("observationId != ObservationSession.Current.Id") && !state.Contains("!IsWorldVisible"),
            "source: speech/listening baseline updates owned observation even before first visible layout; burst still waits");
        Check(presenter.Contains("worldEffects.SetLoopEffect(loop)") && presenter.Contains("NatureEffectPolicy.QuestionSeparation") &&
            presenter.Contains("worldEffects.SetLoopEffect(CharacterEffect.None)") && screens.Contains("galleryEffects.SetLoopEffect(CharacterEffect.Celebrate)"),
            "source: only visible capture/photo characters opt in to loops; world hides stop and question separation is reserved");
        Check(!chat.Contains("SetLoopEffect(") && controller.Contains("private void OnDisable() { StopEffects(); }"),
            "source: chat never opts into result loop and disabling discards loop state");
        Console.WriteLine($"EFFECT RESULT: {count} policy/source cases passed. No Unity rendering, hardware, or performance measurement.");
    }
}
