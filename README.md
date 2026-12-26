# Better Camera for Dawn of War 4

A BepInEx plugin that lets the camera zoom out further and rotate freely with the mouse.

> **Status: in development.** Use it in single-player and AI skirmish only. Extra zoom is an advantage over other players.

## What it changes

The aim is to add to the game's camera without changing how it already controls.

| | Normal game | Better Camera default |
|---|---|---|
| Furthest zoom | 130 | 222 (1.7x), adjustable up to 2x (`MaxZoom`) |
| Mouse tilt range | 15° to 52° | 3° to 85° |
| Rotate | Hold ALT + middle mouse | Hold ALT (`RotateWithAltOnly`) |

Up to the normal zoom limit, scroll steps, keyboard scrolling and camera angle are the game's own. Panning and mouse speed are left alone entirely. The wider tilt limits only apply while you rotate with the mouse.

## Install

1. Install the [DoW4 BepInEx Pack](https://www.nexusmods.com/warhammer40000dawnofwariv/mods/2) and launch the game once.
2. Remove the Zoom Out mod if you have it. While it is installed, Better Camera leaves zoom alone.
3. Build and copy the plugin into the game with `dotnet build -c Release -t:Deploy`.

Settings are in `BepInEx\config\jbelford.dow4.bettercamera.cfg` after the first launch. To change them in game, install [BepInEx.ConfigurationManager](https://github.com/BepInEx/BepInEx.ConfigurationManager) (the IL2CPP version). Changes apply immediately. Its default key, F1, is also the first Stratagem, so set `Show config manager` to another key such as F10.

If the game is not in the default Steam folder, add `-p:GameDir="D:\...\DawnOfWar4\DawnOfWar4"`.

## Development

[ScriptEngine.IL2CPP](https://github.com/jbelford/ScriptEngine.IL2CPP/tree/net6-support) reloads the mod while the game is running. Install it once with the game closed, from a clone of that branch:

```powershell
dotnet build src\ScriptEngine.IL2CPP\ScriptEngine.IL2CPP.csproj -c Release "-p:GameDir=<folder with DawnOfWar4.exe>"
```

Then use this instead of `Deploy`:

```powershell
dotnet build -c Release -t:DeployDev
```

This puts the mod in `BepInEx\scripts`, and the running game picks it up about a second later. Settings are re-read on each reload. `Deploy` switches back to a normal install.

Anything the mod changes in the game must be undone in `Plugin.Unload()`, or it will still be there after a reload.

## Releasing

1. Set the new version in `BetterCamera.csproj` and `src\Plugin.cs`, then commit and push.
2. Run `.\release.ps1` to build `bin\BetterCamera-<version>.zip`, and test that zip in game.
3. Run `.\release.ps1 -Publish` to create the GitHub release. Add `-Notes "..."` to write your own release notes.

This runs on a PC with the game installed, because the build needs files generated from it.
## How the game's camera works

Found by inspecting Patch 2 (Steam build 27447005). Everything is in `KingArt.Cameras.RTS.RTSCamera`.

- **Tilt limits** come from `RTSCameraProfile`: 15° to 52° at every zoom level. The same limits, with `TiltCurve`, set the default view, so changing them permanently would also move the default angle.
- **`Rotation()` multiplies mouse movement by `Time.unscaledDeltaTime`.** Mouse movement is already per frame, so turning speed depends on frame rate and a slow frame causes a jump.
- **`CameraUpdate()` ignores mouse movement identical to the previous frame's.** This drops input during slow, steady turns.
- **Zoom is a value from 0 to 1** that drives distance, pan speed, scroll speed and angle through curves. Raising `MaxZoomDistance` stretches that whole range and changes how everything feels, so this mod lets the value go above 1 instead.
- **Rotation needs two inputs**, `FreeLook` (ALT) and `MouseRotate` (middle mouse). `RotateWithAltOnly` supplies the second one.
- **`Move()` and `Rotation()` fight over the cursor.** During a pan, `Move()` hides and locks it, then `Rotation()` shows and unlocks it in the same frame because ALT is not held. This can make it flicker.
- **`ResetTriggered` resets tilt, rotation, zoom and height at once.** It is bound to Backspace by default.

## License

[MIT](LICENSE). This is an unofficial mod, not affiliated with KING Art, Deep Silver or Games Workshop.
