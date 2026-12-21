using BepInEx;
using System.IO;
using UnityEngine;
using WInjecting.Core;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting;

[BepInPlugin(WiInfo.GUID, WiInfo.Name, WiInfo.Version)]
public class Plugin : BaseUnityPlugin
{
    private void Awake()
    {
        Cfg.Bind(Config);
        try { Directory.CreateDirectory(Soundboard.Folder); } catch { }

        GameObject root = new GameObject(WiInfo.ObjectName);
        root.AddComponent<OnScreenNotify>();
        root.AddComponent<Main>();
        DontDestroyOnLoad(root);
    }
}
