using System.Globalization;
using UnityEngine;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal sealed class HandMenu
{
    public static readonly string[] ButtonNames = { "Y", "X", "L stick", "R stick", "B", "A" };
    public static readonly string[] SideNames = { "Left hand", "Right hand" };

    private const float W = 0.30f;
    private const float H = 0.405f;
    private const int PerPage = 7;
    private const float RowW = 0.27f;
    private const float RowH = 0.031f;
    private const float FirstRowY = 0.1035f;
    private const float RowPitch = 0.0365f;
    private const float Depth = 0.01f;
    private const float FrontZ = -0.0075f;
    private const float TextZ = -0.0133f;
    private const float Pad = 0.009f;
    private const float PressCooldown = 0.2f;

    private static readonly Quaternion FaceRot = Quaternion.LookRotation(Vector3.left, Vector3.forward);
    private static readonly string[] Formats = { "F0", "F1", "F2", "F3", "F4", "F5", "F6" };
    private static readonly Color TextLight = new Color(0.95f, 0.96f, 0.98f, 1f);
    private static readonly Color TextDim = new Color(0.58f, 0.62f, 0.7f, 1f);
    private static readonly Color TextDark = new Color(0.04f, 0.04f, 0.06f, 1f);
    private static readonly Color Danger = new Color(0.8f, 0.17f, 0.2f, 1f);
    private static readonly Color DangerDark = new Color(0.46f, 0.12f, 0.15f, 1f);

    private sealed class Txt
    {
        public TextMesh Tm = null!;
        public string Last = "\u0001";
        public float LastMax = -1f;
        public float Base;
    }

    private sealed class El
    {
        public GameObject Go = null!;
        public MeshFilter Mf = null!;
        public Material? Mat;
        public Txt? Text;
        public float Cx, Cy, Hw, Hh, Hz, Zc, Radius;
        public bool Active = true;
        public bool Interactive;
        public bool Repeat;
        public Action? Press;
        public Color Idle, Shown;
        public float FlashUntil;
    }

    private sealed class Slot
    {
        public float Y;
        public HmItem? Item;
        public float LabelMax;
        public float RightMax;
        public El Main = null!, Aux = null!, Minus = null!, Plus = null!, Value = null!;
        public Txt Label = null!, Right = null!;
    }

    private sealed class Page
    {
        public string Title = "";
        public Func<List<HmItem>> Build = null!;
        public List<HmItem>? Items;
        public int Index;
        public bool Volatile;
    }

    private readonly List<HmTab> tabs;
    private readonly HmTheme theme;
    private readonly Func<string> title;
    private readonly Func<bool> typing;
    private readonly Func<bool> ready;
    private readonly Action disconnect;
    private readonly Action allOff;

    private readonly List<El> els = new();
    private readonly List<Page> nav = new();
    private readonly List<HmItem> visible = new();
    private readonly Dictionary<long, Mesh> meshCache = new();
    private readonly Slot[] slots = new Slot[PerPage];

    private GameObject? root;
    private GameObject? textRoot;
    private GameObject? dot;
    private Material? dotMat;
    private Font? font;
    private bool built;
    private bool failed;
    private bool open;
    private bool prevBtn;
    private bool hasPrev;
    private int pageCount = 1;
    private float openAnim;
    private float curScale = 1f;
    private float nextRefresh;
    private float nextPress;
    private float openedAt;
    private float nextRepeat;
    private float dotShrink = 1f;
    private Vector3 prevLocal;
    private El? touching;
    private El? held;

    private El frame = null!, panel = null!, header = null!, allOffEl = null!, disconnectEl = null!, homeEl = null!, backEl = null!, prevEl = null!, nextEl = null!;
    private Txt titleText = null!, crumbText = null!, footerText = null!;

    public HandMenu(List<HmTab> tabs, HmTheme theme, Func<string> title, Func<bool> typing, Func<bool> ready, Action disconnect, Action allOff)
    {
        this.tabs = tabs;
        this.theme = theme;
        this.title = title;
        this.typing = typing;
        this.ready = ready;
        this.disconnect = disconnect;
        this.allOff = allOff;
    }

    private static Color Solid(Color c) => new Color(c.r, c.g, c.b, 1f);

    public void Tick()
    {
        if (failed) return;
        try
        {
            TickInner();
        }
        catch (Exception e)
        {
            failed = true;
            Debug.Log("[w injecting] hand menu stopped: " + e);
            Dispose();
        }
    }

    public void Dispose()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        if (dot != null) UnityEngine.Object.Destroy(dot);
        root = null;
        dot = null;
        built = false;
    }

    private void TickInner()
    {
        GorillaTagger? tagger = GorillaTagger.Instance;
        if (!Cfg.HandMenuEnabled.Value || !ready() || tagger == null)
        {
            Hide();
            return;
        }

        if (!built) Build();

        bool btn = ButtonHeld(Cfg.HandMenuButton.Value);
        if (Cfg.HandMenuHold.Value)
        {
            if (btn != open) SetOpen(btn);
        }
        else if (btn && !prevBtn) SetOpen(!open);
        prevBtn = btn;

        if (!open)
        {
            Hide();
            return;
        }

        bool menuLeft = Cfg.HandMenuSide.Value == 0;
        Transform? menuHand = menuLeft ? tagger.leftHandTransform : tagger.rightHandTransform;
        Transform? pokeHand = menuLeft ? tagger.rightHandTransform : tagger.leftHandTransform;
        if (menuHand == null || pokeHand == null || root == null || dot == null || textRoot == null)
        {
            Hide();
            return;
        }

        if (!root.activeSelf) root.SetActive(true);
        if (!dot.activeSelf) dot.SetActive(true);

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        openAnim = Mathf.MoveTowards(openAnim, 1f, dt * 10f);
        float ease = 1f - (1f - openAnim) * (1f - openAnim);
        curScale = Cfg.HandMenuScale.Value * Mathf.Lerp(0.85f, 1f, ease);

        Quaternion flip = menuLeft ? Quaternion.identity : Quaternion.Euler(0f, 0f, 180f);
        Quaternion frameRot = menuHand.rotation * flip;
        Vector3 offset = new Vector3(Cfg.HandMenuFwd.Value, -Cfg.HandMenuSideOff.Value, Cfg.HandMenuUp.Value);
        Transform rt = root.transform;
        rt.SetPositionAndRotation(
            menuHand.position + frameRot * offset,
            frameRot * FaceRot * Quaternion.Euler(Cfg.HandMenuTilt.Value, 0f, 0f));
        rt.localScale = Vector3.one * curScale;

        Camera? cam = Camera.main;
        if (cam != null)
        {
            bool facing = rt.InverseTransformPoint(cam.transform.position).z < 0f;
            if (textRoot.activeSelf != facing) textRoot.SetActive(facing);
        }

        Vector3 dotWorld = pokeHand.TransformPoint(new Vector3(Cfg.DotX.Value, Cfg.DotY.Value, Cfg.DotZ.Value));
        dot.transform.position = dotWorld;

        if (Time.unscaledTime >= nextRefresh)
        {
            nextRefresh = Time.unscaledTime + 0.2f;
            Refresh();
        }

        Interact(rt.InverseTransformPoint(dotWorld));
        UpdateStatic();
        UpdateSlots();
        UpdateColors(dt);
        UpdateDot(dt);
    }

    private void Hide()
    {
        if (root != null && root.activeSelf) root.SetActive(false);
        if (dot != null && dot.activeSelf) dot.SetActive(false);
        touching = null;
        held = null;
        hasPrev = false;
    }

    private void SetOpen(bool value)
    {
        open = value;
        openAnim = 0f;
        openedAt = Time.unscaledTime;
        hasPrev = false;
        touching = null;
        held = null;
        Sfx.Play(open ? Snd.Open : Snd.Close);
        if (open) Refresh();
    }

    private static bool ButtonHeld(int i)
    {
        switch (i)
        {
            case 1: return InputLib.LeftX;
            case 2: return InputLib.LeftJoystickClick;
            case 3: return InputLib.RightJoystickClick;
            case 4: return InputLib.RightB;
            case 5: return InputLib.RightA;
            default: return InputLib.LeftY;
        }
    }

    private Page Cur => nav[nav.Count - 1];

    private List<HmItem> RootItems()
    {
        List<HmItem> list = new List<HmItem>();
        foreach (HmTab t in tabs)
        {
            HmItem it = HmItem.Open(t.Name, t.Build);
            if (t.Visible != null) it.Visible = t.Visible;
            list.Add(it);
        }
        return list;
    }

    private void Push(HmItem item)
    {
        nav.Add(new Page { Title = item.Text, Build = item.Children!, Volatile = item.Volatile });
        Refresh();
    }

    private void Pop()
    {
        if (nav.Count > 1) nav.RemoveAt(nav.Count - 1);
        Refresh();
    }

    private void GoHome()
    {
        if (nav.Count > 1) nav.RemoveRange(1, nav.Count - 1);
        Refresh();
    }

    private void FlipPage(int dir)
    {
        Page p = Cur;
        p.Index = ((p.Index + dir) % pageCount + pageCount) % pageCount;
        Refresh();
    }

    private void Refresh()
    {
        if (nav.Count == 0) return;
        Page p = Cur;
        if (p.Items == null) p.Items = p.Build();

        visible.Clear();
        foreach (HmItem it in p.Items)
        {
            if (it.Visible == null || it.Visible()) visible.Add(it);
        }

        pageCount = Mathf.Max(1, Mathf.CeilToInt(visible.Count / (float)PerPage));
        p.Index = Mathf.Clamp(p.Index, 0, pageCount - 1);

        for (int i = 0; i < PerPage; i++)
        {
            int idx = p.Index * PerPage + i;
            Slot s = slots[i];
            HmItem? item = idx < visible.Count ? visible[idx] : null;
            if (s.Item != item || item == null) ConfigureSlot(s, item);
        }

        bool sub = nav.Count > 1;
        homeEl.Interactive = sub;
        backEl.Interactive = sub;
        bool pages = pageCount > 1;
        prevEl.Interactive = pages;
        nextEl.Interactive = pages;
    }

    private void LeftLabel(Slot s, float x, float maxWidth)
    {
        SetAnchor(s.Label.Tm, TextAnchor.MiddleLeft);
        s.Label.Tm.transform.localPosition = new Vector3(x, s.Y, TextZ);
        s.Label.LastMax = -1f;
        s.LabelMax = maxWidth;
        Show(s.Label.Tm, true);
    }

    private void RightText(Slot s, float x, float maxWidth)
    {
        SetAnchor(s.Right.Tm, TextAnchor.MiddleRight);
        s.Right.Tm.transform.localPosition = new Vector3(x, s.Y, TextZ);
        s.Right.LastMax = -1f;
        s.RightMax = maxWidth;
        Show(s.Right.Tm, true);
    }

    private void ConfigureSlot(Slot s, HmItem? it)
    {
        El[] parts = { s.Main, s.Aux, s.Minus, s.Plus, s.Value };
        foreach (El e in parts)
        {
            e.Interactive = false;
            e.Press = null;
            e.Repeat = false;
            Show(e, false);
        }
        Show(s.Label.Tm, false);
        Show(s.Right.Tm, false);
        s.Item = it;
        if (it == null) return;

        HmItem item = it;
        switch (item.Kind)
        {
            case HmKind.Toggle:
            {
                bool sub = item.Children != null;
                float w = sub ? 0.231f : RowW;
                float cx = sub ? -0.0195f : 0f;
                Size(s.Main, cx, s.Y, w, RowH);
                Show(s.Main, true);
                s.Main.Interactive = true;
                s.Main.Press = () => ToggleItem(item);
                LeftLabel(s, cx - w / 2f + Pad, w - 2f * Pad);
                if (sub)
                {
                    Place(s.Aux, 0.117f, s.Y);
                    Show(s.Aux, true);
                    s.Aux.Interactive = true;
                    s.Aux.Press = () => Push(item);
                }
                break;
            }
            case HmKind.Number:
            {
                Place(s.Minus, -0.1185f, s.Y);
                Place(s.Plus, 0.1185f, s.Y);
                Place(s.Value, 0f, s.Y);
                Show(s.Minus, true);
                Show(s.Plus, true);
                Show(s.Value, true);
                s.Minus.Interactive = true;
                s.Plus.Interactive = true;
                s.Minus.Repeat = true;
                s.Plus.Repeat = true;
                s.Minus.Press = () => StepNum(item, -1);
                s.Plus.Press = () => StepNum(item, 1);
                LeftLabel(s, -0.099f + Pad, 0.12f);
                RightText(s, 0.099f - Pad, 0.06f);
                break;
            }
            case HmKind.Choice:
            {
                Size(s.Main, 0f, s.Y, RowW, RowH);
                Show(s.Main, true);
                s.Main.Interactive = true;
                s.Main.Press = () => CycleItem(item);
                LeftLabel(s, -RowW / 2f + Pad, 0.14f);
                RightText(s, RowW / 2f - Pad, 0.095f);
                break;
            }
            case HmKind.Link:
            {
                Size(s.Main, 0f, s.Y, RowW, RowH);
                Show(s.Main, true);
                s.Main.Interactive = true;
                s.Main.Press = () => Push(item);
                LeftLabel(s, -RowW / 2f + Pad, 0.2f);
                RightText(s, RowW / 2f - Pad, 0.02f);
                break;
            }
            case HmKind.Info:
            {
                Size(s.Main, 0f, s.Y, RowW, RowH);
                Show(s.Main, true);
                LeftLabel(s, -RowW / 2f + Pad, 0.1f);
                RightText(s, RowW / 2f - Pad, 0.14f);
                break;
            }
            default:
            {
                Size(s.Main, 0f, s.Y, RowW, RowH);
                Show(s.Main, true);
                s.Main.Interactive = true;
                s.Main.Press = () => item.Run?.Invoke();
                SetAnchor(s.Label.Tm, TextAnchor.MiddleCenter);
                s.Label.Tm.transform.localPosition = new Vector3(0f, s.Y, TextZ);
                s.Label.LastMax = -1f;
                s.LabelMax = RowW - 2f * Pad;
                Show(s.Label.Tm, true);
                break;
            }
        }
    }

    private void ToggleItem(HmItem it)
    {
        bool next = !it.GetBool!();
        it.SetBool!(next);
        if (it.Notify) OnScreenNotify.SendIT(it.Label + (next ? " on" : " off"));
    }

    private void CycleItem(HmItem it)
    {
        int n = it.Names.Length;
        if (n == 0) return;
        it.SetIdx!((it.GetIdx!() + 1) % n);
    }

    private void StepNum(HmItem it, int dir)
    {
        float v = it.GetNum!();
        v = Mathf.Clamp(v + dir * it.Step, it.Min, it.Max);
        v = (float)Math.Round((double)v, Mathf.Clamp(it.Decimals, 0, 6));
        it.SetNum!(Mathf.Clamp(v, it.Min, it.Max));
    }

    private static bool SegmentHitsBox(Vector3 a, Vector3 b, Vector3 center, Vector3 half)
    {
        Vector3 d = b - a;
        float t0 = 0f;
        float t1 = 1f;
        for (int i = 0; i < 3; i++)
        {
            float ai = a[i] - center[i];
            float di = d[i];
            float hi = half[i];
            if (Mathf.Abs(di) < 0.00000001f)
            {
                if (Mathf.Abs(ai) > hi) return false;
                continue;
            }
            float inv = 1f / di;
            float ta = (-hi - ai) * inv;
            float tb = (hi - ai) * inv;
            if (ta > tb)
            {
                float tmp = ta;
                ta = tb;
                tb = tmp;
            }
            t0 = Mathf.Max(t0, ta);
            t1 = Mathf.Min(t1, tb);
            if (t0 > t1) return false;
        }
        return true;
    }

    private static bool PointInBox(Vector3 p, Vector3 center, Vector3 half) =>
        Mathf.Abs(p.x - center.x) <= half.x && Mathf.Abs(p.y - center.y) <= half.y && Mathf.Abs(p.z - center.z) <= half.z;

    private void Interact(Vector3 local)
    {
        float r = Cfg.DotSize.Value * 0.5f / Mathf.Max(curScale, 0.01f);
        Vector3 start = hasPrev ? prevLocal : local;
        float now = Time.unscaledTime;
        bool canPress = now >= nextPress && now - openedAt > 0.25f;

        El? inside = null;
        El? entered = null;
        float insideBest = float.MaxValue;
        float enteredBest = float.MaxValue;
        foreach (El e in els)
        {
            if (!e.Interactive || !e.Active) continue;
            Vector3 center = new Vector3(e.Cx, e.Cy, e.Zc);
            Vector3 half = new Vector3(e.Hw + r, e.Hh + r, e.Hz + r);
            float depth = Mathf.Max(Mathf.Abs(local.x - e.Cx) / e.Hw, Mathf.Abs(local.y - e.Cy) / e.Hh);
            if (PointInBox(local, center, half) && depth < insideBest)
            {
                inside = e;
                insideBest = depth;
            }
            if (depth < enteredBest && SegmentHitsBox(start, local, center, half) && !PointInBox(start, center, half))
            {
                entered = e;
                enteredBest = depth;
            }
        }

        touching = inside;
        if (inside == null || inside != held) held = null;

        if (entered != null && canPress)
        {
            nextPress = now + PressCooldown;
            held = entered;
            nextRepeat = now + 0.5f;
            Fire(entered);
        }
        else if (held != null && held == inside && held.Repeat && now >= nextRepeat)
        {
            nextRepeat = now + 0.1f;
            Fire(held);
        }

        prevLocal = local;
        hasPrev = true;
    }

    private void Fire(El e)
    {
        e.FlashUntil = Time.unscaledTime + 0.15f;
        e.Press?.Invoke();
        Click();
        if (nav.Count > 0 && Cur.Volatile) Cur.Items = null;
        Refresh();
    }

    private void Click()
    {
        GorillaTagger? t = GorillaTagger.Instance;
        if (t == null) return;
        bool pokeLeft = Cfg.HandMenuSide.Value == 1;
        t.StartVibration(pokeLeft, t.tagHapticStrength / 2f, t.tagHapticDuration / 2f);
        if (t.offlineVRRig != null) t.offlineVRRig.PlayHandTapLocal(8, pokeLeft, 0.4f);
    }

    private Color OnText(Color bg)
    {
        float lum = bg.r * 0.299f + bg.g * 0.587f + bg.b * 0.114f;
        return lum > 0.6f ? TextDark : TextLight;
    }

    private void UpdateStatic()
    {
        Color accent = Solid(theme.Accent);
        Color panelC = Solid(theme.Panel);
        Color card = Solid(theme.Card);
        Color button = Solid(theme.Button);

        frame.Idle = accent;
        panel.Idle = panelC;
        header.Idle = card;

        string t = title();
        if (typing()) t += "_";
        SetText(titleText, t, 0.15f, accent);

        allOffEl.Idle = Danger;
        disconnectEl.Idle = DangerDark;
        SetText(allOffEl.Text!, "All off", 0.12f, TextLight);
        SetText(disconnectEl.Text!, "Disconnect", 0.12f, TextLight);

        bool sub = nav.Count > 1;
        string crumb = Cur.Title;
        if (sub) crumb = nav[nav.Count - 2].Title + " > " + crumb;
        SetText(crumbText, crumb, 0.1f, TextDim);

        homeEl.Idle = sub ? button : card;
        backEl.Idle = homeEl.Idle;
        SetText(homeEl.Text!, "Home", 0.12f, sub ? TextLight : TextDim);
        SetText(backEl.Text!, "Back", 0.12f, sub ? TextLight : TextDim);

        bool pages = pageCount > 1;
        prevEl.Idle = pages ? button : card;
        nextEl.Idle = prevEl.Idle;
        SetText(prevEl.Text!, "<", 0.05f, pages ? TextLight : TextDim);
        SetText(nextEl.Text!, ">", 0.05f, pages ? TextLight : TextDim);

        SetText(footerText, "Page " + (Cur.Index + 1) + " of " + pageCount, 0.2f, TextDim);
    }

    private void UpdateSlots()
    {
        Color accent = Solid(theme.Accent);
        Color button = Solid(theme.Button);
        Color card = Solid(theme.Card);
        Color accentSoft = Color.Lerp(accent, Color.white, 0.25f);

        foreach (Slot s in slots)
        {
            HmItem? it = s.Item;
            if (it == null) continue;

            switch (it.Kind)
            {
                case HmKind.Toggle:
                {
                    bool on = it.GetBool!();
                    s.Main.Idle = on ? accent : button;
                    SetText(s.Label, it.Text, s.LabelMax, on ? OnText(accent) : TextLight);
                    if (it.Children != null)
                    {
                        s.Aux.Idle = button;
                        SetText(s.Aux.Text!, ">", 0.03f, TextLight);
                    }
                    break;
                }
                case HmKind.Number:
                {
                    s.Minus.Idle = button;
                    s.Plus.Idle = button;
                    s.Value.Idle = card;
                    SetText(s.Label, it.Text, s.LabelMax, TextLight);
                    SetText(s.Right, it.GetNum!().ToString(Formats[Mathf.Clamp(it.Decimals, 0, 6)], CultureInfo.InvariantCulture), s.RightMax, accentSoft);
                    SetText(s.Minus.Text!, "-", 0.03f, TextLight);
                    SetText(s.Plus.Text!, "+", 0.03f, TextLight);
                    break;
                }
                case HmKind.Choice:
                {
                    s.Main.Idle = button;
                    int idx = Mathf.Clamp(it.GetIdx!(), 0, Mathf.Max(0, it.Names.Length - 1));
                    SetText(s.Label, it.Text, s.LabelMax, TextLight);
                    SetText(s.Right, it.Names.Length > 0 ? it.Names[idx] : "-", s.RightMax, accentSoft);
                    break;
                }
                case HmKind.Link:
                {
                    s.Main.Idle = button;
                    SetText(s.Label, it.Text, s.LabelMax, TextLight);
                    SetText(s.Right, ">", s.RightMax, TextDim);
                    break;
                }
                case HmKind.Info:
                {
                    s.Main.Idle = card;
                    SetText(s.Label, it.Label, s.LabelMax, TextDim);
                    SetText(s.Right, it.Text, s.RightMax, TextLight);
                    break;
                }
                default:
                {
                    s.Main.Idle = Color.Lerp(button, accent, 0.4f);
                    SetText(s.Label, it.Text, s.LabelMax, TextLight);
                    break;
                }
            }
        }
    }

    private void UpdateColors(float dt)
    {
        float now = Time.unscaledTime;
        float k = 1f - Mathf.Exp(-22f * dt);
        Color accent = Solid(theme.Accent);
        foreach (El e in els)
        {
            if (!e.Active || e.Mat == null) continue;
            Color target = e.Idle;
            if (e.Interactive && e == touching) target = Color.Lerp(e.Idle, Color.white, 0.2f);
            if (now < e.FlashUntil) target = Color.Lerp(e.Idle, accent, 0.6f);
            e.Shown = Color.Lerp(e.Shown, target, k);
            if (e.Mat.color != e.Shown) e.Mat.color = e.Shown;
        }
    }

    private void UpdateDot(float dt)
    {
        float goal = touching != null ? 0.75f : 1f;
        dotShrink = Mathf.MoveTowards(dotShrink, goal, dt * 6f);
        dot!.transform.localScale = Vector3.one * (Cfg.DotSize.Value * dotShrink);
        Color a = Solid(theme.Accent);
        Color c = touching != null ? Color.Lerp(a, Color.white, 0.5f) : a;
        if (dotMat != null && dotMat.color != c) dotMat.color = c;
    }

    private void Build()
    {
        built = true;
        font = LoadFont();
        root = new GameObject("WInjecting_HandMenu");
        UnityEngine.Object.DontDestroyOnLoad(root);
        textRoot = new GameObject("text");
        textRoot.transform.SetParent(root.transform, false);
        els.Clear();
        nav.Clear();

        Color panelC = Solid(theme.Panel);
        Color card = Solid(theme.Card);
        Color button = Solid(theme.Button);
        Color accent = Solid(theme.Accent);

        frame = Box("frame", 0f, 0f, W + 0.006f, H + 0.006f, 0.004f, 0.0035f, 0.0185f, accent, false, null, 0f);
        panel = Box("panel", 0f, 0f, W, H, Depth, 0f, 0.0155f, panelC, false, null, 0f);
        header = Box("header", 0f, 0.1775f, RowW, 0.04f, 0.006f, -0.008f, 0.009f, card, false, null, 0f);

        titleText = NewText("title", TextAnchor.MiddleLeft, 0.0034f);
        titleText.Tm.transform.localPosition = new Vector3(-RowW / 2f + Pad, 0.1775f, -0.0122f);
        crumbText = NewText("crumb", TextAnchor.MiddleRight, 0.0017f);
        crumbText.Tm.transform.localPosition = new Vector3(RowW / 2f - Pad, 0.1775f, -0.0122f);

        allOffEl = Box("alloff", -0.0695f, 0.1385f, 0.131f, 0.028f, Depth, FrontZ, 0.007f, Danger, true, "All off", 0.0022f);
        allOffEl.Press = () => allOff();
        disconnectEl = Box("disconnect", 0.0695f, 0.1385f, 0.131f, 0.028f, Depth, FrontZ, 0.007f, DangerDark, true, "Disconnect", 0.0022f);
        disconnectEl.Press = () => disconnect();

        for (int i = 0; i < PerPage; i++)
        {
            float y = FirstRowY - i * RowPitch;
            Slot s = new Slot { Y = y };
            s.Main = Box("row" + i, 0f, y, RowW, RowH, Depth, FrontZ, 0.007f, button, false, null, 0f);
            s.Aux = Box("aux" + i, 0.117f, y, 0.036f, RowH, Depth, FrontZ, 0.007f, button, false, ">", 0.0026f);
            s.Minus = Box("minus" + i, -0.1185f, y, 0.033f, RowH, Depth, FrontZ, 0.007f, button, false, "-", 0.0032f);
            s.Plus = Box("plus" + i, 0.1185f, y, 0.033f, RowH, Depth, FrontZ, 0.007f, button, false, "+", 0.0032f);
            s.Value = Box("value" + i, 0f, y, 0.198f, RowH, Depth, FrontZ, 0.007f, card, false, null, 0f);
            s.Label = NewText("label" + i, TextAnchor.MiddleLeft, 0.0023f);
            s.Right = NewText("right" + i, TextAnchor.MiddleRight, 0.0023f);
            slots[i] = s;
            ConfigureSlot(s, null);
        }

        homeEl = Box("home", -0.0695f, -0.1505f, 0.131f, 0.028f, Depth, FrontZ, 0.007f, button, true, "Home", 0.0022f);
        homeEl.Press = () => GoHome();
        backEl = Box("back", 0.0695f, -0.1505f, 0.131f, 0.028f, Depth, FrontZ, 0.007f, button, true, "Back", 0.0022f);
        backEl.Press = () => Pop();

        footerText = NewText("footer", TextAnchor.MiddleCenter, 0.0016f);
        footerText.Tm.transform.localPosition = new Vector3(0f, -0.1865f, -0.0065f);

        prevEl = Box("prev", -0.1945f, -0.006f, 0.058f, 0.25f, Depth, FrontZ, 0.012f, button, true, "<", 0.0062f);
        prevEl.Press = () => FlipPage(-1);
        nextEl = Box("next", 0.1945f, -0.006f, 0.058f, 0.25f, Depth, FrontZ, 0.012f, button, true, ">", 0.0062f);
        nextEl.Press = () => FlipPage(1);

        dot = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dot.name = "WInjecting_HandMenuDot";
        Collider? col = dot.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.Destroy(col);
        UnityEngine.Object.DontDestroyOnLoad(dot);
        Renderer dr = dot.GetComponent<Renderer>();
        dr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        dr.receiveShadows = false;
        dotMat = Gfx.SolidMaterial(accent) ?? Gfx.DepthMaterial(accent) ?? Gfx.Material(accent);
        dotMat.renderQueue = 4000;
        dr.sharedMaterial = dotMat;

        root.SetActive(false);
        dot.SetActive(false);

        nav.Add(new Page { Title = "Menu", Build = RootItems });
        Refresh();
    }

    private El Box(string name, float cx, float cy, float w, float h, float depth, float zc, float radius, Color color, bool interactive, string? text, float charSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(root!.transform, false);
        go.transform.localPosition = new Vector3(cx, cy, zc);
        MeshFilter mf = go.AddComponent<MeshFilter>();
        mf.sharedMesh = RoundedMesh(w, h, depth, radius);
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        Material m = Gfx.SolidMaterial(color) ?? Gfx.DepthMaterial(color) ?? Gfx.Material(color);
        mr.sharedMaterial = m;

        El e = new El
        {
            Go = go, Mf = mf, Mat = m, Cx = cx, Cy = cy, Hw = w / 2f, Hh = h / 2f, Hz = depth / 2f, Zc = zc, Radius = radius,
            Interactive = interactive, Idle = color, Shown = color
        };
        if (text != null)
        {
            e.Text = NewText(name + "_t", TextAnchor.MiddleCenter, charSize);
            e.Text.Tm.transform.localPosition = new Vector3(cx, cy, zc - depth / 2f - 0.0008f);
            e.Text.Tm.text = text;
            e.Text.Last = text;
        }
        els.Add(e);
        return e;
    }

    private Mesh RoundedMesh(float w, float h, float depth, float radius)
    {
        long key = ((long)Mathf.RoundToInt(w * 10000f) << 42)
                 | ((long)Mathf.RoundToInt(h * 10000f) << 28)
                 | ((long)Mathf.RoundToInt(depth * 10000f) << 14)
                 | (long)Mathf.RoundToInt(radius * 10000f);
        if (meshCache.TryGetValue(key, out Mesh? cached) && cached != null) return cached;

        float r = Mathf.Clamp(radius, 0.0005f, Mathf.Min(w, h) * 0.5f - 0.0005f);
        const int seg = 5;
        Vector2[] centers =
        {
            new Vector2(w / 2f - r, h / 2f - r),
            new Vector2(-(w / 2f - r), h / 2f - r),
            new Vector2(-(w / 2f - r), -(h / 2f - r)),
            new Vector2(w / 2f - r, -(h / 2f - r)),
        };
        int n = 4 * (seg + 1);
        Vector2[] ring = new Vector2[n];
        Vector2[] outward = new Vector2[n];
        for (int c = 0; c < 4; c++)
        {
            for (int i = 0; i <= seg; i++)
            {
                float a = (c * 90f + 90f * i / seg) * Mathf.Deg2Rad;
                Vector2 dir = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                int k = c * (seg + 1) + i;
                ring[k] = centers[c] + dir * r;
                outward[k] = dir;
            }
        }

        float zf = -depth / 2f;
        float zb = depth / 2f;
        List<Vector3> verts = new List<Vector3>();
        List<Vector3> norms = new List<Vector3>();
        List<int> tris = new List<int>();

        int fc = verts.Count;
        verts.Add(new Vector3(0f, 0f, zf));
        norms.Add(Vector3.back);
        for (int k = 0; k < n; k++)
        {
            verts.Add(new Vector3(ring[k].x, ring[k].y, zf));
            norms.Add(Vector3.back);
        }
        for (int k = 0; k < n; k++)
        {
            int a = fc + 1 + k;
            int b = fc + 1 + (k + 1) % n;
            tris.Add(fc); tris.Add(a); tris.Add(b);
            tris.Add(fc); tris.Add(b); tris.Add(a);
        }

        int bc = verts.Count;
        verts.Add(new Vector3(0f, 0f, zb));
        norms.Add(Vector3.forward);
        for (int k = 0; k < n; k++)
        {
            verts.Add(new Vector3(ring[k].x, ring[k].y, zb));
            norms.Add(Vector3.forward);
        }
        for (int k = 0; k < n; k++)
        {
            int a = bc + 1 + k;
            int b = bc + 1 + (k + 1) % n;
            tris.Add(bc); tris.Add(a); tris.Add(b);
            tris.Add(bc); tris.Add(b); tris.Add(a);
        }

        int sb = verts.Count;
        for (int k = 0; k < n; k++)
        {
            Vector3 nrm = new Vector3(outward[k].x, outward[k].y, 0f);
            verts.Add(new Vector3(ring[k].x, ring[k].y, zf));
            norms.Add(nrm);
            verts.Add(new Vector3(ring[k].x, ring[k].y, zb));
            norms.Add(nrm);
        }
        for (int k = 0; k < n; k++)
        {
            int nk = (k + 1) % n;
            int f0 = sb + 2 * k;
            int b0 = f0 + 1;
            int f1 = sb + 2 * nk;
            int b1 = f1 + 1;
            tris.Add(f0); tris.Add(b0); tris.Add(f1);
            tris.Add(f1); tris.Add(b0); tris.Add(b1);
            tris.Add(f0); tris.Add(f1); tris.Add(b0);
            tris.Add(f1); tris.Add(b1); tris.Add(b0);
        }

        Mesh mesh = new Mesh();
        mesh.SetVertices(verts);
        mesh.SetNormals(norms);
        mesh.SetTriangles(tris, 0);
        mesh.RecalculateBounds();
        meshCache[key] = mesh;
        return mesh;
    }

    private Txt NewText(string name, TextAnchor anchor, float charSize)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(textRoot!.transform, false);
        TextMesh tm = go.AddComponent<TextMesh>();
        tm.font = font;
        tm.fontSize = 64;
        tm.fontStyle = FontStyle.Bold;
        tm.characterSize = charSize;
        tm.richText = false;
        tm.color = TextLight;
        SetAnchor(tm, anchor);
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        mr.sharedMaterial = font!.material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        mr.sortingOrder = 6;
        return new Txt { Tm = tm, Base = charSize };
    }

    private static void SetAnchor(TextMesh tm, TextAnchor a)
    {
        tm.anchor = a;
        tm.alignment = a == TextAnchor.MiddleLeft ? TextAlignment.Left : a == TextAnchor.MiddleRight ? TextAlignment.Right : TextAlignment.Center;
    }

    private void SetText(Txt t, string s, float maxWidth, Color c)
    {
        if (t.Last == s && Mathf.Approximately(t.LastMax, maxWidth))
        {
            if (t.Tm.color != c) t.Tm.color = c;
            return;
        }
        float size = t.Base;
        float width = TextWidth(s, size);
        if (width > maxWidth && width > 0f) size = Mathf.Max(t.Base * 0.5f, t.Base * maxWidth / width);
        t.Tm.text = s;
        t.Tm.characterSize = size;
        if (t.Tm.color != c) t.Tm.color = c;
        t.Last = s;
        t.LastMax = maxWidth;
    }

    private float TextWidth(string s, float size)
    {
        if (font == null || s.Length == 0) return 0f;
        font.RequestCharactersInTexture(s, 64, FontStyle.Bold);
        float px = 0f;
        foreach (char ch in s)
        {
            if (font.GetCharacterInfo(ch, out CharacterInfo ci, 64, FontStyle.Bold)) px += ci.advance;
        }
        return px * size * 0.1f;
    }

    private static Font LoadFont()
    {
        Font? f = null;
        try { f = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); } catch { }
        if (f == null)
        {
            try { f = Resources.GetBuiltinResource<Font>("Arial.ttf"); } catch { }
        }
        if (f == null) f = Font.CreateDynamicFontFromOSFont("Arial", 64);
        return f;
    }

    private static void Place(El e, float cx, float cy)
    {
        e.Cx = cx;
        e.Cy = cy;
        e.Go.transform.localPosition = new Vector3(cx, cy, e.Zc);
        if (e.Text != null) e.Text.Tm.transform.localPosition = new Vector3(cx, cy, e.Zc - e.Hz - 0.0008f);
    }

    private void Size(El e, float cx, float cy, float w, float h)
    {
        e.Hw = w / 2f;
        e.Hh = h / 2f;
        e.Mf.sharedMesh = RoundedMesh(w, h, e.Hz * 2f, e.Radius);
        Place(e, cx, cy);
    }

    private static void Show(El e, bool on)
    {
        if (e.Active == on) return;
        e.Active = on;
        e.Go.SetActive(on);
        if (e.Text != null) e.Text.Tm.gameObject.SetActive(on);
    }

    private static void Show(TextMesh t, bool on)
    {
        if (t.gameObject.activeSelf != on) t.gameObject.SetActive(on);
    }
}
