internal static class EffectChecks
{
    public static void Run(string root)
    {
        int count=0;
        void Check(bool ok,string label){if(!ok)throw new InvalidOperationException("FAIL effect: "+label);count++;}
        var timeline=new NatureEffectTimeline();timeline.SetBase(CharacterEffect.Thinking);timeline.Play(CharacterEffect.Celebrate);
        timeline.Tick(.2f);Check(timeline.Active==CharacterEffect.Celebrate,"burst temporarily takes priority");
        timeline.SetBase(CharacterEffect.Listening);Check(timeline.Active==CharacterEffect.Listening&&timeline.Time==0,"listening interrupts celebration");
        timeline.SetBase(CharacterEffect.None);timeline.Play(CharacterEffect.NotFound);timeline.Tick(1);
        Check(timeline.Active==CharacterEffect.None,"not-found expires at deadline");timeline.Play(CharacterEffect.Saved);timeline.Stop();
        Check(timeline.Active==CharacterEffect.None&&timeline.Time==0,"stop resets all effects");
        var gate=new NatureObservationEffects();
        Check(gate.TryPlay(1,CharacterEffect.Celebrate)&&!gate.TryPlay(1,CharacterEffect.Celebrate)&&!gate.TryPlay(1,CharacterEffect.Saved),"success deduplicated and simultaneous save suppressed");
        Check(gate.TryPlay(2,CharacterEffect.NotFound)&&!gate.TryPlay(2,CharacterEffect.NotFound)&&!gate.TryPlay(1,CharacterEffect.Celebrate),"new owner accepts, stale owner rejected");
        Check(gate.TryPlay(3,CharacterEffect.Saved)&&!gate.TryPlay(3,CharacterEffect.Saved),"save once per observation");
        foreach(var effect in new[]{CharacterEffect.Celebrate,CharacterEffect.NotFound,CharacterEffect.Saved,CharacterEffect.Thinking,CharacterEffect.Listening})
        foreach(var size in new[]{(144f,44f),(190f,54f),(240f,64f),(90f,42f)})
        foreach(float t in new[]{0f,.11f,.3f,.6f,.85f,1f,5f})
        {
            int visible=0;
            for(int i=0;i<6;i++)
            {
                var f=NatureEffectPolicy.Frame(effect,t,i,size.Item1,size.Item2);
                if(!f.Visible)continue;visible++;
                float radius=Math.Max(10,Math.Min(22,size.Item1*.085f))*f.Scale*.71f;
                if(f.Alpha<0||f.Alpha>1.00001f||Math.Abs(f.X)+radius>size.Item1/2+.001||Math.Abs(f.Y)+radius>size.Item2/2+.001)
                    throw new InvalidOperationException("effect exceeds reserved rectangle");
            }
            Check(visible<=5,"bounded elements/positions/alpha at fixed time");
        }
        Check(NatureEffectPolicy.Frame(CharacterEffect.NotFound,.4f,0,190,54).Shape==NatureEffectShape.Question&&
            NatureEffectPolicy.Frame(CharacterEffect.Saved,.4f,0,90,42).Shape==NatureEffectShape.Leaf,"distinct question and leaf symbols");
        string controller=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterEmotionEffectController.cs"));
        string screens=File.ReadAllText(Path.Combine(root,"Assets/script/NatureScreens.cs"));
        string presenter=File.ReadAllText(Path.Combine(root,"Assets/script/CharacterARPresenter.cs"));
        Check(controller.Contains("NatureEffectPolicy.Frame")&&controller.Contains("timeline.Tick")&&controller.Contains("OnApplicationPause")&&controller.Contains("graphic.raycastTarget = false"),"runtime uses tested timing, cleanup and nonblocking graphics");
        Check(screens.Contains("galleryEffects.Initialize(effectRect)")&&screens.Contains("effect.PlayOnce(CharacterEffect.Saved)")&&presenter.Contains("CharacterEffect.NotFound"),"gallery, saved-card and world failure effects connected");
        Console.WriteLine($"EFFECT RESULT: {count} policy/source cases passed. No Unity rendering, hardware, or performance measurement.");
    }
}
