using System.Collections.Generic;
using System.Linq;
using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The first screen: modes on the left, what they are and the levels on the right.
    public static partial class StoreSceneBuilder
    {
        static readonly (GameMode mode, string name, string symbol, string title, string text)[] modeTexts =
        {
            (GameMode.Escape, "STORY", "Person", "STORY: NINE DAYS", "Your brother Daniel built the machine under the mall. Nine days ago he did not come home. You are Mika. You have his camera, and ten levels to find him."),
            (GameMode.Endless, "ENDLESS", "Clock", "ENDLESS", "Every exit leads to another random level. More and faster monsters each time. How deep do you get?"),
            (GameMode.Blackout, "BLACKOUT", "Energy", "BLACKOUT", "No lamp works. You only have your flashlight, and its battery is empty twice as fast. For people who sleep too well."),
            (GameMode.TimeAttack, "TIME ATTACK", "Star", "TIME ATTACK", "The same ten levels, but the tape is running out. Leave each level before the clock shows zero, or everything in there learns where you are."),
            (GameMode.Explore, "EXPLORE", "View", "EXPLORE", "No monsters. Walk around, look at the levels, and listen to the lamps. It is still not a nice place."),
            (GameMode.Mall, "THE MALL", "Weapon", "OVERCLOCK MALL", "The main game: collect computer parts, fuse them into mad weapons, and fight the robots of the mall."),
            (GameMode.Creative, "MALL: CREATIVE", "Creative", "CREATIVE MODE", "The mall with every item for free. Nothing hurts you, and you can fly. B opens all items.")
        };

        static void BuildStartMenu(Transform canvas, BackroomsGame game, PlayerMovement movement, VhsScreen vhs)
        {
            Vector2 middle = Vector2.one / 2;
            var screen = Area(canvas, "Start Menu", "#000000", Vector2.zero, Vector2.zero);
            Stretch(screen);
            screen.GetComponent<Image>().color = new Color(0, 0, 0, 0.45f);
            screen.SetSiblingIndex(vhs.transform.GetSiblingIndex()); // below the tape, so the menu is on the tape too

            // A red slab on a slant with dots and a star, and the name in letters cut out of paper.
            var paint = Picture(screen, "Paint", UiPictures.Brush, PartCatalog.ParseColor("#a00014"), new(260, -80), new(2400, 760));
            paint.transform.localRotation = Quaternion.Euler(0, 0, 9);
            Deep(paint, 240);
            var slab = Picture(screen, "Red Slab", UiPictures.Lean, PartCatalog.ParseColor(Red), new(-690, 0), new(860, 1500));
            slab.transform.localRotation = Quaternion.Euler(0, 0, -7);
            MakeThick(slab, new(26, -14), "#6e000e", 0.45f).Rim(8, Color.white);
            Deep(slab, 160);
            screen.gameObject.AddComponent<Tilt>().Strength = 5;
            Fill(slab.transform, "Dots", UiPictures.Halftone, Faded("#0a0a0a", 0.55f));
            var star = Picture(screen, "Star", UiPictures.Burst, Faded("#0a0a0a", 0.9f), new(-770, 60), new(1000, 1000));
            star.gameObject.AddComponent<Jitter>().SetUp(1, 8, 9);
            Deep(star, 90);
            Picture(screen, "Ink", UiPictures.Splash, Color.white, new(-330, -430), new(300, 300));
            CutOut(screen, "OVERCLOCK MALL", new(-855, 405), 104);
            TapeText(screen, "Game Subtitle", "TAPE 2:  THE BACKROOMS", 40, "#ffffff", middle, new(-300, 312), new(1100, 50), TextAnchor.MiddleLeft);

            var modes = new List<Object>();
            for (int i = 0; i < modeTexts.Length; i++)
            {
                var button = MakeButton(screen, modeTexts[i].name, modeTexts[i].name, 27, "#ffffff", new(-630, 212 - i * 82), new(440, 70), modeTexts[i].symbol);
                modes.Add(button);
            }

            var box = Glass(screen, "Description", new(215, -58), new(1130, 610), Red, 0.88f);
            var title = TapeText(box, "Title", "", 54, "#ffffff", middle, new(0, 240), new(1040, 70), TextAnchor.MiddleLeft);
            var text = Label(box, "Text", "", 27, Bright, middle, new(0, 140), new(1040, 110));
            text.alignment = TextAnchor.UpperLeft;
            var record = Label(box, "Record", "", 23, Gold, middle, new(-160, -255), new(720, 40), true);
            record.alignment = TextAnchor.MiddleLeft;

            var levelBox = new GameObject("Levels", typeof(RectTransform)).GetComponent<RectTransform>();
            levelBox.SetParent(box, false);
            var caption = Label(levelBox, "Caption", "BEGIN WITH LEVEL", 21, Red, middle, new(0, 58), new(1040, 30), true);
            caption.alignment = TextAnchor.MiddleLeft;
            var levels = new List<Object>();
            for (int i = 0; i < game.Levels.Length; i++)
            {
                var button = MakeButton(levelBox, "Level " + i, "", 20, "#ffffff", new(-416 + i % 5 * 208, -12 - i / 5 * 108), new(198, 98));
                var name = button.GetComponentInChildren<Text>();
                name.text = $"<size=40>{game.Levels[i].number}</size>\n{game.Levels[i].title}";
                (name.lineSpacing, name.rectTransform.sizeDelta) = (0.85f, new(190, 92));
                ShrinkToFit(name);
                levels.Add(button);
            }

            var menu = game.gameObject.AddComponent<StartMenu>();
            Set(menu, "game", game);
            Set(menu, "movement", movement);
            Set(menu, "vhs", vhs);
            Set(menu, "window", screen.gameObject);
            Set(menu, "levelBox", levelBox.gameObject);
            menu.Modes = modeTexts.Select(m => new StartMenu.ModeText { mode = m.mode, title = m.title, text = m.text }).ToArray();
            Set(menu, "modeButtons", modes.ToArray());
            Set(menu, "levelButtons", levels.ToArray());
            Set(menu, "title", title);
            Set(menu, "text", text);
            Set(menu, "record", record);
            Set(menu, "startButton", MakeButton(box, "Start", "PLAY", 34, "#c22a2e", new(385, -252), new(290, 68), "Play"));
            Set(menu, "quitButton", MakeButton(screen, "Quit", "QUIT", 22, "#3a4358", new(-630, -386), new(440, 52), "Quit"));
        }

        // The window that opens with Esc. Smaller than the one in the mall.
        static void BuildBackroomsPause(GameObject canvas, PlayerMovement movement, Camera camera)
        {
            var settings = new GameObject("Settings").AddComponent<GameSettings>();
            Set(settings, "movement", movement);
            Set(settings, "eyes", camera);
            var shade = Area(canvas.transform, "Pause Menu", "#05070d", Vector2.zero, Vector2.zero);
            Stretch(shade);
            shade.GetComponent<Image>().color = new Color(0, 0, 0, 0.85f);
            var window = Glass(shade, "Window", new(-LeftSide, 0), new(640, 700), Red, 0.99f);
            window.gameObject.AddComponent<PopIn>();
            window.anchoredPosition = Vector2.zero;
            var inside = new GameObject("Inside", typeof(RectTransform)).GetComponent<RectTransform>();
            inside.SetParent(window, false);
            inside.anchoredPosition = new(-LeftSide, 0); // the rows are made for the wide window of the mall
            Heading(window, "Clock", "TAPE STOPPED", "", Red);

            BuildFpsCounter(canvas.transform);
            var menu = canvas.AddComponent<PauseMenu>();
            Set(menu, "movement", movement);
            Set(menu, "settings", settings);
            Set(menu, "window", shade.gameObject);
            MakeSlider(menu, "volume", inside, "Volume", "Sound", 200, 0, 1);
            MakeSlider(menu, "sensitivity", inside, "Mouse speed", "Mouse", 136, 0.2f, 3);
            MakeSlider(menu, "viewAngle", inside, "Field of view", "View", 72, 60, 100);
            var keys = Label(inside, "Keys", "W A S D  walk    ·    Shift  run    ·    F  flashlight", 22, Bright, Vector2.one / 2, new(LeftSide, 6), new(560, 40));
            keys.color = PartCatalog.ParseColor(Quiet);
            Set(menu, "continueButton", MakeButton(inside, "Continue", "CONTINUE  [Esc]", 28, "#c22a2e", new(LeftSide, -78), new(540, 68), "Play"));
            Set(menu, "menuButton", MakeButton(inside, "Menu", "MAIN MENU", 24, "#46536f", new(LeftSide, -164), new(540, 56), "Skull"));
            Set(menu, "quitButton", MakeButton(inside, "Quit", "QUIT GAME", 22, "#46536f", new(LeftSide, -238), new(540, 52), "Quit"));
            shade.gameObject.SetActive(false);
        }
    }
}
