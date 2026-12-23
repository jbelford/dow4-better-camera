# Better Camera for Dawn of War 4

A BepInEx plugin that lets the camera zoom out further and rotate freely with the mouse.

> **Status: not yet tested in game.** Use it in single-player and AI skirmish only. Extra zoom is an advantage over other players.

## What it changes

| | Normal game | Better Camera default |
|---|---|---|
| Furthest zoom | 130 | 227.5 (1.75x) |
| Lowest mouse tilt | 15° | 3° |
| Highest mouse tilt | 52° | 85° |
| Rotation speed | Changes with frame rate | Same at any frame rate |
| Cursor after a middle-mouse pan | Roughly corrected | Back over the ground it started on |

The default view is unchanged. The wider tilt limits only apply while you rotate with the mouse.

## Install

1. Install the [DoW4 BepInEx Pack](https://www.nexusmods.com/warhammer40000dawnofwariv/mods/2) and launch the game once.
2. Remove the Zoom Out mod if you have it. While it is installed, Better Camera leaves zoom alone.
3. Build and copy the plugin into the game with `dotnet build -c Release -t:Deploy`.

Settings are in `BepInEx\config\jbelford.dow4.bettercamera.cfg` after the first launch.

If the game is not in the default Steam folder, add `-p:GameDir="D:\...\DawnOfWar4\DawnOfWar4"`.

## How the game's camera works

Found by inspecting Patch 2 (Steam build 27447005). Everything is in `KingArt.Cameras.RTS.RTSCamera`.

- **Tilt limits** come from `RTSCameraProfile`: 15° to 52° at every zoom level. The same limits, with `TiltCurve`, set the default view, so changing them permanently would also move the default angle.
- **`Rotation()` multiplies mouse movement by `Time.unscaledDeltaTime`.** Mouse movement is already per frame, so turning speed depends on frame rate and a slow frame causes a jump.
- **`CameraUpdate()` ignores mouse movement identical to the previous frame's.** This drops input during slow, steady turns.
- **Pan speed follows camera distance.** `PanningSpeedZoomedIn` and `PanningSpeedZoomedOut` are blended with the same curve as distance, so raising `MaxZoomDistance` alone makes panning too slow.
- **`Move()` corrects the cursor when a pan ends** if `MousePositionResetMode` is `PanEnd`, but it re-records its starting point every frame, so it only accounts for the last frame of movement.
- **`ResetTriggered` resets tilt, rotation, zoom and height at once.** Which key sets it is not confirmed.

## Tracking down snapping

Set `LogTiltJumps = true`, reproduce the snap, then look for `Tilt jump` lines in `BepInEx\LogOutput.log`. `reset=True` means the game reset the camera.
