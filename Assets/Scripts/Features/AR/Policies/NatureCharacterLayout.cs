using System;

using System.Collections.Generic;


public static class NatureCharacterLayout
{
    public static float Scale(float distance, float fov, float safeFraction)
    {
        if (float.IsNaN(distance) || float.IsInfinity(distance) || distance <= 0) return 0;
        if(float.IsNaN(fov)||float.IsInfinity(fov))fov=60;
        if(float.IsNaN(safeFraction)||float.IsInfinity(safeFraction))safeFraction=1;
        fov = Math.Max(20,Math.Min(120,fov)); safeFraction=Math.Max(.1f,Math.Min(1,safeFraction));
        float projected = (float)(2 * distance * Math.Tan(fov*Math.PI/360) * .18 * safeFraction / .15);
        return Math.Min(Math.Max(.05f,Math.Min(.18f,distance*.095f))/.18f,projected);
    }
    public static bool Place(float center,float bottom,float width,float height,float left,float low,float right,float top,out float x,out float y)
    {
        x=center;y=bottom;
        if(width<=0||height<=0||width>right-left||height>top-low)return false;
        x=Math.Max(left+width/2,Math.Min(right-width/2,center));
        y=Math.Max(low,Math.Min(top-height,bottom));return true;
    }
}
