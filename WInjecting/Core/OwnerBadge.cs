using Photon.Pun;
using UnityEngine;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal sealed class OwnerBadge : IDisposable
{
    private const string PropKey = "wi.menu";
    private const string ResourceName = "owner_logo.rgba";
    private const float Width = 0.55f;
    private const float Gap = 0.16f;
    private const float BounceHeight = 0.12f;
    private const float BounceRate = 2.6f;
    private const float SpinDegrees = 45f;
    private const float MaxPlausibleSize = 6f;

    private GameObject? go;
    private Transform? tf;
    private Material? mat;
    private Mesh? mesh;
    private Texture2D? tex;
    private string? fatal;
    private float aspect = 0.4f;

    private VRRig? rig;
    private Renderer[] renderers = Array.Empty<Renderer>();
    private float nextScan;
    private float nextPublish;
    private Vector3 basePos;
    private bool hasPos;

    public string Status { get; private set; } = "off";

    public static string CopyLocalUserId()
    {
        string id = PhotonNetwork.LocalPlayer?.UserId ?? "";
        if (id.Length == 0) return "no player id yet, join a room first";
        GUIUtility.systemCopyBuffer = id;
        return "player id copied";
    }

    public void Tick(bool show)
    {
        if (PhotonNetwork.InRoom) Publish();

        if (!show) { Idle("off"); return; }
        if (WiInfo.OwnerUserId.Length == 0) { Idle("owner id not set"); return; }
        if (!PhotonNetwork.InRoom) { Idle("not in a room"); return; }
        if (PhotonNetwork.LocalPlayer?.UserId == WiInfo.OwnerUserId) { Idle("you are the owner"); return; }

        if (!EnsureObject())
        {
            Status = fatal ?? "badge not ready";
            Hide();
            return;
        }

        if (Time.unscaledTime >= nextScan)
        {
            nextScan = Time.unscaledTime + 1f;
            Rescan();
        }

        Camera? cam = Camera.main;
        if (rig == null || renderers.Length == 0 || cam == null)
        {
            Hide();
            return;
        }

        if (!TryTop(out Bounds top))
        {
            Status = "owner rig has no usable renderers";
            Hide();
            return;
        }

        Place(cam, top);
        Status = "showing";
    }

    public void Dispose()
    {
        if (go != null) UnityEngine.Object.Destroy(go);
        if (mesh != null) UnityEngine.Object.Destroy(mesh);
        if (mat != null) UnityEngine.Object.Destroy(mat);
        if (tex != null) UnityEngine.Object.Destroy(tex);
        go = null;
        tf = null;
        mesh = null;
        mat = null;
        tex = null;
    }

    private void Publish()
    {
        if (Time.unscaledTime < nextPublish) return;
        nextPublish = Time.unscaledTime + 3f;

        Photon.Realtime.Player? me = PhotonNetwork.LocalPlayer;
        if (me == null) return;
        if (me.CustomProperties.ContainsKey(PropKey) && me.CustomProperties[PropKey] as string == WiInfo.Version) return;

        me.SetCustomProperties(new ExitGames.Client.Photon.Hashtable { { PropKey, WiInfo.Version } });
    }

    private void Idle(string status)
    {
        Status = status;
        rig = null;
        renderers = Array.Empty<Renderer>();
        hasPos = false;
        Hide();
    }

    private void Hide()
    {
        if (go != null && go.activeSelf) go.SetActive(false);
    }

    private void Rescan()
    {
        rig = null;
        renderers = Array.Empty<Renderer>();

        Photon.Realtime.Player? owner = null;
        bool present = false;
        foreach (Photon.Realtime.Player p in PhotonNetwork.PlayerList)
        {
            if (p.IsLocal || p.UserId != WiInfo.OwnerUserId) continue;
            present = true;
            if (p.CustomProperties.ContainsKey(PropKey)) owner = p;
            break;
        }

        if (!present)
        {
            Status = "owner is not in this room";
            return;
        }
        if (owner == null)
        {
            Status = "owner is here but not using the menu";
            return;
        }

        foreach (VRRig candidate in UnityEngine.Object.FindObjectsByType<VRRig>(FindObjectsSortMode.None))
        {
            PhotonView? view = candidate.GetComponentInParent<PhotonView>();
            if (view == null || view.Owner == null || view.Owner.ActorNumber != owner.ActorNumber) continue;
            rig = candidate;
            break;
        }

        if (rig == null)
        {
            Status = "owner rig not found, VRRig may not carry a PhotonView on this build";
            return;
        }

        List<Renderer> found = new();
        foreach (Renderer r in rig.GetComponentsInChildren<Renderer>(true))
        {
            if (r is MeshRenderer || r is SkinnedMeshRenderer) found.Add(r);
        }
        renderers = found.ToArray();
    }

    private bool TryTop(out Bounds total)
    {
        total = default;
        bool any = false;
        foreach (Renderer r in renderers)
        {
            if (r == null || !r.enabled || !r.gameObject.activeInHierarchy) continue;
            Bounds b = r.bounds;
            Vector3 size = b.size;
            if (!Finite(b.center) || !Finite(size)) continue;
            if (size.x > MaxPlausibleSize || size.y > MaxPlausibleSize || size.z > MaxPlausibleSize) continue;
            if (!any)
            {
                total = b;
                any = true;
            }
            else
            {
                total.Encapsulate(b);
            }
        }
        return any;
    }

    private static bool Finite(Vector3 v) =>
        !float.IsNaN(v.x) && !float.IsInfinity(v.x)
        && !float.IsNaN(v.y) && !float.IsInfinity(v.y)
        && !float.IsNaN(v.z) && !float.IsInfinity(v.z);

    private void Place(Camera cam, Bounds top)
    {
        Vector3 target = new Vector3(top.center.x, top.max.y + Gap, top.center.z);
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        basePos = hasPos ? Vector3.Lerp(basePos, target, 1f - Mathf.Exp(-14f * dt)) : target;
        hasPos = true;

        float bounce = Mathf.Abs(Mathf.Sin(Time.time * BounceRate)) * BounceHeight;
        Vector3 pos = basePos + Vector3.up * bounce;

        Vector3 away = pos - cam.transform.position;
        away.y = 0f;
        if (away.sqrMagnitude < 0.0001f) away = Vector3.forward;
        away.Normalize();

        float phase = Mathf.Repeat(Time.time * SpinDegrees, 180f) - 90f;
        tf!.SetPositionAndRotation(pos, Quaternion.AngleAxis(phase, Vector3.up) * Quaternion.LookRotation(away));
        tf.localScale = new Vector3(Width, Width * aspect, 1f);
        go!.SetActive(true);
    }

    private bool EnsureObject()
    {
        if (go != null) return true;
        if (fatal != null) return false;

        tex = LoadLogo();
        if (tex == null)
        {
            fatal = "logo resource missing from the build";
            return false;
        }

        mat = Gfx.DepthMaterial(Color.white);
        if (mat == null)
        {
            fatal = "no shader found for the badge";
            return false;
        }
        mat.mainTexture = tex;
        aspect = tex.height / (float)tex.width;

        mesh = BuildQuad();
        go = new GameObject("WInjectingOwnerBadge");
        tf = go.transform;
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        go.SetActive(false);
        return true;
    }

    private static Mesh BuildQuad()
    {
        Mesh m = new Mesh { name = "WInjectingBadgeQuad" };
        m.vertices = new[]
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
            new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
        };
        m.uv = new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) };
        m.normals = new[] { Vector3.back, Vector3.back, Vector3.back, Vector3.back };
        m.triangles = new[] { 0, 2, 1, 2, 3, 1 };
        m.RecalculateBounds();
        return m;
    }

    private static Texture2D? LoadLogo()
    {
        using Stream? s = typeof(OwnerBadge).Assembly.GetManifestResourceStream(ResourceName);
        if (s == null) return null;

        byte[] head = new byte[8];
        if (ReadFull(s, head) != head.Length) return null;
        int w = BitConverter.ToInt32(head, 0);
        int h = BitConverter.ToInt32(head, 4);
        if (w < 1 || h < 1 || w > 4096 || h > 4096) return null;

        byte[] data = new byte[w * h * 4];
        if (ReadFull(s, data) != data.Length) return null;

        Texture2D t = new Texture2D(w, h, TextureFormat.RGBA32, false)
        {
            wrapMode = TextureWrapMode.Clamp,
            filterMode = FilterMode.Bilinear
        };
        t.LoadRawTextureData(data);
        t.Apply(false, true);
        return t;
    }

    private static int ReadFull(Stream s, byte[] buf)
    {
        int got = 0;
        while (got < buf.Length)
        {
            int n = s.Read(buf, got, buf.Length - got);
            if (n <= 0) break;
            got += n;
        }
        return got;
    }
}
