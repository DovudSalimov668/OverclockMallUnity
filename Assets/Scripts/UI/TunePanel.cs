using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Sliders on the CUSTOMIZE page. Above: any color you like for the open group. Below: your body.
    /// </summary>
    public class TunePanel : MonoBehaviour
    {
        class Row
        {
            public GameObject all;
            public Slider slider;
            public Text value;
            public Image fill;
            public Func<float, string> show;
        }

        const float Width = 330, Step = 40;

        static readonly (string name, BodySize[] parts)[] Pages =
        {
            ("BODY", new[] { BodySize.Fat, BodySize.Muscle, BodySize.Height, BodySize.Build, BodySize.Head, BodySize.Neck, BodySize.Shoulders }),
            ("TRUNK", new[] { BodySize.Chest, BodySize.Belly, BodySize.Waist, BodySize.Hips, BodySize.Bottom }),
            ("LIMBS", new[] { BodySize.Arms, BodySize.UpperArms, BodySize.Forearms, BodySize.Hands, BodySize.Legs, BodySize.Thighs, BodySize.Calves, BodySize.Feet })
        };

        readonly List<Row> colorRows = new();
        readonly Dictionary<BodySize, Row> bodyRows = new();
        readonly Image[] tabs = new Image[Pages.Length];
        int open;
        bool isWaiting;
        float nextChange;
        Text heading;
        Font font;
        LookPart? part;
        bool isShowing;
        Action changed;

        public static TunePanel AddTo(Transform page, Font font, Action changed)
        {
            var back = new GameObject("Tune", typeof(RectTransform)).AddComponent<Image>();
            back.transform.SetParent(page, false);
            (back.rectTransform.anchoredPosition, back.rectTransform.sizeDelta) = (new(-400, -10), new(Width + 40, 660));
            back.color = new Color(0.03f, 0.03f, 0.05f, 0.82f);
            var panel = back.gameObject.AddComponent<TunePanel>();
            (panel.font, panel.changed) = (font, changed);
            panel.Build();
            return panel;
        }

        void Build()
        {
            float y = 300;
            heading = Words("YOUR OWN COLOR", 24, new(0, y), TextAnchor.MiddleLeft);
            foreach (string name in new[] { "Color", "Strength", "Brightness", "Shine", "Metal" })
                colorRows.Add(MakeRow(name, y -= Step, 0, 1, v => $"{v * 100:0}", MixColor));
            y -= 52;
            float third = Width / 3f;
            for (int i = 0; i < Pages.Length; i++)
            {
                int number = i;
                tabs[i] = MakeButton(Pages[i].name, new(third * (i - 1), y), third - 6, () => Turn(number));
                float down = y;
                foreach (var what in Pages[i].parts)
                {
                    var (least, _, most) = CharacterLook.Limits(what);
                    var row = MakeRow(Label(what), down -= Step, least, most, v => $"{v * 100:0} %", () =>
                    {
                        CharacterLook.Resize(what, bodyRows[what].slider.value);
                        isWaiting = true;
                    });
                    bodyRows[what] = row;
                }
            }
            y -= Step * 8;
            Turn(0);
            MakeButton("NORMAL BODY", new(0, y - 44), Width, () =>
            {
                CharacterLook.NormalBody();
                Show(part);
                changed();
            });
        }

        // A new form of the body takes a moment. So while you drag, it is made only a few times each second.
        void Update()
        {
            if (!isWaiting || Time.unscaledTime < nextChange) return;
            isWaiting = false;
            changed();
            nextChange = Time.unscaledTime + 0.15f;
        }

        void OnDisable()
        {
            if (isWaiting) changed();
            isWaiting = false;
        }

        static string Label(BodySize what) => what switch
        {
            BodySize.Arms => "Arm length", BodySize.Legs => "Leg length", BodySize.UpperArms => "Upper arms", BodySize.Muscle => "Muscles", _ => what.ToString()
        };

        void Turn(int number)
        {
            open = number;
            for (int i = 0; i < Pages.Length; i++)
                foreach (var what in Pages[i].parts) bodyRows[what].all.SetActive(i == open);
            PaintTabs();
        }

        void PaintTabs()
        {
            for (int i = 0; i < tabs.Length; i++) tabs[i].color = i == open ? Accent.Now : new Color(0.2f, 0.21f, 0.26f);
        }

        Image MakeButton(string words, Vector2 place, float width, Action click)
        {
            var back = new GameObject(words, typeof(RectTransform)).AddComponent<Image>();
            back.transform.SetParent(transform, false);
            (back.rectTransform.anchoredPosition, back.rectTransform.sizeDelta, back.color) = (place, new(width, 34), new Color(0.2f, 0.21f, 0.26f));
            Words(words, 18, Vector2.zero, TextAnchor.MiddleCenter, back.transform, width);
            back.gameObject.AddComponent<Button>().onClick.AddListener(() => click());
            return back;
        }

        /// <summary>Shows the values of this group. Hair cuts and headgear have no color of their own.</summary>
        public void Show(LookPart? newPart)
        {
            part = newPart;
            isShowing = true; // setting a slider would count as a change
            bool hasColor = part is { } p && CharacterLook.HasOwnColor(p) && (p != LookPart.Menu || UiSkin.Chosen == 0);
            heading.gameObject.SetActive(hasColor);
            for (int i = 0; i < colorRows.Count; i++) colorRows[i].all.SetActive(hasColor && (i < 3 || CharacterLook.IsCloth(part.Value)));
            if (hasColor)
            {
                var now = CharacterLook.Now(part.Value);
                Color.RGBToHSV(now.color, out float hue, out float strength, out float bright);
                foreach (var (row, value) in new[] { (0, hue), (1, strength), (2, bright), (3, now.shine), (4, now.metal) }) Put(colorRows[row], value);
                PaintRows();
            }
            foreach (var (what, row) in bodyRows) Put(row, CharacterLook.SizeOf(what));
            PaintTabs();
            isShowing = false;
        }

        static void Put(Row row, float value)
        {
            row.slider.value = value;
            row.value.text = row.show(value);
        }

        void MixColor()
        {
            var color = Color.HSVToRGB(colorRows[0].slider.value, colorRows[1].slider.value, colorRows[2].slider.value);
            CharacterLook.Mix(part.Value, color, colorRows[3].slider.value, colorRows[4].slider.value);
            PaintRows();
            changed();
        }

        void PaintRows()
        {
            float hue = colorRows[0].slider.value;
            colorRows[0].fill.color = Color.HSVToRGB(hue, 1, 1);
            colorRows[1].fill.color = Color.HSVToRGB(hue, colorRows[1].slider.value, 1);
            colorRows[2].fill.color = Color.HSVToRGB(hue, colorRows[1].slider.value, colorRows[2].slider.value);
        }

        Row MakeRow(string name, float y, float min, float max, Func<float, string> show, Action moved)
        {
            var all = new GameObject(name, typeof(RectTransform));
            all.transform.SetParent(transform, false);
            ((RectTransform)all.transform).anchoredPosition = new(0, y);
            var row = new Row { all = all, show = show };
            Words(name, 18, new(-Width / 2 + 55, 0), TextAnchor.MiddleLeft, all.transform, 110);
            row.value = Words("", 17, new(Width / 2 - 24, 0), TextAnchor.MiddleRight, all.transform, 60);

            Image Part(string partName, Transform parent, Color color)
            {
                var image = new GameObject(partName, typeof(RectTransform)).AddComponent<Image>();
                image.transform.SetParent(parent, false);
                image.color = color;
                return image;
            }
            var track = Part("Slider", all.transform, new Color(0.25f, 0.26f, 0.3f));
            (track.rectTransform.anchoredPosition, track.rectTransform.sizeDelta) = (new(18, 0), new(150, 12));
            row.fill = Part("Fill", track.transform, Accent.Now);
            (row.fill.rectTransform.offsetMin, row.fill.rectTransform.offsetMax) = (Vector2.zero, Vector2.zero);
            var knob = Part("Knob", track.transform, Color.white);
            knob.rectTransform.sizeDelta = new(12, 14);
            row.slider = track.gameObject.AddComponent<Slider>();
            (row.slider.fillRect, row.slider.handleRect, row.slider.targetGraphic) = (row.fill.rectTransform, knob.rectTransform, knob);
            (row.slider.minValue, row.slider.maxValue, row.slider.navigation) = (min, max, new Navigation { mode = Navigation.Mode.None });
            row.slider.onValueChanged.AddListener(value =>
            {
                if (isShowing) return;
                row.value.text = show(value);
                moved();
            });
            return row;
        }

        Text Words(string words, int size, Vector2 position, TextAnchor side, Transform parent = null, float width = Width)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent != null ? parent : transform, false);
            (text.rectTransform.anchoredPosition, text.rectTransform.sizeDelta) = (position, new(width, 34));
            (text.text, text.font, text.fontSize, text.alignment, text.color, text.raycastTarget) = (words, font, size, side, Color.white, false);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            return text;
        }
    }
}
