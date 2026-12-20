using BepInEx;
using UnityEngine;

namespace WInjecting.Core;

internal static class PullPresetStore
{
    private static string Folder => Path.Combine(Paths.ConfigPath, "w injecting", "pull presets");

    public static List<string> List()
    {
        Directory.CreateDirectory(Folder);
        List<string> names = new();
        foreach (string file in Directory.GetFiles(Folder, "*.json"))
            names.Add(Path.GetFileNameWithoutExtension(file));
        return names;
    }

    public static void Save(string name, PullConfig config)
    {
        string safe = SafeName(name);
        if (safe.Length == 0) return;

        Directory.CreateDirectory(Folder);
        File.WriteAllText(Path.Combine(Folder, safe + ".json"), JsonUtility.ToJson(config, true));
    }

    public static void Load(string name, PullConfig config)
    {
        string path = Path.Combine(Folder, SafeName(name) + ".json");
        if (!File.Exists(path)) return;

        bool enabled = config.Enabled;
        JsonUtility.FromJsonOverwrite(File.ReadAllText(path), config);
        config.Enabled = enabled;
    }

    public const string CodePrefix = "wi-pull:";

    public static string Export(PullConfig config) =>
        CodePrefix + Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(JsonUtility.ToJson(config)));

    public static bool Import(string code, PullConfig config)
    {
        code = code.Trim();
        if (!code.StartsWith(CodePrefix)) return false;
        try
        {
            string json = System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(code.Substring(CodePrefix.Length)));
            bool enabled = config.Enabled;
            JsonUtility.FromJsonOverwrite(json, config);
            config.Enabled = enabled;
            return true;
        }
        catch
        {
            return false;
        }
    }

    public static void Delete(string name)
    {
        string path = Path.Combine(Folder, SafeName(name) + ".json");
        if (File.Exists(path)) File.Delete(path);
    }

    private static string SafeName(string name)
    {
        foreach (char c in Path.GetInvalidFileNameChars())
            name = name.Replace(c.ToString(), "");
        return name.Trim();
    }
}
