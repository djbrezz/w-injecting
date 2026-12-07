namespace WInjecting.Core;

[Serializable]
public class PullConfig
{
    public bool Enabled;

    public float Strength = 0.020f;
    public float ClimbGain = 0.015f;
    public float FallGain = 0.015f;
    public float FlatGain = 1f;
    public float VerticalGain = 1f;
    public float SpeedScaling = 0.001f;
    public float Limit = 0.35f;
    public float HeavyScaling = 1.5f;
    public float HeavyLimit = 1.35f;
    public bool UseVertical = true;

    public bool CapSpeed = true;
    public float SpeedCap = 15f;
    public float MinSpeed = 0f;

    public int Mode = 1;
    public int Hand = 0;
    public int Activation = 0;
    public int InputIndex = 0;
    public float GripThreshold = 0.5f;
    public int PushTicks = 4;
    public float Rearm = 0f;

    public bool JumpBoost;
    public bool JumpOnlyWithPull;
    public float JumpSpeed = 8.5f;
    public float JumpMultiplier = 1.5f;

    public void ResetTuning()
    {
        Strength = 0.020f;
        ClimbGain = 0.015f;
        FallGain = 0.015f;
        FlatGain = 1f;
        VerticalGain = 1f;
        SpeedScaling = 0.001f;
        Limit = 0.35f;
        HeavyScaling = 1.5f;
        HeavyLimit = 1.35f;
        UseVertical = true;
        CapSpeed = true;
        SpeedCap = 15f;
        MinSpeed = 0f;
        Mode = 1;
        GripThreshold = 0.5f;
        PushTicks = 4;
        Rearm = 0f;
        JumpSpeed = 8.5f;
        JumpMultiplier = 1.5f;
    }
}
