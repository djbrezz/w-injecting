using GorillaLocomotion;
using UnityEngine;
using WInjecting.Core;
using WInjecting.Stuff;

namespace WInjecting.Libraries;

public sealed class GunLib
{
    public struct Hit
    {
        public bool HasRay;
        public bool Valid;
        public Vector3 Origin, Direction, Point, Normal;
        public float Distance;
    }

    private static readonly RaycastHit[] buffer = new RaycastHit[32];

    private GameObject? root;
    private LineRenderer? line;
    private Transform? dot;
    private Material? lineMat, dotMat;
    private readonly ColorSpec spec = new();

    public static bool TryGetRay(int mode, GTPlayer p, out Vector3 origin, out Vector3 dir)
    {
        origin = Vector3.zero;
        dir = Vector3.forward;
        if (mode == 0)
        {
            Camera? head = Camera.main;
            if (head == null) return false;
            origin = head.transform.position;
            dir = head.transform.forward;
            return true;
        }

        Transform? c = p.GetControllerTransform(mode == 2);
        if (c == null) return false;
        origin = c.position;
        dir = c.forward;
        return true;
    }

    public static Hit Cast(int mode, GTPlayer p, float range)
    {
        Hit h = default;
        if (!TryGetRay(mode, p, out Vector3 origin, out Vector3 dir)) return h;
        h.HasRay = true;
        h.Origin = origin;
        h.Direction = dir;

        int n = Physics.RaycastNonAlloc(origin, dir, buffer, range, ~0, QueryTriggerInteraction.Ignore);
        float best = float.MaxValue;
        for (int i = 0; i < n; i++)
        {
            RaycastHit r = buffer[i];
            if (r.collider == null || r.collider.transform.IsChildOf(p.transform)) continue;
            if (r.distance < 0.05f || r.distance >= best) continue;
            best = r.distance;
            h.Valid = true;
            h.Point = r.point;
            h.Normal = r.normal;
            h.Distance = r.distance;
        }
        return h;
    }

    public void Show(Vector3 from, Vector3 to, bool hit, Color c)
    {
        if (root == null) Build();
        if (root == null || line == null || dot == null || dotMat == null) return;

        if (!root.activeSelf) root.SetActive(true);

        spec.Mode = Cfg.PointerColorMode.Value;
        spec.Hue = Cfg.PointerHue.Value;
        spec.Sat = Cfg.PointerSat.Value;
        spec.RainbowSpeed = Cfg.PointerRainbow.Value;
        Color col = spec.Get(c);

        float a = hit ? Cfg.PointerHit.Value : Cfg.PointerMiss.Value;
        float w = Cfg.PointerWidth.Value;
        line.enabled = Cfg.PointerLine.Value;
        line.startWidth = w;
        line.endWidth = w;
        line.startColor = new Color(col.r, col.g, col.b, a);
        line.endColor = new Color(col.r, col.g, col.b, Cfg.PointerFade.Value ? a * 0.2f : a);
        line.SetPosition(0, from);
        line.SetPosition(1, to);

        bool showDot = hit && Cfg.PointerDot.Value;
        dot.gameObject.SetActive(showDot);
        if (showDot)
        {
            float d = Vector3.Distance(from, to);
            float size = Cfg.PointerDotSize.Value + (Cfg.PointerDotGrow.Value ? d * Cfg.PointerDotGrowth.Value : 0f);
            dot.position = to;
            dot.localScale = Vector3.one * size;
            dotMat.color = new Color(col.r, col.g, col.b, 1f);
        }
    }

    public void Hide()
    {
        if (root != null && root.activeSelf) root.SetActive(false);
    }

    public void Dispose()
    {
        if (root != null) UnityEngine.Object.Destroy(root);
        if (lineMat != null) UnityEngine.Object.Destroy(lineMat);
        if (dotMat != null) UnityEngine.Object.Destroy(dotMat);
        root = null;
        line = null;
        dot = null;
    }

    private void Build()
    {
        root = new GameObject("WInjecting_gun");
        line = root.AddComponent<LineRenderer>();
        line.positionCount = 2;
        line.useWorldSpace = true;
        line.startWidth = 0.012f;
        line.endWidth = 0.012f;
        line.numCapVertices = 2;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.receiveShadows = false;
        lineMat = Gfx.Material(Color.white);
        line.material = lineMat;

        GameObject d = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        d.name = "WInjecting_gun_dot";
        Collider? col = d.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.Destroy(col);
        d.transform.SetParent(root.transform, false);
        MeshRenderer r = d.GetComponent<MeshRenderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        dotMat = Gfx.Material(Color.white);
        r.material = dotMat;
        dot = d.transform;
    }
}
