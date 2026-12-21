#pragma warning disable CS0618
using GorillaLocomotion;
using UnityEngine;
using WInjecting.Libraries;
using WInjecting.Stuff;

namespace WInjecting.Core;

internal class Movement
{
    public readonly PullEngine Pull = new();

    public static readonly string[] ButtonNames = { "A", "B", "X", "Y", "R stick", "L stick", "R grip", "L grip" };
    public static readonly string[] DirectionNames = { "Head", "R hand", "L hand" };
    public static readonly string[] BrakeInputNames = { "Triggers", "Grips", "R trigger", "L trigger" };

    public bool SpeedEnabled;

    public float SpeedFactor = 1.15f;
    public float SpeedMaxFactor = 1.15f;

    public bool PredsEnabled;
    public float PredLead = 0.02f;
    public float PredMax = 0.08f;
    public float PredSmooth = 0.5f;

    public float PredMinSpeed = 3f;
    public float PredFullSpeed = 7f;
    public bool PredLockLength = true;
    public int PredHand;

    public bool LongArmsEnabled;

    public float LongArmsFactor = 1.15f;

    public bool LowGravEnabled;

    public float LowGravFraction = 0.25f;

    public bool AirBrakeEnabled;

    public float AirBrakeStrength = 0.12f;
    public bool AirBrakeVertical;
    public int AirBrakeInput;

    public bool ReachEnabled;
    public float ReachFactor = 1.3f;
    public float ReachStickFactor = 1.3f;

    public bool DashEnabled;
    public float DashPower = 3.5f;
    public float DashCooldown = 1.5f;
    public float DashMax = 18f;
    public int DashButton;
    public int DashDirection;
    public bool DashFlat;

    public bool FlyEnabled;
    public float FlySpeed = 6f;
    public float FlySmooth = 0f;
    public int FlyButton = 1;
    public int FlyDirection;
    public bool FlyStopOnRelease;

    public bool SpiderEnabled;
    public float SpiderRange = 45f;
    public float SpiderPull = 20f;
    public float SpiderMax = 14f;
    public int SpiderButton = 4;
    public int SpiderAim = 1;

    public bool SwingEnabled;
    public float SwingRange = 45f;
    public float SwingReel = 1.5f;
    public float SwingStiff = 55f;
    public float SwingMax = 26f;
    public int SwingButton = 3;
    public int SwingAim = 1;

    public bool RescueEnabled;
    public float RescueDrop = 12f;

    public bool StrafeEnabled;
    public float StrafeTurn = 3f;
    public int StrafeButton = 2;
    public int StrafeAim;

    public bool SlingEnabled;
    public float SlingPower = 14f;
    public float SlingMax = 24f;
    public int SlingButton = 7;
    public int SlingHand;

    public static readonly string[] HandNames = { "R hand", "L hand" };

    public readonly GunLib Gun = new();
    public Color PointerColor = new Color(0f, 0.6f, 1f, 1f);

    public bool TeleEnabled;
    public float TeleRange = 40f;
    public int TeleButton = 5;
    public int TeleDirection = 1;

    public bool NoCheckArms = true;
    public bool NoCheckPull = true;
    public float PullQuietSpeed = 3f;
    public bool LegitHold;
    public bool HandsOnHead { get; private set; }

    private const float HeadEnter = 0.30f;
    private const float HeadExit = 0.45f;

    private bool HideArms => LegitHold || (NoCheckArms && HandsOnHead);
    private bool PauseBoosts => LegitHold || (NoCheckPull && HandsOnHead);

    public bool HasCheckpoint => checkpointSet;
    public bool BoostsPaused => PauseBoosts;
    public Action? OnReturn;

    private bool prevTele;
    private bool prevSpider, spiderOn;
    private Vector3 spiderPoint;
    private bool prevSwing, swinging;
    private Vector3 swingPoint;
    private float swingLen;
    private bool rescueHave;
    private Vector3 rescueSpot;
    private Quaternion rescueRot;
    private float nextRescueSave, rescueCool;
    private bool prevSling, slinging;
    private Vector3 slingLocal;
    private bool prevDashButton;
    private bool prevFly;
    private float nextDash;

    private bool speedApplied;
    private float baseJump, baseMaxJump, wroteJump, wroteMaxJump;

    private bool reachApplied;
    private float baseArm, baseStick, wroteArm;

    private bool scaleApplied;
    private Vector3 baseScale, wroteScale;

    private class PredState
    {
        public bool Applied, HasLast;
        public Vector3 Base, Wrote, LastRel, Vel;
    }

    private readonly PredState predLeft = new();
    private readonly PredState predRight = new();

    private bool checkpointSet;
    private Vector3 checkpoint;
    private Quaternion checkpointRot = Quaternion.identity;

    private Rigidbody? rb;

    public void Tick()
    {
        GTPlayer? player = GTPlayer.Instance;
        if (player == null)
        {
            rb = null;
            return;
        }

        if (rb == null) rb = player.GetComponent<Rigidbody>();

        UpdateHandsOnHead(player);
        Pull.Suspended = PauseBoosts;
        Pull.GateQuiet = NoCheckPull;
        Pull.QuietSpeed = PullQuietSpeed;

        ApplySpeed(player);
        ApplyLongArms(player);
        ApplyReach(player);
        ApplyPreds(player);
        Pull.Tick(player);
        ApplyLowGravity();
        ApplyAirBrake();
        ApplyDash();
        ApplyFly();
        ApplyTele(player);
        ApplySpider(player);
        ApplySwing(player);
        ApplyRescue(player);
        ApplyStrafe(player);
        ApplySling(player);
    }

    public void DisableAll()
    {
        SpeedEnabled = false;
        LongArmsEnabled = false;
        ReachEnabled = false;
        PredsEnabled = false;
        NoSlip.Enabled = false;
        LowGravEnabled = false;
        AirBrakeEnabled = false;
        DashEnabled = false;
        FlyEnabled = false;
        TeleEnabled = false;
        SpiderEnabled = false;
        SwingEnabled = false;
        RescueEnabled = false;
        StrafeEnabled = false;
        SlingEnabled = false;
        spiderOn = false;
        swinging = false;
        rescueHave = false;
        slinging = false;
        Gun.Hide();
        Pull.S.Enabled = false;
        Pull.S.JumpBoost = false;
        Tick();
    }

    private void ApplySpeed(GTPlayer p)
    {
        PullConfig pc = Pull.S;
        bool pause = PauseBoosts || (NoCheckPull && Pull.Quiet);
        bool boost = pc.JumpBoost && (!pc.JumpOnlyWithPull || pc.Enabled) && !pause;
        bool speed = SpeedEnabled && !pause;

        if (boost || speed)
        {
            if (!speedApplied
                || !Mathf.Approximately(p.jumpMultiplier, wroteJump)
                || !Mathf.Approximately(p.maxJumpSpeed, wroteMaxJump))
            {
                baseJump = p.jumpMultiplier;
                baseMaxJump = p.maxJumpSpeed;
            }

            if (boost)
            {
                wroteJump = pc.JumpMultiplier;
                wroteMaxJump = pc.JumpSpeed;
            }
            else
            {
                wroteJump = baseJump * SpeedFactor;
                wroteMaxJump = baseMaxJump * SpeedMaxFactor;
            }
            p.jumpMultiplier = wroteJump;
            p.maxJumpSpeed = wroteMaxJump;
            speedApplied = true;
        }
        else if (speedApplied)
        {
            p.jumpMultiplier = baseJump;
            p.maxJumpSpeed = baseMaxJump;
            speedApplied = false;
        }
    }

    private void ApplyLongArms(GTPlayer p)
    {
        Transform t = p.transform;
        if (LongArmsEnabled && !HideArms)
        {
            if (!scaleApplied || t.localScale != wroteScale) baseScale = t.localScale;

            wroteScale = baseScale * LongArmsFactor;
            t.localScale = wroteScale;
            scaleApplied = true;
        }
        else if (scaleApplied)
        {
            t.localScale = baseScale;
            scaleApplied = false;
        }
    }

    private void ApplyReach(GTPlayer p)
    {
        if (ReachEnabled && !HideArms)
        {
            if (!reachApplied || !Mathf.Approximately(p.maxArmLength, wroteArm))
            {
                baseArm = p.maxArmLength;
                if (!reachApplied) baseStick = p.unStickDistance;
            }
            wroteArm = baseArm * ReachFactor;
            p.MaxArmLengthAllowed = wroteArm;
            p.unStickDistance = baseStick * ReachStickFactor;
            reachApplied = true;
        }
        else if (reachApplied)
        {
            p.MaxArmLengthAllowed = baseArm;
            p.unStickDistance = baseStick;
            reachApplied = false;
        }
    }

    private void UpdateHandsOnHead(GTPlayer p)
    {
        Transform? l = p.GetControllerTransform(true);
        Transform? r = p.GetControllerTransform(false);
        if (l == null || r == null || p.headCollider == null)
        {
            HandsOnHead = false;
            return;
        }

        Vector3 head = p.headCollider.transform.position;
        float s = Mathf.Max(p.scale, 0.01f);
        float dl = (l.position - head).magnitude / s;
        float dr = (r.position - head).magnitude / s;
        float limit = HandsOnHead ? HeadExit : HeadEnter;
        HandsOnHead = dl < limit && dr < limit;
    }

    private void ApplyLowGravity()
    {
        if (!LowGravEnabled || rb == null) return;
        rb.AddForce(-Physics.gravity * LowGravFraction, ForceMode.Acceleration);
    }

    private static bool Pressed(int button)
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

    private static bool GetDirection(int mode, out Vector3 dir)
    {
        dir = Vector3.forward;
        if (mode == 0)
        {
            Camera? head = Camera.main;
            if (head == null) return false;
            dir = head.transform.forward;
            return true;
        }

        GTPlayer? p = GTPlayer.Instance;
        if (p == null) return false;
        Transform? c = p.GetControllerTransform(mode == 2);
        if (c == null) return false;
        dir = c.forward;
        return true;
    }

    private void ApplyAirBrake()
    {
        if (!AirBrakeEnabled || rb == null) return;

        bool held;
        switch (AirBrakeInput)
        {
            case 1: held = InputLib.LeftGrab && InputLib.RightGrab; break;
            case 2: held = InputLib.RightTrigger; break;
            case 3: held = InputLib.LeftTrigger; break;
            default: held = InputLib.LeftTrigger && InputLib.RightTrigger; break;
        }
        if (!held) return;

        Vector3 v = rb.linearVelocity;
        float k = 1f - AirBrakeStrength;
        rb.linearVelocity = new Vector3(v.x * k, AirBrakeVertical ? v.y * k : v.y, v.z * k);
    }

    private void ApplyDash()
    {
        bool pressed = Pressed(DashButton);
        bool edge = pressed && !prevDashButton;
        prevDashButton = pressed;

        if (!DashEnabled || !edge || rb == null || Time.time < nextDash) return;
        if (!GetDirection(DashDirection, out Vector3 dir)) return;

        if (DashFlat)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return;
            dir.Normalize();
        }

        Vector3 v = rb.linearVelocity;
        Vector3 next = v + dir * DashPower;
        float cap = Mathf.Max(DashMax, v.magnitude);
        if (next.magnitude > cap) next = next.normalized * cap;
        rb.linearVelocity = next;
        nextDash = Time.time + DashCooldown;
    }

    private void ApplyFly()
    {
        bool held = FlyEnabled && Pressed(FlyButton);
        if (rb != null)
        {
            if (held && GetDirection(FlyDirection, out Vector3 dir))
                rb.linearVelocity = Vector3.Lerp(dir * FlySpeed, rb.linearVelocity, FlySmooth);
            else if (prevFly && !held && FlyEnabled && FlyStopOnRelease)
                rb.linearVelocity = Vector3.zero;
        }
        prevFly = held;
    }

    private void ApplyTele(GTPlayer p)
    {
        bool held = TeleEnabled && Pressed(TeleButton);
        bool release = prevTele && !held;
        prevTele = held;
        if (!release || PauseBoosts) return;

        GunLib.Hit h = GunLib.Cast(TeleDirection, p, TeleRange);
        if (!h.Valid) return;
        p.TeleportTo(h.Point + h.Normal * 0.35f, p.transform.rotation, false, false);
    }

    private void ApplySpider(GTPlayer p)
    {
        bool held = SpiderEnabled && !PauseBoosts && Pressed(SpiderButton);
        if (held && !prevSpider)
        {
            GunLib.Hit h = GunLib.Cast(SpiderAim, p, SpiderRange);
            spiderOn = h.Valid;
            spiderPoint = h.Point;
        }
        if (!held) spiderOn = false;
        prevSpider = held;
        if (!spiderOn || rb == null) return;

        Vector3 to = spiderPoint - p.headCollider.transform.position;
        float dist = to.magnitude;
        if (dist < 1.5f)
        {
            spiderOn = false;
            return;
        }

        Vector3 v = rb.linearVelocity;
        float cap = Mathf.Max(SpiderMax, v.magnitude);
        v += to / dist * (SpiderPull * Time.fixedDeltaTime);
        if (v.magnitude > cap) v = v.normalized * cap;
        rb.linearVelocity = v;
    }

    private void ApplySwing(GTPlayer p)
    {
        bool held = SwingEnabled && !PauseBoosts && Pressed(SwingButton);
        if (held && !prevSwing)
        {
            GunLib.Hit h = GunLib.Cast(SwingAim, p, SwingRange);
            swinging = h.Valid;
            swingPoint = h.Point;
            if (swinging) swingLen = Mathf.Max(1.5f, Vector3.Distance(p.headCollider.transform.position, h.Point));
        }
        if (!held) swinging = false;
        prevSwing = held;
        if (!swinging || rb == null) return;

        float dt = Time.fixedDeltaTime;
        swingLen = Mathf.Max(1.5f, swingLen - SwingReel * dt);

        Vector3 to = swingPoint - p.headCollider.transform.position;
        float dist = to.magnitude;
        if (dist < 0.01f) return;
        if (dist > swingLen)
        {
            Vector3 dir = to / dist;
            Vector3 v = rb.linearVelocity;
            float away = -Vector3.Dot(v, dir);
            if (away > 0f) v += dir * away;
            v += dir * ((dist - swingLen) * SwingStiff * dt);
            float cap = Mathf.Max(SwingMax, 1f);
            if (v.magnitude > cap) v = v.normalized * cap;
            rb.linearVelocity = v;
        }
    }

    private void ApplyRescue(GTPlayer p)
    {
        if (!RescueEnabled || rb == null)
        {
            rescueHave = false;
            return;
        }

        Vector3 pos = p.transform.position;
        float now = Time.time;
        if ((p.IsGroundedHand || p.IsGroundedButt) && now >= nextRescueSave)
        {
            rescueSpot = pos;
            rescueRot = p.transform.rotation;
            rescueHave = true;
            nextRescueSave = now + 0.4f;
        }

        if (!rescueHave || now < rescueCool) return;
        if (pos.y > rescueSpot.y - RescueDrop || rb.linearVelocity.y > -4f) return;

        foreach (RaycastHit h in Physics.RaycastAll(p.headCollider.transform.position, Vector3.down, 60f, ~0, QueryTriggerInteraction.Ignore))
        {
            if (h.collider != null && !h.collider.transform.IsChildOf(p.transform)) return;
        }

        p.TeleportTo(rescueSpot, rescueRot, false, false);
        rb.linearVelocity = Vector3.zero;
        rescueCool = now + 2f;
        OnScreenNotify.SendIT("rescued");
    }

    private void ApplyStrafe(GTPlayer p)
    {
        if (!StrafeEnabled || rb == null || PauseBoosts || !Pressed(StrafeButton)) return;
        if (p.IsGroundedHand || p.IsGroundedButt) return;
        if (!GetDirection(StrafeAim, out Vector3 dir)) return;

        Vector3 v = rb.linearVelocity;
        Vector3 flat = new Vector3(v.x, 0f, v.z);
        float speed = flat.magnitude;
        dir.y = 0f;
        if (speed < 1.5f || dir.sqrMagnitude < 0.0001f) return;

        Vector3 turned = Vector3.RotateTowards(flat / speed, dir.normalized, StrafeTurn * Time.fixedDeltaTime, 0f) * speed;
        rb.linearVelocity = new Vector3(turned.x, v.y, turned.z);
    }

    private void ApplySling(GTPlayer p)
    {
        bool held = SlingEnabled && !PauseBoosts && Pressed(SlingButton);
        Transform? hand = p.GetControllerTransform(SlingHand == 1);
        if (hand == null)
        {
            slinging = false;
            prevSling = held;
            return;
        }

        if (held && !prevSling)
        {
            slingLocal = p.transform.InverseTransformPoint(hand.position);
            slinging = true;
        }
        if (!held && prevSling && slinging && rb != null)
        {
            Vector3 pull = p.transform.TransformPoint(slingLocal) - hand.position;
            if (pull.magnitude > 0.15f)
            {
                Vector3 add = pull * SlingPower;
                if (add.magnitude > SlingMax) add = add.normalized * SlingMax;
                rb.linearVelocity += add;
            }
        }
        if (!held) slinging = false;
        prevSling = held;
    }

    public void PointerFrame()
    {
        GTPlayer? p = GTPlayer.Instance;
        if (p == null || PauseBoosts)
        {
            Gun.Hide();
            return;
        }

        if (slinging)
        {
            Transform? hand = p.GetControllerTransform(SlingHand == 1);
            if (hand != null)
            {
                Gun.Show(p.transform.TransformPoint(slingLocal), hand.position, true, PointerColor);
                return;
            }
        }

        if (spiderOn)
        {
            if (GunLib.TryGetRay(SpiderAim, p, out Vector3 o, out _))
            {
                Gun.Show(o, spiderPoint, true, PointerColor);
                return;
            }
        }

        if (swinging)
        {
            if (GunLib.TryGetRay(SwingAim, p, out Vector3 so, out _))
            {
                Gun.Show(so, swingPoint, true, PointerColor);
                return;
            }
        }

        int mode;
        float range;
        if (TeleEnabled && Pressed(TeleButton)) { mode = TeleDirection; range = TeleRange; }
        else if (SwingEnabled && Pressed(SwingButton)) { mode = SwingAim; range = SwingRange; }
        else if (SpiderEnabled && Pressed(SpiderButton)) { mode = SpiderAim; range = SpiderRange; }
        else
        {
            Gun.Hide();
            return;
        }

        GunLib.Hit h = GunLib.Cast(mode, p, range);
        if (!h.HasRay) Gun.Hide();
        else if (h.Valid) Gun.Show(h.Origin, h.Point, true, PointerColor);
        else Gun.Show(h.Origin, h.Origin + h.Direction * Cfg.PointerMissLength.Value, false, PointerColor);
    }

    private void ApplyPreds(GTPlayer p)
    {
        PredHandTick(p, true, predLeft, PredHand != 2);
        PredHandTick(p, false, predRight, PredHand != 1);
    }

    private static bool Same(Vector3 a, Vector3 b) => (a - b).sqrMagnitude < 1e-10f;

    private void PredHandTick(GTPlayer p, bool left, PredState s, bool allowed)
    {
        Transform? c = p.GetControllerTransform(left);
        if (c == null || p.headCollider == null) return;

        Vector3 current = p.GetHandOffset(left);
        Quaternion rotOffset = p.GetHandRotOffset(left);

        if (!PredsEnabled || !allowed)
        {
            if (s.Applied)
            {
                if (Same(current, s.Wrote)) p.SetHandOffsets(left, s.Base, rotOffset);
                s.Applied = false;
                s.HasLast = false;
            }
            return;
        }

        if (!s.Applied || !Same(current, s.Wrote)) s.Base = current;

        float scale = Mathf.Max(p.scale, 0.01f);
        Vector3 handWorld = c.position + c.rotation * s.Base * scale;
        Vector3 rel = handWorld - p.headCollider.transform.position;

        float dt = Time.fixedDeltaTime;
        Vector3 v = s.HasLast && dt > 0f ? (rel - s.LastRel) / dt : Vector3.zero;
        s.LastRel = rel;
        s.HasLast = true;
        if (v.sqrMagnitude > 400f) v = Vector3.zero;
        s.Vel = Vector3.Lerp(v, s.Vel, PredSmooth);

        float gate = PauseBoosts ? 0f : Mathf.Clamp01(Mathf.InverseLerp(PredMinSpeed, PredFullSpeed, Pull.RecentSpeed));
        Vector3 target = rel + s.Vel * (PredLead * gate);
        if (PredLockLength)
        {
            float len = rel.magnitude;
            if (target.sqrMagnitude > len * len) target = target.normalized * len;
        }
        Vector3 shift = Vector3.ClampMagnitude(target - rel, PredMax * scale);

        Vector3 next = s.Base + Quaternion.Inverse(c.rotation) * shift / scale;
        p.SetHandOffsets(left, next, rotOffset);
        s.Wrote = next;
        s.Applied = true;
    }

    public void SetCheckpoint()
    {
        GTPlayer? p = GTPlayer.Instance;
        if (p == null) return;
        checkpoint = p.transform.position;
        checkpointRot = p.transform.rotation;
        checkpointSet = true;
    }

    public void GoToCheckpoint()
    {
        GTPlayer? p = GTPlayer.Instance;
        if (p == null || !checkpointSet) return;
        p.TeleportTo(checkpoint, checkpointRot, false, false);
        OnReturn?.Invoke();
    }
}
