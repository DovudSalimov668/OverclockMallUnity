# How to add things

## Change the balance

No code needed. Edit the file, then press Play.

| What | File | Where |
|---|---|---|
| Damage, speed and reach of an item | `Assets/Data/fusionTables.json` | `bases` → `stats`, each as `[lowest, highest]` |
| What a hit does (slow, stun, burn) | `Assets/Data/combat.json` | `weapons` → `onHit` |
| Life, speed and damage of a robot | `Assets/Data/robots.json` | `kinds` |
| How easy the ground floor is | `Assets/Data/robots.json` | `firstFloor` |
| What lies on the shelves | `Assets/Data/lootTables.json` | `zones` |
| How rare good items are | `Assets/Data/rarity.json` | `tiers` |

`firstFloor` means:

| Name | Meaning |
|---|---|
| `without` | These kinds of robots don't live there |
| `mostPerPlace` | The largest group |
| `farFromStart` | No robots within this many meters of the start |
| `hp`, `damage` | Factors: 0.5 = half as much |
| `respawn` | 3 = a broken robot takes three times as long to come back |

The size and strength of the energy field are at the top of `Assets/Scripts/Mall/SafeField.cs`.

## Add a close-range weapon with a real model

1. Put the model and its pictures into `Assets/ThirdParty/PolyHaven/Weapons/NAME/`:
   `NAME.fbx`, `NAME_Color.jpg`, `NAME_Normal.jpg`, `NAME_Mask.png` (red = metal, alpha = smoothness).
2. Add a line to the list in `Assets/Scripts/Editor/RealWeaponMaker.cs`. `tip` is the direction of the tip in the file, `edge` the sharp side,
   `size` a factor, and `move` puts the handle into the hand: it should lie around x = -0.12, y = 0.03. `without` leaves out a part of the file.
3. In Unity: **Overclock Mall → Make Real Weapons**.
4. Add the item to `bases` in `fusionTables.json`. `model.shape` is the shape from step 2.
5. Add the same `id` to `weapons` in `combat.json`, with `"mode": "melee"`, a color and a sound.
6. Two hands or a heavy swing? Add the shape to `NeedsBothHands` or `IsHeavy` in `Assets/Scripts/Combat/PlayerWeapon.cs`.
7. Name the source in `CREDITS.md`.

It then appears by itself in creative mode, in fusions and in the loot of the Backrooms bosses.

## Add robots

Copy an object with the `RobotPost` component in the Mall scene and choose its `kind`, a name from `robots.json`.
For a lasting change also edit the scene builder, see below.

## Add Backrooms levels

Levels 11 and deeper are made by a random generator. Level 14 always has the same surfaces and colors, but a new maze each time.
Raise `Last` in `Assets/Scripts/Backrooms/RandomLevels.cs` and look at the new levels. Surfaces come from `LevelSurfaceMaker.cs`.

## Add a mission

In `Assets/Scripts/Mall/Missions.cs`:

1. Add a name to `Step`, before `Done`.
2. Write its text in `Write()`.
3. Say when it is finished in `LookAround()` or in an event.
4. Say where the star points in `Place()`.

## Scenes are made by code

The scene builder (`Assets/Scripts/Editor/StoreSceneBuilder*.cs`) makes the scenes.
**Rebuild … Scene** in the Overclock Mall menu replaces a scene, and changes made by hand are lost. Put lasting changes into the builder.

## Rules of this project

- Models, textures and sounds are real files with a clear license, never made up in code.
- Every new file gets a line in `CREDITS.md`.
- Unity changes some files in `Assets/Materials` by itself while you play. Don't commit those by accident.
