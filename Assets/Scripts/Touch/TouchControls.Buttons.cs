using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    // The buttons on the screen: where they are, how they look, and what they press.
    public partial class TouchControls
    {
        enum Group { Play, More, Window }

        class Button
        {
            public Key key;
            public Group group;
            public bool stays; // one press holds the key, the next one lets it go
            public bool looks; // the same finger also turns you
            public bool isAttack, isMore, isDown;
            public RectTransform place;
            public Image back;
        }

        // Only the plate gets see-through. The letters stay easy to read.
        static Color Dark => new(0.09f, 0.11f, 0.18f, SeeThrough.ButtonAlpha);
        static Color Lit => new(Accent.Now.r, Accent.Now.g, Accent.Now.b, Mathf.Max(0.6f, SeeThrough.ButtonAlpha));

        readonly List<Button> buttons = new();
        Canvas canvas;
        RectTransform ring, knob;
        bool showsMore;

        // The corners: 0 = left or bottom, 1 = right or top. The places count from there, in pixels of a 1080 high screen.
        void BuildButtons()
        {
            canvas = new GameObject("Buttons", typeof(RectTransform)).AddComponent<Canvas>();
            canvas.transform.SetParent(transform, false);
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 500;
            var scaler = canvas.gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            (scaler.referenceResolution, scaler.matchWidthOrHeight) = (new Vector2(1920, 1080), 1);

            Add("ATTACK", Key.None, 1, 0, -210, 325, 190).isAttack = true;
            buttons[^1].looks = true;
            Add("JUMP", Key.Space, 1, 0, -90, 185, 130);
            Add("ROLL", Key.C, 1, 0, -250, 160, 110);
            Add("CROUCH", Key.LeftCtrl, 1, 0, -390, 160, 110).stays = true;
            Add("USE", Key.E, 1, 0, -390, 335, 130);
            Add("DROP", Key.Q, 1, 0, -390, 475, 100);
            Add("GADGET", Key.G, 1, 0, -80, 475, 110);
            Add("COOL", Key.R, 1, 0, -210, 495, 110);
            Add("SLOW", Key.X, 1, 0, -80, 605, 110);

            Add("BAG", Key.Tab, 0, 1, 80, -330, 110);
            Add("EAT", Key.H, 0, 1, 80, -450, 110);
            Add("LIGHT", Key.F, 0, 1, 200, -330, 110);
            Add("CAR", Key.T, 0, 1, 200, -450, 110);
            Add("MORE", Key.None, 0, 1, 320, -330, 110).isMore = true;
            Add("PAUSE", Key.Escape, 1, 1, -70, -65, 100);

            var rare = new[] { ("CAMERA", Key.V), ("PHOTO", Key.P), ("ITEMS", Key.B), ("SIT", Key.J), ("KNEEL", Key.N), ("LIE", Key.L), ("CRAWL", Key.Z), ("DANCE", Key.K) };
            for (int i = 0; i < rare.Length; i++) Add(rare[i].Item1, rare[i].Item2, 0, 1, 440 + i % 4 * 120, -330 - i / 4 * 120, 110, Group.More);
            Add("BACK", Key.Escape, 1, 1, -70, -65, 110, Group.Window);

            ring = Picture("Stick", canvas.transform, Dark, StickReach * 1.5f);
            knob = Picture("Knob", ring, Accent.Now, 80);
            ring.gameObject.SetActive(false);
            Paint();
            SeeThrough.Changed += Paint;
        }

        // The thick side would shine through, so only solid buttons have it.
        void Paint()
        {
            foreach (var button in buttons) button.back.color = button.isDown || button.isMore && showsMore ? Lit : Dark;
            ring.GetComponent<Image>().color = Dark;
            foreach (var thick in canvas.GetComponentsInChildren<Thick>(true)) thick.enabled = SeeThrough.Buttons == 0;
        }

        Button Add(string label, Key key, float cornerX, float cornerY, float x, float y, float size, Group group = Group.Play)
        {
            var place = Picture(label, canvas.transform, Dark, size);
            place.anchorMin = place.anchorMax = new Vector2(cornerX, cornerY);
            place.anchoredPosition = new Vector2(x, y);
            place.localRotation = Quaternion.Euler(0, 0, -4);
            Write(place, label, size * 0.2f, new Vector2(0, key == Key.None ? 0 : -size * 0.16f));
            string letter = key switch { Key.None or Key.Space => "", Key.LeftCtrl => "", Key.Escape => "", Key.Tab => "", _ => key.ToString() };
            if (letter != "") Write(place, letter, size * 0.36f, new Vector2(0, size * 0.14f));
            var button = new Button { key = key, group = group, place = place, back = place.GetComponent<Image>() };
            buttons.Add(button);
            return button;
        }

        static RectTransform Picture(string name, Transform parent, Color color, float size)
        {
            var image = new GameObject(name, typeof(RectTransform)).AddComponent<Image>();
            image.transform.SetParent(parent, false);
            (image.color, image.raycastTarget) = (color, false); // fingers are followed in TouchControls.cs
            image.rectTransform.sizeDelta = Vector2.one * size;
            image.gameObject.AddComponent<Thick>().SetUp(new Vector2(4, -6), Accent.Now, 0.3f); // like the other parts of the UI
            return image.rectTransform;
        }

        static void Write(RectTransform parent, string words, float size, Vector2 place)
        {
            var text = new GameObject("Text", typeof(RectTransform)).AddComponent<Text>();
            text.transform.SetParent(parent, false);
            (text.text, text.fontSize, text.alignment, text.raycastTarget) = (words, Mathf.RoundToInt(size), TextAnchor.MiddleCenter, false);
            text.font = Resources.Load<Font>("UiFonts/RussoOne");
            (text.horizontalOverflow, text.verticalOverflow) = (HorizontalWrapMode.Overflow, VerticalWrapMode.Overflow);
            text.rectTransform.anchoredPosition = place;
            text.gameObject.AddComponent<Shadow>().effectDistance = new Vector2(2, -2); // readable on bright walls too
        }

        bool IsShown(Button button) => button.place.gameObject.activeSelf;

        void ShowButtons(bool plays)
        {
            foreach (var button in buttons)
            {
                bool show = button.group switch { Group.Play => plays, Group.More => plays && showsMore, _ => !plays && player != null };
                if (IsShown(button) == show) continue;
                button.place.gameObject.SetActive(show);
                if (!show && button.isDown && !button.stays) Press(button, false);
            }
            if (!plays && ring.gameObject.activeSelf || stick == Vector2.zero && ring.gameObject.activeSelf && !fingers.Exists(f => f.isStick)) ring.gameObject.SetActive(false);
        }

        void ShowStick(Vector2 start, Vector2 way)
        {
            ring.gameObject.SetActive(true);
            ring.position = start;
            knob.anchoredPosition = way * StickReach;
        }

        Button ButtonAt(Vector2 place) => buttons.Find(b => IsShown(b) && RectTransformUtility.RectangleContainsScreenPoint(b.place, place, null));

        bool IsHeld(Key key) => buttons.Exists(b => b.key == key && b.isDown);

        void Press(Button button, bool down)
        {
            if (button.isMore)
            {
                if (down) showsMore = !showsMore;
                button.back.color = showsMore ? Lit : Dark;
                return;
            }
            if (button.stays)
            {
                if (!down) return;
                down = !button.isDown;
            }
            button.isDown = down;
            button.back.color = down ? Lit : Dark;
            if (button.isAttack) attacks = down;
            else if (down) keys.Add(button.key);
            else keys.Remove(button.key);
        }
    }
}
