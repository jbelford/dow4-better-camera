using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;

namespace BetterCamera;

/// <summary>
/// Adds zoom range past the game's limit. The game's zoom value runs from 0 to 1; here it may go above 1.
/// Everything from 0 to 1 stays as it was, so scroll steps, pan speed and camera angle do not change.
/// </summary>
[HarmonyPatch(typeof(RTSCamera))]
internal static class ZoomPatch
{
    private const float NormalLimit = 1f;
    private const float FurthestZoomValue = 3f;

    // Profiles and cameras outlive a battle, so remember which ones have been handled.
    private static readonly Dictionary<IntPtr, float> ZoomLimits = new();
    private static readonly Dictionary<IntPtr, float> AppliedFarClip = new();

    [HarmonyPatch(nameof(RTSCamera.Zoom))]
    [HarmonyPrefix]
    private static void BeforeZoom(RTSCamera __instance)
    {
        var profile = __instance.CurrentProfile;
        if (profile == null)
            return;

        if (!ZoomLimits.TryGetValue(profile.Pointer, out var limit))
            ZoomLimits[profile.Pointer] = limit = ExtendZoom(profile);
        if (limit <= NormalLimit)
            return;

        var zoom = __instance._zoom;
        zoom._maxZoom = limit + profile.ZoomBounceOffset;

        // Without recent input the game pulls anything above 1 back to 1.
        if (zoom._current > NormalLimit)
            zoom._inputActive = true;
    }

    [HarmonyPatch(nameof(RTSCamera.ApplyCameraProfile))]
    [HarmonyPostfix]
    private static void AfterApplyCameraProfile(RTSCamera __instance)
    {
        // The game plays this animation when scrolling out above 1, which is no longer the end of the range.
        var director = __instance.MaxZoomTiltDirector;
        if (director != null && director.playableAsset != null)
        {
            Plugin.Logger.LogInfo($"Turned off the zoom limit animation '{director.playableAsset.name}'.");
            director.playableAsset = null;
        }

        var camera = __instance.MainCamera;
        if (camera == null || (AppliedFarClip.TryGetValue(camera.Pointer, out var applied) && applied == camera.farClipPlane))
            return;

        var vanilla = camera.farClipPlane;
        camera.farClipPlane = vanilla * Plugin.FarClipMultiplier.Value;
        AppliedFarClip[camera.Pointer] = camera.farClipPlane;
        Plugin.Logger.LogInfo($"Draw distance {vanilla:0.#} -> {camera.farClipPlane:0.#}");
    }

    /// <summary>Returns the zoom value at which the camera reaches the configured distance.</summary>
    private static float ExtendZoom(RTSCameraProfile profile)
    {
        var range = profile.MaxZoomDistance - profile.MinZoomDistance;
        var curve = profile.DistanceCurve;
        if (!profile.UseDistanceForZoom || range <= 0f || curve == null || curve.length == 0 || Plugin.MaxZoomMultiplier.Value <= 1f)
            return NormalLimit;

        // Carry the curve on in a straight line so there is room for the extra distance.
        var last = curve[curve.length - 1];
        if (last.time < FurthestZoomValue)
            curve.AddKey(new Keyframe(
                FurthestZoomValue, last.value + (FurthestZoomValue - last.time) * last.outTangent, last.outTangent, last.outTangent));

        var target = (profile.MaxZoomDistance * Plugin.MaxZoomMultiplier.Value - profile.MinZoomDistance) / range;
        float low = NormalLimit, high = FurthestZoomValue;
        for (var i = 0; i < 24; i++)
        {
            var middle = (low + high) / 2f;
            if (curve.Evaluate(middle) < target)
                low = middle;
            else
                high = middle;
        }

        var distance = profile.MinZoomDistance + range * curve.Evaluate(high);
        Plugin.Logger.LogInfo($"Profile '{profile.Name}': max distance {profile.MaxZoomDistance:0.#} -> {distance:0.#} (zoom value {high:0.00})");
        return high;
    }
}
