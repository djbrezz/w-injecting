using UnityEngine;

namespace WInjecting.Core;

internal class ConsoleAdmin
{
    public enum State { Unknown, Admin, NotAdmin }

    public State Status { get; private set; } = State.Unknown;
    public bool IsAdmin => Status == State.Admin;
    public string LastResult = "";

    private bool probing;
    private float probeSentAt;
    private float nextProbe = 5f;
    private float fastUntil;

    public void Nudge()
    {
        fastUntil = Time.unscaledTime + 60f;
        nextProbe = Time.unscaledTime + 3f;
    }

    public void Recheck() => nextProbe = 0f;

    public void Tick(bool consoleEnabled)
    {
        if (!consoleEnabled)
        {
            Status = State.Unknown;
            return;
        }

        float now = Time.unscaledTime;
        if (probing && now - probeSentAt > 15f) probing = false;
        if (probing || now < nextProbe) return;

        probing = true;
        probeSentAt = now;
        try
        {

            ConsoleU.Loader.ExecuteCommand("isusing", argsJson: null, target: null, onResult: r =>
                ConsoleBridge.Post(() => Handle(r)));
        }
        catch (Exception)
        {
            probing = false;
            nextProbe = now + 15f;
        }
    }

    private void Handle(string? result)
    {
        probing = false;
        float now = Time.unscaledTime;
        bool fast = now < fastUntil;

        switch (result)
        {
            case null:
            case "denied":
                Status = State.Admin;
                nextProbe = now + 300f;
                break;
            case "not_admin":
                Status = State.NotAdmin;
                nextProbe = now + (fast ? 4f : 30f);
                break;
            default:
                nextProbe = now + (fast ? 4f : 8f);
                break;
        }
    }

    public void Run(string cmd, string? argsJson, string? target)
    {
        LastResult = cmd + ": sending";
        try
        {
            ConsoleU.Loader.ExecuteCommand(cmd, argsJson: argsJson, target: target, onResult: r =>
                ConsoleBridge.Post(() =>
                {
                    LastResult = cmd + ": " + (r ?? "ok");
                    if (r == "not_admin") Recheck();
                }));
        }
        catch (Exception e)
        {
            LastResult = cmd + ": error " + e.Message;
        }
    }

    public static string F(float v) => v.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture);

    public static string Escape(string s)
    {
        System.Text.StringBuilder b = new();
        foreach (char c in s)
        {
            if (c < 32) continue;
            if (c == '\\' || c == '"') b.Append('\\');
            b.Append(c);
        }
        return b.ToString();
    }
}
