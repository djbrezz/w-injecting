using System.Reflection;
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

    public bool BoxesEnabled;
    public float BoxWidth = 0.45f;
    public float BoxHeight = 0.9f;
    public float BoxLift = 0f;
    public float BoxLine = 0.01f;
    public float BoxOpacity = 0.9f;
    public bool BoxThroughWalls = true;
    public readonly ColorSpec BoxColor = new ColorSpec { Mode = 0 };

    public static readonly string[] TracerTypeNames = { "Normal", "Casual", "Infection" };

    public bool TracersEnabled;

    public int TracerType;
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
        public LineRenderer? Box;
        public Material? BoxMat;
        public bool BoxXray;
        public bool Infected;
        public Color Code = Color.white;
    }

    private readonly Dictionary<VRRig, Track> tracks = new();
    private readonly List<VRRig> dead = new();
    private VRRig[] rigs = Array.Empty<VRRig>();
    private float nextScan;
    private float nextState;
    private bool selfInfected;

    private static readonly FieldInfo? SkinField = typeof(VRRig).GetField("mainSkin");
    private static readonly FieldInfo? ColorField = typeof(VRRig).GetField("playerColor");

    private static bool ReadInfected(VRRig rig)
    {
        if (SkinField == null || SkinField.GetValue(rig) is not Renderer skin) return false;
        Material? m = skin.sharedMaterial;
        if (m == null) return false;
        string n = m.name;
        return n.IndexOf("fected", StringComparison.OrdinalIgnoreCase) >= 0
               || n.IndexOf("lava", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    private static Color ReadCode(VRRig rig)
    {
        if (ColorField == null || ColorField.GetValue(rig) is not Color c) return Color.white;
        Color.RGBToHSV(c, out float h, out float s, out float v);
        return Color.HSVToRGB(h, s, Mathf.Max(v, 0.6f));
    }

    public void Tick()
    {
        if (!MarkersEnabled && !TracersEnabled && !BoxesEnabled)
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
        bool refreshState = false;
        if (TracersEnabled && TracerType != 0 && Time.unscaledTime >= nextState)
        {
            nextState = Time.unscaledTime + 0.25f;
            refreshState = true;
            selfInfected = self != null && ReadInfected(self);
        }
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

            if (refreshState)
            {
                t.Infected = ReadInfected(rig);
                t.Code = ReadCode(rig);
            }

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
            if (show && TracerType == 2) show = selfInfected ? !t.Infected : t.Infected;
            if (show)
            {
                if (t.Line == null) t.Line = MakeLine();
                if (t.LineMat == null || t.LineXray != TracerThroughWalls)
                {
                    SwapMaterial(ref t.LineMat, TracerThroughWalls);
                    t.LineXray = TracerThroughWalls;
                    t.Line.sharedMaterial = t.LineMat;
                }

                Color c = TracerType == 1 ? t.Code : TracerColor.Get(Tint, far01);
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

            if (BoxesEnabled && active)
            {
                if (t.Box == null) t.Box = MakeBox();
                if (t.BoxMat == null || t.BoxXray != BoxThroughWalls)
                {
                    SwapMaterial(ref t.BoxMat, BoxThroughWalls);
                    t.BoxXray = BoxThroughWalls;
                    t.Box.sharedMaterial = t.BoxMat;
                }

                Color c = BoxColor.Get(Tint, far01);
                c.a = BoxOpacity;
                t.Box.gameObject.SetActive(true);
                t.Box.startWidth = BoxLine;
                t.Box.endWidth = BoxLine;
                t.Box.startColor = c;
                t.Box.endColor = c;
                FillBox(t.Box, pos + Vector3.up * BoxLift, rig.transform.eulerAngles.y);
            }
            else if (t.Box != null)
            {
                t.Box.gameObject.SetActive(false);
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
        BoxesEnabled = false;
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
        if (t.Box != null) UnityEngine.Object.Destroy(t.Box.gameObject);
        if (t.BoxMat != null) UnityEngine.Object.Destroy(t.BoxMat);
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

    private LineRenderer MakeBox()
    {
        GameObject go = new GameObject("WInjecting_box");
        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.positionCount = 16;
        lr.useWorldSpace = true;
        lr.numCornerVertices = 2;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        lr.receiveShadows = false;
        return lr;
    }

    private void FillBox(LineRenderer lr, Vector3 center, float yaw)
    {
        Quaternion q = Quaternion.Euler(0f, yaw, 0f);
        float hw = BoxWidth * 0.5f;
        float hh = BoxHeight * 0.5f;
        Vector3[] b = new Vector3[4];
        Vector3[] t = new Vector3[4];
        float[] sx = { -1f, 1f, 1f, -1f };
        float[] sz = { -1f, -1f, 1f, 1f };
        for (int i = 0; i < 4; i++)
        {
            Vector3 flat = q * new Vector3(sx[i] * hw, 0f, sz[i] * hw);
            b[i] = center + flat + Vector3.down * hh;
            t[i] = center + flat + Vector3.up * hh;
        }
        Vector3[] path = { b[0], b[1], b[2], b[3], b[0], t[0], t[1], t[2], t[3], t[0], t[1], b[1], b[2], t[2], t[3], b[3] };
        lr.SetPositions(path);
    }
}
