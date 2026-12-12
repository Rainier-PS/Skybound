# Skybound Free Ride

A low poly helicopter free ride for Unity, built on top of Base Helicopter Controller 1.6.
The player flies over a hand-made island that repeats endlessly, with scattered trees,
rocks, stumps and low poly hills. The game starts on a title screen.

![Skybound Homepage](./Images/Homepage.png)
![Skybound Map 1](./Images/Screenshot-1.png)
![Skybound Map 2](./Images/Screenshot-2.png)

## Live Demo
[itch.io](https://rainier-ps.itch.io/skybound)

## Getting started

1. Open the project with Unity 2019.3.0f6.
2. Open `Assets/2_NewHelicopter/MainMenu.unity`. It is the first scene in the Build
   Settings.
3. Press Play.
4. Press PLAY on the title screen to load `Assets/2_NewHelicopter/FreeRide.unity`.

To test the flight scene alone, open `FreeRide.unity` and press Play.

## Features

- Title screen with a short splash. The game name fades in on a black screen, holds, then
  the main menu fades in. A click, Space, Enter or Esc skips the splash.
- The menu has PLAY, CONTROLS and QUIT. CONTROLS opens a panel with the key list. CLOSE,
  Esc or a click outside the panel closes it.
- The menu is built at runtime and needs no prefabs. Name, subtitle, target scene,
  background image, colours and timings are Inspector fields on the `Main Menu` object.
  The background picture is `Assets/2_NewHelicopter/Resources/MenuBackground.png`.
- Infinite map. The starting island is repeated on a 420 m grid around the player, with
  per tile rotation, prop fill and size variation, streamed in and out as the player moves.
  The center island is left untouched.
- Low poly hills in grey and green, placed in the repeated tiles only, scaled to a height
  in meters and kept apart by a minimum spacing so they never overlap. The center island
  stays flat.
- Keyboard flight controls with roll, pitch and yaw.
- Engine power is clamped to 0 to 30. The short scale makes the up and down keys quick:
  the full range takes about 1.3 seconds. Lift, rotor speed and engine sound keep their
  old top values, so the helicopter flies the same as before.
- Hover with the Z key: holds the height where you press it. Press Z again, or use a
  flight key, to take control back.
- Loiter with the X key: circles the spot where you press it at the same height, with
  the nose into the turn and a steady bank. The circle starts from the current nose
  direction and keeps the speed you already have, then the speed and bank fade in over
  about 1.5 seconds, so there is no jolt at the start. Press
  X again, or use a flight key, to take control back. The radius, speed, bank and turn
  direction are Inspector settings.
- Auto land with the L key: one press starts a vertical descent. It descends fast when
  high up and slows down near the ground, so a landing from any height is quick but
  gentle. The helicopter stops side drift, levels out, touches down and shuts the engine
  off. Press L again or use an engine key to stop the landing.
- Auto cruise with the F key: spools the engine to full power and pitches forward until
  it is cancelled with F or any pitch or altitude key. Hover, loiter and auto land also
  cancel auto cruise.
- Four camera views with the C key: cockpit, chase, side and orbit. The chase, side
  and orbit views zoom with the mouse wheel. Hold the right mouse button to turn and tilt
  them. Each view starts again from its default distance and angle when you switch.
- Corner menu with info, settings, restart and a MENU button, plus helicopter selection.
  All panels are built at runtime and share the look of the menu.
- Quit to the title screen from the flight with the M key or the MENU corner button. The
  game asks first. The title screen has its own QUIT button that closes the app.
- Settings for music volume, helicopter volume and the auto cruise toggle. The music
  volume, the helicopter volume and the helicopter choice are stored with PlayerPrefs.
  The auto cruise toggle starts as ON in each run and is not stored.
- Helicopter selection between the three low poly models in the project (Heli 1, Heli 2,
  Heli 3). Only the visual model changes, the flight behavior stays the same. The choice
  is remembered.
- Restart with confirmation. The helicopter returns to its starting helipad, with engine,
  speed, tilt, auto cruise, hover, loiter and auto land reset.
- On-screen up and down buttons change engine power on desktop as well as on mobile.

## Controls

Title screen:

| Input | Action |
| --- | --- |
| Enter, Space, PLAY | Load the flight scene |
| Click CONTROLS | Open the controls panel |
| Esc, CLOSE, click outside the panel | Close the panel, or quit when no panel is open |
| Click, Space, Enter, Esc | Skip the splash |

In flight:

| Input | Action |
| --- | --- |
| W / S | Pitch forward and back |
| A / D | Roll left and right |
| Left / Right arrows, Q / E | Yaw |
| Up / Down arrows, Left Shift / Space | Engine power (0 to 30) |
| Z | Hover: hold the current height (press again to release) |
| X | Loiter: circle the spot at the same height (press again to release) |
| L | Auto land: one press to land below |
| F | Toggle auto cruise |
| R | Restart at the helipad (asks first) |
| M | Quit to the title screen (asks first) |
| I | Info panel |
| O | Settings panel |
| H | Helicopter selection |
| C | Change the camera view: cockpit, chase, side, orbit |
| Mouse wheel | Zoom the camera (chase, side, orbit) |
| Hold right mouse button, move the mouse | Turn and tilt the camera (chase, side, orbit) |
| Esc | Close the open panel |
| Alt + Enter | Switch between full screen and a window |

The on-screen arrows from the virtual joystick prefab feed the engine input, and the
on-screen joystick feeds pitch, roll and yaw. Both work with the mouse or touch on every
platform, next to the keys.

## Scenes

The Build Settings hold two scenes, in this order:

1. `Assets/2_NewHelicopter/MainMenu.unity`: title screen. PLAY loads `FreeRide`.
2. `Assets/2_NewHelicopter/FreeRide.unity`: the game.

The C key on the title screen opens the controls panel. In the flight scene, the M key
or the MENU corner button asks first, then returns to the title screen. The QUIT button
on the title screen closes the app.

## Build a playable app

The app name comes from `Edit > Project Settings > Player > Product Name`, which is
`Skybound`. A build made before a name change keeps the old name, so build again after
you change it. The other name fields do not set the app name.

Windows `.exe`:

1. Open `File > Build Settings`.
2. Select `PC, Mac & Linux Standalone`, then set `Target Platform` to `Windows` and
   `Architecture` to `x86_64`.
3. Click `Switch Platform`.
4. Check that both scenes are listed and ticked, with `MainMenu` first.
5. Click `Build`. Pick an empty folder outside the project, for example
   `C:/Users/<you>/Desktop/SkyboundBuild`.
6. The folder gets `Skybound.exe` and its data folder. Run the `.exe`. Keep the data
   folder next to it. To move the game, copy the whole folder.

macOS `.app`:

1. On a Mac, open the project and `File > Build Settings`.
2. Select `PC, Mac & Linux Standalone`, set `Target Platform` to `Mac OS X` and
   `Architecture` to `x86_64`.
3. Click `Switch Platform`, then `Build`. Pick an empty folder.
4. The folder gets `Skybound.app`. Drag it to `Applications` to install it. macOS may
   block an unsigned app: right click it and choose `Open`.

A Windows build runs on Windows only. A macOS build needs a Mac. To ship both, build on
both systems. The build is unsigned, so Windows SmartScreen may ask for confirmation.

## Scripts in `Assets/2_NewHelicopter`

- `MainMenu.cs`: splash fade, title screen, the PLAY, CONTROLS and QUIT buttons, the
  controls panel and the scene load.
- `CameraRig.cs`: cockpit, chase, side and orbit camera views, zoom and mouse turn.
  `GameMenu.cs` adds it to the main camera when the flight scene starts.
- `HelicopterController.cs`: rigidbody flight model, keyboard and virtual joystick input,
  the 0 to 30 engine limit, hover, loiter circle, auto land, auto cruise, restart pose and
  rotor handling.
- `InfiniteMap.cs`: following ground plane, repeated island decorations, grey and green
  hill scattering and tile streaming.
- `GameMenu.cs`: runtime built info, settings, helicopter selection, restart and quit
  to title panels.
- `_UIView/UI/UIViewController.cs` and `_UIView/UI/GyroscopeViewController.cs`: the flight
  HUD. Engine, height and height above the ground update every physics step. The old
  up force line is hidden, and the HUD is safe when a reference is missing.

Supporting assets live in `Assets/0_Graphics` (tree, rock and helicopter packs),
`Assets/Plugins/SimpleInput` (virtual input) and `Assets/1_OldHelicopter` (the previous
version of the scene and scripts).

## Credits

Base Helicopter Controller 1.6 by suncube, MIT licensed. See `LICENSE`.

External resources:

- Ground and environment: [Lowpoly trees and rocks](https://assetstore.unity.com/packages/3d/vegetation/lowpoly-trees-and-rocks-88376)
- Helicopter models: [Low Poly Helicopters Pack Free](https://assetstore.unity.com/packages/3d/vehicles/air/low-poly-helicopters-pack-free-121151)
- Virtual joystick: [Simple Input System](https://assetstore.unity.com/packages/tools/input-management/simple-input-system-113033)
