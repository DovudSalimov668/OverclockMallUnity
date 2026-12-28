# State of the project

28 December 2026. The game can be played from the menu to the end of the missions. It is still growing.

## Done

- The mall with ten floors, a bunker, a campus, cars, elevators, shops, food and secret places
- Collecting, fusing, taking apart and rerolling items; 35 usual weapons, armor, back items and gadgets
- 21 kinds of enemies, among them mechs, the Janitor and the Rune Warden
- Ten missions for new players, with a star on the compass
- An easier ground floor, and energy fields that protect you at the workbenches
- 16 close-range weapons with realistic models, recorded sword cuts and punches
- The Backrooms: ten hand-made levels with a story, five modes, and random levels up to 21, the last one
- First and third person, photo mode, customizing, a man or a woman with 20 body sliders (fat wobbles by physics), own 3D characters
- A phone version (Android 8 and newer) with touch controls, see-through buttons and very light graphics
- Katana moves after real sword schools: guard, five cuts, thrust, footwork, drawing
- Creative mode, thirteen screen styles, changeable keys, sound and video settings

## Tested

| What | Where | Result |
|---|---|---|
| Missions 1 to 10, by a script | Unity editor | Passed |
| Energy field: enter, fuse, goes out after 3 s, comes back, leave | Unity editor | Passed |
| All new weapons: held, in a swing, from behind, in the backpack | Unity editor, pictures | Passed |
| Menu first, mission box, ground floor robots, energy field, real weapon models | Windows test program (`-mallcheck`) | Passed |
| Touch: stick, looking, buttons, quick slots, with a pretend finger | Unity editor | Passed |
| Backpack, all items, pause menu and settings by touch | Unity editor | Passed |
| The first Android app installs, starts and runs | Honor 9 Lite, Android 8, 3 GB | Works; its frames per second are not known |
| The normal Windows program starts | Windows | No game errors in its log |

**Not tested:** a full playthrough by a person, the boss fights in levels 11 to 21, a real fight with each new weapon,
weaker PCs, and a 15-minute run. The speed was not measured again after the last additions; older numbers are in the
[performance plan](../PERFORMANCE_PLAN.md).

## Still open

| Idea | State |
|---|---|
| Service pistol and stick grenade | Built: hit and damage checked with one robot, no real fight yet |
| Chests with loot | Built, 22 in the mall; not played yet |
| Clearer backpack: type of each item and its slot | Built; not played yet |
| New weapons in the shop displays and as loot in the mall | Built: 22 wall racks in the shops, you can take the weapons |
| Moving hair and clothes, body reactions to hits | Built: long hair, buns, jacket, hits, and landings where the knees catch the fall |
| Saving the backpack between two starts | Built; saving and reading 583 items checked, not played yet |
| The snowboard mountain | Paused |
| Phone: speed | The lowest graphics are built in, but nobody measured the frames per second on a phone |
| Phone: car, photo mode and start menu by touch | Not checked. The hints on the screen still name PC keys |
| Phone: own icon | Still the one of Unity |
| Katana moves | Checked in pictures, not in a real fight. The sound of drawing was never heard in a test |
| Performance | A 15-minute run and the final report are missing, see the performance plan |

## Check the mall in a program

Make a **Development Build**, then start it with `-mallcheck C:\some\folder`. The folder must exist. The report is `mall.txt`.
