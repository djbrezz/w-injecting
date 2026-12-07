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
        MenuKey = file.Bind("UI", "MenuKey", 0, new ConfigDescription("0 Insert, 1 Home, 2 Delete, 3 F1", new AcceptableValueRange<int>(0, 3)));
    }
}
