using System;

using System.Collections.Generic;

public enum NatureScreen { MainExplore = 0, Dictionary = 1, Profile = 2, Chat = 3, Detail = 4, Title = 5 }

public sealed class NatureNavigation
{
    private readonly Stack<NatureScreen> history = new Stack<NatureScreen>();
    public NatureScreen Current { get; private set; } = NatureScreen.Title;
    public void Root(NatureScreen screen) { history.Clear(); Current = screen; }
    public void Open(NatureScreen screen) { if (Current == NatureScreen.Title || screen == Current) return; history.Push(Current); Current = screen; }
    public void Back() { if (Current != NatureScreen.Title) Current = history.Count > 0 ? history.Pop() : NatureScreen.MainExplore; }
    public static bool IsChild(NatureScreen screen) => screen == NatureScreen.Chat || screen == NatureScreen.Detail;
}
