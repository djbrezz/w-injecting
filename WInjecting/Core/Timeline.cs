using GorillaLocomotion;
using UnityEngine;
using WInjecting.Libraries;

namespace WInjecting.Core;

internal sealed class Timeline
{
    private struct Snap
    {
        public Vector3 Pos;
        public Quaternion Rot;
        public Vector3 Vel;
    }

    private struct Look
    {
        public Vector3 Head, Left, Right;
    }

    private const float SampleRate = 25f;

    public bool RewindEnabled;
    public float RewindSpeed = 1.5f;
    public float RewindSeconds = 20f;
    public int RewindButton = 5;

    public bool GhostEnabled;
    public float GhostOpacity = 0.5f;

    public Color Tint = new Color(0f, 0.6f, 1f, 1f);
    public bool Rewinding { get; private set; }

    private Snap[] ring = Array.Empty<Snap>();
    private int ringHead;
    private int ringCount;
    private Rigidbody? rb;
    private float carry;
    private Snap lastPopped;
    private float nextBuzz;

    private readonly List<Look> attempt = new();
    private List<Look> ghost = new();
    private float playStart;
    private float nextSample;

    private GameObject? ghostRoot;
    private Transform? gHead, gLeft, gRight;
    private Material? gMat;

    private static bool Held(int button)
    {
        switch (button)
        {
            case 0: return InputLib.RightA;
            case 1: return InputLib.RightB;
            case 2: return InputLib.LeftX;
            case 3: return InputLib.LeftY;
            case 4: return InputLib.RightJoystickClick;
            case 5: return InputLib.LeftJoystickClick;
            case 6: return InputLib.RightGrab;
            default: return InputLib.LeftGrab;
        }
    }

    public void Tick(bool paused)
    {
        GTPlayer? p = GTPlayer.Instance;
        if (p == null || p.headCollider == null) return;
        if (!RewindEnabled && !GhostEnabled)
        {
            Rewinding = false;
            return;
        }

        if (rb == null) rb = p.GetComponent<Rigidbody>();
        if (rb == null) return;

        int cap = Mathf.Clamp(Mathf.RoundToInt(RewindSeconds / Mathf.Max(Time.fixedDeltaTime, 0.005f)), 100, 6000);
        if (ring.Length != cap)
        {
            ring = new Snap[cap];
            ringHead = 0;
            ringCount = 0;
        }

        bool want = RewindEnabled && !paused && Held(RewindButton);
        if (want && ringCount > 2)
        {
            Rewinding = true;
            carry += RewindSpeed;
            int steps = (int)carry;
            carry -= steps;
            for (int i = 0; i < steps && ringCount > 1; i++)
            {
                ringHead = (ringHead - 1 + cap) % cap;
                lastPopped = ring[ringHead];
                ringCount--;
            }
            if (steps > 0) p.TeleportTo(lastPopped.Pos, lastPopped.Rot, false, false);
            rb.linearVelocity = Vector3.zero;
            Pulse();
            return;
        }

        if (Rewinding)
        {
            Rewinding = false;
            carry = 0f;
            rb.linearVelocity = lastPopped.Vel;
        }

        ring[ringHead] = new Snap { Pos = p.transform.position, Rot = p.transform.rotation, Vel = rb.linearVelocity };
        ringHead = (ringHead + 1) % cap;
        if (ringCount < cap) ringCount++;

        RecordGhost(p);
    }

    private void Pulse()
    {
        GorillaTagger? t = GorillaTagger.Instance;
        if (t == null || Time.unscaledTime < nextBuzz) return;
        nextBuzz = Time.unscaledTime + 0.12f;
        t.StartVibration(true, 0.12f, 0.04f);
        t.StartVibration(false, 0.12f, 0.04f);
    }

    private void RecordGhost(GTPlayer p)
    {
        if (!GhostEnabled || Time.time < nextSample || attempt.Count >= 3000) return;
        Transform? l = p.GetControllerTransform(true);
        Transform? r = p.GetControllerTransform(false);
        if (l == null || r == null) return;
        nextSample = Time.time + 1f / SampleRate;
        attempt.Add(new Look { Head = p.headCollider.transform.position, Left = l.position, Right = r.position });
    }

    public void NewAttempt()
    {
        if (attempt.Count >= 75) ghost = new List<Look>(attempt);
        attempt.Clear();
        playStart = Time.time;
        nextSample = 0f;
    }

    public void Draw()
    {
        bool show = GhostEnabled && ghost.Count > 1;
        float t = (Time.time - playStart) * SampleRate;
        int i = (int)t;
        if (!show || i >= ghost.Count - 1)
        {
            HideGhost();
            return;
        }

        if (ghostRoot == null) BuildGhost();
        if (ghostRoot == null || gHead == null || gLeft == null || gRight == null || gMat == null) return;

        float f = t - i;
        Look a = ghost[i];
        Look b = ghost[i + 1];
        if (!ghostRoot.activeSelf) ghostRoot.SetActive(true);
        gHead.position = Vector3.Lerp(a.Head, b.Head, f);
        gLeft.position = Vector3.Lerp(a.Left, b.Left, f);
        gRight.position = Vector3.Lerp(a.Right, b.Right, f);
        Color c = new Color(Tint.r, Tint.g, Tint.b, GhostOpacity);
        if (gMat.color != c) gMat.color = c;
    }

    public void DisableAll()
    {
        RewindEnabled = false;
        GhostEnabled = false;
        Rewinding = false;
        HideGhost();
    }

    public void Dispose()
    {
        if (ghostRoot != null) UnityEngine.Object.Destroy(ghostRoot);
        if (gMat != null) UnityEngine.Object.Destroy(gMat);
        ghostRoot = null;
        gMat = null;
    }

    private void HideGhost()
    {
        if (ghostRoot != null && ghostRoot.activeSelf) ghostRoot.SetActive(false);
    }

    private void BuildGhost()
    {
        ghostRoot = new GameObject("WInjecting_ghost");
        gMat = Gfx.DepthMaterial(Tint) ?? Gfx.Material(Tint);
        gHead = Part("head", 0.24f);
        gLeft = Part("left", 0.11f);
        gRight = Part("right", 0.11f);
    }

    private Transform Part(string name, float size)
    {
        GameObject s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.name = name;
        Collider? col = s.GetComponent<Collider>();
        if (col != null) UnityEngine.Object.Destroy(col);
        s.transform.SetParent(ghostRoot!.transform, false);
        s.transform.localScale = Vector3.one * size;
        Renderer r = s.GetComponent<Renderer>();
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        r.receiveShadows = false;
        r.sharedMaterial = gMat;
        return s.transform;
    }
}
