using GorillaNetworking;
using Photon.Pun;
using UnityEngine;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting.Core;

public partial class Main
{
    private HandMenu? handMenu;
    private readonly HmTheme handTheme = new();
    private readonly Dictionary<string, int> handModSent = new();
    private static readonly string[] OffOn = { "Off", "On" };
    private float handKickArmedUntil;

    private PullConfig HandS => movement.Pull.S;

    private void StartHandMenu()
    {
        handMenu = new HandMenu(
            BuildHandTabs(),
            handTheme,
            HandTitle,
            () => titlePhase == 0 || titlePhase == 2,
            () => loader.Done,
            () => PhotonNetwork.Disconnect(),
            PanicOff,
            () => updater.Available,
            HandUpdateScreen);
    }

    private string handTitleCache = "";
    private int handTitleKey = -1;

    private string HandTitle()
    {
        int key = titleIdx * 1000 + titleLen;
        if (key != handTitleKey)
        {
            handTitleKey = key;
            string full = Titles[titleIdx];
            handTitleCache = full.Substring(0, Mathf.Clamp(titleLen, 0, full.Length));
        }
        return handTitleCache;
    }

    private void SyncHandTheme()
    {
        handTheme.Panel = windowColor;
        handTheme.Card = cardColor;
        handTheme.Button = buttonColor;
        handTheme.Hover = hoverColor;
        handTheme.Track = trackColor;
        handTheme.Accent = accentColor;
        handTheme.Alt = altColor;
    }

    private List<HmTab> BuildHandTabs() => new List<HmTab>
    {
        new HmTab { Name = "Movement", Build = HandMovement },
        new HmTab { Name = "Pull", Build = HandPull },
        new HmTab { Name = "Hands", Build = HandHands },
        new HmTab { Name = "Visuals", Build = HandVisuals },
        new HmTab { Name = "Room", Build = HandRoom },
        new HmTab { Name = "Soundboard", Build = HandSoundboard },
        new HmTab { Name = "Info", Build = HandInfo },
        new HmTab { Name = "Settings", Build = HandSettings },
        new HmTab { Name = "Console", Build = HandConsole, Visible = () => consoleAdmin.IsAdmin && Cfg.ConsoleEnabled.Value },
    };

    private static List<HmItem> HandColor(ColorSpec c, bool withDistance)
    {
        return new List<HmItem>
        {
            HmItem.Pick("Color", withDistance ? ColorSpec.NamesWithDistance : ColorSpec.Names, () => c.Mode, v => c.Mode = v),
            HmItem.Num("Hue", () => c.Hue, v => c.Hue = v, 0f, 1f).When(() => c.Mode == 1),
            HmItem.Num("Saturation", () => c.Sat, v => c.Sat = v, 0f, 1f).When(() => c.Mode == 1),
            HmItem.Num("Rainbow speed", () => c.RainbowSpeed, v => c.RainbowSpeed = v, 0.02f, 1f).When(() => c.Mode == 2),
        };
    }

    private List<HmItem> HandMovement()
    {
        Movement m = movement;
        return new List<HmItem>
        {
            HmItem.Toggle("Preds", () => m.PredsEnabled, v => m.PredsEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Lead (s)", () => m.PredLead, v => m.PredLead = v, 0f, 0.15f, "F3"),
                HmItem.Num("Starts at (m/s)", () => m.PredMinSpeed, v => m.PredMinSpeed = v, 1f, 8f, "F1"),
                HmItem.Num("Full at (m/s)", () => m.PredFullSpeed, v => m.PredFullSpeed = v, 2f, 12f, "F1"),
                HmItem.Num("Max shift (m)", () => m.PredMax, v => m.PredMax = v, 0.02f, 0.5f),
                HmItem.Num("Smoothing", () => m.PredSmooth, v => m.PredSmooth = v, 0f, 0.9f),
                HmItem.Toggle("Lock arm length", () => m.PredLockLength, v => m.PredLockLength = v, null, false),
                HmItem.Pick("Hands", HandNames, () => m.PredHand, v => m.PredHand = v),
            }),
            HmItem.Toggle("Speed", () => m.SpeedEnabled, v => m.SpeedEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Jump boost", () => m.SpeedFactor, v => m.SpeedFactor = v, 1f, 2.2f),
                HmItem.Num("Top speed", () => m.SpeedMaxFactor, v => m.SpeedMaxFactor = v, 1f, 2.2f),
            }),
            HmItem.Toggle("Long arms", () => m.LongArmsEnabled, v => m.LongArmsEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Scale", () => m.LongArmsFactor, v => m.LongArmsFactor = v, 1f, 2f),
            }),
            HmItem.Toggle("Reach", () => m.ReachEnabled, v => m.ReachEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Arm length", () => m.ReachFactor, v => m.ReachFactor = v, 1f, 2f),
                HmItem.Num("Unstick distance", () => m.ReachStickFactor, v => m.ReachStickFactor = v, 1f, 3f),
            }),
            HmItem.Open("Check mode", () => new List<HmItem>
            {
                HmItem.Toggle("Hide arms on head", () => m.NoCheckArms, v => m.NoCheckArms = v),
                HmItem.Toggle("Pause pull in checks", () => m.NoCheckPull, v => m.NoCheckPull = v),
                HmItem.Num("Needs speed (m/s)", () => m.PullQuietSpeed, v => m.PullQuietSpeed = v, 1f, 6f, "F1"),
            }),
            HmItem.Toggle("Spider", () => m.SpiderEnabled, v => m.SpiderEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Range", () => m.SpiderRange, v => m.SpiderRange = v, 5f, 100f, "F0"),
                HmItem.Num("Pull", () => m.SpiderPull, v => m.SpiderPull = v, 5f, 40f, "F0"),
                HmItem.Num("Max speed", () => m.SpiderMax, v => m.SpiderMax = v, 6f, 30f, "F0"),
                HmItem.Pick("Button", Movement.ButtonNames, () => m.SpiderButton, v => m.SpiderButton = v),
                HmItem.Pick("Aim", Movement.DirectionNames, () => m.SpiderAim, v => m.SpiderAim = v),
            }),
            HmItem.Toggle("Swing", () => m.SwingEnabled, v => m.SwingEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Range", () => m.SwingRange, v => m.SwingRange = v, 5f, 100f, "F0"),
                HmItem.Num("Reel in", () => m.SwingReel, v => m.SwingReel = v, 0f, 8f, "F1"),
                HmItem.Num("Rope tightness", () => m.SwingStiff, v => m.SwingStiff = v, 15f, 120f, "F0"),
                HmItem.Num("Max speed", () => m.SwingMax, v => m.SwingMax = v, 8f, 45f, "F0"),
                HmItem.Pick("Button", Movement.ButtonNames, () => m.SwingButton, v => m.SwingButton = v),
                HmItem.Pick("Aim", Movement.DirectionNames, () => m.SwingAim, v => m.SwingAim = v),
            }),
            HmItem.Toggle("Rescue", () => m.RescueEnabled, v => m.RescueEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Fall distance", () => m.RescueDrop, v => m.RescueDrop = v, 6f, 40f, "F0"),
            }),
            HmItem.Toggle("Rewind", () => timeline.RewindEnabled, v => timeline.RewindEnabled = v, () => new List<HmItem>
            {
                HmItem.Pick("Hold", Movement.ButtonNames, () => timeline.RewindButton, v => timeline.RewindButton = v),
                HmItem.Num("Speed", () => timeline.RewindSpeed, v => timeline.RewindSpeed = v, 0.5f, 4f, "F1"),
                HmItem.Num("History (s)", () => timeline.RewindSeconds, v => timeline.RewindSeconds = v, 5f, 60f, "F0", 5f),
            }),
            HmItem.Toggle("Ghost run", () => timeline.GhostEnabled, v => timeline.GhostEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Opacity", () => timeline.GhostOpacity, v => timeline.GhostOpacity = v, 0.1f, 1f),
                HmItem.Do("Start new run", timeline.NewAttempt),
            }),
            HmItem.Toggle("Strafe", () => m.StrafeEnabled, v => m.StrafeEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Turn", () => m.StrafeTurn, v => m.StrafeTurn = v, 0.5f, 8f, "F1"),
                HmItem.Pick("Button", Movement.ButtonNames, () => m.StrafeButton, v => m.StrafeButton = v),
                HmItem.Pick("Aim", Movement.DirectionNames, () => m.StrafeAim, v => m.StrafeAim = v),
            }),
            HmItem.Toggle("Slingshot", () => m.SlingEnabled, v => m.SlingEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Power", () => m.SlingPower, v => m.SlingPower = v, 4f, 40f, "F0"),
                HmItem.Num("Max speed", () => m.SlingMax, v => m.SlingMax = v, 8f, 40f, "F0"),
                HmItem.Pick("Button", Movement.ButtonNames, () => m.SlingButton, v => m.SlingButton = v),
                HmItem.Pick("Hand", Movement.HandNames, () => m.SlingHand, v => m.SlingHand = v),
            }),
            HmItem.Toggle("Point teleport", () => m.TeleEnabled, v => m.TeleEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Range", () => m.TeleRange, v => m.TeleRange = v, 5f, 100f, "F0"),
                HmItem.Pick("Hold, release to go", Movement.ButtonNames, () => m.TeleButton, v => m.TeleButton = v),
                HmItem.Pick("Aim", Movement.DirectionNames, () => m.TeleDirection, v => m.TeleDirection = v),
            }),
            HmItem.Do("Set checkpoint", () =>
            {
                m.SetCheckpoint();
                OnScreenNotify.SendIT("checkpoint set");
            }),
            HmItem.Do("Go to checkpoint", () => m.GoToCheckpoint()),
            HmItem.Toggle("No slip (grip ice)", () => NoSlip.Enabled, v => NoSlip.Enabled = v),
            HmItem.Toggle("Low gravity", () => m.LowGravEnabled, v => m.LowGravEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Amount", () => m.LowGravFraction, v => m.LowGravFraction = v, 0f, 1f),
            }),
            HmItem.Toggle("Air brake", () => m.AirBrakeEnabled, v => m.AirBrakeEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Strength", () => m.AirBrakeStrength, v => m.AirBrakeStrength = v, 0.03f, 0.5f),
                HmItem.Toggle("Slow vertical", () => m.AirBrakeVertical, v => m.AirBrakeVertical = v, null, false),
                HmItem.Pick("Hold", Movement.BrakeInputNames, () => m.AirBrakeInput, v => m.AirBrakeInput = v),
            }),
            HmItem.Toggle("Dash", () => m.DashEnabled, v => m.DashEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Power", () => m.DashPower, v => m.DashPower = v, 1f, 12f, "F1"),
                HmItem.Num("Max speed", () => m.DashMax, v => m.DashMax = v, 6f, 40f, "F1"),
                HmItem.Num("Cooldown (s)", () => m.DashCooldown, v => m.DashCooldown = v, 0f, 5f),
                HmItem.Toggle("Flat dash", () => m.DashFlat, v => m.DashFlat = v, null, false),
                HmItem.Pick("Button", Movement.ButtonNames, () => m.DashButton, v => m.DashButton = v),
                HmItem.Pick("Direction", Movement.DirectionNames, () => m.DashDirection, v => m.DashDirection = v),
            }),
            HmItem.Toggle("Fly", () => m.FlyEnabled, v => m.FlyEnabled = v, () => new List<HmItem>
            {
                HmItem.Num("Speed", () => m.FlySpeed, v => m.FlySpeed = v, 2f, 25f, "F1"),
                HmItem.Num("Floatiness", () => m.FlySmooth, v => m.FlySmooth = v, 0f, 0.95f),
                HmItem.Toggle("Stop on release", () => m.FlyStopOnRelease, v => m.FlyStopOnRelease = v, null, false),
                HmItem.Pick("Button", Movement.ButtonNames, () => m.FlyButton, v => m.FlyButton = v),
                HmItem.Pick("Direction", Movement.DirectionNames, () => m.FlyDirection, v => m.FlyDirection = v),
            }),
        };
    }

    private List<HmItem> HandPull() => new List<HmItem>
    {
        HmItem.Toggle("Pull Mod", () => HandS.Enabled, v => HandS.Enabled = v),
        HmItem.Open("Push", HandPullPush),
        HmItem.Open("Feel", HandPullFeel),
        HmItem.Open("Input", HandPullInput),
        HmItem.Open("Jump", HandPullJump),
        HmItem.Open("Saves", HandPullSaves, true),
    };

    private List<HmItem> HandPullPush() => new List<HmItem>
    {
        HmItem.Pick("Mode", ModeNames, () => HandS.Mode, v => HandS.Mode = v),
        HmItem.Num("Power", () => HandS.Strength, v => HandS.Strength = v, 0f, 0.1f, "F3"),
        HmItem.Num("Max pull", () => HandS.Limit, v => HandS.Limit = v, 0.02f, 1f, "F3"),
        HmItem.Int("Pull length", () => HandS.PushTicks, v => HandS.PushTicks = v, 1, 25),
        HmItem.Do("Light", () => PullQuickPresets.Light(HandS)),
        HmItem.Do("Medium", () => PullQuickPresets.Medium(HandS)),
        HmItem.Do("Heavy", () => PullQuickPresets.Heavy(HandS)),
    };

    private List<HmItem> HandPullFeel() => new List<HmItem>
    {
        HmItem.Num("Flat pull", () => HandS.FlatGain, v => HandS.FlatGain = v, 0f, 3f),
        HmItem.Toggle("Vertical pull", () => HandS.UseVertical, v => HandS.UseVertical = v, () => new List<HmItem>
        {
            HmItem.Num("Vertical amount", () => HandS.VerticalGain, v => HandS.VerticalGain = v, 0f, 3f),
            HmItem.Num("Uphill", () => HandS.ClimbGain, v => HandS.ClimbGain = v, 0f, 0.2f, "F3"),
            HmItem.Num("Downhill", () => HandS.FallGain, v => HandS.FallGain = v, 0f, 0.2f, "F3"),
        }),
        HmItem.Num("Speed bonus", () => HandS.SpeedScaling, v => HandS.SpeedScaling = v, 0f, 0.01f, "F4"),
        HmItem.Num("Heavy bonus x", () => HandS.HeavyScaling, v => HandS.HeavyScaling = v, 1f, 4f),
        HmItem.Num("Heavy max x", () => HandS.HeavyLimit, v => HandS.HeavyLimit = v, 1f, 3f),
        HmItem.Toggle("Speed clamp", () => HandS.CapSpeed, v => HandS.CapSpeed = v, () => new List<HmItem>
        {
            HmItem.Num("Max speed", () => HandS.SpeedCap, v => HandS.SpeedCap = v, 5f, 40f, "F1"),
        }),
        HmItem.Num("Min speed", () => HandS.MinSpeed, v => HandS.MinSpeed = v, 0f, 10f, "F1"),
        HmItem.Do("Reset tuning", () => HandS.ResetTuning()),
    };

    private List<HmItem> HandPullInput() => new List<HmItem>
    {
        HmItem.Pick("Hand", HandNames, () => HandS.Hand, v => HandS.Hand = v),
        HmItem.Pick("Activate", ActivationNames, () => HandS.Activation, v => HandS.Activation = v),
        HmItem.Pick("Button", PullInputs.Names, () => HandS.InputIndex, v => HandS.InputIndex = v),
        HmItem.Num("Grip amount", () => HandS.GripThreshold, v => HandS.GripThreshold = v, 0.1f, 0.95f),
        HmItem.Num("Cooldown (s)", () => HandS.Rearm, v => HandS.Rearm = v, 0f, 2f)
            .When(() => HandS.Activation == (int)PullEngine.ActivationType.OnRelease),
    };

    private List<HmItem> HandPullJump() => new List<HmItem>
    {
        HmItem.Toggle("Jump boost", () => HandS.JumpBoost, v => HandS.JumpBoost = v),
        HmItem.Toggle("Only with Pull Mod", () => HandS.JumpOnlyWithPull, v => HandS.JumpOnlyWithPull = v),
        HmItem.Num("Max jump speed", () => HandS.JumpSpeed, v => HandS.JumpSpeed = v, 1f, 15f, "F1"),
        HmItem.Num("Jump multiplier", () => HandS.JumpMultiplier, v => HandS.JumpMultiplier = v, 1f, 3f),
    };

    private List<HmItem> HandPullSaves()
    {
        List<HmItem> list = new List<HmItem>
        {
            HmItem.Do("Save new preset", () =>
            {
                PullPresetStore.Save("hand" + DateTime.Now.ToString("HHmmss"), HandS);
                presetList = PullPresetStore.List();
            }),
            HmItem.Do("Copy settings code", () =>
            {
                GUIUtility.systemCopyBuffer = PullPresetStore.Export(HandS);
                OnScreenNotify.SendIT("settings code copied");
            }),
            HmItem.Do("Paste settings code", () =>
            {
                OnScreenNotify.SendIT(PullPresetStore.Import(GUIUtility.systemCopyBuffer, HandS) ? "settings loaded" : "that is not a settings code");
            }),
        };
        foreach (string name in PullPresetStore.List())
        {
            string n = name;
            list.Add(HmItem.Do("Load " + n, () => PullPresetStore.Load(n, HandS)));
            list.Add(HmItem.Do("Delete " + n, () => PullPresetStore.Delete(n)));
        }
        return list;
    }

    private List<HmItem> HandHands()
    {
        Hands h = hands;
        List<HmItem> platformColor = HandColor(h.PlatformColor, false);
        List<HmItem> items = new List<HmItem>
        {
            HmItem.Num("Size", () => h.PlatformSize, v => h.PlatformSize = v, 0.5f, 3f),
            HmItem.Num("Thickness", () => h.PlatformThickness, v => h.PlatformThickness = v, 0.005f, 0.2f, "F3"),
            HmItem.Num("Width", () => h.PlatformWidth, v => h.PlatformWidth = v, 0.1f, 0.8f),
            HmItem.Num("Length", () => h.PlatformLength, v => h.PlatformLength = v, 0.1f, 0.8f),
            HmItem.Num("Offset below hand", () => h.PlatformOffset, v => h.PlatformOffset = v, 0f, 0.2f, "F3"),
            HmItem.Num("Opacity", () => h.PlatformOpacity, v => h.PlatformOpacity = v, 0.1f, 1f),
            HmItem.Num("Stay after release (s)", () => h.PlatformLinger, v => h.PlatformLinger = v, 0f, 3f),
            HmItem.Toggle("Left hand", () => h.PlatformLeft, v => h.PlatformLeft = v, null, false),
            HmItem.Toggle("Right hand", () => h.PlatformRight, v => h.PlatformRight = v, null, false),
            HmItem.Toggle("Visible", () => h.PlatformsVisible, v => h.PlatformsVisible = v, null, false),
        };
        items.AddRange(platformColor);
        return new List<HmItem>
        {
            HmItem.Toggle("Platforms", () => h.PlatformsEnabled, v => h.PlatformsEnabled = v, () => items),
        };
    }

    private List<HmItem> HandVisuals()
    {
        Visuals vz = visuals;
        List<HmItem> tracers = new List<HmItem>
        {
            HmItem.Pick("Type", Visuals.TracerTypeNames, () => vz.TracerType, v => vz.TracerType = v),
            HmItem.Pick("From", OriginNames, () => vz.TracerOrigin, v => vz.TracerOrigin = v),
            HmItem.Num("Width", () => vz.TracerWidth, v => vz.TracerWidth = v, 0.002f, 0.08f, "F3"),
            HmItem.Num("End width", () => vz.TracerEndWidth, v => vz.TracerEndWidth = v, 0f, 1f),
            HmItem.Num("Opacity", () => vz.TracerOpacity, v => vz.TracerOpacity = v, 0.05f, 1f),
            HmItem.Num("End opacity", () => vz.TracerEndOpacity, v => vz.TracerEndOpacity = v, 0f, 1f),
            HmItem.Num("Aim height", () => vz.TracerHeight, v => vz.TracerHeight = v, 0f, 2f),
            HmItem.Num("Hide closer than", () => vz.TracerMinDist, v => vz.TracerMinDist = v, 0f, 20f, "F1"),
            HmItem.Toggle("Limit distance", () => vz.TracerLimit, v => vz.TracerLimit = v, null, false),
            HmItem.Num("Max distance", () => vz.TracerMaxDist, v => vz.TracerMaxDist = v, 5f, 150f, "F0").When(() => vz.TracerLimit),
            HmItem.Toggle("Fade with distance", () => vz.TracerFade, v => vz.TracerFade = v, null, false),
            HmItem.Toggle("Through walls", () => vz.TracerThroughWalls, v => vz.TracerThroughWalls = v, null, false),
        };

        List<HmItem> tracerColors = HandColor(vz.TracerColor, true);
        foreach (HmItem ci in tracerColors)
        {
            Func<bool>? before = ci.Visible;
            if (before == null) ci.Visible = () => vz.TracerType != 1;
            else ci.Visible = () => before() && vz.TracerType != 1;
        }
        tracers.AddRange(tracerColors);

        List<HmItem> markers = new List<HmItem>
        {
            HmItem.Num("Lead (s)", () => vz.MarkTime, v => vz.MarkTime = v, 0.05f, 1f),
            HmItem.Num("Size", () => vz.MarkSize, v => vz.MarkSize = v, 0.03f, 0.6f),
            HmItem.Num("Opacity", () => vz.MarkOpacity, v => vz.MarkOpacity = v, 0.1f, 1f),
            HmItem.Toggle("Through walls", () => vz.MarkThroughWalls, v => vz.MarkThroughWalls = v, null, false),
        };
        markers.AddRange(HandColor(vz.MarkColor, true));

        List<HmItem> boxes = new List<HmItem>
        {
            HmItem.Num("Width", () => vz.BoxWidth, v => vz.BoxWidth = v, 0.2f, 1.2f),
            HmItem.Num("Height", () => vz.BoxHeight, v => vz.BoxHeight = v, 0.3f, 2f),
            HmItem.Num("Lift", () => vz.BoxLift, v => vz.BoxLift = v, -1f, 1f),
            HmItem.Num("Line width", () => vz.BoxLine, v => vz.BoxLine = v, 0.003f, 0.05f, "F3"),
            HmItem.Num("Opacity", () => vz.BoxOpacity, v => vz.BoxOpacity = v, 0.1f, 1f),
            HmItem.Toggle("Through walls", () => vz.BoxThroughWalls, v => vz.BoxThroughWalls = v, null, false),
        };
        boxes.AddRange(HandColor(vz.BoxColor, true));

        return new List<HmItem>
        {
            HmItem.Toggle("Tracers", () => vz.TracersEnabled, v => vz.TracersEnabled = v, () => tracers),
            HmItem.Toggle("Boxes", () => vz.BoxesEnabled, v => vz.BoxesEnabled = v, () => boxes),
            HmItem.Toggle("Player markers", () => vz.MarkersEnabled, v => vz.MarkersEnabled = v, () => markers),
            HmItem.Toggle("Close buzz", () => buzz.Enabled, v => buzz.Enabled = v, () => new List<HmItem>
            {
                HmItem.Num("Range (m)", () => buzz.Range, v => buzz.Range = v, 2f, 20f, "F1"),
                HmItem.Num("Strength", () => buzz.Strength, v => buzz.Strength = v, 0.1f, 1f),
                HmItem.Pick("Hands", Buzz.HandNames, () => buzz.Hands, v => buzz.Hands = v),
            }),
            HmItem.Open("Pointer style", HandPointer),
        };
    }

    private List<HmItem> HandPointer() => new List<HmItem>
    {
        HmItem.Toggle("Line", () => Cfg.PointerLine.Value, v => Cfg.PointerLine.Value = v, null, false),
        HmItem.Num("Line width", () => Cfg.PointerWidth.Value, v => Cfg.PointerWidth.Value = v, 0.002f, 0.05f, "F3"),
        HmItem.Num("Hit opacity", () => Cfg.PointerHit.Value, v => Cfg.PointerHit.Value = v, 0.1f, 1f),
        HmItem.Num("Miss opacity", () => Cfg.PointerMiss.Value, v => Cfg.PointerMiss.Value = v, 0f, 1f),
        HmItem.Num("Miss length", () => Cfg.PointerMissLength.Value, v => Cfg.PointerMissLength.Value = v, 1f, 30f, "F1"),
        HmItem.Toggle("Fade toward end", () => Cfg.PointerFade.Value, v => Cfg.PointerFade.Value = v, null, false),
        HmItem.Toggle("Dot", () => Cfg.PointerDot.Value, v => Cfg.PointerDot.Value = v, null, false),
        HmItem.Num("Dot size", () => Cfg.PointerDotSize.Value, v => Cfg.PointerDotSize.Value = v, 0.02f, 0.3f, "F3"),
        HmItem.Toggle("Dot grows", () => Cfg.PointerDotGrow.Value, v => Cfg.PointerDotGrow.Value = v, null, false),
        HmItem.Num("Dot growth", () => Cfg.PointerDotGrowth.Value, v => Cfg.PointerDotGrowth.Value = v, 0f, 0.01f, "F4").When(() => Cfg.PointerDotGrow.Value),
        HmItem.Pick("Color", ColorSpec.Names, () => Cfg.PointerColorMode.Value, v => Cfg.PointerColorMode.Value = v),
        HmItem.Num("Hue", () => Cfg.PointerHue.Value, v => Cfg.PointerHue.Value = v, 0f, 1f).When(() => Cfg.PointerColorMode.Value == 1),
        HmItem.Num("Saturation", () => Cfg.PointerSat.Value, v => Cfg.PointerSat.Value = v, 0f, 1f).When(() => Cfg.PointerColorMode.Value == 1),
        HmItem.Num("Rainbow speed", () => Cfg.PointerRainbow.Value, v => Cfg.PointerRainbow.Value = v, 0.02f, 1f).When(() => Cfg.PointerColorMode.Value == 2),
        HmItem.Do("Reset pointer", Cfg.ResetPointer),
    };

    private List<HmItem> HandRoom() => new List<HmItem>
    {
        HmItem.Do("Room", () =>
        {
            if (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null) GUIUtility.systemCopyBuffer = PhotonNetwork.CurrentRoom.Name;
        }, () => "Copy: " + (PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : "not in a room")),
        HmItem.Do("Join from clipboard", () =>
        {
            roomCode = GUIUtility.systemCopyBuffer.Trim();
            JoinRoom(roomCode);
        }),
        HmItem.Do("Rejoin last", () =>
        {
            if (lastRoom.Length > 0 && !rejoining) StartCoroutine(RejoinRoutine(lastRoom));
        }, () => lastRoom.Length > 0 ? "Rejoin " + lastRoom : "Rejoin last"),
        HmItem.Do("Leave", () => PhotonNetwork.Disconnect()),
    };

    private float handFps = 60f;
    private Rigidbody? handRb;

    private string HandFps()
    {
        handFps = Mathf.Lerp(handFps, 1f / Mathf.Max(Time.unscaledDeltaTime, 0.0001f), 0.05f);
        return Mathf.RoundToInt(handFps).ToString();
    }

    private string HandSpeed()
    {
        GorillaLocomotion.GTPlayer? p = GorillaLocomotion.GTPlayer.Instance;
        if (p == null) return "-";
        if (handRb == null) handRb = p.GetComponent<Rigidbody>();
        return handRb != null ? handRb.linearVelocity.magnitude.ToString("F1") + " m/s" : "-";
    }

    private List<HmItem> HandInfo() => new List<HmItem>
    {
        HmItem.Info("FPS", HandFps),
        HmItem.Info("Speed", HandSpeed),
        HmItem.Info("Ping", () => PhotonNetwork.IsConnected ? PhotonNetwork.GetPing() + " ms" : "-"),
        HmItem.Info("Players", () => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.PlayerCount.ToString() : "-"),
        HmItem.Info("Room", () => PhotonNetwork.InRoom && PhotonNetwork.CurrentRoom != null ? PhotonNetwork.CurrentRoom.Name : "-"),
        HmItem.Info("Region", () => PhotonNetwork.IsConnected ? PhotonNetwork.CloudRegion : "-"),
        HmItem.Info("Mods on", () => CountActive().ToString()),
        HmItem.Info("Menu", () => WiInfo.Version + " " + updater.MenuStatus),
        HmItem.Info("Game", () => updater.GameStatus),
    };

    private List<HmItem> HandSettings() => new List<HmItem>
    {
        HmItem.Toggle("FPS counter", () => Cfg.FpsEnabled.Value, v => Cfg.FpsEnabled.Value = v, () => new List<HmItem>
        {
            HmItem.Pick("Show on", FpsOverlay.DisplayNames, () => Cfg.FpsDisplay.Value, v => Cfg.FpsDisplay.Value = v),
            HmItem.Pick("Corner", FpsOverlay.CornerNames, () => Cfg.FpsCorner.Value, v => Cfg.FpsCorner.Value = v),
            HmItem.Num("Size", () => Cfg.FpsScale.Value, v => Cfg.FpsScale.Value = v, 0.7f, 1.8f),
            HmItem.Num("Opacity", () => Cfg.FpsOpacity.Value, v => Cfg.FpsOpacity.Value = v, 0.3f, 1f),
            HmItem.Int("Target fps", () => Cfg.FpsTarget.Value, v => Cfg.FpsTarget.Value = v, 30, 240),
            HmItem.Toggle("Show frame time", () => Cfg.FpsShowMs.Value, v => Cfg.FpsShowMs.Value = v, null, false),
            HmItem.Toggle("Show ping", () => Cfg.FpsShowPing.Value, v => Cfg.FpsShowPing.Value = v, null, false),
            HmItem.Toggle("Show frame graph", () => Cfg.FpsGraph.Value, v => Cfg.FpsGraph.Value = v, null, false),
        }, false),
        HmItem.Pick("Theme", ThemeNames, () => theme, v =>
        {
            ApplyTheme(v);
            Cfg.Theme.Value = v;
        }),
        HmItem.Toggle("Custom accent", () => Cfg.CustomAccent.Value, v =>
        {
            Cfg.CustomAccent.Value = v;
            themeDirtyAt = Time.unscaledTime + 0.05f;
        }, () => new List<HmItem>
        {
            HmItem.Num("Hue", () => Cfg.AccentHue.Value, v =>
            {
                Cfg.AccentHue.Value = v;
                themeDirtyAt = Time.unscaledTime + 0.15f;
            }, 0f, 1f),
            HmItem.Num("Saturation", () => Cfg.AccentSat.Value, v =>
            {
                Cfg.AccentSat.Value = v;
                themeDirtyAt = Time.unscaledTime + 0.15f;
            }, 0.2f, 1f),
        }, false),
        HmItem.Num("Opacity", () => Cfg.Opacity.Value, v => Cfg.Opacity.Value = v, 0.4f, 1f),
        HmItem.Num("Animation speed", () => Cfg.AnimSpeed.Value, v => Cfg.AnimSpeed.Value = v, 0.5f, 2.5f),
        HmItem.Toggle("Sounds", () => Cfg.SoundsEnabled.Value, v => Cfg.SoundsEnabled.Value = v, () => new List<HmItem>
        {
            HmItem.Num("Volume", () => Cfg.SoundVolume.Value, v => Cfg.SoundVolume.Value = v, 0f, 1f),
        }, false),
        HmItem.Toggle("Typing title", () => Cfg.TitleAnimated.Value, v => Cfg.TitleAnimated.Value = v, null, false),
        HmItem.Toggle("Owner badge", () => Cfg.OwnerBadge.Value, v => Cfg.OwnerBadge.Value = v, () => new List<HmItem>
        {
            HmItem.Info("Badge", () => ownerBadge.Status),
            HmItem.Do("Copy my player id", () => OnScreenNotify.SendIT(OwnerBadge.CopyLocalUserId())),
        }, false),
        HmItem.Toggle("Discord presence", () => Cfg.RpcEnabled.Value, v => Cfg.RpcEnabled.Value = v, () => new List<HmItem>
        {
            HmItem.Toggle("Show room code", () => Cfg.RpcShowRoomCode.Value, v => Cfg.RpcShowRoomCode.Value = v),
            HmItem.Toggle("Show mods", () => Cfg.RpcShowMods.Value, v => Cfg.RpcShowMods.Value = v),
        }),
        HmItem.Open("Updates", HandUpdates),
        HmItem.Open("Console", HandSettingsConsole),
        HmItem.Open("Hand menu", HandSettingsMenu),
        HmItem.Do("All off", PanicOff),
    };

    private List<HmItem> HandUpdateScreen() => new List<HmItem>
    {
        HmItem.Info("Update required", () => updater.LatestTag),
        HmItem.Info("You have", () => WiInfo.Version),
        HmItem.Do("Open update page", () => Application.OpenURL(updater.ReleasePage)),
        HmItem.Do("Check again", () =>
        {
            if (!updater.Busy) StartCoroutine(updater.CheckAll());
        }),
    };

    private List<HmItem> HandUpdates() => new List<HmItem>
    {
        HmItem.Toggle("Check menu updates", () => Cfg.UpdateCheck.Value, v => Cfg.UpdateCheck.Value = v, null, false),
        HmItem.Toggle("Watch game news", () => Cfg.GameNews.Value, v => Cfg.GameNews.Value = v, null, false),
        HmItem.Do("Check now", () =>
        {
            if (!updater.Busy) StartCoroutine(updater.CheckAll());
        }),
        HmItem.Do("Open update page", () =>
        {
            Application.OpenURL(updater.ReleaseUrl.Length > 0 ? updater.ReleaseUrl : "https://github.com/" + WiInfo.Repo + "/releases");
        }),
        HmItem.Do("Open latest post", () =>
        {
            if (updater.NewsUrl.Length > 0) Application.OpenURL(updater.NewsUrl);
        }),
    };

    private List<HmItem> HandSettingsConsole() => new List<HmItem>
    {
        HmItem.Toggle("Console (restart)", () => Cfg.ConsoleEnabled.Value, v => Cfg.ConsoleEnabled.Value = v, null, false),
        HmItem.Toggle("Admins can switch mods on", () => Cfg.ConsoleAllowEnable.Value, v => Cfg.ConsoleAllowEnable.Value = v, null, false),
        HmItem.Toggle("Admin log-in prompt", () => Cfg.ConsoleAutoLogin.Value, v =>
        {
            Cfg.ConsoleAutoLogin.Value = v;
            ConsoleU.Loader.AutoLogin = v;
        }, null, false),
        HmItem.Do("Admin log in", () =>
        {
            ConsoleU.Loader.BeginLink();
            consoleAdmin.Nudge();
        }),
    };

    private List<HmItem> HandSettingsMenu() => new List<HmItem>
    {
        HmItem.Toggle("Hand menu", () => Cfg.HandMenuEnabled.Value, v => Cfg.HandMenuEnabled.Value = v, null, false),
        HmItem.Pick("Open with", HandMenu.ButtonNames, () => Cfg.HandMenuButton.Value, v => Cfg.HandMenuButton.Value = v),
        HmItem.Pick("Menu hand", HandMenu.SideNames, () => Cfg.HandMenuSide.Value, v => Cfg.HandMenuSide.Value = v),
        HmItem.Toggle("Hold to show", () => Cfg.HandMenuHold.Value, v => Cfg.HandMenuHold.Value = v, null, false),
        HmItem.Num("Scale", () => Cfg.HandMenuScale.Value, v => Cfg.HandMenuScale.Value = v, 0.4f, 1.6f, "F2", 0.05f),
        HmItem.Num("Up", () => Cfg.HandMenuUp.Value, v => Cfg.HandMenuUp.Value = v, -0.3f, 0.3f, "F2", 0.01f),
        HmItem.Num("Out", () => Cfg.HandMenuFwd.Value, v => Cfg.HandMenuFwd.Value = v, -0.2f, 0.3f, "F2", 0.01f),
        HmItem.Num("Side", () => Cfg.HandMenuSideOff.Value, v => Cfg.HandMenuSideOff.Value = v, -0.3f, 0.3f, "F2", 0.01f),
        HmItem.Num("Tilt", () => Cfg.HandMenuTilt.Value, v => Cfg.HandMenuTilt.Value = v, -90f, 90f, "F0", 5f),
        HmItem.Num("Dot X", () => Cfg.DotX.Value, v => Cfg.DotX.Value = v, -0.2f, 0.2f, "F2", 0.01f),
        HmItem.Num("Dot Y", () => Cfg.DotY.Value, v => Cfg.DotY.Value = v, -0.3f, 0.2f, "F2", 0.01f),
        HmItem.Num("Dot Z", () => Cfg.DotZ.Value, v => Cfg.DotZ.Value = v, -0.2f, 0.2f, "F2", 0.01f),
        HmItem.Num("Dot size", () => Cfg.DotSize.Value, v => Cfg.DotSize.Value = v, 0.006f, 0.03f, "F3", 0.002f),
    };

    private string? HandTarget() => consoleTarget.Length > 0 ? consoleTarget : null;

    private static string HandPlayerName(Photon.Realtime.Player p) =>
        string.IsNullOrEmpty(p.NickName) ? "player " + p.ActorNumber : p.NickName;

    private List<Photon.Realtime.Player> HandPlayers()
    {
        List<Photon.Realtime.Player> list = new List<Photon.Realtime.Player>();
        if (!PhotonNetwork.InRoom) return list;
        foreach (Photon.Realtime.Player p in PhotonNetwork.PlayerList)
        {
            if (!p.IsLocal && !string.IsNullOrEmpty(p.UserId)) list.Add(p);
        }
        return list;
    }

    private string HandTargetLabel()
    {
        if (consoleTarget.Length > 0)
        {
            foreach (Photon.Realtime.Player p in HandPlayers())
            {
                if (p.UserId == consoleTarget) return "Target: " + HandPlayerName(p);
            }
        }
        return "Target: whole room";
    }

    private void HandCycleTarget()
    {
        List<string> ids = new List<string> { "" };
        foreach (Photon.Realtime.Player p in HandPlayers()) ids.Add(p.UserId);
        int at = ids.IndexOf(consoleTarget);
        consoleTarget = ids[(at + 1) % ids.Count];
    }

    private bool HandNeedTarget(out string target)
    {
        string? t = HandTarget();
        target = t ?? "";
        if (t == null) OnScreenNotify.SendIT("pick a target first");
        return t != null;
    }

    private List<HmItem> HandConsole() => new List<HmItem>
    {
        HmItem.Do("Target", HandCycleTarget, HandTargetLabel),
        HmItem.Open("Quick mods", HandConsoleMods),
        HmItem.Open("Moderation", HandConsoleModeration),
        HmItem.Do("Who is using", () => consoleAdmin.Run("isusing", null, null)),
    };

    private List<HmItem> HandConsoleMods()
    {
        List<HmItem> list = new List<HmItem>();
        foreach ((string key, string label, _) in ConsoleMods)
        {
            string k = key;
            list.Add(HmItem.Pick(label, OffOn,
                () => handModSent.TryGetValue(k, out int cur) ? cur : 0,
                v =>
                {
                    handModSent[k] = v;
                    consoleAdmin.Run(ModCommand, "{\"name\":\"" + k + "\",\"value\":" + (v == 1 ? "true" : "false") + "}", HandTarget());
                }));
        }
        return list;
    }

    private List<HmItem> HandConsoleModeration() => new List<HmItem>
    {
        HmItem.Num("Timeout (s)", () => timeoutSeconds, v => timeoutSeconds = Mathf.RoundToInt(v), 10f, 600f, "F0", 10f),
        HmItem.Do("Timeout", () =>
        {
            if (HandNeedTarget(out string t)) consoleAdmin.Run("timeout", "{\"seconds\":" + timeoutSeconds + "}", t);
        }),
        HmItem.Do("Kick", () =>
        {
            if (!HandNeedTarget(out string t)) return;
            if (Time.unscaledTime < handKickArmedUntil)
            {
                handKickArmedUntil = 0f;
                consoleAdmin.Run("kick", null, t);
            }
            else handKickArmedUntil = Time.unscaledTime + 3f;
        }, () => Time.unscaledTime < handKickArmedUntil ? "Press again to kick" : "Kick"),
        HmItem.Do("Mute", () =>
        {
            if (HandNeedTarget(out string t)) consoleAdmin.Run("mute", "{\"id\":\"" + ConsoleAdmin.Escape(t) + "\"}", null);
        }),
        HmItem.Do("Unmute", () =>
        {
            if (HandNeedTarget(out string t)) consoleAdmin.Run("unmute", "{\"id\":\"" + ConsoleAdmin.Escape(t) + "\"}", null);
        }),
        HmItem.Do("Bring to me", () =>
        {
            string? me = PhotonNetwork.LocalPlayer?.UserId;
            if (HandNeedTarget(out string t) && !string.IsNullOrEmpty(me))
                consoleAdmin.Run("tp_to", "{\"playfabId\":\"" + ConsoleAdmin.Escape(me!) + "\"}", t);
        }),
        HmItem.Do("Go to them", () =>
        {
            string? me = PhotonNetwork.LocalPlayer?.UserId;
            if (HandNeedTarget(out string t) && !string.IsNullOrEmpty(me))
                consoleAdmin.Run("tp_to", "{\"playfabId\":\"" + ConsoleAdmin.Escape(t) + "\"}", me);
        }),
    };
}
