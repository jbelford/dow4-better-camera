using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BetterCamera;

[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.Rotation))]
internal static class RotationPatch
{
    private const float ReferenceFrameTime = 1f / 60f;
    private const int FramesToIgnoreAfterCapture = 2;
    private const float TiltJumpDegrees = 4f;

    private static int _framesToIgnore;

    internal struct State
    {
        public RTSCameraProfile? Profile;
        public float InMin, InMax, OutMin, OutMax;
        public float Tilt;
    }

    private static void Prefix(RTSCamera __instance, out State __state)
    {
        __state = new State { Tilt = __instance.RotX };

        var profile = __instance.CurrentProfile;
        var controller = __instance._rtsCameraController;
        if (profile == null || controller == null)
            return;

        var wasRotating = __instance._isFreeLooking;
        var isRotating = __instance._inputEnabled && controller.FreeLook && controller.MouseRotate;
        if (!wasRotating && !isRotating)
            return;

        // The profile limits also shape the default view, so only widen them for this one call.
        __state.Profile = profile;
        __state.InMin = profile.ZoomedInMinTiltAngle;
        __state.InMax = profile.ZoomedInMaxTiltAngle;
        __state.OutMin = profile.ZoomedOutMinTiltAngle;
        __state.OutMax = profile.ZoomedOutMaxTiltAngle;
        profile.ZoomedInMinTiltAngle = profile.ZoomedOutMinTiltAngle = Plugin.MinTiltAngle.Value;
        profile.ZoomedInMaxTiltAngle = profile.ZoomedOutMaxTiltAngle = Plugin.MaxTiltAngle.Value;

        if (isRotating)
            __instance._mouseAxis = GetMouseMovement(__instance, controller, started: !wasRotating);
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

        if (Plugin.LogTiltJumps.Value && Mathf.Abs(__instance.RotX - __state.Tilt) > TiltJumpDegrees)
            LogJump(__instance, __state.Tilt);
    }

    private static Vector2 GetMouseMovement(RTSCamera camera, RTSCameraController controller, bool started)
    {
        var movement = camera._mouseAxis;

        if (Plugin.SmoothRotation.Value)
        {
            // Locking the cursor moves it to the centre of the screen, which can register as a large movement.
            if (started)
                _framesToIgnore = FramesToIgnoreAfterCapture;
            if (_framesToIgnore > 0)
            {
                _framesToIgnore--;
                return Vector2.zero;
            }

            // The game discards movement identical to the previous frame's, even if the mouse really did move again.
            if (movement == Vector2.zero && MouseMovedThisFrame())
                movement = controller.MouseAxis;

            // The game multiplies movement by frame time. Mouse movement is already per frame, so cancel that out.
            var frameTime = Time.unscaledDeltaTime;
            if (frameTime > 0f)
                movement *= ReferenceFrameTime / frameTime;
        }

        return movement * Plugin.RotationSensitivity.Value;
    }

    private static bool MouseMovedThisFrame()
    {
        var mouse = Mouse.current;
        return mouse != null && mouse.delta.ReadValue() != Vector2.zero;
    }

    private static void LogJump(RTSCamera camera, float before)
    {
        var controller = camera._rtsCameraController;
        Plugin.Logger.LogInfo(
            $"Tilt jump {before:0.0} -> {camera.RotX:0.0} | rotating={camera._isFreeLooking} freeTilt={camera.FreeTilt} " +
            $"reset={controller?.ResetTriggered} freeLookKey={controller?.FreeLook} mouseRotateKey={controller?.MouseRotate} " +
            $"mouse={camera._mouseAxis.x:0.0},{camera._mouseAxis.y:0.0} frame={Time.unscaledDeltaTime * 1000f:0.0}ms zoom={camera.ZoomValueRaw:0.00}");
    }
}
