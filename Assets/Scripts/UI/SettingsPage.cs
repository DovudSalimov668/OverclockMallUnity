using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The page SETTINGS. Every line has a name, two arrows with the choice between them, and an explanation.</summary>
    public partial class SettingsPage : MonoBehaviour
    {
        const float RowHeight = 50, Width = 1560;
        const float FingerRow = 104; // about 6 mm on a phone
        static bool ForFingers => TouchControls.IsOn;

        readonly List<(SettingChoice line, Text words)> rows = new();
        GameObject page;
        int tab;

        static readonly SettingsTab[] Tabs = { new() { name = "VIDEO", lines = VideoSettings.Lines, reset = VideoSettings.Reset }, PlayOptions.Sound, PlayOptions.Game, new() { name = "KEYS", reset = Keys.Reset } };

        /// <summary>The page was closed. The sliders of the pause menu show other values now.</summary>
        public event System.Action Closed;

        /// <summary>The page waits for the key you want. Esc then only stops the waiting.</summary>
        public static bool IsListening { get; private set; }

        public bool IsOpen => page != null;

        static Color Paper => UiSkin.Now.paper;
        static Color Ink => AccentPaint.Lift(UiSkin.Now.ink, Paper);

        /// <summary>Adds the button that opens the page.</summary>
        public static SettingsPage AddTo(Transform parent, Vector2 anchor, Vector2 position)
        {
            SettingsPage opener = null;
            var words = FramePicker.MakeButton(parent, anchor, position, 240, () => opener.Open());
            words.text = "ALL SETTINGS";
            return opener = words.transform.parent.gameObject.AddComponent<SettingsPage>();
        }

        public void Open()
        {
            if (page != null) Destroy(page); // the UI style may be another one now
            Forget();
            Build();
            ShowValues();
        }

        void Build()
        {
            var root = GetComponentInParent<Canvas>().rootCanvas.transform;
            var shade = SkinPicker.Box(root, "Settings Page", Vector2.one / 2, Vector2.zero, Vector2.zero, new Color(Paper.r, Paper.g, Paper.b, 1));
            (shade.rectTransform.anchorMin, shade.rectTransform.anchorMax, shade.rectTransform.sizeDelta) = (Vector2.zero, Vector2.one, Vector2.zero);
            page = shade.gameObject;
            var skin = UiSkin.Now;
            var font = skin.LoadFont();
            SkinPicker.Words(page.transform, "SETTINGS", Mathf.RoundToInt(50 * (font != null ? skin.fontScale : 1)), Ink, new(-560, 460), new(440, 80), font);

            float edge = ForFingers ? 84 : 56; // how high the buttons are
            for (int i = 0; i < Tabs.Length; i++)
            {
                if (ForFingers && Tabs[i].lines == null) continue; // a phone has no keys
                int number = i;
                Button(page.transform, Tabs[i].name, new(-200 + i * 260, ForFingers ? 480 : 456), new(240, edge), () =>
                {
                    tab = number;
                    Open();
                }, i == tab ? Accent.Now : Color.Lerp(Paper, UiSkin.Now.ink, 0.15f));
            }
            Button(page.transform, "RESET", new(-170, ForFingers ? -480 : -462), new(300, edge + 4), () => { Tabs[tab].reset(); ShowValues(); });
            Button(page.transform, "DONE", new(170, ForFingers ? -480 : -462), new(300, edge + 4), Close);
            if (Tabs[tab].lines == null)
            {
                AddKeys();
                return;
            }
            var lines = System.Array.FindAll(Tabs[tab].lines, l => l.isShown == null || l.isShown());
            var list = ForFingers ? AddList(lines.Length) : null;
            for (int i = 0; i < lines.Length; i++)
            {
                if (ForFingers) AddFingerRow(list, lines[i], i);
                else AddRow(lines[i], i);
            }
        }

        void AddRow(SettingChoice line, int number)
        {
            var back = Color.Lerp(Paper, UiSkin.Now.ink, number % 2 == 0 ? 0.07f : 0.02f);
            var row = SkinPicker.Box(page.transform, line.name, Vector2.one / 2, new(0, 375 - number * (RowHeight + 3)), new(Width, RowHeight), back).transform;
            Words(row, line.name, 24, new(-545, 0), new(430, 40), TextAnchor.MiddleLeft);
            Button(row, "<", new(-285, 0), new(60, 44), () => Step(line, -1));
            rows.Add((line, Words(row, "", 24, new(-85, 0), new(320, 40), TextAnchor.MiddleCenter)));
            Button(row, ">", new(115, 0), new(60, 44), () => Step(line, 1));
            Words(row, line.hint, 20, new(465, 0), new(590, 40), TextAnchor.MiddleLeft);
        }

        void Step(SettingChoice line, int by)
        {
            line.Step(by);
            ShowValues();
        }

        static Text Words(Transform parent, string words, int size, Vector2 position, Vector2 area, TextAnchor side)
        {
            var text = SkinPicker.Words(parent, words, size, Ink, position, area, null);
            text.alignment = side;
            return text;
        }

        static Text Button(Transform parent, string words, Vector2 position, Vector2 size, UnityEngine.Events.UnityAction clicked, Color? color = null)
        {
            var image = SkinPicker.Box(parent, words, Vector2.one / 2, position, size, color ?? Accent.Now);
            image.gameObject.AddComponent<Button>().onClick.AddListener(clicked);
            var text = SkinPicker.Words(image.transform, words, 28, AccentPaint.Lift(Color.white, color ?? Accent.Now), Vector2.zero, size, null);
            text.fontStyle = FontStyle.Bold;
            return text;
        }

        void ShowValues()
        {
            foreach (var (line, words) in rows) words.text = line.Words;
            ShowKeys();
        }

        // The size of the screen only changes at the end of the frame, so look again.
        void LateUpdate()
        {
            if (waiting != null) Catch();
            if (page != null && Time.frameCount % 20 == 0) ShowValues();
        }

        void Close()
        {
            PlayerPrefs.Save();
            Forget();
            Destroy(page);
            Closed?.Invoke();
        }

        void OnDisable()
        {
            if (page != null) Close(); // the menu was closed
        }
    }
}
