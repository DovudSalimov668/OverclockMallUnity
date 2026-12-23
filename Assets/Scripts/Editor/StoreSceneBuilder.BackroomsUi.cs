using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // Everything on the screen in the Backrooms: the tape, the titles, and a few numbers.
    public static partial class StoreSceneBuilder
    {
        // Letters of an old video recorder: a font in which every letter has the same width.
        static Text TapeText(Transform parent, string name, string text, int size, string color, Vector2 anchor, Vector2 position, Vector2 area, TextAnchor side)
        {
            var label = Label(parent, name, text, size, color, anchor, position, area);
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>("Assets/ThirdParty/Tape/Tape.ttf");
            if (font != null) label.font = font;
            (label.fontSize, label.alignment, label.supportRichText) = (size, side, true);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            return label;
        }

        static VhsScreen BuildVhs(Transform canvas)
        {
            Vector2 middle = Vector2.one / 2;
            var box = new GameObject("Tape", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(canvas, false);
            Stretch(box);
            var tape = Cover(box, "Tape Picture", "#ffffff");
            tape.material = materials.Tape();

            Object[] title = new Object[3], subtitle = new Object[3];
            string[] colors = { "#ff2b3a", "#28d8ff", "#f4f4ee" };
            for (int i = 0; i < 3; i++) title[i] = TapeText(box, "Title", "", 112, colors[i], middle, new(0, 70), new(1700, 150), TextAnchor.MiddleCenter);
            for (int i = 0; i < 3; i++) subtitle[i] = TapeText(box, "Subtitle", "", 54, colors[i], middle, new(0, -35), new(1700, 80), TextAnchor.MiddleCenter);

            var vhs = box.gameObject.AddComponent<VhsScreen>();
            Set(vhs, "tape", tape);
            Set(vhs, "title", title);
            Set(vhs, "subtitle", subtitle);
            Set(vhs, "date", TapeText(box, "Date", "", 34, "#f4f4ee", new(1, 1), new(-60, -46), new(460, 130), TextAnchor.UpperRight));
            Set(vhs, "corner", TapeText(box, "Corner", "", 34, "#f4f4ee", new(0, 1), new(60, -46), new(700, 90), TextAnchor.UpperLeft));
            Set(vhs, "note", TapeText(box, "Note", "", 32, "#f4f4ee", new(0.5f, 0), new(0, 150), new(1600, 50), TextAnchor.MiddleCenter));
            var sound = box.gameObject.AddComponent<AudioSource>();
            sound.playOnAwake = false;
            Set(vhs, "sounds", sound);
            Set(vhs, "boom", Real("vhs_boom", null));
            Set(vhs, "snow", Real("vhs_snow", null));
            return vhs;
        }

        // What Mika and Daniel say, at the lower edge like in a film.
        static StoryVoice BuildStoryVoice(Transform canvas)
        {
            var box = Picture(canvas, "Story", UiPictures.Round, Faded("#05060a", 0.72f), Vector2.zero, new(1180, 120)).rectTransform;
            box.anchorMin = box.anchorMax = new(0.5f, 0);
            box.anchoredPosition = new(0, 268);
            var voice = box.gameObject.AddComponent<StoryVoice>();
            Set(voice, "box", box.gameObject.AddComponent<CanvasGroup>());
            Set(voice, "who", TapeText(box, "Who", "", 26, "#ffcf5c", Vector2.one / 2, new(0, 34), new(1110, 34), TextAnchor.MiddleLeft));
            var what = TapeText(box, "What", "", 32, "#f4f4ee", Vector2.one / 2, new(0, -14), new(1110, 80), TextAnchor.MiddleLeft);
            what.horizontalOverflow = HorizontalWrapMode.Wrap;
            Set(voice, "what", what);
            var source = box.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            Set(voice, "voice", source);
            Set(voice, "murmurs", Reals("murmur_", new AudioClip[0]));
            return voice;
        }

        static BackroomsHud BuildBackroomsHud(Transform canvas, PlayerBody player)
        {
            var danger = Cover(canvas, "Danger", "#000000");
            danger.sprite = UiPictures.Edges;
            var box = new GameObject("Player Display", typeof(RectTransform)).GetComponent<RectTransform>();
            box.SetParent(canvas, false);
            Stretch(box);

            var corner = new GameObject("Corner", typeof(RectTransform)).GetComponent<RectTransform>();
            corner.SetParent(box, false);
            corner.anchorMin = corner.anchorMax = corner.sizeDelta = Vector2.zero;
            TapeText(corner, "Battery Name", "BATT", 30, "#f4f4ee", Vector2.one / 2, new(100, 98), new(90, 40), TextAnchor.MiddleLeft);
            TapeText(corner, "Breath Name", "BREATH", 30, "#f4f4ee", Vector2.one / 2, new(100, 58), new(90, 40), TextAnchor.MiddleLeft);

            var hud = canvas.gameObject.AddComponent<BackroomsHud>();
            Set(hud, "player", player);
            Set(hud, "box", box.gameObject);
            Set(hud, "danger", danger);
            Set(hud, "battery", Meter(corner, "Battery", "#f4f4ee", new(178, 98), 200, 12));
            Set(hud, "breath", Meter(corner, "Breath", "#8fd8ff", new(178, 58), 200, 12));
            Set(hud, "fuses", TapeText(box, "Fuses", "", 40, "#ffcf5c", new(1, 0), new(-60, 48), new(600, 54), TextAnchor.MiddleRight));
            Set(hud, "clock", TapeText(box, "Clock", "", 60, "#ffffff", new(0.5f, 1), new(0, -40), new(400, 70), TextAnchor.MiddleCenter));
            Picture(box, "Dot", UiPictures.Disc, Faded("#ffffff", 0.45f), Vector2.zero, new(4, 4));
            return hud;
        }
    }
}
