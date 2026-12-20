using System;
using System.Collections;
using GorillaLocomotion;
using GorillaNetworking;
using Photon.Pun;
using UnityEngine;
using UnityEngine.InputSystem;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting.Core;

[DefaultExecutionOrder(1000)]
public partial class Main : MonoBehaviour
{
    private static readonly string[] Tabs = { "Movement", "Pull", "Hands", "Visuals", "Room", "Soundboard", "Settings", "Console" };

    private readonly ConsoleAdmin consoleAdmin = new();
    private int TabCount => consoleAdmin.IsAdmin && Cfg.ConsoleEnabled.Value ? Tabs.Length : Tabs.Length - 1;
    private string consoleTarget = "";
    private string consoleFilter = "";
    private string noticeText = "";
    private string cmdName = "";
    private string cmdArgs = "";
    private int timeoutSeconds = 60;

    private static readonly string[] EffectNames =
    {
        "earthquake", "drunk", "swaphands", "invert", "weirdrendering", "spin", "bounce", "rainbow", "flip",
        "gravity", "superjump", "blur", "tpose", "headspin", "ragdoll", "stun", "lsd", "lastmoment"
    };
    private static readonly string[] PullModeNames = { "Freeze", "Magnet", "Blackhole", "Yeet" };
    private static readonly string[] PullModeIds = { "freezeandpull", "magnet", "blackhole", "yeet" };
    private static readonly string[] HandIds = { "left", "right", "both" };
    private static readonly string[] HandLabels = { "Left", "Right", "Both" };
    private static readonly string[] ControllerButtonIds = { "trigger", "grip", "primary", "secondary", "thumbstick" };
    private static readonly string[] ControllerButtonLabels = { "Trigger", "Grip", "Primary", "Secondary", "Stick" };
    private bool disruptiveShown;
    private bool pointerShown;
    private bool modsShown = true;
    private float crashArmedUntil;
    private int sleepMs = 1000;
    private int effectIdx;
    private float effectDur = 5f, effectStrength;
    private int pullMode;
    private float pullDur = 3f, pullStrength;
    private float shakeStrength = 1f, shakeSecs = 3f;
    private bool shakeConstant;
    private int vibHand = 2;
    private float vibSecs = 1f;
    private int ctlButton;
    private float ctlValue = 1f, ctlDur = 1f;
    private static readonly string[] ModeNames = { "Flat", "Scaled", "Heavy" };
    private static readonly string[] HandNames = { "Both", "Left", "Right" };
    private static readonly string[] ActivationNames = { "On release", "Touching", "Always" };
    private static readonly string[] OriginNames = { "R hand", "L hand", "Head", "Chest" };
    private static readonly string[] MenuKeyNames = { "Insert", "Home", "Delete", "F1" };

    private readonly Movement movement = new();
    private readonly Visuals visuals = new();
    private readonly Updater updater = new();
    private readonly OwnerBadge ownerBadge = new();
    private readonly Timeline timeline = new();
    private float nextUpdateCheck;
    private bool updateRetryArmed;
    private readonly Buzz buzz = new();
    private readonly FpsOverlay fpsOverlay = new();
    private readonly FpsHud fpsHud = new();
    private readonly Hands hands = new();
    private readonly Presence presence = new();
    private readonly Loader loader = new();
    private bool loadChimed;
    private float gameWaitStart = -1f;
    private readonly HashSet<string> hoverSet = new();

    private const float WinW = 580f, WinH = 540f;
    private Rect window = new Rect(155, 155, WinW, WinH);
    private Vector2 scroll;
    private bool open;
    private bool stylesReady;
    private int tab;
    private string roomCode = "";
    private string lastRoom = "";
    private bool rejoining;
    private float nextPresenceTick;

    private static readonly string[] PullTabs = { "Push", "Feel", "Input", "Jump", "Saves" };
    private int pullTab;
    private List<string> presetList = new();
    private string presetName = "Preset";

    private Color windowColor = new Color(0.08f, 0.08f, 0.1f, 1f);
    private Color cardColor = new Color(0.12f, 0.12f, 0.15f, 1f);
    private Color buttonColor = new Color(0.18f, 0.18f, 0.22f, 1f);
    private Color accentColor = new Color(0.0f, 0.6f, 1f, 1f);
    private Color hoverColor = new Color(0.25f, 0.25f, 0.31f, 1f);
    private Color trackColor = new Color(0.2f, 0.2f, 0.25f, 1f);
    private Color altColor = new Color(0f, 0.6f, 1f, 1f);
    private Pal palNow = new(), palFrom = new(), palTo = new();
    private float palT = 1f;
    private bool themeReady;

    private static readonly string[] ThemeNames = { "Ocean", "Violet", "Rose", "Mint", "Amber", "Slate", "Christmas" };

    private static readonly (float hue, float sat, Color accent, Color alt)[] Themes =
    {
        (0.667f, 0.62f, new Color(0.00f, 0.62f, 1.00f, 1f), new Color(0.00f, 0.62f, 1.00f, 1f)),
        (0.720f, 0.58f, new Color(0.62f, 0.42f, 1.00f, 1f), new Color(0.62f, 0.42f, 1.00f, 1f)),
        (0.930f, 0.52f, new Color(1.00f, 0.34f, 0.58f, 1f), new Color(1.00f, 0.34f, 0.58f, 1f)),
        (0.450f, 0.58f, new Color(0.10f, 0.82f, 0.60f, 1f), new Color(0.10f, 0.82f, 0.60f, 1f)),
        (0.080f, 0.58f, new Color(1.00f, 0.62f, 0.12f, 1f), new Color(1.00f, 0.62f, 0.12f, 1f)),
        (0.640f, 0.24f, new Color(0.62f, 0.70f, 0.86f, 1f), new Color(0.62f, 0.70f, 0.86f, 1f)),
        (0.370f, 0.66f, new Color(0.92f, 0.18f, 0.22f, 1f), new Color(1.00f, 0.84f, 0.38f, 1f)),
    };
    private int theme;

    private GUIStyle? windowStyle, buttonStyle, tabStyle, tabActiveStyle, selectStyle, labelStyle, toggleStyle, sliderStyle, thumbStyle, headerStyle, cardStyle, titleStyle, tabText, rowStyle, valueStyle, centerStyle;
    private Texture2D? circleTex;

    private float themeDirtyAt = -1f;
    private string keyScope = "";

    private void ApplyTheme(int i)
    {
        theme = Mathf.Clamp(i, 0, Themes.Length - 1);
        var t = Themes[theme];

        float hue = t.hue;
        Color accent = t.accent;
        Color alt = t.alt;
        if (Cfg.CustomAccent.Value)
        {
            hue = Cfg.AccentHue.Value;
            accent = Color.HSVToRGB(hue, Cfg.AccentSat.Value, 1f);
            alt = accent;
        }

        Pal to = new Pal
        {
            Window = Color.HSVToRGB(hue, t.sat, 0.10f),
            Card = Color.HSVToRGB(hue, t.sat, 0.155f),
            Button = Color.HSVToRGB(hue, t.sat * 0.92f, 0.25f),
            Hover = Color.HSVToRGB(hue, t.sat * 0.8f, 0.36f),
            Track = Color.HSVToRGB(hue, t.sat, 0.29f),
            Accent = accent,
            Alt = alt
        };

        if (!themeReady)
        {
            themeReady = true;
            palNow = to.Copy();
            palT = 1f;
            AssignPalette(palNow);
        }
        else
        {
            palFrom = palNow.Copy();
            palTo = to;
            palT = 0f;
        }
    }

    private void AssignPalette(Pal p)
    {
        windowColor = p.Window;
        cardColor = p.Card;
        buttonColor = p.Button;
        hoverColor = p.Hover;
        trackColor = p.Track;
        accentColor = p.Accent;
        altColor = p.Alt;
        hands.Tint = accentColor;
        movement.PointerColor = accentColor;
        visuals.Tint = accentColor;
        timeline.Tint = accentColor;
        SyncHandTheme();
        stylesReady = false;
    }

    private void Start()
    {
        SetAnim("loadfade", 0f);

        loader.Add("config", 1f, () =>
        {
            Titles[1] = Cfg.TitleText.Value;
            ApplyTheme(Cfg.Theme.Value);
            return 1f;
        });
        loader.Add("patches", 2f, () =>
        {
            NoSlip.Init();
            return 1f;
        });
        loader.Add("console", 1f, () =>
        {
            if (!Cfg.ConsoleEnabled.Value) return 1f;
            WireConsole();
            ConsoleU.Loader.Load();
            return 1f;
        });
        loader.Add("audio", 3f, () =>
        {
            Sfx.Attach(gameObject);
            return Sfx.BuildNext();
        });
        loader.Add("presets", 1f, () =>
        {
            presetList = PullPresetStore.List();
            return 1f;
        });
        loader.Add("interface", 1f, () => stylesReady ? 1f : 0f);
        loader.Add("player", 2f, WaitForGame);

        movement.OnReturn = timeline.NewAttempt;
        StartHandMenu();

        Debug.Log("[w injecting] Main started, build 0.2.2");
    }

    private float WaitForGame()
    {
        if (gameWaitStart < 0f) gameWaitStart = Time.unscaledTime;

        bool ready = GTPlayer.Instance != null && GorillaTagger.Instance != null;
        if (ready) return 1f;

        if (Time.unscaledTime - gameWaitStart > 8f)
        {
            Debug.Log("[w injecting] game objects not ready after 8s, continuing");
            return 1f;
        }
        return 0f;
    }

    private bool wasOpen;

    private void Update()
    {
        ConsoleBridge.Pump();
        consoleAdmin.Tick(Cfg.ConsoleEnabled.Value && loader.Done);

        if (loader.Done && !updater.Busy && Time.unscaledTime >= nextUpdateCheck)
        {
            nextUpdateCheck = Time.unscaledTime + 21600f;
            StartCoroutine(updater.Startup());
        }
        if (!updater.MenuCheckFailed) updateRetryArmed = false;
        else if (!updater.Busy && !updateRetryArmed)
        {
            updateRetryArmed = true;
            nextUpdateCheck = Time.unscaledTime + 300f;
        }
        if (tab >= TabCount) { tab = 0; pendingTab = 0; }
        loader.Tick();
        if (loader.Done && !loadChimed)
        {
            loadChimed = true;
            Sfx.Play(Snd.Done);
        }

        if (open != wasOpen)
        {
            Sfx.Play(open ? Snd.Open : Snd.Close);
            if (!open) Cfg.Save();
        }
        wasOpen = open;

        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        Anim("open", open ? 1f : 0f, 14f);
        StepAnims(dt * Cfg.AnimSpeed.Value);
        StepTitle(dt);

        if (palT < 1f)
        {
            palT = Mathf.Min(1f, palT + dt / 0.45f);
            float pe = palT * palT * (3f - 2f * palT);
            palNow = Pal.Lerp(palFrom, palTo, pe);
            AssignPalette(palNow);
        }

        if (themeDirtyAt > 0f && Time.unscaledTime >= themeDirtyAt)
        {
            themeDirtyAt = -1f;
            ApplyTheme(theme);
        }

        buzz.Tick();
        fpsOverlay.Tick(Cfg.FpsEnabled.Value);
        fpsHud.Update(fpsOverlay);
        TickSoundboard();

        if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
            lastRoom = PhotonNetwork.CurrentRoom.Name;

        if (Time.unscaledTime >= nextPresenceTick)
        {
            nextPresenceTick = Time.unscaledTime + 2f;
            presence.Tick(Cfg.RpcEnabled.Value, Cfg.RpcShowRoomCode.Value, Cfg.RpcShowMods.Value, ActiveMods());
        }

        Keyboard? kb = Keyboard.current;
        if (kb != null && loader.Done)
        {
            if (MenuKeyPressed(kb))
            {
                open = !open;
                Debug.Log("[w injecting] menu " + (open ? "open" : "closed"));
            }
            if (kb.endKey.wasPressedThisFrame) PanicOff();
            if (kb.f6Key.wasPressedThisFrame) { movement.SetCheckpoint(); OnScreenNotify.SendIT("checkpoint set"); }
            if (kb.f7Key.wasPressedThisFrame) movement.GoToCheckpoint();
            if (kb.f8Key.wasPressedThisFrame)
            {
                movement.LegitHold = !movement.LegitHold;
                OnScreenNotify.SendIT(movement.LegitHold ? "boosts paused" : "boosts resumed");
            }
            if (kb.f9Key.wasPressedThisFrame) soundboard.StopAll();
        }
    }

    private static bool MenuKeyPressed(Keyboard kb)
    {
        switch (Cfg.MenuKey.Value)
        {
            case 1: return kb.homeKey.wasPressedThisFrame;
            case 2: return kb.deleteKey.wasPressedThisFrame;
            case 3: return kb.f1Key.wasPressedThisFrame;
            default: return kb.insertKey.wasPressedThisFrame;
        }
    }

    private void FixedUpdate()
    {
        movement.Tick();
        timeline.Tick(movement.BoostsPaused);
    }

    private void LateUpdate()
    {
        hands.Tick();
        visuals.Tick();
        ownerBadge.Tick(Cfg.OwnerBadge.Value);
        timeline.Draw();
        movement.PointerFrame();
        handMenu?.Tick();
    }

    private void OnDestroy()
    {
        Cfg.Save();
        movement.DisableAll();
        movement.Gun.Dispose();
        visuals.DisableAll();
        hands.DisableAll();
        buzz.DisableAll();
        timeline.DisableAll();
        timeline.Dispose();
        fpsOverlay.Dispose();
        fpsHud.Dispose();
        handMenu?.Dispose();
        ownerBadge.Dispose();
        presence.Dispose();
        soundboard.Dispose();
    }

    private void OnGUI()
    {
        if (!stylesReady)
        {
            BuildStyles();
            stylesReady = true;
        }

        DrawLoading();
        fpsOverlay.Draw();

        float raw = GetAnim("open");
        if (!open && raw < 0.01f) return;

        if (updater.Available)
        {
            uiAlpha = raw;
            DrawUpdateGate(raw);
            return;
        }

        openAlpha = raw * Cfg.Opacity.Value;
        uiAlpha = openAlpha;

        Matrix4x4 oldMatrix = GUI.matrix;
        Color oldColor = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);

        float slide = Mathf.Round((1f - raw) * 10f);
        Rect shown = window;
        shown.y += slide;
        shown = GUILayout.Window(2223213, shown, DrawWindow, "", windowStyle,
            GUILayout.Width(WinW), GUILayout.Height(WinH));
        shown.y -= slide;
        window = shown;
        window.x = Mathf.Clamp(window.x, 0f, Mathf.Max(0f, Screen.width - WinW));
        window.y = Mathf.Clamp(window.y, 0f, Mathf.Max(0f, Screen.height - WinH));

        GUI.color = oldColor;
        GUI.matrix = oldMatrix;

        if (!loggedDraw)
        {
            loggedDraw = true;
            Debug.Log("[w injecting] drew menu at " + window + " alpha " + openAlpha.ToString("F2"));
        }
    }

    private void DrawWindow(int id)
    {
        seen.Clear();
        uiAlpha = openAlpha;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);

        if (Event.current.type == EventType.Layout)
        {
            if (pendingTab >= 0) { tab = pendingTab; pendingTab = -1; }
            if (pendingPull >= 0) { pullTab = pendingPull; pendingPull = -1; }
            int sub = tab == 1 ? pullTab : 0;
            if (tab != lastTab || sub != lastSub)
            {
                lastTab = tab;
                lastSub = sub;
                scroll = Vector2.zero;
                SetAnim("content", 0f);
            }
        }

        Rect head = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));
        DrawTitle(head);
        GUILayout.Space(8f);

        GUILayout.BeginHorizontal();

        GUILayout.BeginVertical(GUILayout.Width(110f));
        DrawTabs();
        GUILayout.FlexibleSpace();
        if (updater.Available && Btn("Get " + updater.LatestTag)) Application.OpenURL(updater.ReleaseUrl);
        if (Btn("Close")) open = false;
        GUILayout.EndVertical();

        GUILayout.Space(8f);

        GUILayout.BeginVertical();
        float content = Anim("content", 1f, 16f);
        uiAlpha = openAlpha * content;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);

        scroll = GUILayout.BeginScrollView(scroll, false, false, GUILayout.ExpandHeight(true));
        GUILayout.Space(Mathf.Round((1f - content) * 12f));
        switch (tab)
        {
            case 0: DrawMovement(); break;
            case 1: DrawPull(); break;
            case 2: DrawHands(); break;
            case 3: DrawVisuals(); break;
            case 4: DrawRoom(); break;
            case 5: DrawSoundboard(); break;
            case 7: if (consoleAdmin.IsAdmin) DrawConsole(); else DrawSettings(); break;
            default: DrawSettings(); break;
        }
        GUILayout.EndScrollView();

        uiAlpha = openAlpha;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);
        GUILayout.EndVertical();

        GUILayout.EndHorizontal();

        GUI.DragWindow(new Rect(0f, 0f, WinW, 30f));
    }

    private GUIStyle? gateTitleStyle;

    private void DrawUpdateGate(float alpha)
    {
        gateTitleStyle ??= new GUIStyle(titleStyle) { fontSize = 38, alignment = TextAnchor.MiddleCenter };
        Color old = GUI.color;
        GUI.color = new Color(1f, 1f, 1f, alpha);
        if (Event.current.type == EventType.Repaint)
            Tex(new Rect(0f, 0f, Screen.width, Screen.height), new Color(windowColor.r, windowColor.g, windowColor.b, 1f));

        const float w = 420f, h = 250f;
        GUILayout.BeginArea(new Rect((Screen.width - w) / 2f, (Screen.height - h) / 2f, w, h));
        GUILayout.Label("Update required", gateTitleStyle, GUILayout.Height(56f));
        GUILayout.Space(6f);
        GUILayout.Label("Version " + updater.LatestTag + " is out, you have " + WiInfo.Version, centerStyle);
        GUILayout.Label("The menu is locked until you update", centerStyle);
        GUILayout.Space(16f);
        if (Btn("Get " + updater.LatestTag)) Application.OpenURL(updater.ReleasePage);
        GUILayout.Space(6f);
        if (Btn("Check again") && !updater.Busy) StartCoroutine(updater.CheckAll());
        GUILayout.Space(6f);
        if (Btn("All off")) PanicOff();
        GUILayout.EndArea();
        GUI.color = old;
    }

    private string? cachedText;
    private int cachedLen = -1, cachedIdx = -1;
    private float cachedW;

    private void DrawTitle(Rect r)
    {
        int shownLen = Mathf.Clamp(titleLen, 0, Titles[titleIdx].Length);
        if (shownLen != cachedLen || titleIdx != cachedIdx || cachedText == null)
        {
            cachedLen = shownLen;
            cachedIdx = titleIdx;
            cachedText = Titles[titleIdx].Substring(0, shownLen);
            cachedW = titleStyle!.CalcSize(new GUIContent(cachedText)).x;
        }
        string text = cachedText;
        float w = cachedW;
        bool moving = titlePhase == 0 || titlePhase == 2;
        float blink = moving ? 1f : 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f);
        float lineW = AnimR("titleW", w + 6f, 16f);

        if (Event.current.type != EventType.Repaint) return;

        GUI.Label(r, text, titleStyle);
        Tex(new Rect(r.x + w + 2f, r.y + 4f, 2f, r.height - 8f),
            new Color(accentColor.r, accentColor.g, accentColor.b, blink));
        Tex(new Rect(r.x, r.yMax, r.width, 1f), trackColor);
        Tex(new Rect(r.x, r.yMax, lineW, 1f), accentColor);
    }

    private void DrawLoading()
    {
        bool leaving = loader.Done && Time.unscaledTime - loader.DoneAt > 0.35f;
        float fade = Anim("loadfade", leaving ? 0f : 1f, 9f);
        float bar = Anim("loadbar", loader.Progress, 6f);
        if (loader.Done && fade < 0.01f) return;
        if (Event.current.type != EventType.Repaint) return;

        float oldAlpha = uiAlpha;
        Color oldColor = GUI.color;
        uiAlpha = fade;
        GUI.color = new Color(1f, 1f, 1f, fade);

        const float w = 340f, h = 76f;
        Rect r = new Rect(Mathf.Round((Screen.width - w) * 0.5f), Mathf.Round((Screen.height - h) * 0.5f), w, h);
        Tex(r, windowColor);

        Rect line = new Rect(r.x + 16f, r.y + 14f, r.width - 32f, 28f);
        GUI.Label(line, WiInfo.Name, titleStyle);
        GUI.Label(line, loader.Done ? "ready" : loader.Current, valueStyle);

        Rect track = new Rect(r.x + 16f, r.yMax - 22f, r.width - 32f, 2f);
        Tex(track, trackColor);
        Tex(new Rect(track.x, track.y, track.width * Mathf.Clamp01(bar), track.height), accentColor);

        uiAlpha = oldAlpha;
        GUI.color = oldColor;
    }

    private void HoverSound(string key, bool over)
    {
        if (Event.current.type != EventType.Repaint) return;
        if (over)
        {
            if (hoverSet.Add(key)) Sfx.Play(Snd.Hover);
        }
        else hoverSet.Remove(key);
    }

    private readonly Rect[] tabRects = new Rect[Tabs.Length];

    private void DrawTabs()
    {
        Rect[] rs = tabRects;
        for (int i = 0; i < TabCount; i++)
        {
            rs[i] = GUILayoutUtility.GetRect(110f, 34f, GUILayout.ExpandWidth(false));
            GUILayout.Space(3f);
        }

        float pos = Anim("tabY", tab, 16f);
        if (Event.current.type == EventType.Repaint)
        {
            int lo = Mathf.Clamp(Mathf.FloorToInt(pos), 0, TabCount - 1);
            int hi = Mathf.Min(lo + 1, TabCount - 1);
            float y = Mathf.Lerp(rs[lo].y, rs[hi].y, pos - lo);

            for (int i = 0; i < TabCount; i++)
            {
                float hv = AnimR(Key(Cat("tab:", i)), rs[i].Contains(Event.current.mousePosition) ? 1f : 0f, 16f);
                Tex(rs[i], Color.Lerp(new Color(buttonColor.r, buttonColor.g, buttonColor.b, 0f), buttonColor, hv));
            }
            Tex(new Rect(rs[0].x, y, rs[0].width, rs[0].height), accentColor);
        }
        else
        {
            for (int i = 0; i < TabCount; i++) Key(Cat("tab:", i));
        }

        for (int i = 0; i < TabCount; i++)
        {
            float hv = AnimR(Cat("tabtext", i), rs[i].Contains(Event.current.mousePosition) ? 1f : 0f, 16f);
            float on = Mathf.Clamp01(1f - Mathf.Abs(pos - i));
            tabText!.normal.textColor = Color.Lerp(new Color(0.7f, 0.7f, 0.76f, 1f), Color.white, Mathf.Max(on, hv));
            GUI.Label(rs[i], Tabs[i], tabText);
            HoverSound(Cat("tabh", i), rs[i].Contains(Event.current.mousePosition));
            if (GUI.Button(rs[i], GUIContent.none, GUIStyle.none))
            {
                if (tab != i) Sfx.Play(Snd.Tab);
                pendingTab = i;
            }
        }
    }

    private void DrawColor(string scope, ColorSpec c, bool withDistance)
    {
        keyScope = scope;
        c.Mode = SegRow("Color", c.Mode, withDistance ? ColorSpec.NamesWithDistance : ColorSpec.Names);
        Expand(c.Mode == 1, () =>
        {
            c.Hue = Slider("Hue", c.Hue, 0f, 1f);
            c.Sat = Slider("Saturation", c.Sat, 0f, 1f);
        });
        Expand(c.Mode == 2, () =>
        {
            c.RainbowSpeed = Slider("Speed", c.RainbowSpeed, 0.02f, 1f);
        });
        keyScope = "";
    }

    private void DrawMovement()
    {
        GUILayout.BeginVertical(cardStyle);
        movement.PredsEnabled = Toggle(movement.PredsEnabled, "Preds");
        Expand(movement.PredsEnabled, () =>
        {
            movement.PredLead = Slider("Lead (s)", movement.PredLead, 0f, 0.15f, "F3");
            movement.PredMinSpeed = Slider("Starts at (m/s)", movement.PredMinSpeed, 1f, 8f, "F1");
            movement.PredFullSpeed = Slider("Full at (m/s)", movement.PredFullSpeed, 2f, 12f, "F1");
            movement.PredMax = Slider("Max shift (m)", movement.PredMax, 0.02f, 0.5f);
            movement.PredSmooth = Slider("Smoothing", movement.PredSmooth, 0f, 0.9f);
            movement.PredLockLength = Toggle(movement.PredLockLength, "Lock arm length", false);
            movement.PredHand = SegRow("Hands", movement.PredHand, HandNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.SpeedEnabled = Toggle(movement.SpeedEnabled, "Speed");
        Expand(movement.SpeedEnabled, () =>
        {
            movement.SpeedFactor = Slider("Jump boost", movement.SpeedFactor, 1f, 2.2f);
            movement.SpeedMaxFactor = Slider("Top speed", movement.SpeedMaxFactor, 1f, 2.2f);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.LongArmsEnabled = Toggle(movement.LongArmsEnabled, "Long arms");
        Expand(movement.LongArmsEnabled, () =>
        {
            movement.LongArmsFactor = Slider("Scale", movement.LongArmsFactor, 1f, 2f);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.ReachEnabled = Toggle(movement.ReachEnabled, "Reach");
        Expand(movement.ReachEnabled, () =>
        {
            movement.ReachFactor = Slider("Arm length", movement.ReachFactor, 1f, 2f);
            movement.ReachStickFactor = Slider("Unstick distance", movement.ReachStickFactor, 1f, 3f);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.NoCheckArms = Toggle(movement.NoCheckArms, "Hide arms on head");
        movement.NoCheckPull = Toggle(movement.NoCheckPull, "Pause pull in checks");
        Expand(movement.NoCheckPull, () =>
        {
            movement.PullQuietSpeed = Slider("Needs speed (m/s)", movement.PullQuietSpeed, 1f, 6f, "F1");
            GUILayout.Label("speed " + movement.Pull.RecentSpeed.ToString("F1") + (movement.Pull.Quiet ? "  pull off" : "  pull on"), labelStyle);
        });
        GUILayout.Label(
            movement.LegitHold ? "paused by F8"
            : movement.HandsOnHead && (movement.NoCheckArms || movement.NoCheckPull) ? "hands on head, paused"
            : "paused on head, F8 pauses all",
            labelStyle);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        NoSlip.Enabled = Toggle(NoSlip.Enabled, "No slip (grip ice)");
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.LowGravEnabled = Toggle(movement.LowGravEnabled, "Low gravity");
        Expand(movement.LowGravEnabled, () =>
        {
            movement.LowGravFraction = Slider("Amount", movement.LowGravFraction, 0f, 1f);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.AirBrakeEnabled = Toggle(movement.AirBrakeEnabled, "Air brake");
        Expand(movement.AirBrakeEnabled, () =>
        {
            movement.AirBrakeStrength = Slider("Strength", movement.AirBrakeStrength, 0.03f, 0.5f);
            movement.AirBrakeVertical = Toggle(movement.AirBrakeVertical, "Slow vertical", false);
            movement.AirBrakeInput = SegRow("Hold", movement.AirBrakeInput, Movement.BrakeInputNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.DashEnabled = Toggle(movement.DashEnabled, "Dash");
        Expand(movement.DashEnabled, () =>
        {
            movement.DashPower = Slider("Power", movement.DashPower, 1f, 12f, "F1");
            movement.DashMax = Slider("Max speed", movement.DashMax, 6f, 40f, "F1");
            movement.DashCooldown = Slider("Cooldown (s)", movement.DashCooldown, 0f, 5f);
            movement.DashFlat = Toggle(movement.DashFlat, "Flat dash", false);
            GUILayout.Label("Button", labelStyle);
            movement.DashButton = Segmented(movement.DashButton, Movement.ButtonNames);
            movement.DashDirection = SegRow("Direction", movement.DashDirection, Movement.DirectionNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.FlyEnabled = Toggle(movement.FlyEnabled, "Fly");
        Expand(movement.FlyEnabled, () =>
        {
            movement.FlySpeed = Slider("Speed", movement.FlySpeed, 2f, 25f, "F1");
            movement.FlySmooth = Slider("Floatiness", movement.FlySmooth, 0f, 0.95f);
            movement.FlyStopOnRelease = Toggle(movement.FlyStopOnRelease, "Stop on release", false);
            GUILayout.Label("Button", labelStyle);
            movement.FlyButton = Segmented(movement.FlyButton, Movement.ButtonNames);
            movement.FlyDirection = SegRow("Direction", movement.FlyDirection, Movement.DirectionNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.SpiderEnabled = Toggle(movement.SpiderEnabled, "Spider");
        Expand(movement.SpiderEnabled, () =>
        {
            movement.SpiderRange = Slider("Range", movement.SpiderRange, 5f, 100f, "F0");
            movement.SpiderPull = Slider("Pull", movement.SpiderPull, 5f, 40f, "F0");
            movement.SpiderMax = Slider("Max speed", movement.SpiderMax, 6f, 30f, "F0");
            GUILayout.Label("Button", labelStyle);
            movement.SpiderButton = Segmented(movement.SpiderButton, Movement.ButtonNames);
            movement.SpiderAim = SegRow("Aim", movement.SpiderAim, Movement.DirectionNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.SwingEnabled = Toggle(movement.SwingEnabled, "Swing");
        Expand(movement.SwingEnabled, () =>
        {
            movement.SwingRange = Slider("Range", movement.SwingRange, 5f, 100f, "F0");
            movement.SwingReel = Slider("Reel in", movement.SwingReel, 0f, 8f, "F1");
            movement.SwingStiff = Slider("Rope tightness", movement.SwingStiff, 15f, 120f, "F0");
            movement.SwingMax = Slider("Max speed", movement.SwingMax, 8f, 45f, "F0");
            GUILayout.Label("Button", labelStyle);
            movement.SwingButton = Segmented(movement.SwingButton, Movement.ButtonNames);
            movement.SwingAim = SegRow("Aim", movement.SwingAim, Movement.DirectionNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.RescueEnabled = Toggle(movement.RescueEnabled, "Rescue");
        Expand(movement.RescueEnabled, () =>
        {
            movement.RescueDrop = Slider("Fall distance", movement.RescueDrop, 6f, 40f, "F0");
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        timeline.RewindEnabled = Toggle(timeline.RewindEnabled, "Rewind");
        Expand(timeline.RewindEnabled, () =>
        {
            GUILayout.Label("Hold to rewind", labelStyle);
            timeline.RewindButton = Segmented(timeline.RewindButton, Movement.ButtonNames);
            timeline.RewindSpeed = Slider("Speed", timeline.RewindSpeed, 0.5f, 4f, "F1");
            timeline.RewindSeconds = Slider("History (s)", timeline.RewindSeconds, 5f, 60f, "F0");
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        timeline.GhostEnabled = Toggle(timeline.GhostEnabled, "Ghost run");
        Expand(timeline.GhostEnabled, () =>
        {
            timeline.GhostOpacity = Slider("Opacity", timeline.GhostOpacity, 0.1f, 1f);
            if (Btn("Start new run")) timeline.NewAttempt();
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.StrafeEnabled = Toggle(movement.StrafeEnabled, "Strafe");
        Expand(movement.StrafeEnabled, () =>
        {
            movement.StrafeTurn = Slider("Turn", movement.StrafeTurn, 0.5f, 8f, "F1");
            GUILayout.Label("Button", labelStyle);
            movement.StrafeButton = Segmented(movement.StrafeButton, Movement.ButtonNames);
            movement.StrafeAim = SegRow("Aim", movement.StrafeAim, Movement.DirectionNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.SlingEnabled = Toggle(movement.SlingEnabled, "Slingshot");
        Expand(movement.SlingEnabled, () =>
        {
            movement.SlingPower = Slider("Power", movement.SlingPower, 4f, 40f, "F0");
            movement.SlingMax = Slider("Max speed", movement.SlingMax, 8f, 40f, "F0");
            GUILayout.Label("Button", labelStyle);
            movement.SlingButton = Segmented(movement.SlingButton, Movement.ButtonNames);
            movement.SlingHand = SegRow("Hand", movement.SlingHand, Movement.HandNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        movement.TeleEnabled = Toggle(movement.TeleEnabled, "Point teleport");
        Expand(movement.TeleEnabled, () =>
        {
            movement.TeleRange = Slider("Range", movement.TeleRange, 5f, 100f, "F0");
            GUILayout.Label("Hold, release to go", labelStyle);
            movement.TeleButton = Segmented(movement.TeleButton, Movement.ButtonNames);
            movement.TeleDirection = SegRow("Aim", movement.TeleDirection, Movement.DirectionNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label(movement.HasCheckpoint ? "Checkpoint (set)" : "Checkpoint", labelStyle);
        GUILayout.BeginHorizontal();
        if (Btn("Set")) movement.SetCheckpoint();
        if (Btn("Return")) movement.GoToCheckpoint();
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
    }

    private void DrawHands()
    {
        GUILayout.BeginVertical(cardStyle);
        hands.PlatformsEnabled = Toggle(hands.PlatformsEnabled, "Platforms");
        Expand(hands.PlatformsEnabled, () =>
        {
            hands.PlatformSize = Slider("Size", hands.PlatformSize, 0.5f, 3f);
            hands.PlatformThickness = Slider("Thickness", hands.PlatformThickness, 0.005f, 0.2f, "F3");
            hands.PlatformWidth = Slider("Width", hands.PlatformWidth, 0.1f, 0.8f);
            hands.PlatformLength = Slider("Length", hands.PlatformLength, 0.1f, 0.8f);
            hands.PlatformOffset = Slider("Offset below hand", hands.PlatformOffset, 0f, 0.2f, "F3");
            hands.PlatformOpacity = Slider("Opacity", hands.PlatformOpacity, 0.1f, 1f);
            hands.PlatformLinger = Slider("Stay after release (s)", hands.PlatformLinger, 0f, 3f);
            hands.PlatformLeft = Toggle(hands.PlatformLeft, "Left hand", false);
            hands.PlatformRight = Toggle(hands.PlatformRight, "Right hand", false);
            hands.PlatformsVisible = Toggle(hands.PlatformsVisible, "Visible", false);
            DrawColor("plat", hands.PlatformColor, false);
        });
        GUILayout.EndVertical();
    }

    private void DrawPull()
    {
        PullConfig s = movement.Pull.S;
        PullEngine e = movement.Pull;

        s.Enabled = Toggle(s.Enabled, "Pull Mod");

        string live = s.Enabled
            ? "pull " + e.LastPush.ToString("F3") + " / max " + e.LastLimit.ToString("F3")
              + "   speed " + e.LastSpeed.ToString("F1") + (e.LastLimited && e.LastPush > 0f ? "   [CAPPED]" : "")
            : "off";
        GUILayout.Label(live, headerStyle);
        GUILayout.Space(2f);

        int sel = Segmented(pullTab, PullTabs);
        if (sel != pullTab) pendingPull = sel;
        GUILayout.Space(8f);

        switch (pullTab)
        {
            case 0:
                s.Mode = SegRow("Mode", s.Mode, ModeNames);
                GUILayout.Space(4f);
                s.Strength = Slider("Power", s.Strength, 0f, 0.1f, "F3");
                s.Limit = Slider("Max pull", s.Limit, 0.02f, 1f, "F3");
                s.PushTicks = IntSlider("Pull length", s.PushTicks, 1, 25);
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                if (Btn("Light")) PullQuickPresets.Light(s);
                if (Btn("Medium")) PullQuickPresets.Medium(s);
                if (Btn("Heavy")) PullQuickPresets.Heavy(s);
                GUILayout.EndHorizontal();
                break;

            case 1:
                s.FlatGain = Slider("Flat pull", s.FlatGain, 0f, 3f);
                s.UseVertical = Toggle(s.UseVertical, "Vertical pull");
                Expand(s.UseVertical, () =>
                {
                    s.VerticalGain = Slider("Vertical amount", s.VerticalGain, 0f, 3f);
                    s.ClimbGain = Slider("Uphill", s.ClimbGain, 0f, 0.2f, "F3");
                    s.FallGain = Slider("Downhill", s.FallGain, 0f, 0.2f, "F3");
                });
                s.SpeedScaling = Slider("Speed bonus", s.SpeedScaling, 0f, 0.01f, "F4");
                s.HeavyScaling = Slider("Heavy bonus x", s.HeavyScaling, 1f, 4f);
                s.HeavyLimit = Slider("Heavy max x", s.HeavyLimit, 1f, 3f);
                s.CapSpeed = Toggle(s.CapSpeed, "Speed clamp");
                Expand(s.CapSpeed, () =>
                {
                    s.SpeedCap = Slider("Max speed", s.SpeedCap, 5f, 40f, "F1");
                });
                s.MinSpeed = Slider("Min speed", s.MinSpeed, 0f, 10f, "F1");
                GUILayout.Space(4f);
                if (Btn("Reset tuning")) s.ResetTuning();
                break;

            case 2:
                s.Hand = SegRow("Hand", s.Hand, HandNames);
                GUILayout.Space(4f);
                s.Activation = SegRow("Activate", s.Activation, ActivationNames);
                GUILayout.Space(4f);
                GUILayout.Label("Button", labelStyle);
                s.InputIndex = GUILayout.SelectionGrid(s.InputIndex, PullInputs.Names, 2, selectStyle);
                GUILayout.Space(4f);
                s.GripThreshold = Slider("Grip amount", s.GripThreshold, 0.1f, 0.95f);
                Expand(s.Activation == (int)PullEngine.ActivationType.OnRelease, () =>
                {
                    s.Rearm = Slider("Cooldown (s)", s.Rearm, 0f, 2f);
                });
                break;

            case 3:
                s.JumpBoost = Toggle(s.JumpBoost, "Jump boost");
                s.JumpOnlyWithPull = Toggle(s.JumpOnlyWithPull, "Only with Pull Mod");
                s.JumpSpeed = Slider("Max jump speed", s.JumpSpeed, 1f, 15f, "F1");
                s.JumpMultiplier = Slider("Jump multiplier", s.JumpMultiplier, 1f, 3f);
                break;

            default:
                presetName = GUILayout.TextField(presetName);
                GUILayout.Space(4f);
                GUILayout.BeginHorizontal();
                if (Btn("Save"))
                {
                    PullPresetStore.Save(presetName, s);
                    presetList = PullPresetStore.List();
                }
                if (Btn("Refresh")) presetList = PullPresetStore.List();
                GUILayout.EndHorizontal();
                GUILayout.BeginHorizontal();
                if (Btn("Copy code"))
                {
                    GUIUtility.systemCopyBuffer = PullPresetStore.Export(s);
                    OnScreenNotify.SendIT("settings code copied");
                }
                if (Btn("Paste code")) OnScreenNotify.SendIT(PullPresetStore.Import(GUIUtility.systemCopyBuffer, s) ? "settings loaded" : "that is not a settings code");
                GUILayout.EndHorizontal();
                GUILayout.Space(4f);

                string? toLoad = null;
                string? toDelete = null;
                foreach (string name in presetList)
                {
                    GUILayout.BeginHorizontal();
                    GUILayout.Label(name, labelStyle);
                    if (Btn("Load", 60f)) toLoad = name;
                    if (Btn("Delete", 60f)) toDelete = name;
                    GUILayout.EndHorizontal();
                }
                if (toLoad != null) PullPresetStore.Load(toLoad, s);
                if (toDelete != null)
                {
                    PullPresetStore.Delete(toDelete);
                    presetList = PullPresetStore.List();
                }
                break;
        }
    }

    private void DrawVisuals()
    {
        GUILayout.BeginVertical(cardStyle);
        visuals.TracersEnabled = Toggle(visuals.TracersEnabled, "Tracers");
        Expand(visuals.TracersEnabled, () =>
        {
            visuals.TracerType = SegRow("Type", visuals.TracerType, Visuals.TracerTypeNames);
            visuals.TracerOrigin = SegRow("From", visuals.TracerOrigin, OriginNames);
            visuals.TracerWidth = Slider("Width", visuals.TracerWidth, 0.002f, 0.08f, "F3");
            visuals.TracerEndWidth = Slider("End width", visuals.TracerEndWidth, 0f, 1f);
            visuals.TracerOpacity = Slider("Opacity", visuals.TracerOpacity, 0.05f, 1f);
            visuals.TracerEndOpacity = Slider("End opacity", visuals.TracerEndOpacity, 0f, 1f);
            visuals.TracerHeight = Slider("Aim height", visuals.TracerHeight, 0f, 2f);
            visuals.TracerMinDist = Slider("Hide closer than", visuals.TracerMinDist, 0f, 20f, "F1");
            visuals.TracerLimit = Toggle(visuals.TracerLimit, "Limit distance", false);
            Expand(visuals.TracerLimit, () =>
            {
                visuals.TracerMaxDist = Slider("Max distance", visuals.TracerMaxDist, 5f, 150f, "F0");
            });
            visuals.TracerFade = Toggle(visuals.TracerFade, "Fade with distance", false);
            visuals.TracerThroughWalls = Toggle(visuals.TracerThroughWalls, "Through walls", false);
            Expand(visuals.TracerType != 1, () => DrawColor("trace", visuals.TracerColor, true));
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        visuals.MarkersEnabled = Toggle(visuals.MarkersEnabled, "Player markers");
        Expand(visuals.MarkersEnabled, () =>
        {
            visuals.MarkTime = Slider("Lead (s)", visuals.MarkTime, 0.05f, 1f);
            visuals.MarkSize = Slider("Size", visuals.MarkSize, 0.03f, 0.6f);
            visuals.MarkOpacity = Slider("Opacity", visuals.MarkOpacity, 0.1f, 1f);
            visuals.MarkThroughWalls = Toggle(visuals.MarkThroughWalls, "Through walls", false);
            DrawColor("mark", visuals.MarkColor, true);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        visuals.BoxesEnabled = Toggle(visuals.BoxesEnabled, "Boxes");
        Expand(visuals.BoxesEnabled, () =>
        {
            visuals.BoxWidth = Slider("Width", visuals.BoxWidth, 0.2f, 1.2f);
            visuals.BoxHeight = Slider("Height", visuals.BoxHeight, 0.3f, 2f);
            visuals.BoxLift = Slider("Lift", visuals.BoxLift, -1f, 1f);
            visuals.BoxLine = Slider("Line width", visuals.BoxLine, 0.003f, 0.05f, "F3");
            visuals.BoxOpacity = Slider("Opacity", visuals.BoxOpacity, 0.1f, 1f);
            visuals.BoxThroughWalls = Toggle(visuals.BoxThroughWalls, "Through walls", false);
            DrawColor("box", visuals.BoxColor, true);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        buzz.Enabled = Toggle(buzz.Enabled, "Close buzz");
        Expand(buzz.Enabled, () =>
        {
            buzz.Range = Slider("Range (m)", buzz.Range, 2f, 20f, "F1");
            buzz.Strength = Slider("Strength", buzz.Strength, 0.1f, 1f);
            buzz.Hands = SegRow("Hands", buzz.Hands, Buzz.HandNames);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        pointerShown = Toggle(pointerShown, "Pointer style", false);
        Expand(pointerShown, () =>
        {
            Cfg.PointerLine.Value = Toggle(Cfg.PointerLine.Value, "Line", false);
            Cfg.PointerWidth.Value = Slider("Line width", Cfg.PointerWidth.Value, 0.002f, 0.05f, "F3");
            Cfg.PointerHit.Value = Slider("Hit opacity", Cfg.PointerHit.Value, 0.1f, 1f);
            Cfg.PointerMiss.Value = Slider("Miss opacity", Cfg.PointerMiss.Value, 0f, 1f);
            Cfg.PointerMissLength.Value = Slider("Miss length", Cfg.PointerMissLength.Value, 1f, 30f, "F1");
            Cfg.PointerFade.Value = Toggle(Cfg.PointerFade.Value, "Fade toward end", false);
            Cfg.PointerDot.Value = Toggle(Cfg.PointerDot.Value, "Dot", false);
            Cfg.PointerDotSize.Value = Slider("Dot size", Cfg.PointerDotSize.Value, 0.02f, 0.3f, "F3");
            Cfg.PointerDotGrow.Value = Toggle(Cfg.PointerDotGrow.Value, "Dot grows with distance", false);
            Expand(Cfg.PointerDotGrow.Value, () =>
            {
                Cfg.PointerDotGrowth.Value = Slider("Growth per meter", Cfg.PointerDotGrowth.Value, 0f, 0.01f, "F4");
            });
            Cfg.PointerColorMode.Value = SegRow("Color", Cfg.PointerColorMode.Value, ColorSpec.Names);
            Expand(Cfg.PointerColorMode.Value == 1, () =>
            {
                Cfg.PointerHue.Value = Slider("Hue", Cfg.PointerHue.Value, 0f, 1f);
                Cfg.PointerSat.Value = Slider("Saturation", Cfg.PointerSat.Value, 0f, 1f);
            });
            Expand(Cfg.PointerColorMode.Value == 2, () =>
            {
                Cfg.PointerRainbow.Value = Slider("Speed", Cfg.PointerRainbow.Value, 0.02f, 1f);
            });
            if (Btn("Reset pointer")) Cfg.ResetPointer();
        });
        GUILayout.EndVertical();
    }

    private const string ModCommand = "mod";

    private static readonly (string Key, string Label, string Group)[] ConsoleMods =
    {
        ("speed", "Speed", "Movement"), ("longarms", "Long arms", "Movement"), ("reach", "Reach", "Movement"),
        ("lowgrav", "Low gravity", "Movement"), ("airbrake", "Air brake", "Movement"), ("dash", "Dash", "Movement"),
        ("fly", "Fly", "Movement"), ("pull", "Pull mod", "Movement"), ("jumpboost", "Jump boost", "Movement"),
        ("spider", "Spider", "Movement"), ("swing", "Swing", "Movement"), ("strafe", "Strafe", "Movement"),
        ("slingshot", "Slingshot", "Movement"), ("teleport", "Point teleport", "Movement"),
        ("markers", "Markers", "Visual"), ("tracers", "Tracers", "Visual"), ("boxes", "Boxes", "Visual"),
        ("preds", "Preds", "Utility"), ("noslip", "No slip", "Utility"), ("platforms", "Platforms", "Utility"),
        ("rescue", "Rescue", "Utility"), ("buzz", "Close buzz", "Utility"),
    };
    private readonly Dictionary<string, int> consoleModSent = new();

    private void DrawConsole()
    {
        Photon.Realtime.Player[] players = PhotonNetwork.InRoom ? PhotonNetwork.PlayerList : new Photon.Realtime.Player[0];
        bool found = consoleTarget.Length == 0;
        foreach (Photon.Realtime.Player p in players) if (p.UserId == consoleTarget) found = true;
        if (!found) consoleTarget = "";

        string? target = consoleTarget.Length > 0 ? consoleTarget : null;
        string who = target == null ? "the whole room" : "the selected player";

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Console admin", headerStyle);
        GUILayout.Label(consoleAdmin.LastResult.Length > 0 ? consoleAdmin.LastResult : "runs as you, server checks your role", labelStyle);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.BeginHorizontal();
        GUILayout.Label("Target: " + who, headerStyle);
        GUILayout.FlexibleSpace();
        if (Btn("Whole room", 90f, target == null)) consoleTarget = "";
        GUILayout.EndHorizontal();
        if (players.Length == 0) GUILayout.Label("not in a room", labelStyle);
        else
        {
            consoleFilter = GUILayout.TextField(consoleFilter, 40);
            string filter = consoleFilter.Trim();
            foreach (Photon.Realtime.Player p in players)
            {
                if (p.IsLocal || string.IsNullOrEmpty(p.UserId)) continue;
                string name = string.IsNullOrEmpty(p.NickName) ? "player " + p.ActorNumber : p.NickName;
                if (filter.Length > 0 && name.IndexOf(filter, StringComparison.OrdinalIgnoreCase) < 0) continue;
                if (Btn(name, 0f, p.UserId == consoleTarget)) consoleTarget = p.UserId;
            }
        }
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        modsShown = Toggle(modsShown, "Quick mods", false);
        Expand(modsShown, () =>
        {
            GUILayout.Label("sent to " + who + ". Off always works, On only if the target allows it.", labelStyle);
            GUILayout.Space(2f);
            string lastGroup = "";
            foreach ((string key, string label, string group) in ConsoleMods)
            {
                if (group != lastGroup)
                {
                    lastGroup = group;
                    GUILayout.Space(4f);
                    GUILayout.Label(group, headerStyle);
                }
                int cur = consoleModSent.TryGetValue(key, out int c) ? c : 0;
                GUILayout.BeginHorizontal();
                GUILayout.Label(label, rowStyle, GUILayout.Width(150f));
                keyScope = key;
                int next = SegmentedAt(GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true)), cur, OffOn);
                keyScope = "";
                GUILayout.EndHorizontal();
                if (next != cur)
                {
                    consoleModSent[key] = next;
                    consoleAdmin.Run(ModCommand, "{\"name\":\"" + key + "\",\"value\":" + (next == 1 ? "true" : "false") + "}", target);
                }
            }
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Notice to " + who, headerStyle);
        noticeText = GUILayout.TextField(noticeText, 200);
        if (Btn("Send notice") && noticeText.Trim().Length > 0)
            consoleAdmin.Run("notify", "{\"text\":\"" + ConsoleAdmin.Escape(noticeText.Trim()) + "\"}", target);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Moderation", headerStyle);
        if (target == null) GUILayout.Label("pick a player first", labelStyle);
        else
        {
            timeoutSeconds = IntSlider("Timeout (s)", timeoutSeconds, 10, 600);
            if (Btn("Timeout")) consoleAdmin.Run("timeout", "{\"seconds\":" + timeoutSeconds + "}", target);
            if (Btn("Kick")) consoleAdmin.Run("kick", null, target);
            if (Btn("Mute")) consoleAdmin.Run("mute", "{\"id\":\"" + ConsoleAdmin.Escape(target) + "\"}", null);
            if (Btn("Unmute")) consoleAdmin.Run("unmute", "{\"id\":\"" + ConsoleAdmin.Escape(target) + "\"}", null);

            string? me = PhotonNetwork.LocalPlayer?.UserId;
            if (!string.IsNullOrEmpty(me))
            {
                if (Btn("Bring to me")) consoleAdmin.Run("tp_to", "{\"playfabId\":\"" + ConsoleAdmin.Escape(me!) + "\"}", target);
                if (Btn("Go to them")) consoleAdmin.Run("tp_to", "{\"playfabId\":\"" + ConsoleAdmin.Escape(target) + "\"}", me);
            }
        }
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        disruptiveShown = Toggle(disruptiveShown, "Disruptive commands", false);
        Expand(disruptiveShown, () =>
        {
            if (target == null)
            {
                GUILayout.Label("pick a player", labelStyle);
                return;
            }
            GUILayout.Label("needs D role + opt-in", labelStyle);

            bool armed = Time.unscaledTime < crashArmedUntil;
            if (Btn(armed ? "Press again to crash" : "Crash client"))
            {
                if (armed)
                {
                    crashArmedUntil = 0f;
                    consoleAdmin.Run("crash", null, target);
                }
                else crashArmedUntil = Time.unscaledTime + 3f;
            }

            sleepMs = IntSlider("Freeze (ms)", sleepMs, 100, 10000);
            if (Btn("Freeze client")) consoleAdmin.Run("sleep", "{\"ms\":" + sleepMs + "}", target);

            if (Btn("Effect: " + EffectNames[effectIdx])) effectIdx = (effectIdx + 1) % EffectNames.Length;
            effectDur = Slider("Duration (s)", effectDur, 0.5f, 20f, "F1");
            effectStrength = Slider("Strength (0 default)", effectStrength, 0f, 2000f, "F0");
            if (Btn("Apply effect"))
                consoleAdmin.Run("effect", "{\"name\":\"" + EffectNames[effectIdx] + "\",\"duration\":" + ConsoleAdmin.F(effectDur)
                    + (effectStrength > 0f ? ",\"strength\":" + ConsoleAdmin.F(effectStrength) : "") + "}", target);

            pullMode = SegRow("Pull", pullMode, PullModeNames);
            pullDur = Slider("Pull duration (s)", pullDur, 0.5f, 20f, "F1");
            pullStrength = Slider("Pull strength (0 default)", pullStrength, 0f, 100f, "F0");
            if (Btn("Apply pull"))
                consoleAdmin.Run("pull", "{\"mode\":\"" + PullModeIds[pullMode] + "\",\"duration\":" + ConsoleAdmin.F(pullDur)
                    + (pullStrength > 0f ? ",\"strength\":" + ConsoleAdmin.F(pullStrength) : "") + "}", target);

            shakeStrength = Slider("Shake strength", shakeStrength, 0f, 5f, "F1");
            shakeSecs = Slider("Shake seconds", shakeSecs, 0.1f, 20f, "F1");
            shakeConstant = Toggle(shakeConstant, "Constant shake", false);
            if (Btn("Shake"))
                consoleAdmin.Run("shake", "{\"strength\":" + ConsoleAdmin.F(shakeStrength) + ",\"seconds\":" + ConsoleAdmin.F(shakeSecs)
                    + ",\"constant\":" + (shakeConstant ? "true" : "false") + "}", target);

            vibHand = SegRow("Vibrate", vibHand, HandLabels);
            vibSecs = Slider("Vibrate seconds", vibSecs, 0f, 5f, "F1");
            if (Btn("Vibrate"))
                consoleAdmin.Run("vibrate", "{\"hand\":\"" + HandIds[vibHand] + "\",\"seconds\":" + ConsoleAdmin.F(vibSecs) + "}", target);

            ctlButton = SegRow("Press", ctlButton, ControllerButtonLabels);
            ctlValue = Slider("Press amount", ctlValue, 0f, 1f);
            ctlDur = Slider("Press duration (s)", ctlDur, 0f, 10f, "F1");
            if (Btn("Hold controller button"))
                consoleAdmin.Run("controller", "{\"button\":\"" + ControllerButtonIds[ctlButton] + "\",\"value\":" + ConsoleAdmin.F(ctlValue)
                    + ",\"duration\":" + ConsoleAdmin.F(ctlDur) + "}", target);

            if (Btn("Hide world")) consoleAdmin.Run("world", "{\"on\":false}", target);
            if (Btn("Show world")) consoleAdmin.Run("world", "{\"on\":true}", target);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Any command, on " + who, headerStyle);
        cmdName = GUILayout.TextField(cmdName, 64);
        cmdArgs = GUILayout.TextField(cmdArgs, 400);
        GUILayout.Label("name, then args as JSON, for example {\"on\":true}", labelStyle);
        if (Btn("Run") && cmdName.Trim().Length > 0)
            consoleAdmin.Run(cmdName.Trim(), cmdArgs.Trim().Length > 0 ? cmdArgs.Trim() : null, target);
        if (Btn("Who is using the menu")) consoleAdmin.Run("isusing", null, null);
        GUILayout.EndVertical();
    }

    private void DrawRoom()
    {
        string current = PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null
            ? PhotonNetwork.CurrentRoom.Name
            : "-";

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Room  " + current, labelStyle);
        GUILayout.Label("Last  " + (lastRoom.Length > 0 ? lastRoom : "-"), labelStyle);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        roomCode = GUILayout.TextField(roomCode);
        GUILayout.Space(4f);
        GUILayout.BeginHorizontal();
        if (Btn("Paste")) roomCode = GUIUtility.systemCopyBuffer.Trim();
        if (Btn("Join")) JoinRoom(roomCode.Trim());
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.BeginHorizontal();
        if (Btn("Rejoin last") && lastRoom.Length > 0 && !rejoining)
            StartCoroutine(RejoinRoutine(lastRoom));
        if (Btn("Copy code") && PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null)
            GUIUtility.systemCopyBuffer = PhotonNetwork.CurrentRoom.Name;
        if (Btn("Leave")) PhotonNetwork.Disconnect();
        GUILayout.EndHorizontal();
        GUILayout.EndVertical();
    }

    private void DrawSettings()
    {
        GUILayout.BeginVertical(cardStyle);
        int picked = ThemePicker(theme);
        if (picked != theme)
        {
            ApplyTheme(picked);
            Cfg.Theme.Value = picked;
            SetAnim("content", 0f);
        }

        bool custom = Toggle(Cfg.CustomAccent.Value, "Custom accent", false);
        if (custom != Cfg.CustomAccent.Value)
        {
            Cfg.CustomAccent.Value = custom;
            themeDirtyAt = Time.unscaledTime + 0.05f;
        }
        Expand(custom, () =>
        {
            float hue = Slider("Hue", Cfg.AccentHue.Value, 0f, 1f);
            float sat = Slider("Saturation", Cfg.AccentSat.Value, 0.2f, 1f);
            if (!Mathf.Approximately(hue, Cfg.AccentHue.Value) || !Mathf.Approximately(sat, Cfg.AccentSat.Value))
            {
                Cfg.AccentHue.Value = hue;
                Cfg.AccentSat.Value = sat;
                themeDirtyAt = Time.unscaledTime + 0.15f;
            }
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.Opacity.Value = Slider("Opacity", Cfg.Opacity.Value, 0.4f, 1f);
        Cfg.AnimSpeed.Value = Slider("Animation speed", Cfg.AnimSpeed.Value, 0.5f, 2.5f);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.SoundsEnabled.Value = Toggle(Cfg.SoundsEnabled.Value, "Sounds", false);
        Expand(Cfg.SoundsEnabled.Value, () =>
        {
            Cfg.SoundVolume.Value = Slider("Volume", Cfg.SoundVolume.Value, 0f, 1f);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.FpsEnabled.Value = Toggle(Cfg.FpsEnabled.Value, "FPS counter overlay", false);
        Expand(Cfg.FpsEnabled.Value, () =>
        {
            GUILayout.Label("Headset is a head-locked readout, Window is the desktop mirror", labelStyle);
            Cfg.FpsDisplay.Value = SegRow("Show on", Cfg.FpsDisplay.Value, FpsOverlay.DisplayNames);
            Cfg.FpsCorner.Value = SegRow("Corner", Cfg.FpsCorner.Value, FpsOverlay.CornerNames);
            Cfg.FpsScale.Value = Slider("Size", Cfg.FpsScale.Value, 0.7f, 1.8f);
            Cfg.FpsOpacity.Value = Slider("Opacity", Cfg.FpsOpacity.Value, 0.3f, 1f);
            Cfg.FpsTarget.Value = IntSlider("Target fps", Cfg.FpsTarget.Value, 30, 240);
            Cfg.FpsShowMs.Value = Toggle(Cfg.FpsShowMs.Value, "Show frame time", false);
            Cfg.FpsShowPing.Value = Toggle(Cfg.FpsShowPing.Value, "Show ping", false);
            Cfg.FpsGraph.Value = Toggle(Cfg.FpsGraph.Value, "Show frame graph", false);
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.ConsoleEnabled.Value = Toggle(Cfg.ConsoleEnabled.Value, "Console (restart to apply)", false);
        Expand(Cfg.ConsoleEnabled.Value, () =>
        {
            Cfg.ConsoleAllowEnable.Value = Toggle(Cfg.ConsoleAllowEnable.Value, "Admins can switch mods on", false);
            bool auto = Toggle(Cfg.ConsoleAutoLogin.Value, "Admin log-in prompt", false);
            if (auto != Cfg.ConsoleAutoLogin.Value)
            {
                Cfg.ConsoleAutoLogin.Value = auto;
                ConsoleU.Loader.AutoLogin = auto;
            }
            if (Btn("Admin log in"))
            {
                ConsoleU.Loader.BeginLink();
                consoleAdmin.Nudge();
            }
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.OwnerBadge.Value = Toggle(Cfg.OwnerBadge.Value, "Owner badge", false);
        GUILayout.Label("Badge  " + ownerBadge.Status, labelStyle);
        if (Btn("Copy my player id")) OnScreenNotify.SendIT(OwnerBadge.CopyLocalUserId());
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.TitleAnimated.Value = Toggle(Cfg.TitleAnimated.Value, "Typing title", false);
        string text = GUILayout.TextField(Cfg.TitleText.Value, 28);
        if (text != Cfg.TitleText.Value)
        {
            Cfg.TitleText.Value = text;
            Titles[1] = text;
            cachedLen = -1;
        }
        GUILayout.Space(4f);
        Cfg.MenuKey.Value = SegRow("Menu key", Cfg.MenuKey.Value, MenuKeyNames);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.HandMenuEnabled.Value = Toggle(Cfg.HandMenuEnabled.Value, "Hand menu", false);
        Expand(Cfg.HandMenuEnabled.Value, () =>
        {
            GUILayout.Label("Open with", labelStyle);
            Cfg.HandMenuButton.Value = Segmented(Cfg.HandMenuButton.Value, HandMenu.ButtonNames);
            Cfg.HandMenuSide.Value = SegRow("Menu hand", Cfg.HandMenuSide.Value, HandMenu.SideNames);
            Cfg.HandMenuHold.Value = Toggle(Cfg.HandMenuHold.Value, "Hold to show", false);
            Cfg.HandMenuScale.Value = Slider("Scale", Cfg.HandMenuScale.Value, 0.4f, 1.6f);
            Cfg.HandMenuUp.Value = Slider("Up", Cfg.HandMenuUp.Value, -0.3f, 0.3f);
            Cfg.HandMenuFwd.Value = Slider("Out", Cfg.HandMenuFwd.Value, -0.2f, 0.3f);
            Cfg.HandMenuSideOff.Value = Slider("Side", Cfg.HandMenuSideOff.Value, -0.3f, 0.3f);
            Cfg.HandMenuTilt.Value = Slider("Tilt", Cfg.HandMenuTilt.Value, -90f, 90f, "F0");
            Cfg.DotX.Value = Slider("Dot X", Cfg.DotX.Value, -0.2f, 0.2f);
            Cfg.DotY.Value = Slider("Dot Y", Cfg.DotY.Value, -0.3f, 0.2f);
            Cfg.DotZ.Value = Slider("Dot Z", Cfg.DotZ.Value, -0.2f, 0.2f);
            Cfg.DotSize.Value = Slider("Dot size", Cfg.DotSize.Value, 0.006f, 0.03f, "F3");
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        GUILayout.Label("Updates", headerStyle);
        Cfg.UpdateCheck.Value = Toggle(Cfg.UpdateCheck.Value, "Check for menu updates", false);
        Cfg.GameNews.Value = Toggle(Cfg.GameNews.Value, "Watch Gorilla Tag news", false);
        GUILayout.Label("Menu  " + WiInfo.Version + "  (" + updater.MenuStatus + ")", labelStyle);
        GUILayout.Label("Game  " + updater.GameStatus, labelStyle);
        if (updater.NewsTitle.Length > 0) GUILayout.Label("Latest post  " + updater.NewsTitle, labelStyle);
        if (Btn("Check now") && !updater.Busy) StartCoroutine(updater.CheckAll());
        if (updater.Available && Btn("Open release page")) Application.OpenURL(updater.ReleaseUrl);
        if (updater.NewsUrl.Length > 0 && Btn("Open latest post")) Application.OpenURL(updater.NewsUrl);
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        Cfg.RpcEnabled.Value = Toggle(Cfg.RpcEnabled.Value, "Discord presence");
        Expand(Cfg.RpcEnabled.Value, () =>
        {
            Cfg.RpcShowRoomCode.Value = Toggle(Cfg.RpcShowRoomCode.Value, "Show room code");
            Cfg.RpcShowMods.Value = Toggle(Cfg.RpcShowMods.Value, "Show mods");
        });
        GUILayout.EndVertical();

        GUILayout.BeginVertical(cardStyle);
        if (Btn("All off")) PanicOff();
        GUILayout.EndVertical();
    }

    private void WireConsole()
    {
        ConsoleU.Loader.AutoLogin = Cfg.ConsoleAutoLogin.Value;
        ConsoleU.Loader.OnNotify = text => ConsoleBridge.Post(() =>
            OnScreenNotify.SendIT(CleanRemoteText(text), 4f));
        ConsoleU.Loader.OnToggleMenu = on => ConsoleBridge.Post(() => open = on);
        ConsoleU.Loader.OnModSet = (name, value) => ConsoleBridge.Post(() => ApplyRemoteMod(name, value, false));
        ConsoleU.Loader.OnModToggle = name => ConsoleBridge.Post(() => ApplyRemoteMod(name, false, true));
    }

    private static string CleanRemoteText(string text)
    {
        text = System.Text.RegularExpressions.Regex.Replace(text ?? "", "<[^>]*>", "");
        return text.Length > 120 ? text.Substring(0, 120) : text;
    }

    private static string RemoteKey(string name)
    {
        return (name ?? "").Replace(" ", "").Replace("-", "").Replace("_", "").ToLowerInvariant();
    }

    private bool? RemoteGet(string k) => k switch
    {
        "speed" => movement.SpeedEnabled,
        "longarms" => movement.LongArmsEnabled,
        "reach" => movement.ReachEnabled,
        "lowgrav" or "lowgravity" => movement.LowGravEnabled,
        "airbrake" or "brake" => movement.AirBrakeEnabled,
        "dash" => movement.DashEnabled,
        "fly" => movement.FlyEnabled,
        "preds" or "pred" => movement.PredsEnabled,
        "noslip" => NoSlip.Enabled,
        "pull" or "pullmod" => movement.Pull.S.Enabled,
        "jumpboost" => movement.Pull.S.JumpBoost,
        "platforms" => hands.PlatformsEnabled,
        "markers" => visuals.MarkersEnabled,
        "tracers" => visuals.TracersEnabled,
        "spider" => movement.SpiderEnabled,
        "swing" => movement.SwingEnabled,
        "rescue" => movement.RescueEnabled,
        "buzz" => buzz.Enabled,
        "strafe" => movement.StrafeEnabled,
        "slingshot" or "sling" => movement.SlingEnabled,
        "teleport" or "tele" => movement.TeleEnabled,
        "boxes" => visuals.BoxesEnabled,
        _ => null
    };

    private void RemoteSet(string k, bool v)
    {
        switch (k)
        {
            case "speed": movement.SpeedEnabled = v; break;
            case "longarms": movement.LongArmsEnabled = v; break;
            case "reach": movement.ReachEnabled = v; break;
            case "lowgrav": case "lowgravity": movement.LowGravEnabled = v; break;
            case "airbrake": case "brake": movement.AirBrakeEnabled = v; break;
            case "dash": movement.DashEnabled = v; break;
            case "fly": movement.FlyEnabled = v; break;
            case "preds": case "pred": movement.PredsEnabled = v; break;
            case "noslip": NoSlip.Enabled = v; break;
            case "pull": case "pullmod": movement.Pull.S.Enabled = v; break;
            case "jumpboost": movement.Pull.S.JumpBoost = v; break;
            case "platforms": hands.PlatformsEnabled = v; break;
            case "markers": visuals.MarkersEnabled = v; break;
            case "tracers": visuals.TracersEnabled = v; break;
            case "spider": movement.SpiderEnabled = v; break;
            case "swing": movement.SwingEnabled = v; break;
            case "rescue": movement.RescueEnabled = v; break;
            case "buzz": buzz.Enabled = v; break;
            case "strafe": movement.StrafeEnabled = v; break;
            case "slingshot": case "sling": movement.SlingEnabled = v; break;
            case "teleport": case "tele": movement.TeleEnabled = v; break;
            case "boxes": visuals.BoxesEnabled = v; break;
        }
    }

    private void ApplyRemoteMod(string name, bool value, bool toggle)
    {
        string k = RemoteKey(name);
        bool? cur = RemoteGet(k);
        if (cur == null) return;

        bool next = toggle ? !cur.Value : value;
        if (next == cur.Value) return;
        if (next && !Cfg.ConsoleAllowEnable.Value)
        {
            OnScreenNotify.SendIT("console tried to turn " + k + " on (blocked)", 3f);
            return;
        }

        RemoteSet(k, next);
        OnScreenNotify.SendIT("console: " + k + (next ? " on" : " off"), 3f);
    }

    private void PanicOff()
    {
        movement.DisableAll();
        visuals.DisableAll();
        hands.DisableAll();
        buzz.DisableAll();
        timeline.DisableAll();
        OnScreenNotify.SendIT("all mods off");
    }

    private List<string> ActiveList()
    {
        List<string> names = new();
        if (movement.SpeedEnabled) names.Add("Speed");
        if (movement.Pull.S.Enabled) names.Add("Pull");
        if (movement.Pull.S.JumpBoost) names.Add("JumpBoost");
        if (movement.LongArmsEnabled) names.Add("LongArms");
        if (movement.ReachEnabled) names.Add("Reach");
        if (movement.PredsEnabled) names.Add("Preds");
        if (NoSlip.Enabled) names.Add("NoSlip");
        if (movement.LowGravEnabled) names.Add("LowGrav");
        if (movement.AirBrakeEnabled) names.Add("Brake");
        if (movement.DashEnabled) names.Add("Dash");
        if (movement.FlyEnabled) names.Add("Fly");
        if (hands.PlatformsEnabled) names.Add("Platforms");
        if (visuals.MarkersEnabled) names.Add("Markers");
        if (visuals.TracersEnabled) names.Add("Tracers");
        if (movement.SpiderEnabled) names.Add("Spider");
        if (movement.SwingEnabled) names.Add("Swing");
        if (movement.StrafeEnabled) names.Add("Strafe");
        if (movement.SlingEnabled) names.Add("Slingshot");
        if (movement.TeleEnabled) names.Add("Teleport");
        if (visuals.BoxesEnabled) names.Add("Boxes");
        if (buzz.Enabled) names.Add("Close buzz");
        if (movement.RescueEnabled) names.Add("Rescue");
        if (timeline.RewindEnabled) names.Add("Rewind");
        if (timeline.GhostEnabled) names.Add("Ghost run");
        return names;
    }

    private string ActiveMods() => string.Join(", ", ActiveList().ToArray());

    private int CountActive() => ActiveList().Count;

    private void JoinRoom(string code)
    {
        if (string.IsNullOrEmpty(code) || PhotonNetworkController.Instance == null) return;

        if (PhotonNetwork.InRoom)
        {
            PhotonNetwork.Disconnect();
            return;
        }
        PhotonNetworkController.Instance.AttemptToJoinSpecificRoom(code, JoinType.Solo);
    }

    private IEnumerator RejoinRoutine(string code)
    {
        rejoining = true;

        if (PhotonNetwork.InRoom) PhotonNetwork.Disconnect();

        float waited = 0f;
        while ((PhotonNetwork.InRoom || !PhotonNetwork.IsConnectedAndReady) && waited < 15f)
        {
            waited += Time.unscaledDeltaTime;
            yield return null;
        }

        if (waited < 15f)
        {
            yield return new WaitForSeconds(0.5f);
            JoinRoom(code);
        }
        rejoining = false;
    }

    private class AnimF
    {
        public float Cur, Target, Rate;
    }

    private bool loggedDraw;
    private readonly Dictionary<string, AnimF> anims = new();
    private readonly Dictionary<string, int> seen = new();
    private readonly Dictionary<string, float> measured = new();
    private float uiAlpha = 1f, openAlpha = 1f;
    private int pendingTab = -1, pendingPull = -1, lastTab = -1, lastSub = -1;

    private static float Ease(float x)
    {
        x = Mathf.Clamp01(x);
        return x * x * (3f - 2f * x);
    }

    private float Anim(string key, float target, float rate = 14f)
    {
        if (!anims.TryGetValue(key, out AnimF? a))
        {
            a = new AnimF { Cur = target };
            anims[key] = a;
        }
        a.Target = target;
        a.Rate = rate;
        return a.Cur;
    }

    private float AnimR(string key, float target, float rate)
    {
        if (Event.current.type == EventType.Repaint) return Anim(key, target, rate);
        return anims.TryGetValue(key, out AnimF? a) ? a.Cur : target;
    }

    private float GetAnim(string key) => anims.TryGetValue(key, out AnimF? a) ? a.Cur : 0f;

    private void SetAnim(string key, float value)
    {
        if (!anims.TryGetValue(key, out AnimF? a))
        {
            a = new AnimF { Target = 1f, Rate = 11f };
            anims[key] = a;
        }
        a.Cur = value;
    }

    private void StepAnims(float dt)
    {
        foreach (AnimF a in anims.Values)
        {
            a.Cur = Mathf.Abs(a.Target - a.Cur) < 0.0005f
                ? a.Target
                : Mathf.Lerp(a.Cur, a.Target, 1f - Mathf.Exp(-a.Rate * dt));
        }
    }

    private readonly Dictionary<(string, int, int, int), string> keyCache = new();
    private readonly Dictionary<(string, string), string> catCache = new();
    private readonly Dictionary<(string, int), string> catIntCache = new();

    private string Key(string name)
    {
        seen.TryGetValue(name, out int n);
        seen[name] = n + 1;
        (string, int, int, int) k = (name, n, tab, pullTab);
        if (!keyCache.TryGetValue(k, out string? s))
        {
            s = name + "#" + n + "@" + tab + "." + pullTab;
            keyCache[k] = s;
        }
        return s;
    }

    private string Cat(string a, string b)
    {
        if (!catCache.TryGetValue((a, b), out string? s)) catCache[(a, b)] = s = a + b;
        return s;
    }

    private string Cat(string a, int b)
    {
        if (!catIntCache.TryGetValue((a, b), out string? s)) catIntCache[(a, b)] = s = a + b;
        return s;
    }

    private readonly string[] Titles = { WiInfo.Name, "made by dj" };
    private int titleIdx, titleLen, titlePhase, titleFrom;
    private float titleTimer;

    private void StepTitle(float dt)
    {
        if (!Cfg.TitleAnimated.Value)
        {
            titleIdx = 0;
            titleLen = Titles[0].Length;
            titlePhase = 1;
            titleTimer = 0f;
            return;
        }

        string full = Titles[titleIdx];
        titleTimer += dt;
        switch (titlePhase)
        {
            case 0:
                titleLen = Mathf.Min(full.Length, Mathf.FloorToInt(titleTimer * 11f));
                if (titleLen >= full.Length) { titlePhase = 1; titleTimer = 0f; }
                break;
            case 1:
                if (titleTimer >= 2.2f) { titlePhase = 2; titleTimer = 0f; titleFrom = full.Length; }
                break;
            case 2:
                titleLen = Mathf.Max(0, titleFrom - Mathf.FloorToInt(titleTimer * 20f));
                if (titleLen <= 0) { titlePhase = 3; titleTimer = 0f; }
                break;
            default:
                if (titleTimer >= 0.45f)
                {
                    titleIdx = (titleIdx + 1) % Titles.Length;
                    titlePhase = 0;
                    titleTimer = 0f;
                }
                break;
        }
    }

    private void Tex(Rect r, Color c, Texture? t = null)
    {
        Color old = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * uiAlpha);
        GUI.DrawTexture(r, t != null ? t : Texture2D.whiteTexture);
        GUI.color = old;
    }

    private void TexUV(Rect r, Color c, Texture t, Rect uv)
    {
        Color old = GUI.color;
        GUI.color = new Color(c.r, c.g, c.b, c.a * uiAlpha);
        GUI.DrawTextureWithTexCoords(r, t, uv);
        GUI.color = old;
    }

    private void Pill(Rect r, Color c)
    {
        if (circleTex == null || r.width < 1f) return;
        float h = r.height;
        float cap = h * 0.5f;
        if (r.width <= h)
        {
            Tex(r, c, circleTex);
            return;
        }
        TexUV(new Rect(r.x, r.y, cap, h), c, circleTex, new Rect(0f, 0f, 0.5f, 1f));
        TexUV(new Rect(r.xMax - cap, r.y, cap, h), c, circleTex, new Rect(0.5f, 0f, 0.5f, 1f));
        Tex(new Rect(r.x + cap, r.y, r.width - h, h), c);
    }

    private bool Toggle(bool value, string label, bool notify = true)
    {
        Rect r = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));
        string key = Key(Cat("tg:", label));
        float on = AnimR(key, value ? 1f : 0f, 20f);
        float hv = AnimR(Cat(key, "h"), r.Contains(Event.current.mousePosition) ? 1f : 0f, 14f);

        if (Event.current.type == EventType.Repaint)
        {
            GUI.Label(new Rect(r.x, r.y, r.width - 52f, r.height), label, rowStyle);

            Rect track = new Rect(r.xMax - 44f, r.y + 4f, 40f, 18f);
            Color off = Color.Lerp(new Color(0.22f, 0.22f, 0.27f, 1f), new Color(0.3f, 0.3f, 0.36f, 1f), hv);
            Pill(track, Color.Lerp(off, accentColor, on));

            float size = 14f + hv * 1.5f;
            float kw = size + Mathf.Sin(on * Mathf.PI) * 6f;
            float x = Mathf.Lerp(track.x + 2f, track.xMax - 2f - kw, on);
            Pill(new Rect(x, track.y + (track.height - size) * 0.5f, kw, size), Color.white);
        }

        bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
        bool next = clicked ? !value : value;
        HoverSound(key, r.Contains(Event.current.mousePosition));
        if (next != value)
        {
            Sfx.Play(next ? Snd.On : Snd.Off);
            if (notify) OnScreenNotify.SendIT(label + (next ? " on" : " off"));
        }
        return next;
    }

    private bool Btn(string text, float width = 0f, bool selected = false)
    {
        Rect r = width > 0f
            ? GUILayoutUtility.GetRect(width, 26f, GUILayout.Width(width))
            : GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));
        string bk = Key(Cat("bt:", text));
        bool over = r.Contains(Event.current.mousePosition);
        float hv = AnimR(bk, over ? 1f : 0f, 18f);
        float pr = AnimR(Cat(bk, "p"), over && Mouse.current != null && Mouse.current.leftButton.isPressed ? 1f : 0f, 30f);

        if (Event.current.type == EventType.Repaint)
        {
            Rect bg = new Rect(r.x + pr, r.y + pr, r.width - pr * 2f, r.height - pr * 2f);
            Color baseCol = selected ? Color.Lerp(accentColor, hoverColor, hv * 0.25f) : Color.Lerp(buttonColor, hoverColor, hv);
            Tex(bg, Color.Lerp(baseCol, accentColor, pr * 0.35f));
            GUI.Label(r, text, centerStyle);
        }
        bool clicked = GUI.Button(r, GUIContent.none, GUIStyle.none);
        if (clicked) Sfx.Play(Snd.Click);
        HoverSound(bk, over);
        return clicked;
    }

    private int ThemePicker(int sel)
    {
        Rect r = GUILayoutUtility.GetRect(0f, 34f, GUILayout.ExpandWidth(true));
        const float size = 22f, step = 32f;
        float startX = r.xMax - (Themes.Length - 1) * step - size - 4f;

        if (Event.current.type == EventType.Repaint)
            GUI.Label(new Rect(r.x, r.y, startX - r.x - 6f, r.height), Cat("Theme  ", ThemeNames[sel]), rowStyle);

        int result = sel;
        for (int i = 0; i < Themes.Length; i++)
        {
            Rect c = new Rect(startX + i * step, r.y + (r.height - size) * 0.5f, size, size);
            string k = Key(Cat("th:", i));
            float on = AnimR(k, i == sel ? 1f : 0f, 18f);
            float hv = AnimR(Cat(k, "h"), c.Contains(Event.current.mousePosition) ? 1f : 0f, 16f);

            if (Event.current.type == EventType.Repaint)
            {
                if (on > 0.01f)
                {
                    float e = 4f * on;
                    Tex(new Rect(c.x - e, c.y - e, c.width + e * 2f, c.height + e * 2f), new Color(1f, 1f, 1f, on), circleTex);
                    float g = 2f * on;
                    Tex(new Rect(c.x - g, c.y - g, c.width + g * 2f, c.height + g * 2f), cardColor, circleTex);
                }
                float h = hv * 1.5f;
                Tex(new Rect(c.x - h, c.y - h, c.width + h * 2f, c.height + h * 2f), Themes[i].accent, circleTex);
                if (Themes[i].alt != Themes[i].accent)
                    Tex(new Rect(c.x + 6f - h, c.y + 6f - h, c.width - 12f + h * 2f, c.height - 12f + h * 2f), Themes[i].alt, circleTex);
            }
            if (GUI.Button(c, GUIContent.none, GUIStyle.none))
            {
                result = i;
                if (i != sel) Sfx.Play(Snd.Click);
            }
        }
        return result;
    }

    private int Segmented(int sel, string[] names)
    {
        Rect r = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));
        return SegmentedAt(r, sel, names);
    }

    private int SegRow(string label, int sel, string[] names)
    {
        Rect r = GUILayoutUtility.GetRect(0f, 26f, GUILayout.ExpandWidth(true));
        const float lw = 92f;
        if (Event.current.type == EventType.Repaint)
            GUI.Label(new Rect(r.x, r.y, lw, r.height), label, rowStyle);
        return SegmentedAt(new Rect(r.x + lw, r.y, r.width - lw, r.height), sel, names);
    }

    private int SegmentedAt(Rect r, int sel, string[] names)
    {
        float pos = AnimR(Key(Cat(Cat("sg:", keyScope), names[0])), sel, 14f);
        float w = r.width / names.Length;

        if (Event.current.type == EventType.Repaint)
        {
            Tex(r, buttonColor);
            Tex(new Rect(r.x + pos * w, r.y, w, r.height), accentColor);
        }

        int result = sel;
        for (int i = 0; i < names.Length; i++)
        {
            Rect cell = new Rect(r.x + i * w, r.y, w, r.height);
            float on = Mathf.Clamp01(1f - Mathf.Abs(pos - i));
            centerStyle!.normal.textColor = Color.Lerp(new Color(0.72f, 0.72f, 0.78f, 1f), Color.white, on);
            GUI.Label(cell, names[i], centerStyle);
            if (GUI.Button(cell, GUIContent.none, GUIStyle.none)) result = i;
        }
        centerStyle!.normal.textColor = Color.white;
        if (result != sel) Sfx.Play(Snd.Click);
        return result;
    }

    private void Expand(bool show, Action body)
    {
        string key = Key("ex");
        float a = Anim(key, show ? 1f : 0f, 18f);
        if (a <= 0.004f && !show) return;

        float full = measured.TryGetValue(key, out float m) ? m : 120f;

        float oldAlpha = uiAlpha;
        uiAlpha = oldAlpha * a;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);

        if (a >= 0.995f) GUILayout.BeginVertical();
        else GUILayout.BeginVertical(GUILayout.Height(Mathf.Round(full * a)));

        GUILayout.BeginVertical();
        body();
        GUILayout.EndVertical();
        if (Event.current.type == EventType.Repaint)
        {
            Rect last = GUILayoutUtility.GetLastRect();
            if (last.height > 1f) measured[key] = last.height;
        }

        GUILayout.EndVertical();

        uiAlpha = oldAlpha;
        GUI.color = new Color(1f, 1f, 1f, uiAlpha);
    }

    private float Slider(string label, float value, float min, float max, string format = "F2")
        => SliderCore(label, value, min, max, false, format);

    private int IntSlider(string label, int value, int min, int max)
        => Mathf.RoundToInt(SliderCore(label, value, min, max, true, "F0"));

    private float SliderCore(string label, float value, float min, float max, bool snap, string format)
    {
        Rect r = GUILayoutUtility.GetRect(0f, 38f, GUILayout.ExpandWidth(true));
        int id = GUIUtility.GetControlID(FocusType.Passive);
        Rect hit = new Rect(r.x, r.y + 18f, r.width, 20f);
        Event ev = Event.current;
        bool hot = GUIUtility.hotControl == id;
        float next = value;

        switch (ev.GetTypeForControl(id))
        {
            case EventType.MouseDown:
                if (ev.button == 0 && hit.Contains(ev.mousePosition))
                {
                    GUIUtility.hotControl = id;
                    next = FromMouse(r, ev.mousePosition.x, min, max, snap);
                    ev.Use();
                }
                break;
            case EventType.MouseDrag:
                if (hot)
                {
                    next = FromMouse(r, ev.mousePosition.x, min, max, snap);
                    ev.Use();
                }
                break;
            case EventType.MouseUp:
                if (hot)
                {
                    GUIUtility.hotControl = 0;
                    ev.Use();
                }
                break;
        }
        hot = GUIUtility.hotControl == id;
        if (!Mathf.Approximately(next, value)) Sfx.Tick(Mathf.InverseLerp(min, max, next));

        string key = Key(Cat(Cat("sl:", keyScope), label));
        float frac = Mathf.InverseLerp(min, max, next);
        float shown = AnimR(key, frac, hot ? 50f : 20f);
        float grow = AnimR(Cat(key, "g"), hot || hit.Contains(ev.mousePosition) ? 1f : 0f, 16f);

        if (ev.type == EventType.Repaint)
        {
            string text = snap ? Mathf.RoundToInt(next).ToString() : next.ToString(format);
            Rect row = new Rect(r.x, r.y, r.width, 20f);
            GUI.Label(row, label, rowStyle);
            GUI.Label(row, text, valueStyle);

            Rect track = new Rect(r.x + 8f, r.y + 27f, r.width - 16f, 6f);
            Pill(track, trackColor);
            Pill(new Rect(track.x, track.y, shown * track.width, track.height), accentColor);

            float size = Mathf.Lerp(12f, 17f, grow);
            float cx = track.x + shown * track.width;
            Tex(new Rect(cx - size * 0.5f, track.y + track.height * 0.5f - size * 0.5f, size, size), Color.white, circleTex);
        }
        return next;
    }

    private static float FromMouse(Rect r, float mouseX, float min, float max, bool snap)
    {
        float t = Mathf.InverseLerp(r.x + 8f, r.xMax - 8f, mouseX);
        float v = Mathf.Lerp(min, max, t);
        return snap ? Mathf.Round(v) : v;
    }

    private static Texture2D MakeCircle()
    {
        const int size = 64;
        Texture2D t = new Texture2D(size, size, TextureFormat.RGBA32, false);
        t.filterMode = FilterMode.Bilinear;
        t.wrapMode = TextureWrapMode.Clamp;
        float c = (size - 1) * 0.5f;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float d = Mathf.Sqrt((x - c) * (x - c) + (y - c) * (y - c));
                float a = Mathf.Clamp01(c + 0.5f - d);
                t.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    private void BuildStyles()
    {
        foreach (Texture2D old in styleTex) if (old != null) UnityEngine.Object.Destroy(old);
        styleTex.Clear();

        Texture2D windowTex = Solid(windowColor);
        Texture2D buttonTex = Solid(buttonColor);
        Texture2D accentTex = Solid(accentColor);
        Texture2D trackTex = Solid(trackColor);

        if (circleTex == null) circleTex = MakeCircle();

        cardStyle = new GUIStyle();
        cardStyle.normal.background = Solid(cardColor);
        cardStyle.padding = new RectOffset(10, 10, 8, 8);
        cardStyle.margin = new RectOffset(0, 0, 0, 6);

        windowStyle = new GUIStyle(GUI.skin.window);
        SetBackground(windowStyle, windowTex);
        windowStyle.border = new RectOffset(0, 0, 0, 0);
        windowStyle.padding = new RectOffset(12, 12, 10, 12);
        SetText(windowStyle, Color.white);

        buttonStyle = new GUIStyle(GUI.skin.button);
        SetBackground(buttonStyle, buttonTex);
        SetText(buttonStyle, Color.white);

        tabStyle = new GUIStyle(buttonStyle);
        tabActiveStyle = new GUIStyle(buttonStyle);
        SetBackground(tabActiveStyle, accentTex);

        selectStyle = new GUIStyle(buttonStyle);
        selectStyle.onNormal.background = accentTex;
        selectStyle.onHover.background = accentTex;
        selectStyle.onActive.background = accentTex;
        selectStyle.onFocused.background = accentTex;

        labelStyle = new GUIStyle(GUI.skin.label);
        SetText(labelStyle, Color.white);

        titleStyle = new GUIStyle(labelStyle) { fontSize = 18, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleLeft };
        titleStyle.padding = new RectOffset(0, 0, 0, 0);
        SetText(titleStyle, Color.white);

        tabText = new GUIStyle(labelStyle) { fontSize = 13, alignment = TextAnchor.MiddleCenter };
        rowStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleLeft };
        valueStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleRight };
        SetText(valueStyle, new Color(0.75f, 0.75f, 0.8f, 1f));
        centerStyle = new GUIStyle(labelStyle) { alignment = TextAnchor.MiddleCenter };

        headerStyle = new GUIStyle(labelStyle) { fontStyle = FontStyle.Bold };
        SetText(headerStyle, accentColor);

        toggleStyle = new GUIStyle(GUI.skin.toggle);
        SetText(toggleStyle, Color.white);

        sliderStyle = new GUIStyle(GUI.skin.horizontalSlider);
        sliderStyle.normal.background = trackTex;
        sliderStyle.hover.background = trackTex;
        sliderStyle.active.background = trackTex;

        thumbStyle = new GUIStyle(GUI.skin.horizontalSliderThumb);
        thumbStyle.normal.background = accentTex;
        thumbStyle.hover.background = accentTex;
        thumbStyle.active.background = accentTex;
    }

    private static readonly List<Texture2D> styleTex = new();

    private static Texture2D Solid(Color c)
    {
        Texture2D t = new Texture2D(1, 1);
        styleTex.Add(t);
        t.SetPixel(0, 0, c);
        t.Apply();
        t.hideFlags = HideFlags.HideAndDontSave;
        return t;
    }

    private static void SetBackground(GUIStyle s, Texture2D t)
    {
        s.normal.background = t;
        s.hover.background = t;
        s.active.background = t;
        s.focused.background = t;
        s.onNormal.background = t;
        s.onHover.background = t;
        s.onActive.background = t;
        s.onFocused.background = t;
    }

    private static void SetText(GUIStyle s, Color c)
    {
        s.normal.textColor = c;
        s.hover.textColor = c;
        s.active.textColor = c;
        s.focused.textColor = c;
        s.onNormal.textColor = c;
        s.onHover.textColor = c;
        s.onActive.textColor = c;
        s.onFocused.textColor = c;
    }
}
