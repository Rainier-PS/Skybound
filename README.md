# Skybound Free Ride

A low poly helicopter free ride for Unity, built on top of Base Helicopter Controller 1.6.
The player flies over a hand-made island that repeats endlessly, with scattered trees,
rocks, stumps and low poly hills.

## Getting started

1. Open the project with Unity 2019.3.0f6.
2. Open `Assets/2_NewHelicopter/FreeRide.unity`.
3. Press Play.

## Features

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
- Corner menu with info, settings and restart, plus helicopter selection. All panels are
  built at runtime and share the look of the menu.
- Settings for music volume, helicopter volume and the auto cruise toggle. Values are
  stored with PlayerPrefs.
- Helicopter selection between the three low poly models in the project (Heli 1, Heli 2,
  Heli 3). Only the visual model changes, the flight behavior stays the same. The choice
  is remembered.
- Restart with confirmation. The helicopter returns to its starting helipad, with engine,
  speed, tilt, auto cruise, hover, loiter and auto land reset.
- On-screen up and down buttons change engine power on desktop as well as on mobile.

## Controls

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
| I | Info panel |
| O | Settings panel |
| H | Helicopter selection |
| Esc | Close the open panel |

The on-screen arrows from the virtual joystick prefab feed the engine input, and the
on-screen joystick feeds pitch, roll and yaw. Both work with the mouse or touch on every
platform, next to the keys.

## Scripts in `Assets/2_NewHelicopter`

- `HelicopterController.cs`: rigidbody flight model, keyboard and virtual joystick input,
  the 0 to 30 engine limit, hover, loiter circle, auto land, auto cruise, restart pose and
  rotor handling.
- `InfiniteMap.cs`: following ground plane, repeated island decorations, grey and green
  hill scattering and tile streaming.
- `GameMenu.cs`: runtime built info, settings, helicopter selection and restart panels.
- `_UIView/UI/UIViewController.cs`, `_UIView/UI/GyroscopeViewController.cs`: existing
  flight HUD, unchanged by this build.

Supporting assets live in `Assets/0_Graphics` (tree, rock and helicopter packs),
`Assets/Plugins/SimpleInput` (virtual input) and `Assets/1_OldHelicopter` (the previous
version of the scene and scripts).

## Credits

Base Helicopter Controller 1.6 by suncube, MIT licensed. See `LICENSE`.

External resources:

- Ground and environment: [Lowpoly trees and rocks](https://assetstore.unity.com/packages/3d/vegetation/lowpoly-trees-and-rocks-88376)
- Helicopter models: [Low Poly Helicopters Pack Free](https://assetstore.unity.com/packages/3d/vehicles/air/low-poly-helicopters-pack-free-121151)
- Virtual joystick: [Simple Input System](https://assetstore.unity.com/packages/tools/input-management/simple-input-system-113033)
