using System.Reflection;
using GorillaLocomotion;
using UnityEngine;
using WInjecting.Libraries;

namespace WInjecting.Core;

internal class Hands
{

    public bool PlatformsEnabled;
    public bool PlatformsVisible = true;
    public float PlatformSize = 1f;
    public float PlatformThickness = 0.0125f;
    public float PlatformWidth = 0.28f;
    public float PlatformLength = 0.3825f;
    public float PlatformOffset = 0.04f;
    public float PlatformLinger = 0f;
    public float PlatformOpacity = 0.45f;
    public bool PlatformLeft = true;
    public bool PlatformRight = true;
    public readonly ColorSpec PlatformColor = new ColorSpec { Mode = 0 };

    public Color Tint = new Color(0f, 0.6f, 1f, 1f);

    private class HandState
    {
        public bool IsLeft;
        public GameObject? Platform;
        public Material? PlatformMat;
        public float PlatformAge;
        public float ReleasedAt;
        public bool GripHeld;
    }

    private readonly HandState left = new() { IsLeft = true };
    private readonly HandState right = new();
    private static FieldInfo? layerField;
    private static bool layerLookedUp;

    public void Tick()
    {
        GorillaTagger? tagger = GorillaTagger.Instance;
        GTPlayer? player = GTPlayer.Instance;
        if (tagger == null || player == null)
        {
            DropPlatform(left);
            DropPlatform(right);
            return;
        }

        Platform(player, tagger.leftHandTransform, left, PlatformLeft && InputLib.LeftGripValue > 0.5f);
        Platform(player, tagger.rightHandTransform, right, PlatformRight && InputLib.RightGripValue > 0.5f);
    }

    public void DisableAll()
    {
        PlatformsEnabled = false;
        DropPlatform(left);
        DropPlatform(right);
    }

    private void Platform(GTPlayer player, Transform? hand, HandState h, bool grip)
    {
        if (!PlatformsEnabled || hand == null)
        {
            DropPlatform(h);
            return;
        }

        if (grip && !h.GripHeld)
        {
            DropPlatform(h);
            h.Platform = MakePlatform(player, hand, h);
        }
        else if (!grip && h.GripHeld)
        {
            h.ReleasedAt = Time.unscaledTime;
        }
        h.GripHeld = grip;

        if (h.Platform == null) return;

        float fade = 1f;
        if (!grip)
        {
            float remaining = PlatformLinger - (Time.unscaledTime - h.ReleasedAt);
            if (remaining <= 0f)
            {
                DropPlatform(h);
                return;
            }
            fade = Mathf.Clamp01(remaining / 0.25f);
        }

        h.PlatformAge += Time.unscaledDeltaTime;
        float t = Mathf.Clamp01(h.PlatformAge / 0.12f);
        float grow = 1f - (1f - t) * (1f - t);
        h.Platform.transform.localScale =
            new Vector3(PlatformThickness, PlatformWidth, PlatformLength) * (PlatformSize * Mathf.Lerp(0.6f, 1f, grow));

        if (h.PlatformMat != null)
        {
            Color c = PlatformColor.Get(Tint);
            c.a = PlatformOpacity * grow * fade;
            h.PlatformMat.color = c;
        }
    }

    private GameObject MakePlatform(GTPlayer player, Transform hand, HandState h)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = "WInjecting_platform";
        go.layer = SolidLayer(player);
        go.transform.position = hand.position + Vector3.down * PlatformOffset;
        go.transform.rotation = hand.rotation;

        Renderer r = go.GetComponent<Renderer>();
        h.PlatformAge = 0f;
        h.PlatformMat = null;
        if (PlatformsVisible)
        {
            Material? m = Gfx.DepthMaterial(new Color(Tint.r, Tint.g, Tint.b, 0f));
            if (m != null)
            {
                r.material = m;
                h.PlatformMat = m;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
            }
            else r.enabled = false;
        }
        else r.enabled = false;
        return go;
    }

    private static void DropPlatform(HandState h)
    {
        if (h.Platform != null) UnityEngine.Object.Destroy(h.Platform);
        if (h.PlatformMat != null) UnityEngine.Object.Destroy(h.PlatformMat);
        h.Platform = null;
        h.PlatformMat = null;
        h.GripHeld = false;
    }

    private static int SolidLayer(GTPlayer player)
    {
        if (!layerLookedUp)
        {
            layerLookedUp = true;
            layerField = typeof(GTPlayer).GetField("locomotionEnabledLayers",
                BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic);
        }
        if (layerField == null) return 0;

        object? o = layerField.GetValue(player);
        int mask = o is LayerMask lm ? lm.value : o is int i ? i : 0;
        for (int layer = 0; layer < 32; layer++)
        {
            if ((mask & (1 << layer)) != 0) return layer;
        }
        return 0;
    }
}
