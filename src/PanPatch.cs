using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BetterCamera;

/// <summary>
/// Smooths middle-mouse panning and, when it ends, puts the cursor back over the ground it was on at the start.
/// </summary>
[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.Move))]
internal static class PanPatch
{
    // Stay clear of the screen edge, where the game would start edge scrolling.
    private const float EdgeMargin = 12f;

    private static RTSCameraProfile _changedProfile;
    private static RTSCamera.MousePositionResetModeType _resetMode;

    private static bool _panning;
    private static Vector2 _cursorAtStart;
    private static float _startTime;
    private static float _endTime;
    private static Vector3? _groundAtStart;

    private static void Prefix(RTSCamera __instance, out bool __state)
    {
        __state = false;

        var profile = __instance.CurrentProfile;
        var controller = __instance._rtsCameraController;
        var camera = __instance.MainCamera;
        var mouse = Mouse.current;
        if (profile == null || controller == null || camera == null || mouse == null)
            return;

        var panning = __instance._inputEnabled && controller.Pan && !controller.FreeLook;
        if (panning && Plugin.SmoothPanning.Value)
            __instance._mouseAxis = MouseMovement.GetSmoothed(__instance, controller);

        if (!Plugin.KeepCursorOnGround.Value)
        {
            Restore();
            _panning = false;
            return;
        }

        // In this mode the game leaves the cursor alone when a pan ends.
        if (profile.MousePositionResetMode != RTSCamera.MousePositionResetModeType.Center)
        {
            Restore();
            _changedProfile = profile;
            _resetMode = profile.MousePositionResetMode;
            profile.MousePositionResetMode = RTSCamera.MousePositionResetModeType.Center;
        }

        if (panning && !_panning)
        {
            _startTime = Time.realtimeSinceStartup;
            _cursorAtStart = mouse.position.ReadValue();
            _groundAtStart = GetGround(camera, _cursorAtStart, __instance.ParentTransform.position.y - profile.HeightOffset);
        }
        else if (_panning && !controller.Pan)
        {
            __state = true;
        }
        _panning = panning;
    }

    internal static void Restore()
    {
        if (_changedProfile != null)
            _changedProfile.MousePositionResetMode = _resetMode;
        _changedProfile = null;
    }

    private static void Postfix(RTSCamera __instance, bool __state)
    {
        if (!__state)
            return;

        // Use where the ground is now, not where the glide will take it: aiming ahead makes the cursor jump.
        var cursor = GetCursorPosition(__instance.MainCamera);
        Mouse.current.WarpCursorPosition(cursor);

        var sincePreviousPan = _startTime - _endTime;
        _endTime = Time.realtimeSinceStartup;
        if (Plugin.LogPanning.Value)
            Plugin.Logger.LogInfo(
                $"Pan ended: held={_endTime - _startTime:0.00}s sincePrevious={sincePreviousPan:0.00}s cursor {_cursorAtStart.x:0},{_cursorAtStart.y:0} -> {cursor.x:0},{cursor.y:0} | " +
                $"glide={__instance._lastPanDir.x:0.0},{__instance._lastPanDir.y:0.0} tilt={__instance.RotX:0.0} " +
                $"zoom={__instance.ZoomValueRaw:0.00} frame={Time.unscaledDeltaTime * 1000f:0.0}ms");
    }

    private static Vector3? GetGround(Camera camera, Vector2 cursor, float groundHeight)
    {
        var ray = camera.ScreenPointToRay(new Vector3(cursor.x, cursor.y, 0f));
        if (ray.direction.y >= -0.001f)
            return null;

        var distance = (groundHeight - ray.origin.y) / ray.direction.y;
        return distance > 0f ? ray.origin + ray.direction * distance : null;
    }

    private static Vector2 GetCursorPosition(Camera camera)
    {
        if (_groundAtStart is not { } ground)
            return _cursorAtStart;

        var screen = camera.WorldToScreenPoint(ground);
        if (screen.z <= 0f)
            return _cursorAtStart;

        return new Vector2(
            Mathf.Clamp(screen.x, EdgeMargin, camera.pixelWidth - EdgeMargin),
            Mathf.Clamp(screen.y, EdgeMargin, camera.pixelHeight - EdgeMargin));
    }
}
