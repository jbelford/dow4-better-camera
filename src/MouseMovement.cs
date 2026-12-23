using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BetterCamera;

/// <summary>Corrects two faults in how the game turns mouse movement into camera movement.</summary>
internal static class MouseMovement
{
    private const float FrameTimeSmoothing = 0.05f;

    private static float _typicalFrameTime;

    /// <summary>Call once per frame.</summary>
    internal static void UpdateTypicalFrameTime()
    {
        var frameTime = Time.unscaledDeltaTime;
        if (_typicalFrameTime <= 0f)
            _typicalFrameTime = frameTime;
        // Cap each sample so one long freeze barely moves the average.
        _typicalFrameTime = Mathf.Lerp(_typicalFrameTime, Mathf.Min(frameTime, _typicalFrameTime * 2f), FrameTimeSmoothing);
    }

    internal static Vector2 GetSmoothed(RTSCamera camera, RTSCameraController controller)
    {
        var movement = camera._mouseAxis;

        // The game discards movement identical to the previous frame's, even if the mouse really did move again.
        if (movement == Vector2.zero && MouseMovedThisFrame())
            movement = controller.MouseAxis;

        // The game multiplies movement by frame time, so a slow frame moves the camera too far.
        // Using the typical frame time instead keeps the normal speed without the jumps.
        var frameTime = Time.unscaledDeltaTime;
        if (frameTime > 0f && _typicalFrameTime > 0f)
            movement *= _typicalFrameTime / frameTime;

        return movement;
    }

    private static bool MouseMovedThisFrame()
    {
        var mouse = Mouse.current;
        return mouse != null && mouse.delta.ReadValue() != Vector2.zero;
    }
}
