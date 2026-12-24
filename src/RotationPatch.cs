using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BetterCamera;

/// <summary>Widens the tilt range while rotating with the mouse, and lets ALT rotate on its own.</summary>
[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.Rotation))]
internal static class RotationPatch
{
    private static Vector2 _cursorAtStart;

    internal struct State
    {
        public bool WasRotating;
        public bool PressedMouse;
        public RTSCameraProfile Profile;
        public float InMin, InMax, OutMin, OutMax;
    }

    private static void Prefix(RTSCamera __instance, out State __state)
    {
        __state = new State { WasRotating = __instance._isFreeLooking };

        var profile = __instance.CurrentProfile;
        var controller = __instance._rtsCameraController;
        if (profile == null || controller == null)
            return;

        // The game wants ALT and the mouse button together, so stand in for the button during this call.
        if (Plugin.RotateWithAltOnly.Value && controller.FreeLook && !controller.MouseRotate)
        {
            controller.MouseRotate = true;
            __state.PressedMouse = true;
        }

        var isRotating = __instance._inputEnabled && controller.FreeLook && controller.MouseRotate;
        if (!isRotating && !__state.WasRotating)
            return;

        if (!__state.WasRotating && Mouse.current != null)
            _cursorAtStart = Mouse.current.position.ReadValue();

        // The profile limits also shape the default view, so only widen them for this one call.
        __state.Profile = profile;
        __state.InMin = profile.ZoomedInMinTiltAngle;
        __state.InMax = profile.ZoomedInMaxTiltAngle;
        __state.OutMin = profile.ZoomedOutMinTiltAngle;
        __state.OutMax = profile.ZoomedOutMaxTiltAngle;
        profile.ZoomedInMinTiltAngle = profile.ZoomedOutMinTiltAngle = Plugin.MinTiltAngle.Value;
        profile.ZoomedInMaxTiltAngle = profile.ZoomedOutMaxTiltAngle = Plugin.MaxTiltAngle.Value;
    }

    private static void Postfix(RTSCamera __instance, State __state)
    {
        if (__state.Profile != null)
        {
            __state.Profile.ZoomedInMinTiltAngle = __state.InMin;
            __state.Profile.ZoomedInMaxTiltAngle = __state.InMax;
            __state.Profile.ZoomedOutMinTiltAngle = __state.OutMin;
            __state.Profile.ZoomedOutMaxTiltAngle = __state.OutMax;
        }

        var controller = __instance._rtsCameraController;
        if (__state.PressedMouse)
            controller.MouseRotate = false;

        // Rotating locks the cursor. Put it back afterwards, unless the player went straight into a pan.
        if (Plugin.RotateWithAltOnly.Value && __state.WasRotating && !__instance._isFreeLooking
            && !controller.Pan && Mouse.current != null)
            Mouse.current.WarpCursorPosition(_cursorAtStart);
    }
}
