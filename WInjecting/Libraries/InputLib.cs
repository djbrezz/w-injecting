using UnityEngine;
using Valve.VR;

namespace WInjecting.Libraries;

internal static class InputLib
{
    private static ControllerInputPoller? Poller => ControllerInputPoller.instance;

    public static float LeftGripValue => Poller != null ? Poller.leftControllerGripFloat : 0f;
    public static float RightGripValue => Poller != null ? Poller.rightControllerGripFloat : 0f;

    public static bool LeftGrab => LeftGripValue > 0.5f;
    public static bool RightGrab => RightGripValue > 0.5f;

    public static bool LeftTrigger => Poller != null && Poller.leftControllerTriggerButton;
    public static bool RightTrigger => Poller != null && Poller.rightControllerTriggerButton;

    public static bool RightA => Poller != null && Poller.rightControllerPrimaryButton;
    public static bool RightB => Poller != null && Poller.rightControllerSecondaryButton;
    public static bool LeftX => Poller != null && Poller.leftControllerPrimaryButton;
    public static bool LeftY => Poller != null && Poller.leftControllerSecondaryButton;

    public static bool RightJoystickClick =>
        SteamVR_Actions.gorillaTag_RightJoystickClick != null && SteamVR_Actions.gorillaTag_RightJoystickClick.state;

    public static bool LeftJoystickClick =>
        SteamVR_Actions.gorillaTag_LeftJoystickClick != null && SteamVR_Actions.gorillaTag_LeftJoystickClick.state;
}
