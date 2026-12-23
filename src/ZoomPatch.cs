using HarmonyLib;
using KingArt.Cameras.RTS;

namespace BetterCamera;

[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.ApplyCameraProfile))]
internal static class ZoomPatch
{
    // Profiles and cameras outlive a battle, so remember what we changed or the multiplier would stack.
    private static readonly Dictionary<IntPtr, float> AppliedZoom = new();
    private static readonly Dictionary<IntPtr, float> AppliedFarClip = new();

    private static void Prefix(RTSCameraProfile profile)
    {
        if (profile == null || IsApplied(AppliedZoom, profile.Pointer, profile.MaxZoomDistance))
            return;

        var vanilla = profile.MaxZoomDistance;
        profile.MaxZoomDistance = vanilla * Plugin.MaxZoomMultiplier.Value;
        // The game matches pan speed to camera distance, so both limits must grow together.
        profile.PanningSpeedZoomedOut *= Plugin.MaxZoomMultiplier.Value;
        AppliedZoom[profile.Pointer] = profile.MaxZoomDistance;
        Plugin.Logger.LogInfo($"Profile '{profile.Name}': max zoom {vanilla:0.#} -> {profile.MaxZoomDistance:0.#}");
    }

    private static void Postfix(RTSCamera __instance)
    {
        var camera = __instance.MainCamera;
        if (camera == null || IsApplied(AppliedFarClip, camera.Pointer, camera.farClipPlane))
            return;

        var vanilla = camera.farClipPlane;
        camera.farClipPlane = vanilla * Plugin.FarClipMultiplier.Value;
        AppliedFarClip[camera.Pointer] = camera.farClipPlane;
        Plugin.Logger.LogInfo($"Draw distance {vanilla:0.#} -> {camera.farClipPlane:0.#}");
    }

    private static bool IsApplied(Dictionary<IntPtr, float> applied, IntPtr key, float current) =>
        applied.TryGetValue(key, out var value) && value == current;
}
