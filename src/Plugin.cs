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

    internal static ConfigEntry<float> MaxZoomMultiplier;
    internal static ConfigEntry<float> FarClipMultiplier;
    internal static ConfigEntry<float> MinTiltAngle;
    internal static ConfigEntry<float> MaxTiltAngle;
    internal static ConfigEntry<float> RotationSensitivity;
    internal static ConfigEntry<bool> SmoothRotation;
    internal static ConfigEntry<bool> RotateWithAltOnly;
    internal static ConfigEntry<bool> SmoothPanning;
    internal static ConfigEntry<bool> KeepCursorOnGround;
    internal static ConfigEntry<bool> LogTiltJumps;
    internal static ConfigEntry<bool> LogPanning;

    public override void Load()
    {
        Logger = Log;

        MaxZoomMultiplier = Config.Bind("Zoom", "MaxZoomMultiplier", 1.75f, new ConfigDescription(
            "How far the camera can zoom out compared to the normal limit. 1 = normal.",
            new AcceptableValueRange<float>(1f, 3f)));
        FarClipMultiplier = Config.Bind("Zoom", "FarClipMultiplier", 1.75f, new ConfigDescription(
            "How far terrain is drawn compared to normal. Raise it if distant ground disappears.",
            new AcceptableValueRange<float>(1f, 5f)));

        MinTiltAngle = Config.Bind("Rotation", "MinTiltAngle", 3f, new ConfigDescription(
            "Lowest angle while rotating with the mouse, in degrees. Near 0 looks along the ground. The game's limit is 15.",
            new AcceptableValueRange<float>(1f, 15f)));
        MaxTiltAngle = Config.Bind("Rotation", "MaxTiltAngle", 85f, new ConfigDescription(
            "Highest angle while rotating with the mouse, in degrees. 90 would be straight down. The game's limit is 52.",
            new AcceptableValueRange<float>(52f, 89f)));
        RotationSensitivity = Config.Bind("Rotation", "Sensitivity", 1f, new ConfigDescription(
            "Extra multiplier for mouse rotation speed. 1 = normal.",
            new AcceptableValueRange<float>(0.1f, 5f)));
        SmoothRotation = Config.Bind("Rotation", "SmoothRotation", true,
            "Fixes jerky mouse rotation caused by uneven frame times, dropped mouse input and the jump when rotation starts.");

        RotateWithAltOnly = Config.Bind("Rotation", "RotateWithAltOnly", true,
            "Hold ALT and move the mouse to rotate, like Dawn of War 1. When off, you also need the middle mouse button.");

        SmoothPanning = Config.Bind("Panning", "SmoothPanning", true,
            "Fixes uneven middle-mouse panning caused by uneven frame times and dropped mouse input, and stops the cursor flickering.");
        KeepCursorOnGround = Config.Bind("Panning", "KeepCursorOnGround", true,
            "After a middle-mouse pan, puts the cursor back over the ground it started on. Turn off for the game's own behaviour.");

        LogTiltJumps = Config.Bind("Debug", "LogTiltJumps", false,
            "Writes a log line whenever the camera angle changes suddenly. Useful for tracking down snapping.");

        LogPanning = Config.Bind("Debug", "LogPanning", false,
            "Writes a log line with the cursor's start and end position after each middle-mouse pan.");

        _harmony = new Harmony(Id);
        _harmony.PatchAll(typeof(RotationPatch));
        _harmony.PatchAll(typeof(PanPatch));

        if (IL2CPPChainloader.Instance.Plugins.ContainsKey(ZoomOutId))
            Log.LogWarning("The Zoom Out mod is also installed, so Better Camera is leaving zoom alone. Remove Zoom Out to use Better Camera's zoom.");
        else
            _harmony.PatchAll(typeof(ZoomPatch));

        MaxZoomMultiplier.SettingChanged += OnZoomSettingChanged;
        FarClipMultiplier.SettingChanged += OnZoomSettingChanged;

        Log.LogInfo("Better Camera loaded.");
    }

    private static void OnZoomSettingChanged(object sender, EventArgs e) => ZoomPatch.ApplySettings();

    /// <summary>Undoes everything, so the mod can be reloaded while the game runs.</summary>
    public override bool Unload()
    {
        _harmony.UnpatchSelf();
        ZoomPatch.Restore();
        PanPatch.Restore();
        return true;
    }
}
