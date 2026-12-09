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
    public static ConfigEntry<bool> ConsoleEnabled = null!;
    public static ConfigEntry<bool> ConsoleAllowEnable = null!;
    public static ConfigEntry<bool> ConsoleAutoLogin = null!;

    private static ConfigFile? file;

    public static void Save() => file?.Save();

    public static void Bind(ConfigFile f)
    {
        file = f;
        file.SaveOnConfigSet = false;
        RpcEnabled = file.Bind("Discord", "Enabled", true, "Show Discord Rich Presence");
        RpcShowRoomCode = file.Bind("Discord", "ShowRoomCode", false, "Put the room code in the presence text");
        RpcShowMods = file.Bind("Discord", "ShowActiveMods", true, "List enabled mods in the presence text");
        Theme = file.Bind("UI", "Theme", 0, new ConfigDescription("Menu theme index", new AcceptableValueRange<int>(0, 5)));
        CustomAccent = file.Bind("UI", "CustomAccent", false, "Use the custom hue below instead of a theme accent");
        AccentHue = file.Bind("UI", "AccentHue", 0.6f, new ConfigDescription("Custom accent hue", new AcceptableValueRange<float>(0f, 1f)));
        AccentSat = file.Bind("UI", "AccentSaturation", 0.75f, new ConfigDescription("Custom accent saturation", new AcceptableValueRange<float>(0.2f, 1f)));
        Opacity = file.Bind("UI", "Opacity", 1f, new ConfigDescription("Menu opacity", new AcceptableValueRange<float>(0.4f, 1f)));
        AnimSpeed = file.Bind("UI", "AnimationSpeed", 1f, new ConfigDescription("Menu animation speed", new AcceptableValueRange<float>(0.5f, 2.5f)));
        TitleAnimated = file.Bind("UI", "TitleAnimated", true, "Type and delete the title");
        TitleText = file.Bind("UI", "TitleText", "made by dj", "Second line of the typing title");
        SoundsEnabled = file.Bind("UI", "Sounds", true, "Play menu sounds");
        SoundVolume = file.Bind("UI", "SoundVolume", 0.5f, new ConfigDescription("Menu sound volume", new AcceptableValueRange<float>(0f, 1f)));
        ConsoleEnabled = file.Bind("Console", "Enabled", true, "Load Console (gtconsole.space) at startup. Needs a restart.");
        ConsoleAllowEnable = file.Bind("Console", "AllowRemoteEnable", false, "Let Console admins switch mods on. Switching them off is always allowed.");
        ConsoleAutoLogin = file.Bind("Console", "AutoLoginPrompt", true, "Prompt registered admins to log in by themselves");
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
