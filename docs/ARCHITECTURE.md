# How the project works

Unity 6000.7.1f1, Universal Render Pipeline 17.7 (Forward+), DirectX 12, the Input System, C#. About 330 script files.

## Folders

| Folder | What is in it |
|---|---|
| `Assets/Data` | All numbers of the game as JSON: items, fusions, fights, robots, loot, the plan of the mall |
| `Assets/Scenes` | `Backrooms` (also the start menu), `Mall`, `Campus`. `Store` is the first small test shop and not in the program |
| `Assets/Scripts` | The code, see below |
| `Assets/Materials`, `Assets/Shaders` | Surfaces and special effects |
| `Assets/Resources` | Things that are loaded while the game runs: real weapon models, Backrooms surfaces, the energy field |
| `Assets/ThirdParty` | Downloaded models, textures, sounds and fonts, see [CREDITS](../CREDITS.md) |
| `Builds` | The finished program. Git ignores it |

## Code

| Folder | Job |
|---|---|
| `Player` | Walking, camera, first and third person, body, clothes, fists and swords, backpack, gear, food, own 3D models |
| `Combat` | Life and damage, weapons, shots, gadgets |
| `Fusion` | Items, how parts become an item, the workbench |
| `Parts` | The parts on the shelves and the models of all items |
| `Robots` | All enemies and where they live |
| `Mall` | Elevators, doors, cars, floors, missions, the energy field, ways to other worlds |
| `Backrooms` | The start menu, levels, mazes, monsters, story, modes |
| `Campus`, `Snow` | The campus; the snowboard mountain is not finished |
| `UI`, `Audio` | Windows, screen styles, compass, pictures of items; sounds and music |
| `Bench` | Speed tests |
| `Editor` | Tools that only run inside Unity: scene builder, import rules, program builder |

## How the game starts

1. `Backrooms.unity` opens. `BackroomsGame` sees the mode `Menu`, so `StartMenu` shows.
2. Mall and Creative load `Mall.unity`. The other modes begin a level in the same scene.
3. A Backrooms door in the mall loads the Backrooms on top of the mall. `MallSleep` puts the mall to sleep, so you keep your backpack.

In Unity, `Editor/MenuFirst.cs` makes the Play button always start with the menu. The tick at
**Overclock Mall → Play Starts With The Menu** switches that off.

## Important classes

| Class | What to know |
|---|---|
| `GameData` | Loads the JSON files. Most other classes ask it for numbers |
| `Fusion` | Turns 2 to 4 parts into an item. Good parts give more power, and tags of the parts make some kinds more likely |
| `Workbench`, `MallWorkbenches` | There is one workbench. It moves to the table that is close to you |
| `SafeField` | The energy field of the workbench. It sets `PlayerHealth.IsSafe`; robots then can't see or hurt you |
| `RobotSpawner` | Makes robots at every `RobotPost`, lets far ones sleep, and makes the ground floor easier |
| `Robot` | The common brain: idle, patrol, alert, chase. Special robots inherit from it |
| `Missions` | Finds the current task from what you have, so you can't get stuck. Progress from mission 6 on is saved |
| `Compass` | The strip at the top. `Goal` is the yellow star |
| `RealWeapons` | Finds a realistic model for an item. Without one, `DetailedModels` builds a simple one |
| `CyborgBody` | The body. It learns the paths of the hands from recorded animations, for punches and cuts |
| `RandomLevels` | Makes the look of the Backrooms levels after the ten hand-made ones |

## What is saved

`PlayerPrefs` keeps settings, keys, your look, records and the missions from number 6 on. The mall itself is not saved: backpack and gear are empty again
after a restart.

## The Overclock Mall menu in Unity

| Entry | What it does |
|---|---|
| Build for Windows | Makes the program in `Builds/Windows` |
| Rebuild … Scene | Makes a scene anew from code. **Changes by hand in that scene are lost** |
| Calculate What Is Visible | Prepares the hiding of things behind walls. Do it after rebuilding the mall |
| Make Level Surfaces | Surfaces for the random Backrooms levels |
| Make Real Weapons | Weapon models out of the downloaded files |
| Play Starts With The Menu | See above |
