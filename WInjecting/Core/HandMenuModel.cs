using UnityEngine;

namespace WInjecting.Core;

internal enum HmKind { Toggle, Number, Choice, Action, Link, Info }

internal sealed class HmItem
{
    public HmKind Kind;
    public string Label = "";
    public Func<string>? LabelFn;
    public Func<bool>? GetBool;
    public Action<bool>? SetBool;
    public Func<float>? GetNum;
    public Action<float>? SetNum;
    public float Min, Max, Step;
    public int Decimals = 2;
    public string[] Names = Array.Empty<string>();
    public Func<int>? GetIdx;
    public Action<int>? SetIdx;
    public Action? Run;
    public Func<List<HmItem>>? Children;
    public bool Volatile;
    public Func<bool>? Visible;
    public bool Notify = true;

    public string Text => LabelFn != null ? LabelFn() : Label;

    public HmItem When(Func<bool> visible)
    {
        Visible = visible;
        return this;
    }

    public static HmItem Toggle(string label, Func<bool> get, Action<bool> set, Func<List<HmItem>>? sub = null, bool notify = true) =>
        new HmItem { Kind = HmKind.Toggle, Label = label, GetBool = get, SetBool = set, Children = sub, Notify = notify };

    public static HmItem Num(string label, Func<float> get, Action<float> set, float min, float max, string format = "F2", float step = 0f)
    {
        int dec = 2;
        if (format.Length > 1 && int.TryParse(format.Substring(1), out int d)) dec = d;
        if (step <= 0f) step = NiceStep(min, max, dec);
        return new HmItem { Kind = HmKind.Number, Label = label, GetNum = get, SetNum = set, Min = min, Max = max, Step = step, Decimals = dec };
    }

    public static HmItem Int(string label, Func<int> get, Action<int> set, int min, int max) =>
        new HmItem
        {
            Kind = HmKind.Number, Label = label, GetNum = () => get(), SetNum = v => set(Mathf.RoundToInt(v)),
            Min = min, Max = max, Step = 1f, Decimals = 0
        };

    public static HmItem Pick(string label, string[] names, Func<int> get, Action<int> set) =>
        new HmItem { Kind = HmKind.Choice, Label = label, Names = names, GetIdx = get, SetIdx = set };

    public static HmItem Do(string label, Action run, Func<string>? labelFn = null) =>
        new HmItem { Kind = HmKind.Action, Label = label, LabelFn = labelFn, Run = run };

    public static HmItem Info(string label, Func<string> value) =>
        new HmItem { Kind = HmKind.Info, Label = label, LabelFn = value };

    public static HmItem Open(string label, Func<List<HmItem>> children, bool isVolatile = false) =>
        new HmItem { Kind = HmKind.Link, Label = label, Children = children, Volatile = isVolatile };

    private static float NiceStep(float min, float max, int dec)
    {
        float raw = (max - min) / 20f;
        float floor = Mathf.Pow(10f, -dec);
        if (raw <= floor) return floor;
        float mag = Mathf.Pow(10f, Mathf.Floor(Mathf.Log10(raw)));
        float n = raw / mag;
        float nice = n < 1.5f ? 1f : n < 3.5f ? 2f : n < 7.5f ? 5f : 10f;
        return Mathf.Max(nice * mag, floor);
    }
}

internal sealed class HmTab
{
    public string Name = "";
    public Func<List<HmItem>> Build = null!;
    public Func<bool>? Visible;
}

internal sealed class HmTheme
{
    public Color Panel = new Color(0.08f, 0.08f, 0.1f, 1f);
    public Color Card = new Color(0.12f, 0.12f, 0.15f, 1f);
    public Color Button = new Color(0.18f, 0.18f, 0.22f, 1f);
    public Color Hover = new Color(0.25f, 0.25f, 0.31f, 1f);
    public Color Track = new Color(0.2f, 0.2f, 0.25f, 1f);
    public Color Accent = new Color(0f, 0.6f, 1f, 1f);
    public Color Alt = new Color(0f, 0.6f, 1f, 1f);
}
