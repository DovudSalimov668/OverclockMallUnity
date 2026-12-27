using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The window that opens with Esc.
    public static partial class StoreSceneBuilder
    {
        static void BuildPauseMenu(PlayerMovement movement, Hud hud, RobotSpawner robots, CreativeMode creative)
        {
            var settings = new GameObject("Settings").AddComponent<GameSettings>();
            Set(settings, "movement", movement);
            Set(settings, "robots", robots);
            Set(settings, "creative", creative);
            Set(settings, "eyes", movement.Eyes.GetComponentInChildren<Camera>());

            // A dark layer over the whole screen, so you see at once that the game stands still.
            var shade = Area(hud.transform, "Pause Menu", "#05070d", Vector2.zero, Vector2.zero);
            shade.anchorMin = Vector2.zero;
            shade.anchorMax = Vector2.one;
            var dark = shade.GetComponent<Image>().color;
            dark.a = 0.7f;
            shade.GetComponent<Image>().color = dark;

            var window = Glass(shade, "Window", Vector2.zero, new(1240, 780), Blue);
            Backdrop(window);
            window.gameObject.AddComponent<PopIn>();
            Heading(window, "Clock", "PAUSE", "OVERCLOCK MALL   ·   the settings are saved by themselves", Blue);

            var menu = hud.gameObject.AddComponent<PauseMenu>();
            Set(menu, "movement", movement);
            Set(menu, "settings", settings);
            Set(menu, "view", movement.GetComponent<ThirdPerson>());
            Set(menu, "window", shade.gameObject);
            Caption(window, "SETTINGS", new(LeftSide, 262));
            MakeSlider(menu, "volume", window, "Volume", "Sound", 204, 0, 1);
            MakeSlider(menu, "sensitivity", window, "Mouse speed", "Mouse", 140, 0.2f, 3);
            MakeSlider(menu, "viewAngle", window, "Field of view", "View", 76, 60, 100);
            Caption(window, "GAME", new(LeftSide, 16));
            MakeSwitch(menu, "robotsButton", window, "Robots", "Robots", "Robots attack", -40);
            MakeSwitch(menu, "creativeButton", window, "Creative", "Creative", "Creative mode", -104);
            MakeSwitch(menu, "viewButton", window, "View Switch", "Person", "Camera", -168);
            Set(menu, "continueButton", MakeButton(window, "Continue", "CONTINUE  [Esc]", 28, "#1f86c9", new(LeftSide, -248), new(540, 64), "Play"));
            Set(menu, "menuButton", MakeButton(window, "Menu", "MAIN MENU", 22, "#46536f", new(LeftSide - 138, -316), new(264, 48), "Skull"));
            Set(menu, "quitButton", MakeButton(window, "Quit", "QUIT GAME", 22, "#46536f", new(LeftSide + 138, -316), new(264, 48), "Quit"));
            FlyIn(window, new[] { "Robots", "Creative", "View Switch", "Continue", "Menu", "Quit" }.Select(n => window.Find(n)).Where(p => p != null).ToArray());

            Area(window, "Middle Line", "#e8001c", new(-6, -20), new(2, 610)).GetComponent<Image>().raycastTarget = false;
            Caption(window, "KEYS", new(RightSide, 262));
            var keys = new[]
            {
                ("W A S D", "Walk"), ("Shift", "Run"), ("Space", "Jump, or fly with a hover pack"), ("Mouse", "Look, left button attacks"),
                ("E", "Pick up"), ("F", "Use a workbench"), ("Tab", "Backpack and equipment"), ("G", "Use your gadget"), ("R", "Cool your weapon"),
                ("H", "Eat what helps now"), ("C", "Roll while you walk"), ("Ctrl", "Crouch, or slide while you run"), ("Z", "Crawl"), ("J   L", "Sit, lie down"), ("N   K", "Kneel, dance"), ("X", "Sandevistan: slow time"), ("V", "Next camera (10 views)"), ("B", "All items (creative mode)"), ("1 - 9", "Quick slots (creative mode)"), ("F3", "Show the FPS")
            };
            for (int i = 0; i < keys.Length; i++)
            {
                float y = 224 - i * 30.5f;
                if (i % 2 == 0) Picture(window, "Row", UiPictures.Round, Faded("#ffffff", 0.08f), new(RightSide, y), new(560, 31));
                KeyCap(window, keys[i].Item1, new(RightSide - 210, y), 116);
                Label(window, "Key Text", keys[i].Item2, 21, Bright, Vector2.one / 2, new(RightSide + 70, y), new(400, 36)).alignment = TextAnchor.MiddleLeft;
            }
            shade.gameObject.SetActive(false);
            BuildFpsCounter(hud.transform);
        }

        static void BuildFpsCounter(Transform canvas)
        {
            var text = Label(canvas, "FPS", "", 17, "#ffffff", Vector2.one, new(-24, -14), new(360, 28), true);
            text.alignment = TextAnchor.MiddleRight;
            text.raycastTarget = false;
            text.gameObject.AddComponent<FpsCounter>();
        }

        const float LeftSide = -310, RightSide = 305;

        static void Caption(Transform window, string text, Vector2 position)
        {
            // A small red tag.
            var label = Label(window, "Caption", text, 20, "#ffffff", Vector2.one / 2, position + new Vector2(14, 0), new(540, 30), true);
            (label.alignment, label.fontStyle) = (TextAnchor.MiddleLeft, FontStyle.BoldAndItalic);
            float width = label.preferredWidth + 34;
            var tag = Picture(window, "Tag", UiPictures.Round, PartCatalog.ParseColor(Red), position + new Vector2(width / 2 - 274, 0), new(width, 32));
            MakeThick(tag, new(3, -5), "#6e000e", 0.2f);
            tag.transform.SetSiblingIndex(label.transform.GetSiblingIndex());
        }

        static void RowName(Transform window, string name, string text, string symbol, float y)
        {
            Picture(window, "Row", UiPictures.Round, Faded("#ffffff", 0.08f), new(LeftSide, y), new(560, 56));
            Symbol(window, symbol, Quiet, new(LeftSide - 246, y), 30);
            Label(window, name, text, 22, Bright, Vector2.one / 2, new(LeftSide - 85, y), new(270, 40)).alignment = TextAnchor.MiddleLeft;
        }

        // On or off, with one click.
        static void MakeSwitch(PauseMenu menu, string field, Transform window, string name, string symbol, string text, float y)
        {
            RowName(window, name + " Name", text, symbol, y);
            Set(menu, field, MakeButton(window, name, "", 20, "#ffffff", new(LeftSide + 208, y), new(112, 40)));
        }

        // A name, a slider and its value in one line. Fills two fields: "volume" and "volumeText".
        static void MakeSlider(PauseMenu menu, string field, Transform window, string name, string symbol, float y, float min, float max)
        {
            RowName(window, name, name, symbol, y);
            Set(menu, field + "Text", Label(window, name + " Value", "", 22, "#ffffff", Vector2.one / 2, new(LeftSide + 232, y), new(80, 40), true));

            var track = Area(window, name + " Slider", "#3a3a3a", new(LeftSide + 75, y), new(210, 12));
            var fill = Area(track, "Fill", Blue, Vector2.zero, Vector2.zero);
            Fill(fill, "Shine", UiPictures.Fade, new Color(1, 1, 1, 0.35f));
            var handle = Picture(track, "Handle", UiPictures.Disc, Color.white, Vector2.zero, new(26, 14));
            handle.raycastTarget = true;
            var slider = track.gameObject.AddComponent<Slider>();
            slider.navigation = new Navigation { mode = Navigation.Mode.None };
            slider.fillRect = fill;
            slider.handleRect = handle.rectTransform;
            slider.targetGraphic = handle;
            slider.minValue = min;
            slider.maxValue = max;
            Set(menu, field, slider);
        }
    }
}
