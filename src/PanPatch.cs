using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.InputSystem;

namespace BetterCamera;

/// <summary>
/// The game ends a pan by moving the cursor to stay over the same ground. This puts it back where the pan began.
/// </summary>
[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.Move))]
internal static class PanPatch
{
    private static bool _panning;
    private static Vector2 _cursorAtStart;

    private static void Prefix(RTSCamera __instance)
    {
        var profile = __instance.CurrentProfile;
        var controller = __instance._rtsCameraController;
        var mouse = Mouse.current;
        if (profile == null || controller == null || mouse == null)
            return;

        profile.MousePositionResetMode = RTSCamera.MousePositionResetModeType.PanStart;

        var panning = __instance._inputEnabled && controller.Pan;
        if (panning && !_panning)
            _cursorAtStart = mouse.position.ReadValue();
        else if (!panning && _panning)
            // The game updates this while the cursor is locked, so restore the position from before the lock.
            __instance._lastMousePos = _cursorAtStart;
        _panning = panning;
    }
}
