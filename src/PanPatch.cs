using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BetterCamera;

/// <summary>
/// After a middle-mouse pan, puts the cursor back over the ground it was on when the pan began.
/// The game attempts this too, but only corrects for the last frame of movement.
/// </summary>
[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.Move))]
internal static class PanPatch
{
    // Stay clear of the screen edge, where the game would start edge scrolling.
    private const float EdgeMargin = 12f;

    private static bool _panning;
    private static Vector2 _cursorAtStart;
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

        // In this mode the game leaves the cursor alone when a pan ends.
        profile.MousePositionResetMode = RTSCamera.MousePositionResetModeType.Center;

        var panning = __instance._inputEnabled && controller.Pan && !controller.FreeLook;
        if (panning && !_panning)
        {
            _cursorAtStart = mouse.position.ReadValue();
            _groundAtStart = GetGround(camera, _cursorAtStart, __instance.ParentTransform.position.y - profile.HeightOffset);
        }
        else if (_panning && !controller.Pan)
        {
            // Stop the leftover glide, which would carry the ground out from under the cursor.
            __instance._lastPanDir = Vector2.zero;
            __state = true;
        }
        _panning = panning;
    }

    private static void Postfix(RTSCamera __instance, bool __state)
    {
        if (__state)
            Mouse.current.WarpCursorPosition(GetCursorPosition(__instance.MainCamera));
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
