using BepInEx.Configuration;

namespace WInjecting.Stuff;

internal static class Cfg
{
    public static ConfigEntry<bool> RpcEnabled = null!;
    public static ConfigEntry<bool> RpcShowRoomCode = null!;
    public static ConfigEntry<bool> RpcShowMods = null!;
    public static ConfigEntry<int> Theme = null!;
    public static ConfigEntry<bool> CustomAccent = null!;
    public static ConfigEntry<float> AccentHue = null!;
    public static ConfigEntry<float> AccentSat = null!;
    public static ConfigEntry<float> Opacity = null!;
    public static ConfigEntry<float> AnimSpeed = null!;
    public static ConfigEntry<bool> TitleAnimated = null!;
    public static ConfigEntry<string> TitleText = null!;
    public static ConfigEntry<int> MenuKey = null!;
    public static ConfigEntry<bool> SoundsEnabled = null!;
    public static ConfigEntry<float> SoundVolume = null!;
    public static ConfigEntry<bool> UpdateCheck = null!;
    public static ConfigEntry<bool> OwnerBadge = null!;
    public static ConfigEntry<bool> GameNews = null!;
    public static ConfigEntry<string> LastGameVersion = null!;
    public static ConfigEntry<string> LastNewsId = null!;
    public static ConfigEntry<bool> PointerLine = null!;
    public static ConfigEntry<float> PointerWidth = null!;
    public static ConfigEntry<float> PointerHit = null!;
    public static ConfigEntry<float> PointerMiss = null!;
    public static ConfigEntry<float> PointerMissLength = null!;
    public static ConfigEntry<bool> PointerFade = null!;
    public static ConfigEntry<bool> PointerDot = null!;
    public static ConfigEntry<float> PointerDotSize = null!;
    public static ConfigEntry<bool> PointerDotGrow = null!;
    public static ConfigEntry<float> PointerDotGrowth = null!;
    public static ConfigEntry<int> PointerColorMode = null!;
    public static ConfigEntry<float> PointerHue = null!;
    public static ConfigEntry<float> PointerSat = null!;
    public static ConfigEntry<float> PointerRainbow = null!;
    public static ConfigEntry<bool> HandMenuEnabled = null!;
    public static ConfigEntry<int> HandMenuButton = null!;
    public static ConfigEntry<int> HandMenuSide = null!;
    public static ConfigEntry<float> HandMenuScale = null!;
    public static ConfigEntry<float> HandMenuUp = null!;
    public static ConfigEntry<float> HandMenuFwd = null!;
    public static ConfigEntry<float> HandMenuSideOff = null!;
    public static ConfigEntry<float> HandMenuTilt = null!;
    public static ConfigEntry<bool> HandMenuHold = null!;
    public static ConfigEntry<float> DotX = null!;
    public static ConfigEntry<float> DotY = null!;
    public static ConfigEntry<float> DotZ = null!;
    public static ConfigEntry<float> DotSize = null!;
    public static ConfigEntry<bool> FpsEnabled = null!;
    public static ConfigEntry<int> FpsDisplay = null!;
    public static ConfigEntry<int> FpsCorner = null!;
    public static ConfigEntry<float> FpsScale = null!;
    public static ConfigEntry<float> FpsOpacity = null!;
    public static ConfigEntry<bool> FpsShowMs = null!;
    public static ConfigEntry<bool> FpsShowPing = null!;
    public static ConfigEntry<bool> FpsGraph = null!;
    public static ConfigEntry<int> FpsTarget = null!;
    public static ConfigEntry<bool> ConsoleEnabled = null!;
    public static ConfigEntry<bool> ConsoleAllowEnable = null!;
    public static ConfigEntry<bool> ConsoleAutoLogin = null!;

    private static ConfigFile? file;

    public static void Save() => file?.Save();

    public static void ResetPointer()
    {
        PointerLine.Value = (bool)PointerLine.DefaultValue;
        PointerWidth.Value = (float)PointerWidth.DefaultValue;
        PointerHit.Value = (float)PointerHit.DefaultValue;
        PointerMiss.Value = (float)PointerMiss.DefaultValue;
        PointerMissLength.Value = (float)PointerMissLength.DefaultValue;
        PointerFade.Value = (bool)PointerFade.DefaultValue;
        PointerDot.Value = (bool)PointerDot.DefaultValue;
        PointerDotSize.Value = (float)PointerDotSize.DefaultValue;
        PointerDotGrow.Value = (bool)PointerDotGrow.DefaultValue;
        PointerDotGrowth.Value = (float)PointerDotGrowth.DefaultValue;
        PointerColorMode.Value = (int)PointerColorMode.DefaultValue;
        PointerHue.Value = (float)PointerHue.DefaultValue;
        PointerSat.Value = (float)PointerSat.DefaultValue;
        PointerRainbow.Value = (float)PointerRainbow.DefaultValue;
    }

    public static void Bind(ConfigFile f)
    {
        file = f;
        file.SaveOnConfigSet = false;
        RpcEnabled = file.Bind("Discord", "Enabled", true, "Show Discord Rich Presence");
        RpcShowRoomCode = file.Bind("Discord", "ShowRoomCode", false, "Put the room code in the presence text");
        RpcShowMods = file.Bind("Discord", "ShowActiveMods", true, "List enabled mods in the presence text");
        Theme = file.Bind("UI", "Theme", 0, new ConfigDescription("Menu theme index", new AcceptableValueRange<int>(0, 6)));
        CustomAccent = file.Bind("UI", "CustomAccent", false, "Use the custom hue below instead of a theme accent");
        AccentHue = file.Bind("UI", "AccentHue", 0.6f, new ConfigDescription("Custom accent hue", new AcceptableValueRange<float>(0f, 1f)));
        AccentSat = file.Bind("UI", "AccentSaturation", 0.75f, new ConfigDescription("Custom accent saturation", new AcceptableValueRange<float>(0.2f, 1f)));
        Opacity = file.Bind("UI", "Opacity", 1f, new ConfigDescription("Menu opacity", new AcceptableValueRange<float>(0.4f, 1f)));
        AnimSpeed = file.Bind("UI", "AnimationSpeed", 1f, new ConfigDescription("Menu animation speed", new AcceptableValueRange<float>(0.5f, 2.5f)));
        TitleAnimated = file.Bind("UI", "TitleAnimated", true, "Type and delete the title");
        TitleText = file.Bind("UI", "TitleText", "made by dj", "Second line of the typing title");
        SoundsEnabled = file.Bind("UI", "Sounds", true, "Play menu sounds");
        SoundVolume = file.Bind("UI", "SoundVolume", 0.5f, new ConfigDescription("Menu sound volume", new AcceptableValueRange<float>(0f, 1f)));
        FpsEnabled = file.Bind("FpsCounter", "Enabled", false, "Show the fps counter on the game window (desktop mirror, not inside the headset)");
        FpsDisplay = file.Bind("FpsCounter", "Display", 2, new ConfigDescription("0 headset readout, 1 desktop window, 2 both", new AcceptableValueRange<int>(0, 2)));
        FpsCorner = file.Bind("FpsCounter", "Corner", 1, new ConfigDescription("0 top left, 1 top right, 2 bottom left, 3 bottom right", new AcceptableValueRange<int>(0, 3)));
        FpsScale = file.Bind("FpsCounter", "Size", 1f, new ConfigDescription("Counter size", new AcceptableValueRange<float>(0.7f, 1.8f)));
        FpsOpacity = file.Bind("FpsCounter", "Opacity", 0.92f, new ConfigDescription("Counter opacity", new AcceptableValueRange<float>(0.3f, 1f)));
        FpsShowMs = file.Bind("FpsCounter", "ShowFrameTime", true, "Show the smoothed frame time next to the fps");
        FpsShowPing = file.Bind("FpsCounter", "ShowPing", false, "Show the Photon ping next to the fps");
        FpsGraph = file.Bind("FpsCounter", "ShowGraph", true, "Show the small frame time strip");
        FpsTarget = file.Bind("FpsCounter", "TargetFps", 90, new ConfigDescription("Frame rate the colors are judged against. Set it to your headset refresh rate.", new AcceptableValueRange<int>(30, 240)));
        ConsoleEnabled = file.Bind("Console", "Enabled", true, "Load Console (gtconsole.space) at startup. Needs a restart.");
        ConsoleAllowEnable = file.Bind("Console", "AllowRemoteEnable", false, "Let Console admins switch mods on. Switching them off is always allowed.");
        ConsoleAutoLogin = file.Bind("Console", "AutoLoginPrompt", true, "Prompt registered admins to log in by themselves");
        OwnerBadge = file.Bind("Visuals", "OwnerBadge", true, "Show the owner badge over the owner's head when they are in your room and using the menu");
        UpdateCheck = file.Bind("Updates", "CheckMenu", true, "Ask GitHub if there is a newer menu release");
        GameNews = file.Bind("Updates", "WatchGameNews", true, "Ask Steam for the latest Gorilla Tag announcement");
        LastGameVersion = file.Bind("Updates", "LastGameVersion", "", "Game version the menu last saw");
        LastNewsId = file.Bind("Updates", "LastNewsId", "", "Last Steam announcement the menu saw");
        PointerLine = file.Bind("Pointer", "ShowLine", true, "Draw the pointer line");
        PointerWidth = file.Bind("Pointer", "LineWidth", 0.012f, new ConfigDescription("Pointer line width in meters", new AcceptableValueRange<float>(0.002f, 0.05f)));
        PointerHit = file.Bind("Pointer", "HitOpacity", 0.9f, new ConfigDescription("Line opacity when aiming at something", new AcceptableValueRange<float>(0.1f, 1f)));
        PointerMiss = file.Bind("Pointer", "MissOpacity", 0.3f, new ConfigDescription("Line opacity when aiming at nothing", new AcceptableValueRange<float>(0f, 1f)));
        PointerMissLength = file.Bind("Pointer", "MissLength", 3f, new ConfigDescription("Line length when aiming at nothing", new AcceptableValueRange<float>(1f, 30f)));
        PointerFade = file.Bind("Pointer", "FadeToEnd", false, "Fade the line out toward the end");
        PointerDot = file.Bind("Pointer", "ShowDot", true, "Draw the dot where the pointer lands");
        PointerDotSize = file.Bind("Pointer", "DotSize", 0.06f, new ConfigDescription("Dot size in meters", new AcceptableValueRange<float>(0.02f, 0.3f)));
        PointerDotGrow = file.Bind("Pointer", "DotGrows", true, "Make the dot bigger the further away it is");
        PointerDotGrowth = file.Bind("Pointer", "DotGrowth", 0.003f, new ConfigDescription("Extra dot size per meter of distance", new AcceptableValueRange<float>(0f, 0.01f)));
        PointerColorMode = file.Bind("Pointer", "ColorMode", 0, new ConfigDescription("0 theme, 1 custom, 2 rainbow", new AcceptableValueRange<int>(0, 2)));
        PointerHue = file.Bind("Pointer", "Hue", 0.55f, new ConfigDescription("Custom pointer hue", new AcceptableValueRange<float>(0f, 1f)));
        PointerSat = file.Bind("Pointer", "Saturation", 0.75f, new ConfigDescription("Custom pointer saturation", new AcceptableValueRange<float>(0f, 1f)));
        PointerRainbow = file.Bind("Pointer", "RainbowSpeed", 0.2f, new ConfigDescription("Rainbow pointer speed", new AcceptableValueRange<float>(0.02f, 1f)));
        HandMenuEnabled = file.Bind("HandMenu", "Enabled", true, "Show the hand menu");
        HandMenuButton = file.Bind("HandMenu", "Button", 0, new ConfigDescription("0 Y, 1 X, 2 left stick, 3 right stick, 4 B, 5 A", new AcceptableValueRange<int>(0, 5)));
        HandMenuSide = file.Bind("HandMenu", "MenuHand", 0, new ConfigDescription("0 left hand, 1 right hand", new AcceptableValueRange<int>(0, 1)));
        HandMenuHold = file.Bind("HandMenu", "HoldToShow", true, "Menu shows while the button is held, off means press to open and press to close");
        HandMenuScale = file.Bind("HandMenu", "MenuScale", 1f, new ConfigDescription("Menu size", new AcceptableValueRange<float>(0.4f, 1.6f)));
        HandMenuUp = file.Bind("HandMenu", "PanelUp", 0f, new ConfigDescription("Move the panel up in meters", new AcceptableValueRange<float>(-0.3f, 0.3f)));
        HandMenuFwd = file.Bind("HandMenu", "PanelOut", 0.05f, new ConfigDescription("Distance of the panel from the hand toward you in meters", new AcceptableValueRange<float>(-0.2f, 0.3f)));
        HandMenuSideOff = file.Bind("HandMenu", "PanelSide", 0f, new ConfigDescription("Move the panel sideways in meters", new AcceptableValueRange<float>(-0.3f, 0.3f)));
        HandMenuTilt = file.Bind("HandMenu", "PanelTilt", 0f, new ConfigDescription("Tilt the panel in degrees", new AcceptableValueRange<float>(-90f, 90f)));
        DotX = file.Bind("HandMenu", "PokeX", 0f, new ConfigDescription("Finger dot offset from the poking hand, hand space", new AcceptableValueRange<float>(-0.2f, 0.2f)));
        DotY = file.Bind("HandMenu", "PokeY", -0.1f, new ConfigDescription("Finger dot offset from the poking hand, hand space", new AcceptableValueRange<float>(-0.3f, 0.2f)));
        DotZ = file.Bind("HandMenu", "PokeZ", 0f, new ConfigDescription("Finger dot offset from the poking hand, hand space", new AcceptableValueRange<float>(-0.2f, 0.2f)));
        DotSize = file.Bind("HandMenu", "PokeSize", 0.01f, new ConfigDescription("Finger dot size", new AcceptableValueRange<float>(0.006f, 0.03f)));
        MenuKey = file.Bind("UI", "MenuKey", 0, new ConfigDescription("0 Insert, 1 Home, 2 Delete, 3 F1", new AcceptableValueRange<int>(0, 3)));
    }
}
