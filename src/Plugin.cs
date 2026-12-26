using BepInEx;
using BepInEx.Configuration;
using BepInEx.Logging;
using BepInEx.Unity.IL2CPP;
using HarmonyLib;

namespace BetterCamera;

[BepInPlugin(Id, "Better Camera", "0.1.0")]
[BepInDependency(ZoomOutId, BepInDependency.DependencyFlags.SoftDependency)]
public sealed class Plugin : BasePlugin
{
    public const string Id = "jbelford.dow4.bettercamera";
    private const string ZoomOutId = "dow4.zoomout";

    internal static ManualLogSource Logger;

    private Harmony _harmony;

    internal static ConfigEntry<float> MaxZoom;
    internal static ConfigEntry<float> FarClipMultiplier;
    internal static ConfigEntry<float> MinTiltAngle;
    internal static ConfigEntry<float> MaxTiltAngle;
    internal static ConfigEntry<bool> RotateWithAltOnly;

    public override void Load()
    {
        Logger = Log;

        MaxZoom = Config.Bind("Zoom", "MaxZoom", 1.35f, new ConfigDescription(
            "How far the camera can zoom out, on the game's own zoom scale. 1 = normal, 1.25 = about 1.5x the distance, 1.35 = 1.7x, 1.5 = 2x.",
            new AcceptableValueRange<float>(ZoomPatch.NormalLimit, ZoomPatch.FurthestLimit)));
        FarClipMultiplier = Config.Bind("Zoom", "FarClipMultiplier", 1.75f, new ConfigDescription(
            "How far terrain is drawn compared to normal. Raise it if distant ground disappears.",
            new AcceptableValueRange<float>(1f, 5f)));

        MinTiltAngle = Config.Bind("Rotation", "MinTiltAngle", 3f, new ConfigDescription(
            "Lowest angle while rotating with the mouse, in degrees. Near 0 looks along the ground. The game's limit is 15.",
            new AcceptableValueRange<float>(1f, 15f)));
        MaxTiltAngle = Config.Bind("Rotation", "MaxTiltAngle", 85f, new ConfigDescription(
            "Highest angle while rotating with the mouse, in degrees. 90 would be straight down. The game's limit is 52.",
            new AcceptableValueRange<float>(52f, 89f)));

        RotateWithAltOnly = Config.Bind("Rotation", "RotateWithAltOnly", true,
            "Hold ALT and move the mouse to rotate, like Dawn of War 1. When off, you also need the middle mouse button.");

        _harmony = new Harmony(Id);
        _harmony.PatchAll(typeof(RotationPatch));

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(ZoomOutId))
            Log.LogWarning("The Zoom Out mod is also installed, so Better Camera is leaving zoom alone. Remove Zoom Out to use Better Camera's zoom.");
        else
            _harmony.PatchAll(typeof(ZoomPatch));

        FarClipMultiplier.SettingChanged += OnFarClipChanged;

        Log.LogInfo("Better Camera loaded.");
    }

    private static void OnFarClipChanged(object sender, EventArgs e) => ZoomPatch.Restore();

    /// <summary>Undoes everything, so the mod can be reloaded while the game runs.</summary>
    public override bool Unload()
    {
        _harmony.UnpatchSelf();
        ZoomPatch.Restore();
        return true;
    }
}
