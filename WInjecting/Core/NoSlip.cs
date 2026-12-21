using GorillaLocomotion;
using HarmonyLib;
using UnityEngine;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal static class NoSlip
{
    public static bool Enabled;

    private static Harmony? harmony;

    public static void Init()
    {
        try
        {
            harmony = new Harmony(WiInfo.GUID + ".noslip");
            harmony.PatchAll(typeof(NoSlip).Assembly);
        }
        catch (Exception e)
        {
            Debug.LogError("[w injecting] no-slip patch failed: " + e);
        }
    }
}

[HarmonyPatch(typeof(GTPlayer), nameof(GTPlayer.GetSlidePercentage))]
internal static class SlidePatch
{
    [HarmonyPostfix]
    private static void Postfix(GTPlayer __instance, ref float __result)
    {
        if (!NoSlip.Enabled) return;

        if (Mathf.Approximately(__result, __instance.freezeTagHandSlidePercent)) return;
        __result = __instance.defaultSlideFactor;
    }
}
