using System;

using System.Collections.Generic;


public enum CharacterReaction { None, Appear, Wave, Nod, Celebrate, Encourage, FailShake }

internal readonly struct NatureWorldPose
{
    public readonly float X, Y, Degrees, ScaleX, ScaleY;
    public NatureWorldPose(float x = 0f, float y = 0f, float degrees = 0f, float scaleX = 1f, float scaleY = 1f)
    {
        X = x; Y = y; Degrees = degrees; ScaleX = scaleX; ScaleY = scaleY;
    }
}

/// <summary>One-shot poses and their screen clearance, measured in the world canvas's units.</summary>
internal static class NatureWorldReaction
{
    public const float PortraitWidth = 180f, PortraitHeight = 200f;
    public const float ReservedWidth = 250f, ReservedTop = 252f, ReservedBelow = 12f;
    public static readonly NatureWorldPose Rest = new NatureWorldPose(0f);

    private readonly struct Key
    {
        public readonly float Time;
        public readonly NatureWorldPose Pose;
        public Key(float time, float x = 0f, float y = 0f, float degrees = 0f, float scaleX = 1f, float scaleY = 1f)
        {
            Time = time;
            Pose = new NatureWorldPose(x, y, degrees, scaleX, scaleY);
        }
    }

    private static readonly Key[] Appearance =
    {
        new Key(0f, scaleX: .45f, scaleY: .45f),
        new Key(.27f, scaleX: 1.07f, scaleY: 1.07f),
        new Key(.42f)
    };

    private static readonly Key[] Celebration =
    {
        new Key(0f),
        new Key(.10f, scaleX: 1.08f, scaleY: .91f),
        new Key(.26f, y: 24f, degrees: -4f, scaleX: .94f, scaleY: 1.09f),
        new Key(.44f, scaleX: 1.07f, scaleY: .92f),
        new Key(.61f, y: 17f, degrees: 3f, scaleX: .96f, scaleY: 1.06f),
        new Key(.77f, scaleX: 1.04f, scaleY: .96f),
        new Key(.94f)
    };

    private static readonly Key[] Search =
    {
        new Key(0f),
        new Key(.22f, x: -8f, y: 2f, degrees: 6f),
        new Key(.34f, x: -8f, y: 2f, degrees: 6f),
        new Key(.59f, x: 8f, y: 2f, degrees: -6f),
        new Key(.73f, x: 8f, y: 2f, degrees: -6f),
        new Key(.89f, y: -10f, scaleX: 1.035f, scaleY: .95f),
        new Key(1.08f)
    };

    private static Key[] Keys(CharacterReaction reaction) => reaction switch
    {
        CharacterReaction.Appear => Appearance,
        CharacterReaction.Celebrate => Celebration,
        CharacterReaction.FailShake => Search,
        _ => null
    };

    public static float Duration(CharacterReaction reaction)
    {
        var keys = Keys(reaction);
        return keys != null ? keys[keys.Length - 1].Time : reaction == CharacterReaction.None ? 0f : .85f;
    }

    public static float EffectCue(CharacterReaction reaction) => reaction switch
    {
        CharacterReaction.Celebrate => .34f, // Star emission has a 0.10s lead-in before the first landing.
        CharacterReaction.FailShake => .22f,
        _ => 0f
    };

    public static NatureWorldPose Sample(CharacterReaction reaction, float seconds)
    {
        var keys = Keys(reaction);
        float duration = Duration(reaction);
        if (seconds >= duration || float.IsNaN(seconds)) return Rest;
        seconds = Math.Max(0f, seconds);
        if (keys == null)
        {
            float t = seconds / duration;
            if (reaction == CharacterReaction.Nod)
                return new NatureWorldPose(y: -10f * Math.Abs((float)Math.Sin(t * Math.PI * 2)));
            if (reaction == CharacterReaction.Encourage)
            {
                float scale = 1f + .0525f * (float)Math.Sin(t * Math.PI);
                return new NatureWorldPose(scaleX: scale, scaleY: scale);
            }
            return new NatureWorldPose(degrees: 6f * (float)Math.Sin(t * Math.PI * 4));
        }

        for (int i = 1; i < keys.Length; i++)
        {
            if (seconds > keys[i].Time) continue;
            Key from = keys[i - 1], to = keys[i];
            float t = (seconds - from.Time) / (to.Time - from.Time);
            t = t * t * (3f - 2f * t);
            return new NatureWorldPose(
                Mix(from.Pose.X, to.Pose.X, t), Mix(from.Pose.Y, to.Pose.Y, t),
                Mix(from.Pose.Degrees, to.Pose.Degrees, t),
                Mix(from.Pose.ScaleX, to.Pose.ScaleX, t), Mix(from.Pose.ScaleY, to.Pose.ScaleY, t));
        }
        return Rest;
    }

    private static float Mix(float a, float b, float t) => a + (b - a) * t;
}
