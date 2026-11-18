using System;

// Pure production policies: exercised without starting Unity or Android.
public enum NatureStartupState { Title, Permission, Loader, Camera, Ready, Limited, Error }
public sealed class NatureStartupPolicy
{
    public NatureStartupState State { get; private set; } = NatureStartupState.Title;
    public int Generation { get; private set; }
    public bool Busy => State == NatureStartupState.Permission || State == NatureStartupState.Loader || State == NatureStartupState.Camera;
    public bool HasEntered => State == NatureStartupState.Camera || State == NatureStartupState.Ready || State == NatureStartupState.Limited;
    public int Begin()
    {
        if (Busy || State == NatureStartupState.Ready) return -1;
        State = NatureStartupState.Permission;
        return ++Generation;
    }
    public bool Accept(int id, NatureStartupState expected) => id == Generation && State == expected;
    public bool Permission(int id, bool granted)
    {
        if (!Accept(id, NatureStartupState.Permission)) return false;
        State = granted ? NatureStartupState.Loader : NatureStartupState.Limited;
        return true;
    }
    public bool Loader(int id, bool success)
    {
        if (!Accept(id, NatureStartupState.Loader)) return false;
        State = success ? NatureStartupState.Camera : NatureStartupState.Limited;
        return true;
    }
    public bool Camera(int id, bool success)
    {
        if (!Accept(id, NatureStartupState.Camera)) return false;
        State = success ? NatureStartupState.Ready : NatureStartupState.Limited;
        return true;
    }
    public void Error() { Generation++; State = NatureStartupState.Error; }
    public void Cancel() { Generation++; State = NatureStartupState.Title; }
}

public sealed class NaturePermissionRequest
{
    public int Generation { get; private set; }
    public bool Pending { get; private set; }
    public int Begin() { if (Pending) return -1; Pending = true; return ++Generation; }
    public bool Complete(int id, bool onChat)
    {
        if (!Pending || id != Generation) return false;
        Pending = false;
        return onChat;
    }
    public void Cancel() { Pending = false; Generation++; }
}

public sealed class NatureStartupDeadline
{
    private readonly float limit;
    private float elapsed;
    public NatureStartupDeadline(float seconds) => limit = seconds;
    public bool Tick(float delta, bool paused, bool awaitingUser = false)
    {
        if (!paused && !awaitingUser) elapsed += Math.Max(0, Math.Min(delta, .25f));
        return elapsed >= limit;
    }
}

public readonly struct TitleBox
{
    public readonly float X, Y, Width, Height;
    public TitleBox(float x, float y, float width, float height) { X = x; Y = y; Width = width; Height = height; }
    public float Top => Y + Height;
}
public sealed class TitleLayout
{
    // Centered group scaled uniformly to safe-area size; Y is measured from its bottom.
    public readonly float Scale, CharacterScale;
    public readonly bool Landscape;
    public readonly TitleBox Characters, Title, Subtitle, Button, Status;
    public TitleLayout(float safeWidth, float safeHeight)
    {
        Landscape = safeWidth > safeHeight * 1.15f;
        if (Landscape)
        {
            float rightWidth = safeWidth * .44f, right = safeWidth * .52f;
            Scale = Math.Min(rightWidth / 970f, safeHeight / 700f);
            CharacterScale = Math.Min(safeWidth * .43f / 940, safeHeight * .85f / 720);
            Characters = new TitleBox(safeWidth * .255f - 470 * CharacterScale, (safeHeight - 720 * CharacterScale) / 2, 940 * CharacterScale, 720 * CharacterScale);
            Title = new TitleBox(right, safeHeight * .58f, rightWidth, safeHeight * .22f);
            Subtitle = new TitleBox(right, safeHeight * .44f, rightWidth, safeHeight * .10f);
            Button = new TitleBox(right, safeHeight * .18f, rightWidth, safeHeight * .18f);
            Status = new TitleBox(right, safeHeight * .06f, rightWidth, safeHeight * .09f);
            return;
        }
        Scale = Math.Max(.001f, Math.Min(safeWidth / 1080f, safeHeight / 1560f));
        CharacterScale = Scale;
        float w = 1080 * Scale, h = 1560 * Scale;
        float x = (safeWidth - w) / 2, y = (safeHeight - h) / 2;
        Characters = Box(x, y, 70, 660, 940, 720);
        Title = Box(x, y, 55, 464, 970, 160);
        Subtitle = Box(x, y, 65, 374, 950, 76);
        Button = Box(x, y, 165, 130, 750, 168);
        Status = Box(x, y, 100, 42, 880, 68);
    }
    private TitleBox Box(float x, float y, float left, float bottom, float width, float height) =>
        new TitleBox(x + left * Scale, y + bottom * Scale, width * Scale, height * Scale);
    // Actual image bounds are inside these slots, with room for 1.018 scale / 3-degree rotation / bobbing.
    public static TitleBox Character(int index) => index == 0 ? new TitleBox(285, 38, 370, 620) :
        index == 1 ? new TitleBox(0, 38, 285, 470) : new TitleBox(655, 38, 285, 510);
}
