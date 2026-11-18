using System;

using System.Collections.Generic;


public sealed class NatureQuestionGate
{
    private string last = "";
    private float time = -10;
    public bool TrySubmit(string value, bool speech, bool listening, bool pending, float now)
    {
        if (string.IsNullOrWhiteSpace(value) || pending || (listening && !speech)) return false;
        string text = value.Trim();
        if (text == last && now - time < 2f) return false;
        last = text; time = now; return true;
    }
    public void Reset() { last = ""; time = -10; }
    public static bool AcceptSpeech(bool listening, int callback, int session, int currentScreen, int sourceScreen) =>
        listening && callback == session && currentScreen == sourceScreen;
}
