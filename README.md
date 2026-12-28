# Overclock Mall

A first- and third-person 3D game for Windows and Android, made with Unity. You are a cyborg in an abandoned electronics mall.
Collect computer parts, fuse them into mad weapons, and fight the machines that run the place. Behind the mall wait the Backrooms.

It is the Unity version of the browser game [Game](https://github.com/DovudSalimov668/Game).

![The start menu](docs/pictures/menu.jpg)

## Play

1. Get the Windows program: build it (see below), or ask someone for the whole `Windows` folder.
2. Start `Overclock Mall.exe`. The game begins with its menu.
3. Choose **The Mall** and follow the missions at the top left. The yellow star on the compass shows the way.

![The first mission](docs/pictures/missions.jpg)

### The idea

1. **Collect** computer parts from the shelves with **E**.
2. **Fuse** 2 to 4 parts at a workbench with **F**. Better parts make better items.
3. **Equip** the new item in your backpack with **Tab**, then **E**.
4. **Fight** robots. They drop more parts.

Items come in several qualities: Refurbished, Stock, Overclocked, Prototype and Quantum are the usual ones.

### The ten missions

Find 3 parts → open your backpack → fuse a weapon → equip it → destroy a robot → eat → visit another floor →
beat the Janitor → open the server room → enter the Backrooms.

The first fusion of the missions always gives a weapon. You can switch the missions off in **All settings → Game**.
Switching them on again after the last one starts them from the beginning.

### The energy field

![The energy field around a workbench](docs/pictures/energy-field.jpg)

Every workbench in the mall has an energy field. It appears when you walk up to the table. Inside, robots can't see or hurt you.

- It goes out 3 seconds after a fusion. Open the table again to get it back.
- It also goes out when you attack from the inside.

### Keys

All of these can be changed in the settings.

| Key | What it does | Key | What it does |
|---|---|---|---|
| W A S D | Walk | Mouse left | Attack |
| Shift | Run | R | Cool your weapon |
| Space | Jump, fly up, hand brake | G | Use your gadget |
| Ctrl | Crouch, slide | X | Sandevistan: slow time |
| C | Roll, fly down | E | Pick up, use, equip |
| Z / J / L / N | Crawl / sit / lie / kneel | Q | Drop, elevator down |
| K | Dance | Tab | Backpack |
| V | Next camera | H | Eat what helps now |
| P | Photo mode | F | Workbench, flashlight |
| T | Get in or out of a car | B | All items (creative) |
| Esc | Pause | F3 | FPS display |

### Places

| Floor | Name | Floor | Name |
|---|---|---|---|
| B2 | The Backrooms (doors) | 4 | Jungle |
| B1 | Toxic Bunker | 5 | Ocean |
| G | Crystal Plaza (start) | 6 | Candy Land |
| 1 | Volcano | 7 | Ice World |
| 2 | Silk Road Bazaar | 8 | Space Station |
| 3 | Neon City | 9 | Sky Garden |

There is also a campus that you reach from the mall. The ground floor is easier on purpose: fewer and weaker robots, and none near the start.

### Ways to play

| Mode | What it is |
|---|---|
| The Mall | The main game |
| Creative | Every item for free, nothing hurts you, and you can fly |
| Story | Ten Backrooms levels and a story told on tapes |
| Endless | Every exit leads to another random level |
| Blackout | No lamps, only your flashlight |
| Time Attack | Leave each level before the clock shows zero |
| Explore | The Backrooms without monsters |

In **Customize** you change hair, clothes, metal parts, light and headgear, or import your own 3D character.

## Build the Windows program

You need [Unity](https://unity.com/download) **6000.7.1f1** with Windows Build Support, and [Git LFS](https://git-lfs.com).
The free Unity license is enough.

```powershell
git lfs install
```

```powershell
git clone https://github.com/DovudSalimov668/OverclockMallUnity.git
```

1. Open the folder in Unity Hub. The first start takes a while, because Unity imports all files.
2. In Unity: **Overclock Mall → Build for Windows**.
3. The game is in `Builds/Windows`. To share it, send the whole folder, but leave out folders with `DoNotShip` or `BackUpThisFolder` in their name.

## Build the Android app

You also need **Android Build Support** with SDK, NDK and OpenJDK: Unity Hub → Installs → the gear at 6000.7.1f1 → Add modules.

1. In Unity: **Overclock Mall → Build for Android (APK)**. Unity then works for Android, so the Editor shows the lighter phone graphics.
2. The app is `Builds/Android/Overclock Mall.apk`. Copy it to the phone, open it there and allow the installation.
3. Back to the PC version: **Overclock Mall → Build for Windows** switches Unity back.

It needs Android 8 or newer and a 64-bit phone. Phones with 4 GB of memory or less start with fewer pixels, 30 frames per second and only the closest lamps.
A new version installs over the old one and keeps the saved game, as long as it was built on the same computer.

### Play by touch

| Where | What it does |
|---|---|
| Left side | Put a finger down and push: walk, or run when you push all the way |
| Right side | Swipe to look around |
| Buttons | The same keys as on the PC. MORE shows the rare ones |
| Quick slots | Tap them (creative mode) |
| Backpack | One tap shows an item, two taps equip or eat it |
| All items | One tap takes an item, two taps put it into the quick bar |

**All settings → Video → Quality → PHONE** is the fastest. **All settings → Game** makes the buttons and displays see-through.
On a PC you can try the touch buttons on a touch screen: start `Overclock Mall.exe` with `-touch`.

To test inside Unity, press Play. The game starts with its menu, whichever scene is open.

## More

- [How the project works](docs/ARCHITECTURE.md): folders, scenes, data files, editor menu
- [How to add things](docs/ADDING_CONTENT.md): weapons, robots, levels, missions, balance
- [State of the project](docs/STATUS.md): what is done, what was tested, what is still open
- [Performance plan](PERFORMANCE_PLAN.md): measurements and what was improved
- [Credits](CREDITS.md): all models, textures, sounds and fonts, with authors and licenses

The files in `Assets/ThirdParty` have their own licenses, see the credits. The game's own code has no license file yet.
