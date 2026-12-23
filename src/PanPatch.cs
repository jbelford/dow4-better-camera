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

    // Once a pan ends, the game slows the map by this fraction of its speed per second.
    private const float GlideDecayPerSecond = 5f;

    private static bool _panning;
    private static Vector2 _cursorAtStart;
    private static Vector3? _groundAtStart;

    private static void Prefix(RTSCamera __instance, out Vector3? __state)
    {
        __state = null;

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
            return;

        // In this mode the game leaves the cursor alone when a pan ends.
        profile.MousePositionResetMode = RTSCamera.MousePositionResetModeType.Center;

        if (panning && !_panning)
        {
            _cursorAtStart = mouse.position.ReadValue();
            _groundAtStart = GetGround(camera, _cursorAtStart, __instance.ParentTransform.position.y - profile.HeightOffset);
        }
        else if (_panning && !controller.Pan)
        {
            __state = __instance.ParentTransform.position;
        }
        _panning = panning;
    }

    private static void Postfix(RTSCamera __instance, Vector3? __state)
    {
        if (__state is not { } positionBefore)
            return;

        // The first frame of the glide has just happened. Aim for where the ground will be once the glide stops.
        var firstStep = __instance.ParentTransform.position - positionBefore;
        var remainingGlide = firstStep * GetRemainingGlideSteps(Time.unscaledDeltaTime);
        Mouse.current.WarpCursorPosition(GetCursorPosition(__instance.MainCamera, remainingGlide));
    }

    /// <summary>Total distance left to glide, as a multiple of the first step.</summary>
    private static float GetRemainingGlideSteps(float frameTime)
    {
        var decayPerFrame = Mathf.Clamp01(GlideDecayPerSecond * frameTime);
        return decayPerFrame > 0f ? 1f / decayPerFrame - 1f : 0f;
    }

    private static Vector3? GetGround(Camera camera, Vector2 cursor, float groundHeight)
    {
        var ray = camera.ScreenPointToRay(new Vector3(cursor.x, cursor.y, 0f));
        if (ray.direction.y >= -0.001f)
            return null;

        var distance = (groundHeight - ray.origin.y) / ray.direction.y;
        return distance > 0f ? ray.origin + ray.direction * distance : null;
    }

    private static Vector2 GetCursorPosition(Camera camera, Vector3 remainingGlide)
    {
        if (_groundAtStart is not { } ground)
            return _cursorAtStart;

        var screen = camera.WorldToScreenPoint(ground - remainingGlide);
        if (screen.z <= 0f)
            return _cursorAtStart;

        return new Vector2(
            Mathf.Clamp(screen.x, EdgeMargin, camera.pixelWidth - EdgeMargin),
            Mathf.Clamp(screen.y, EdgeMargin, camera.pixelHeight - EdgeMargin));
    }
}
