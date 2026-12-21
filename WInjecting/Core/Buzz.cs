using GorillaLocomotion;
using UnityEngine;

namespace WInjecting.Core;

internal sealed class Buzz
{
    public static readonly string[] HandNames = { "Both", "Left", "Right" };

    public bool Enabled;
    public float Range = 7f;
    public float Strength = 0.5f;
    public int Hands;

    private VRRig[] rigs = Array.Empty<VRRig>();
    private float nextScan;
    private float nextPulse;

    public void Tick()
    {
        GorillaTagger? tagger = GorillaTagger.Instance;
        GTPlayer? p = GTPlayer.Instance;
        if (!Enabled || tagger == null || p == null || p.headCollider == null) return;

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 1f;
            rigs = UnityEngine.Object.FindObjectsByType<VRRig>(FindObjectsSortMode.None);
        }

        Vector3 me = p.headCollider.transform.position;
        VRRig? self = tagger.offlineVRRig;
        float nearest = float.MaxValue;
        foreach (VRRig rig in rigs)
        {
            if (rig == null || rig == self || !rig.gameObject.activeInHierarchy) continue;
            float d = Vector3.Distance(me, rig.transform.position);
            if (d < nearest) nearest = d;
        }

        if (nearest > Range || Time.unscaledTime < nextPulse) return;

        float t = Mathf.Clamp01(nearest / Mathf.Max(Range, 0.5f));
        nextPulse = Time.unscaledTime + Mathf.Lerp(0.09f, 0.55f, t);
        float amp = Strength * Mathf.Lerp(1f, 0.3f, t);
        if (Hands != 2) tagger.StartVibration(true, amp, 0.05f);
        if (Hands != 1) tagger.StartVibration(false, amp, 0.05f);
    }

    public void DisableAll()
    {
        Enabled = false;
    }
}
