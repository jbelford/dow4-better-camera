using HarmonyLib;
using KingArt.Cameras.RTS;
using UnityEngine;
using UnityEngine.Playables;

namespace BetterCamera;

/// <summary>
/// Adds zoom range past the game's limit. The game's zoom value runs from 0 to 1; here it may go above 1.
/// Everything from 0 to 1 stays as it was, so scroll steps, pan speed and camera angle do not change.
/// </summary>
[HarmonyPatch(typeof(RTSCamera), nameof(RTSCamera.Zoom))]
internal static class ZoomPatch
{
    private const float NormalLimit = 1f;
    private const float FurthestZoomValue = 3f;

    // Profiles outlive a battle, so remember which ones have been handled.
    private static readonly Dictionary<IntPtr, float> ZoomLimits = new();

    private static ChangedCamera _changed;

    private sealed class ChangedCamera
    {
        public RTSCamera Owner;
        public Camera Camera;
        public float FarClip;
        public PlayableDirector LimitDirector;
        public PlayableAsset LimitAnimation;
    }

    private static void Prefix(RTSCamera __instance)
    {
        var profile = __instance.CurrentProfile;
        if (profile == null)
            return;

        // Done here rather than when a battle starts, so it also works when the mod is reloaded during one.
        if (_changed == null || _changed.Owner.Pointer != __instance.Pointer)
        {
            Restore();
            _changed = Change(__instance);
        }

        if (!ZoomLimits.TryGetValue(profile.Pointer, out var limit))
            ZoomLimits[profile.Pointer] = limit = ExtendZoom(profile);

        var zoom = __instance._zoom;
        zoom._maxZoom = limit + profile.ZoomBounceOffset;
        if (zoom._target > zoom._maxZoom)
            zoom._target = limit;

        // Without recent input the game pulls anything above 1 back to 1.
        if (limit > NormalLimit && zoom._current > NormalLimit)
            zoom._inputActive = true;
    }

    private static ChangedCamera Change(RTSCamera owner)
    {
        var changed = new ChangedCamera { Owner = owner };

        var camera = owner.MainCamera;
        if (camera != null)
        {
            changed.Camera = camera;
            changed.FarClip = camera.farClipPlane;
            camera.farClipPlane = changed.FarClip * Plugin.FarClipMultiplier.Value;
            Plugin.Logger.LogInfo($"Draw distance {changed.FarClip:0.#} -> {camera.farClipPlane:0.#}");
        }

        // The game plays this animation when scrolling out above 1, which is no longer the end of the range.
        var director = owner.MaxZoomTiltDirector;
        if (director != null && director.playableAsset != null)
        {
            changed.LimitDirector = director;
            changed.LimitAnimation = director.playableAsset;
            director.playableAsset = null;
        }

        return changed;
    }

    /// <summary>Makes the next frame pick up changed settings.</summary>
    internal static void ApplySettings()
    {
        Restore();
        ZoomLimits.Clear();
    }

    /// <summary>Puts the camera back as the game had it.</summary>
    internal static void Restore()
    {
        if (_changed == null)
            return;

        // These compare equal to null once the game has destroyed them.
        if (_changed.Camera != null)
            _changed.Camera.farClipPlane = _changed.FarClip;
        if (_changed.LimitDirector != null)
            _changed.LimitDirector.playableAsset = _changed.LimitAnimation;
        if (_changed.Owner != null && _changed.Owner.CurrentProfile != null)
            _changed.Owner._zoom._maxZoom = NormalLimit + _changed.Owner.CurrentProfile.ZoomBounceOffset;
        _changed = null;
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
