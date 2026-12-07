using BepInEx;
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

        GameObject root = new GameObject(WiInfo.ObjectName);
        root.AddComponent<OnScreenNotify>();
        root.AddComponent<Main>();
        DontDestroyOnLoad(root);
    }
}
