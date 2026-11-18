using System;

using System.Collections.Generic;


public enum CharacterEffect { None, Thinking, Listening, Celebrate, Encourage, NotFound, Saved }
public enum NatureEffectShape { Dot, Star, Wave, Question, Leaf }

public readonly struct NatureEffectFrame
{
    public readonly bool Visible;
    public readonly NatureEffectShape Shape;
    public readonly float X,Y,Scale,Angle,Alpha;
    public NatureEffectFrame(bool visible,NatureEffectShape shape,float x,float y,float scale,float angle,float alpha)
    {Visible=visible;Shape=shape;X=x;Y=y;Scale=scale;Angle=angle;Alpha=alpha;}
}

public static class NatureEffectPolicy
{
    public static bool Burst(CharacterEffect e)=>e==CharacterEffect.Celebrate||e==CharacterEffect.Encourage||e==CharacterEffect.NotFound||e==CharacterEffect.Saved;
    public static float Duration(CharacterEffect e)=>e==CharacterEffect.NotFound?1.6f:e==CharacterEffect.Saved?1.2f:1.4f;
    public static bool CanLoop(CharacterEffect e)=>e==CharacterEffect.Celebrate||e==CharacterEffect.NotFound;
    public static float LoopPeriod(CharacterEffect e)=>Duration(e)+.35f;
    public const float QuestionSeparation = 22f;
    public static float SymbolSize(float width,float height)
    {
        if(float.IsNaN(width)||float.IsNaN(height)||float.IsInfinity(width)||float.IsInfinity(height)||width<16||height<16)return 0;
        // The smallest area still fits the largest symbol scale and its rotated bounds.
        return Math.Min(Math.Max(20,Math.Min(36,width*.16f)),Math.Min(width,height)*.6f);
    }
    public static NatureEffectFrame Frame(CharacterEffect effect,float elapsed,int index,float width,float height)
    {
        if(float.IsNaN(elapsed)||float.IsInfinity(elapsed)||float.IsNaN(width)||float.IsNaN(height)||float.IsInfinity(width)||float.IsInfinity(height))return default;
        int count=effect==CharacterEffect.None?0:effect==CharacterEffect.Thinking||effect==CharacterEffect.Saved?3:
            effect==CharacterEffect.Listening||effect==CharacterEffect.NotFound?1:effect==CharacterEffect.Encourage?2:5;
        if(index<0||index>=count||width<16||height<16||elapsed<0)return default;
        float wave=(float)(.5+.5*Math.Sin(elapsed*5-index*.8));
        if(effect==CharacterEffect.Thinking)return Fit(width,height,NatureEffectShape.Dot,(index-1)*Math.Min(16,width*.12f),wave*4,.65f,0,.4f+wave*.6f);
        if(effect==CharacterEffect.Listening)return Fit(width,height,NatureEffectShape.Wave,width*.3f,4,1+wave*.15f,0,.7f+wave*.3f);
        float delay=effect==CharacterEffect.Celebrate?.1f+index*.025f:effect==CharacterEffect.Saved?index*.06f:0;
        float lifetime=Duration(effect)-delay;
        float t=(elapsed-delay)/lifetime;
        if(t<0||t>=1)return default;
        float fade=(float)Math.Sin(Math.PI*t);
        if (effect == CharacterEffect.NotFound)
        {
            float scale = Math.Min(1.4f, .69f * Math.Min(width, height) / SymbolSize(width, height));
            float alpha = Math.Min(1f, fade * 2.4f);
            return Fit(width, height, NatureEffectShape.Question, width * .32f,
                -height * .1f + t * height * .25f, scale, 0f, alpha);
        }
        if(effect==CharacterEffect.Saved)return Fit(width,height,NatureEffectShape.Leaf,(index-1)*width*.24f+(float)Math.Sin(t*5+index)*width*.04f,-height*.2f+t*height*.65f,.8f,(float)Math.Sin(t*5+index)*18,fade);
        return Fit(width,height,NatureEffectShape.Star,(index%2==0?-1:1)*(width*.37f+t*width*.05f),-height*.25f+index*height*.12f+t*height*.28f,.65f+fade*.3f,0,fade);
    }
    private static NatureEffectFrame Fit(float width,float height,NatureEffectShape shape,float x,float y,float scale,float angle,float alpha)
    {
        float radius=SymbolSize(width,height)*scale*.71f;
        if(radius*2>width||radius*2>height)return default;
        return new NatureEffectFrame(true,shape,Math.Max(-width/2+radius,Math.Min(width/2-radius,x)),Math.Max(-height/2+radius,Math.Min(height/2-radius,y)),scale,angle,alpha);
    }
}

public sealed class NatureEffectTimeline
{
    private CharacterEffect baseline,burst,loop;
    private float stateTime,loopTime;
    public CharacterEffect Loop=>loop;
    public float Time=>burst==CharacterEffect.None&&baseline==CharacterEffect.None&&loop!=CharacterEffect.None?loopTime:stateTime;
    public CharacterEffect Active=>burst!=CharacterEffect.None?burst:baseline!=CharacterEffect.None?baseline:loop;
    public void SetBase(CharacterEffect effect)
    {
        if(baseline==effect)return;
        baseline=effect;
        if(effect==CharacterEffect.Thinking||effect==CharacterEffect.Listening){burst=CharacterEffect.None;stateTime=0;}
        else if(burst==CharacterEffect.None)stateTime=0;
    }
    public void SetLoop(CharacterEffect effect)
    {
        if(!NatureEffectPolicy.CanLoop(effect))effect=CharacterEffect.None;
        if(loop==effect)return; // Per-frame visibility refresh must not restart the animation.
        loop=effect;loopTime=0;
    }
    public void Play(CharacterEffect effect)
    {if(NatureEffectPolicy.Burst(effect)&&effect!=loop){burst=effect;stateTime=0;}}
    public void Tick(float delta)
    {
        if(float.IsNaN(delta)||float.IsInfinity(delta)||delta<0)return;
        if(loop!=CharacterEffect.None)
        {
            float period=NatureEffectPolicy.LoopPeriod(loop);
            loopTime=(loopTime+delta%period)%period;
        }
        if(burst!=CharacterEffect.None||baseline!=CharacterEffect.None)stateTime+=delta;
        else stateTime=0;
        if(burst!=CharacterEffect.None&&stateTime>=NatureEffectPolicy.Duration(burst)){burst=CharacterEffect.None;stateTime=0;}
    }
    public void Stop(){baseline=burst=loop=CharacterEffect.None;stateTime=loopTime=0;}
}

public sealed class NatureObservationEffects
{
    public static NatureObservationEffects Shared {get;}=new NatureObservationEffects();
    private int owner=-1;
    private bool success,notFound,saved;
    public bool TryPlay(int observation,CharacterEffect effect,bool visible=true)
    {
        if(!visible||observation<0)return false;
        if(owner>=0&&observation<owner)return false;
        if(owner!=observation){owner=observation;success=notFound=saved=false;}
        if(effect==CharacterEffect.Celebrate){if(success)return false;success=true;return true;}
        if(effect==CharacterEffect.NotFound){if(notFound)return false;notFound=true;return true;}
        if(effect==CharacterEffect.Saved){if(saved)return false;saved=true;return !success;}
        return true;
    }
    public void Reset(){owner=-1;success=notFound=saved=false;}
}
