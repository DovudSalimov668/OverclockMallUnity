using System.Collections.Generic;
using System.Linq;
using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The first screen: large rows on the left, your character in the middle, what it is about on the right.
    public static partial class StoreSceneBuilder
    {
        // The rows of the main menu, then the modes of the Backrooms.
        static readonly (GameMode mode, string name, string symbol, string title, string text)[] modeTexts =
        {
            (GameMode.Mall, "THE MALL", "Weapon", "OVERCLOCK MALL", "Ten floors, each another world. Collect computer parts, fuse them into mad weapons, and fight the machines that run the place."),
            (GameMode.Creative, "CREATIVE", "Creative", "CREATIVE MODE", "The whole mall with every item for free. Nothing hurts you, and you can fly. Press B for all items."),
            (GameMode.Menu, "THE BACKROOMS", "Skull", "TAPE 2: THE BACKROOMS", "Behind the mall lies a place that should not exist. A story, ten levels, five ways to play."),
            (GameMode.Menu, "CUSTOMIZE", "Person", "CUSTOMIZE", "Hair, clothes, metal, light and headgear. Your look goes with you into the mall. You can also change the color of the menus."),
            (GameMode.Menu, "QUIT", "Quit", "SEE YOU SOON", "Everything is saved."),
            (GameMode.Escape, "STORY", "Person", "STORY: NINE DAYS", "Your brother Daniel built the machine under the mall. Nine days ago he did not come home. You are Mika. You have his camera, and ten levels to find him."),
            (GameMode.Endless, "ENDLESS", "Clock", "ENDLESS", "Every exit leads to another random level. More and faster monsters each time. How deep do you get?"),
            (GameMode.Blackout, "BLACKOUT", "Energy", "BLACKOUT", "No lamp works. You only have your flashlight, and its battery is empty twice as fast. For people who sleep too well."),
            (GameMode.TimeAttack, "TIME ATTACK", "Star", "TIME ATTACK", "The same ten levels, but the tape is running out. Leave each level before the clock shows zero, or everything in there learns where you are."),
            (GameMode.Explore, "EXPLORE", "View", "EXPLORE", "No monsters. Walk around, look at the levels, and listen to the lamps. It is still not a nice place.")
        };
        const int MainRows = 5;

        static readonly string[] lookGroups = { "OUTFITS", "HAIR", "HAIR COLOR", "BEARD", "SKIN", "HEADGEAR", "JACKET", "TROUSERS", "BOOTS", "METAL", "GLOW", "MENU COLOR" };

        static RectTransform Group(Transform parent, string name)
        {
            var group = new GameObject(name, typeof(RectTransform)).GetComponent<RectTransform>();
            group.SetParent(parent, false);
            Stretch(group);
            return group;
        }

        static void BuildStartMenu(Transform canvas, BackroomsGame game, PlayerMovement movement, VhsScreen vhs, MenuStage stage)
        {
            Vector2 middle = Vector2.one / 2;
            var screen = Group(canvas, "Start Menu");
            // Behind everything: an area that turns the character when you drag over it.
            var drag = Area(screen, "Drag Area", "#000000", Vector2.zero, Vector2.zero);
            Stretch(drag, -300);
            drag.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            Set(drag.gameObject.AddComponent<StageDrag>(), "stage", stage);
            screen.gameObject.AddComponent<Tilt>().Strength = 3;

            // A dark sheet on a slant with a colored edge, so that the rows are easy to read on every scenery.
            var edge = Picture(screen, "Colored Edge", UiPictures.Lean, PartCatalog.ParseColor(Red), new(-806, 0), new(760, 1700));
            edge.transform.localRotation = Quaternion.Euler(0, 0, -7);
            Deep(edge, 130);
            var sheet = Picture(screen, "Dark Sheet", UiPictures.Lean, Faded("#08080b", 0.94f), new(-836, 0), new(760, 1700));
            sheet.transform.localRotation = Quaternion.Euler(0, 0, -7);
            Deep(sheet, 120);
            var dots = Fill(sheet.transform, "Dots", UiPictures.Halftone, Faded(Red, 0.16f));
            dots.rectTransform.localScale = new(1, 1, 1);

            // Only on the pages with rows: the name of the game and the keys.
            var top = Group(screen, "Name and Keys");
            CutOut(top, "OVERCLOCK", new(-890, 432), 94);
            CutOut(top, "MALL", new(-836, 318), 94);
            float x = -870;
            foreach (var (key, what, wide) in new[] { ("W S", "choose", 150), ("ENTER", "go", 150), ("MOUSE", "turn your character", 330) })
            {
                float cap = 22 + key.Length * 13;
                KeyCap(top, key, new(x + cap / 2, -490), cap);
                var label = Label(top, what, what, 22, Bright, middle, new(x + cap + 12 + wide / 2f, -490), new(wide, 34));
                label.alignment = TextAnchor.MiddleLeft;
                x += cap + 24 + label.preferredWidth;
            }

            var main = Group(screen, "Main Page");
            var rooms = Group(screen, "Backrooms Page");
            var mainRows = modeTexts.Take(MainRows).Select((m, i) => Row(main, m.name, m.symbol, new(-560 - i * 13, 150 - i * 112), new(620, 92), 60)).ToArray();
            var roomRows = modeTexts.Skip(MainRows).Select((m, i) => Row(rooms, m.name, m.symbol, new(-560 - i * 12, 160 - i * 98), new(600, 80), 50)).ToArray();
            FlyIn(main, mainRows, -500);
            FlyIn(rooms, roomRows, -500);
            var roomsBack = MakeButton(rooms, "Back", "BACK  [Esc]", 24, "#3a4358", new(-752, -356), new(250, 58), "Quit");

            // What the chosen row is about
            var box = Glass(screen, "Info", new(622, 92), new(560, 250), Red, 0.93f);
            var title = TapeText(box, "Title", "", 40, "#ffffff", middle, new(0, 82), new(500, 56), TextAnchor.MiddleLeft);
            title.horizontalOverflow = HorizontalWrapMode.Wrap;
            ShrinkToFit(title);
            var text = Label(box, "Text", "", 25, Bright, middle, new(0, -18), new(500, 136));
            text.alignment = TextAnchor.UpperLeft;
            ShrinkToFit(text);
            var record = Label(box, "Record", "", 21, Gold, middle, new(0, -104), new(500, 30), true);
            record.alignment = TextAnchor.MiddleLeft;

            var levelBox = Glass(screen, "Levels", new(622, -196), new(560, 250), Red, 0.93f);
            var caption = Label(levelBox, "Caption", "BEGIN WITH LEVEL", 20, "#ffffff", middle, new(0, 100), new(510, 28), true);
            caption.alignment = TextAnchor.MiddleLeft;
            var levels = new List<Object>();
            for (int i = 0; i < game.Levels.Length; i++)
            {
                var button = MakeButton(levelBox, "Level " + i, "", 15, "#ffffff", new(-208 + i % 5 * 104, 38 - i / 5 * 98), new(98, 90));
                var name = button.GetComponentInChildren<Text>();
                name.text = $"<size=34>{game.Levels[i].number}</size>\n{game.Levels[i].title}";
                (name.lineSpacing, name.rectTransform.sizeDelta) = (0.85f, new(92, 86));
                ShrinkToFit(name);
                levels.Add(button);
            }
            var play = MakeButton(screen, "Start", "PLAY", 46, "#c22a2e", new(622, -412), new(420, 96), "Play");

            var looks = BuildLookPage(screen, canvas.GetComponent<AccentPaint>(), out var look, out var done);
            var wipe = BuildWipe(canvas);
            int place = vhs.transform.GetSiblingIndex(); // in front of the old tape, or its stripes would run over the letters
            screen.SetSiblingIndex(place + 1);
            wipe.transform.SetAsLastSibling();

            var menu = game.gameObject.AddComponent<StartMenu>();
            var sounds = game.gameObject.AddComponent<AudioSource>();
            sounds.playOnAwake = false;
            var click = Real("tape_click", Clip("confirmation_002"));
            Set(menu, "game", game);
            Set(menu, "movement", movement);
            Set(menu, "vhs", vhs);
            Set(menu, "stage", stage);
            Set(menu, "wipe", wipe);
            Set(menu, "looks", looks);
            Set(menu, "window", screen.gameObject);
            Set(menu, "infoBox", box.gameObject);
            Set(menu, "levelBox", levelBox.gameObject);
            Set(menu, "hints", top.gameObject);
            Set(menu, "pages", new Object[] { main.gameObject, rooms.gameObject, look.gameObject });
            menu.Modes = modeTexts.Select(m => new StartMenu.ModeText { mode = m.mode, title = m.title, text = m.text }).ToArray();
            Set(menu, "mainRows", mainRows);
            Set(menu, "roomRows", roomRows);
            Set(menu, "levelButtons", levels.ToArray());
            Set(menu, "startButton", play);
            Set(menu, "backButtons", new Object[] { roomsBack, done });
            Set(menu, "title", title);
            Set(menu, "text", text);
            Set(menu, "record", record);
            Set(menu, "sounds", sounds);
            Set(menu, "hover", Real("ui_click", Clip("click_001")));
            Set(menu, "click", click);
            Set(looks, "sounds", sounds);
            Set(looks, "model", stage.GetComponentInChildren<CyborgBody>());
            Set(looks, "pick", Real("ui_click", Clip("click_001")));
        }

        // One large row. It is wider than its letters, so the mouse finds it easily.
        static Object Row(Transform parent, string name, string symbol, Vector2 position, Vector2 size, int letters)
        {
            var row = Area(parent, name, "#000000", position, size);
            row.GetComponent<Image>().color = new Color(0, 0, 0, 0);
            row.localRotation = Quaternion.Euler(0, 0, 2.5f);
            var inside = Group(row, "Inside");
            var paper = Fill(inside, "Paper", UiPictures.Lean, Faded("#0a0a0d", 0.86f), 5);
            var slab = Fill(inside, "Slab", UiPictures.Lean, PartCatalog.ParseColor(Red));
            slab.rectTransform.pivot = new(0, 0.5f); // it shoots out from the left
            Stretch(slab.rectTransform);
            MakeThick(slab, new(9, -13), "#6e000e", 0.4f).Rim(4, Color.white);
            var label = Label(inside, "Text", name, letters, "#ffffff", Vector2.one / 2, new(20, 0), size - new Vector2(110, 0), true);
            (label.alignment, label.fontStyle, label.horizontalOverflow) = (TextAnchor.MiddleLeft, FontStyle.BoldAndItalic, HorizontalWrapMode.Overflow);
            var mark = Group(inside, "Mark").gameObject.AddComponent<CanvasGroup>();
            (mark.blocksRaycasts, mark.interactable) = (false, false);
            var star = Picture(mark.transform, "Star", UiPictures.Burst, Color.white, new(size.x / 2 - 40, 0), Vector2.one * size.y * 1.25f);
            star.gameObject.AddComponent<Jitter>().SetUp(1, 8, 20);
            Symbol(mark.transform, symbol, "#0a0a0a", new(size.x / 2 - 40, 0), size.y * 0.55f);
            var entry = row.gameObject.AddComponent<MenuEntry>();
            Set(entry, "paper", paper);
            Set(entry, "slab", slab);
            Set(entry, "label", label);
            Set(entry, "mark", mark);
            Set(entry, "inside", inside);
            return entry;
        }

        // The page with everything you can change about your character.
        static LookPanel BuildLookPage(Transform screen, AccentPaint paint, out RectTransform page, out Button done)
        {
            Vector2 middle = Vector2.one / 2;
            page = Group(screen, "Customize Page");
            CutOut(page, "CUSTOMIZE", new(-890, 455), 84);
            var groups = new List<Object>();
            for (int i = 0; i < lookGroups.Length; i++)
                groups.Add(MakeButton(page, "Group " + lookGroups[i], lookGroups[i], 25, "#ffffff", new(-742 - i * 5, 352 - i * 58), new(290, 48)));
            FlyIn(page, groups.ToArray(), -420);
            done = MakeButton(page, "Done", "DONE  [Esc]", 30, "#c22a2e", new(-790, -400), new(290, 72), "Play");

            var window = Glass(page, "Cards", new(622, 45), new(590, 700), Red, 0.95f);
            var heading = TapeText(window, "Heading", "", 40, "#ffffff", middle, new(0, 304), new(530, 50), TextAnchor.MiddleLeft);
            var cards = new List<LookPanel.Card>();
            for (int i = 0; i < 12; i++)
            {
                var button = MakeButton(window, "Card " + i, "", 21, "#26262b", new(-184 + i % 3 * 184, 198 - i / 3 * 148), new(174, 136));
                var area = button.transform;
                area.localRotation = Quaternion.identity;
                var frame = Fill(area, "Chosen", UiPictures.Round, PartCatalog.ParseColor(Red), 0);
                var name = button.GetComponentInChildren<Text>();
                name.fontStyle = FontStyle.BoldAndItalic;
                (name.rectTransform.anchoredPosition, name.rectTransform.sizeDelta) = (new(0, -42), new(160, 46));
                ShrinkToFit(name);
                name.transform.SetAsLastSibling();
                var colors = new Image[3];
                // The first color fills the card, the other two are stripes on it.
                colors[0] = Picture(area, "Color", UiPictures.Round, Color.white, new(0, 20), new(150, 74));
                colors[1] = Picture(area, "Color 2", UiPictures.Lean, Color.white, new(20, 20), new(44, 74));
                colors[2] = Picture(area, "Color 3", UiPictures.Lean, Color.white, new(50, 20), new(24, 74));
                var photo = new GameObject("Photo").AddComponent<RawImage>();
                photo.transform.SetParent(area, false);
                (photo.rectTransform.anchoredPosition, photo.rectTransform.sizeDelta, photo.raycastTarget) = (new(0, 19), new(162, 86), false);
                cards.Add(new LookPanel.Card { button = button, name = name, colors = colors, frame = frame.gameObject, photo = photo });
            }
            var shuffle = MakeButton(page, "Shuffle", "SURPRISE ME", 28, "#3a4358", new(492, -400), new(290, 72), "Reroll");
            var reset = MakeButton(page, "Reset", "BACK TO MIKA", 24, "#3a4358", new(776, -400), new(240, 72));
            var help = Label(page, "Help", "Drag with the mouse to turn your character", 21, Bright, middle, new(640, -478), new(600, 34));
            help.alignment = TextAnchor.MiddleCenter;

            var looks = page.gameObject.AddComponent<LookPanel>();
            looks.Cards = cards.ToArray();
            Set(looks, "groups", groups.ToArray());
            Set(looks, "heading", heading);
            Set(looks, "shuffle", shuffle);
            Set(looks, "reset", reset);
            Set(looks, "paint", paint);
            Set(looks, "itemMaterial", materials.Part);
            looks.Titles = lookGroups;
            return looks;
        }

        // Three slanted sheets that race across the screen between two pages.
        static ScreenWipe BuildWipe(Transform canvas)
        {
            var group = Group(canvas, "Wipe");
            var sheets = new List<Object>();
            foreach (string color in new[] { "#ffffff", Red, "#08080b" })
            {
                var sheet = Picture(group, "Sheet " + color, UiPictures.Lean, PartCatalog.ParseColor(color), Vector2.zero, new(3300, 1700));
                (sheet.sprite, sheet.raycastTarget) = (null, true);
                sheet.transform.localRotation = Quaternion.Euler(0, 0, -7);
                sheets.Add(sheet.rectTransform);
            }
            var words = Label(group, "Words", "", 64, "#ffffff", Vector2.one / 2, Vector2.zero, new(1600, 120), true);
            words.fontStyle = FontStyle.BoldAndItalic;
            var wipe = group.gameObject.AddComponent<ScreenWipe>();
            Set(wipe, "sheets", sheets.ToArray());
            Set(wipe, "words", words);
            return wipe;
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
            FlyIn(window, new[] { "Continue", "Menu", "Quit" }.Select(n => inside.Find(n)).ToArray());
            shade.gameObject.SetActive(false);
        }
    }
}
