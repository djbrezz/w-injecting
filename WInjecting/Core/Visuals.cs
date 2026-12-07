using GorillaLocomotion;
using UnityEngine;

namespace WInjecting.Core;

internal class Visuals
{

    public Color Tint = new Color(0f, 0.6f, 1f, 1f);

    public bool MarkersEnabled;
    public float MarkTime = 0.25f;
    public float MarkSize = 0.15f;
    public float MarkOpacity = 0.9f;
    public bool MarkThroughWalls = true;
    public readonly ColorSpec MarkColor = new ColorSpec { Mode = 1, Hue = 0f, Sat = 0.75f };

    public bool TracersEnabled;
    public int TracerOrigin;
    public float TracerWidth = 0.01f;
    public float TracerEndWidth = 1f;
    public float TracerOpacity = 0.8f;
    public float TracerEndOpacity = 1f;
    public float TracerHeight = 0f;
    public bool TracerFade;
    public bool TracerThroughWalls = true;
    public bool TracerLimit;
    public float TracerMaxDist = 60f;
    public float TracerMinDist = 0f;
    public readonly ColorSpec TracerColor = new ColorSpec { Mode = 0 };

    private class Track
    {
        public Vector3 Pos;
        public Vector3 Vel;
        public GameObject? Marker;
        public Renderer? MarkRenderer;
        public Material? MarkMat;
        public bool MarkXray;
        public LineRenderer? Line;
        public Material? LineMat;
        public bool LineXray;
    }

    private readonly Dictionary<VRRig, Track> tracks = new();
    private readonly List<VRRig> dead = new();
    private VRRig[] rigs = Array.Empty<VRRig>();
    private float nextScan;

    public void Tick()
    {
        if (!MarkersEnabled && !TracersEnabled)
        {
            if (tracks.Count > 0) Clear();
            return;
        }

        GorillaTagger? tagger = GorillaTagger.Instance;
        float dt = Time.deltaTime;
        if (tagger == null)
        {
            Clear();
            return;
        }
        if (dt <= 0f) return;

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 1f;
            rigs = UnityEngine.Object.FindObjectsByType<VRRig>(FindObjectsSortMode.None);
        }

        VRRig? self = tagger.offlineVRRig;
        bool hasOrigin = GetOrigin(tagger, out Vector3 origin);
        float fadeRange = TracerLimit ? Mathf.Max(TracerMaxDist, 1f) : 60f;

        foreach (VRRig rig in rigs)
        {
            if (rig == null || rig == self) continue;

            Vector3 pos = rig.transform.position;
            if (!tracks.TryGetValue(rig, out Track? t))
            {
                t = new Track { Pos = pos };
                tracks[rig] = t;
            }

            Vector3 raw = (pos - t.Pos) / dt;
            if (raw.sqrMagnitude > 900f) raw = Vector3.zero;
            t.Vel = Vector3.Lerp(t.Vel, raw, 1f - Mathf.Exp(-20f * dt));
            t.Pos = pos;

            bool active = rig.gameObject.activeInHierarchy;
            float dist = hasOrigin ? Vector3.Distance(origin, pos) : 0f;
            float far01 = dist / fadeRange;

            if (MarkersEnabled && active)
            {
                if (t.Marker == null) t.Marker = MakeMarker(t);
                if (t.MarkMat == null || t.MarkXray != MarkThroughWalls)
                {
                    SwapMaterial(ref t.MarkMat, MarkThroughWalls);
                    t.MarkXray = MarkThroughWalls;
                    t.MarkRenderer!.sharedMaterial = t.MarkMat;
                }

                t.Marker.SetActive(true);
                t.Marker.transform.position = pos + t.Vel * MarkTime;
                t.Marker.transform.localScale = Vector3.one * MarkSize;

                Color c = MarkColor.Get(Tint, far01);
                c.a = MarkOpacity;
                t.MarkMat!.color = c;
            }
            else if (t.Marker != null)
            {
                t.Marker.SetActive(false);
            }

            bool show = TracersEnabled && active && hasOrigin
                        && dist >= TracerMinDist
                        && (!TracerLimit || dist <= TracerMaxDist);
            if (show)
            {
                if (t.Line == null) t.Line = MakeLine();
                if (t.LineMat == null || t.LineXray != TracerThroughWalls)
                {
                    SwapMaterial(ref t.LineMat, TracerThroughWalls);
                    t.LineXray = TracerThroughWalls;
                    t.Line.sharedMaterial = t.LineMat;
                }

                Color c = TracerColor.Get(Tint, far01);
                float a = TracerOpacity;
                if (TracerFade) a *= Mathf.Lerp(1f, 0.1f, Mathf.Clamp01(far01));

                t.Line.gameObject.SetActive(true);
                t.Line.startWidth = TracerWidth;
                t.Line.endWidth = TracerWidth * TracerEndWidth;
                t.Line.startColor = new Color(c.r, c.g, c.b, a);
                t.Line.endColor = new Color(c.r, c.g, c.b, a * TracerEndOpacity);
                t.Line.SetPosition(0, origin);
                t.Line.SetPosition(1, pos + Vector3.up * TracerHeight);
            }
            else if (t.Line != null)
            {
                t.Line.gameObject.SetActive(false);
            }
        }

        dead.Clear();
        foreach (KeyValuePair<VRRig, Track> kv in tracks)
        {
            if (kv.Key == null || Array.IndexOf(rigs, kv.Key) < 0) dead.Add(kv.Key!);
        }
        foreach (VRRig rig in dead)
        {
            Destroy(tracks[rig]);
            tracks.Remove(rig);
        }
    }

    public void DisableAll()
    {
        MarkersEnabled = false;
        TracersEnabled = false;
        Clear();
    }

    private bool GetOrigin(GorillaTagger tagger, out Vector3 origin)
    {
        origin = Vector3.zero;
        switch (TracerOrigin)
        {
            case 1:
                if (tagger.leftHandTransform == null) return false;
                origin = tagger.leftHandTransform.position;
                return true;
            case 2:
            case 3:
                GTPlayer? p = GTPlayer.Instance;
                if (p == null || p.headCollider == null) return false;
                origin = p.headCollider.transform.position;
                if (TracerOrigin == 3) origin += Vector3.down * 0.35f;
                return true;
            default:
                if (tagger.rightHandTransform == null) return false;
                origin = tagger.rightHandTransform.position;
                return true;
        }
    }

    private void Clear()
    {
        foreach (Track t in tracks.Values) Destroy(t);
        tracks.Clear();
    }

    private static void Destroy(Track t)
    {
        if (t.Marker != null) UnityEngine.Object.Destroy(t.Marker);
        if (t.Line != null) UnityEngine.Object.Destroy(t.Line.gameObject);
        if (t.MarkMat != null) UnityEngine.Object.Destroy(t.MarkMat);
        if (t.LineMat != null) UnityEngine.Object.Destroy(t.LineMat);
    }

    private static void SwapMaterial(ref Material? slot, bool throughWalls)
    {
        if (slot != null) UnityEngine.Object.Destroy(slot);
        Material? m = throughWalls ? null : Gfx.DepthMaterial(Color.white);
        slot = m != null ? m : Gfx.Material(Color.white);
    }

    private GameObject MakeMarker(Track t)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        go.name = "WInjecting_mark";
        Collider? col = go.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.Destroy(col);
        t.MarkRenderer = go.GetComponent<Renderer>();
        t.MarkRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        t.MarkRenderer.receiveShadows = false;
        return go;
    }

    private LineRenderer MakeLine()
    {
        GameObject go = new GameObject("WInjecting_tracer");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 2;
        lr.useWorldSpace = true;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }
}
