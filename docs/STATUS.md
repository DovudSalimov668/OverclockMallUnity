# State of the project

28 December 2026. The game can be played from the menu to the end of the missions. It is still growing.

## Done

- The mall with ten floors, a bunker, a campus, cars, elevators, shops, food and secret places
- Collecting, fusing, taking apart and rerolling items; 34 usual weapons, armor, back items and gadgets
- 21 kinds of enemies, among them mechs, the Janitor and the Rune Warden
- Ten missions for new players, with a star on the compass
- An easier ground floor, and energy fields that protect you at the workbenches
- 16 close-range weapons with realistic models, recorded sword cuts and punches
- The Backrooms: ten hand-made levels with a story, five modes, and random levels 11 to 20
- First and third person, photo mode, customizing, own 3D characters
- Creative mode, thirteen screen styles, changeable keys, sound and video settings

## Tested

| What | Where | Result |
|---|---|---|
| Missions 1 to 10, by a script | Unity editor | Passed |
| Energy field: enter, fuse, goes out after 3 s, comes back, leave | Unity editor | Passed |
| All new weapons: held, in a swing, from behind, in the backpack | Unity editor, pictures | Passed |
| Menu first, mission box, ground floor robots, energy field, real weapon models | Windows test program (`-mallcheck`) | Passed |
| The normal Windows program starts | Windows | No game errors in its log |

**Not tested:** a full playthrough by a person, the boss fights in levels 11 to 20, a real fight with each new weapon,
weaker PCs, and a 15-minute run. The speed was not measured again after the last additions; older numbers are in the
[performance plan](../PERFORMANCE_PLAN.md).

## Still open

| Idea | State |
|---|---|
| Backrooms levels 21 to 100 | The generator is ready, the levels are not made and checked yet |
| Service pistol and stick grenade | Models are in the project, not in the game |
| Chests with loot | Built, 22 in the mall; not played yet |
| Clearer backpack: type of each item and its slot | Built; not played yet |
| New weapons in the shop displays and as loot in the mall | Not started. They come from fusions, Backrooms bosses and creative mode |
| Mini turret and robot vacuum helpers attack Backrooms monsters | Not started |
| Moving hair and clothes, body reactions to hits | Not started |
| Saving the backpack between two starts | Built; saving and reading 583 items checked, not played yet |
| The snowboard mountain | Paused |
| A version for phones | Not started: it needs touch controls and lighter graphics |

## Check the mall in a program

Make a **Development Build**, then start it with `-mallcheck C:\some\folder`. The folder must exist. The report is `mall.txt`.
