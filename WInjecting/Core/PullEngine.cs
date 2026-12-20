#pragma warning disable CS0618
using GorillaLocomotion;
using UnityEngine;
using WInjecting.Libraries;

namespace WInjecting.Core;

internal class PullEngine
{
    public enum ModeType { Flat, Scaled, Heavy }
    public enum HandType { Both, Left, Right }
    public enum ActivationType { OnRelease, WhileTouching, Always }

    public readonly PullConfig S = new();

    public bool Suspended;

    public bool GateQuiet;
    public float QuietSpeed = 3f;
    public float RecentSpeed;
    public bool Quiet = true;

    private Vector3 lastPos;
    private bool hasLastPos;
    private bool quietLeft = true, quietRight = true;

    public float LastPush;
    public float LastLimit;
    public bool LastLimited;
    public float LastSpeed;

    private bool lastLeft, lastRight;
    private int ticksLeft;
    private float nextArm;

    public void Tick(GTPlayer player)
    {
        bool left = player.IsHandTouching(true);
        bool right = player.IsHandTouching(false);
        bool leftRelease = !left && lastLeft;
        bool rightRelease = !right && lastRight;

        if (left && !lastLeft) quietLeft = Quiet;
        if (right && !lastRight) quietRight = Quiet;
        lastLeft = left;
        lastRight = right;
        TrackSpeed(player);

        bool lq = GateQuiet && quietLeft;
        bool rq = GateQuiet && quietRight;

        if (!S.Enabled || Suspended)
        {
            ticksLeft = 0;
            LastPush = 0f;
            return;
        }

        GorillaTagger? tagger = GorillaTagger.Instance;
        if (tagger == null || tagger.rigidbody == null) return;

        bool active;
        switch ((ActivationType)S.Activation)
        {
            case ActivationType.OnRelease:
                if (Hit(leftRelease && !lq, rightRelease && !rq) && Time.time >= nextArm)
                {
                    ticksLeft = Mathf.Max(1, S.PushTicks);
                    nextArm = Time.time + S.Rearm;
                }
                active = ticksLeft > 0;
                if (active) ticksLeft--;
                break;

            case ActivationType.WhileTouching:
                active = Hit(left && !lq, right && !rq);
                break;

            default:
                active = !(GateQuiet && Quiet);
                break;
        }

        if (!active || !PullInputs.Pressed(S.InputIndex, S.GripThreshold))
        {
            LastPush = 0f;
            return;
        }
        Push(player, tagger.rigidbody);
    }

    private void TrackSpeed(GTPlayer player)
    {
        float dt = Time.fixedDeltaTime;
        Vector3 pos = player.transform.position;
        if (hasLastPos && dt > 0f)
        {
            Vector3 d = pos - lastPos;
            float inst = Mathf.Min(new Vector3(d.x, 0f, d.z).magnitude / dt, 30f);
            RecentSpeed = Mathf.Lerp(RecentSpeed, inst, 1f - Mathf.Exp(-dt / 0.2f));
        }
        lastPos = pos;
        hasLastPos = true;

        if (Quiet) { if (RecentSpeed > QuietSpeed + 0.7f) Quiet = false; }
        else if (RecentSpeed < QuietSpeed) Quiet = true;
    }

    private bool Hit(bool left, bool right)
    {
        switch ((HandType)S.Hand)
        {
            case HandType.Left: return left;
            case HandType.Right: return right;
            default: return left || right;
        }
    }

    private void Push(GTPlayer player, Rigidbody body)
    {
        Vector3 vel = body.linearVelocity;
        if (S.CapSpeed) vel = Vector3.ClampMagnitude(vel, S.SpeedCap);
        float speed = vel.magnitude;
        LastSpeed = speed;
        if (speed < S.MinSpeed) return;

        float gain = S.Strength;
        float limit = S.Limit;

        if (S.Mode == (int)ModeType.Scaled)
            gain += speed * S.SpeedScaling;
        else if (S.Mode == (int)ModeType.Heavy)
        {
            gain += speed * S.SpeedScaling * S.HeavyScaling;
            limit *= S.HeavyLimit;
        }

        Vector3 flat = new Vector3(vel.x, 0f, vel.z) * (gain * S.FlatGain);
        Vector3 up = Vector3.zero;
        if (S.UseVertical)
            up.y = vel.y * (vel.y >= 0f ? S.ClimbGain : S.FallGain) * S.VerticalGain;

        Vector3 push = flat + up;
        LastLimited = push.magnitude > limit;
        push = Vector3.ClampMagnitude(push, limit);

        LastPush = push.magnitude;
        LastLimit = limit;
        player.transform.position += push;
    }
}

internal static class PullInputs
{
    public static readonly string[] Names =
    {
        "Right Grip", "Left Grip",
        "Right Trigger", "Left Trigger",
        "Right Stick Click", "Left Stick Click",
        "A Button", "B Button",
        "X Button", "Y Button",
        "None (always on)"
    };

    public static bool Pressed(int index, float gripThreshold)
    {
        switch (index)
        {
            case 0: return InputLib.RightGripValue > gripThreshold;
            case 1: return InputLib.LeftGripValue > gripThreshold;
            case 2: return InputLib.RightTrigger;
            case 3: return InputLib.LeftTrigger;
            case 4: return InputLib.RightJoystickClick;
            case 5: return InputLib.LeftJoystickClick;
            case 6: return InputLib.RightA;
            case 7: return InputLib.RightB;
            case 8: return InputLib.LeftX;
            case 9: return InputLib.LeftY;
            default: return true;
        }
    }
}

internal static class PullQuickPresets
{
    public static void Light(PullConfig s)
    {
        s.Strength = 0.020f; s.ClimbGain = 0.015f; s.FallGain = 0.015f;
        s.SpeedScaling = 0.0005f; s.Limit = 0.25f; s.PushTicks = 3;
        s.Mode = (int)PullEngine.ModeType.Flat;
        s.JumpSpeed = 8.5f; s.JumpMultiplier = 1.5f;
    }

    public static void Medium(PullConfig s)
    {
        s.Strength = 0.030f; s.ClimbGain = 0.025f; s.FallGain = 0.025f;
        s.SpeedScaling = 0.001f; s.Limit = 0.35f; s.PushTicks = 4;
        s.Mode = (int)PullEngine.ModeType.Scaled;
        s.JumpSpeed = 8.5f; s.JumpMultiplier = 1.5f;
    }

    public static void Heavy(PullConfig s)
    {
        s.Strength = 0.045f; s.ClimbGain = 0.035f; s.FallGain = 0.035f;
        s.SpeedScaling = 0.002f; s.Limit = 0.60f; s.PushTicks = 5;
        s.Mode = (int)PullEngine.ModeType.Heavy;
        s.JumpSpeed = 10f; s.JumpMultiplier = 1.8f;
    }
}
