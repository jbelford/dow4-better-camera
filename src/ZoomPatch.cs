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
    internal const float NormalLimit = 1f;
    internal const float FurthestLimit = 1.5f;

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
        if (_changed == null || _changed.Owner != __instance)
        {
            Restore();
            _changed = Change(__instance);
        }

        var limit = Plugin.MaxZoom.Value;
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
        ExtendCurve(owner.CurrentProfile.DistanceCurve);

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

    /// <summary>Puts the camera back as the game had it. If the mod is still active, the next frame changes it again.</summary>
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

    /// <summary>
    /// The game turns the zoom value into a distance with this curve, which ends at 1.35. Carry it on in a straight line.
    /// The extra point is out of reach without the mod, so it is left in place afterwards.
    /// </summary>
    private static void ExtendCurve(AnimationCurve curve)
    {
        var last = curve[curve.length - 1];
        if (last.time < FurthestLimit)
            curve.AddKey(new Keyframe(
                FurthestLimit, last.value + (FurthestLimit - last.time) * last.outTangent, last.outTangent, last.outTangent));
    }
}
