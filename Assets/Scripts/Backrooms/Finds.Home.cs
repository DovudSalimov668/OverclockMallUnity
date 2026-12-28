using System;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.Backrooms
{
    /// <summary>The door back to the mall. It stands behind you when you come in, and it is always open.</summary>
    public partial class Finds
    {
        static readonly Color homeColor = new(0.3f, 1, 0.45f);

        Transform home, homeWing;
        float homeOpening;

        public Transform Home => home;
        public event Action WentHome;

        /// <summary>"way" is where you look when you begin.</summary>
        public void PlaceHome(LevelMaker level, Vector3 way, Font font)
        {
            float high = Mathf.Min(2.3f, level.Look.height - 0.35f);
            home = new GameObject("Door to the mall").transform;
            home.SetParent(transform, false);
            home.SetPositionAndRotation(Maze.Middle(level.StartCell) - way * 1.45f, Quaternion.LookRotation(way));
            homeOpening = 0;
            foreach (int side in new[] { -1, 1 }) Shape(home, PrimitiveType.Cube, metal, new(side * 0.68f, high / 2, 0), new(0.16f, high, 0.35f));
            Shape(home, PrimitiveType.Cube, metal, new(0, high + 0.08f, 0), new(1.52f, 0.16f, 0.35f));
            homeWing = Shape(home, PrimitiveType.Cube, dark, new(0, high / 2, 0), new(1.2f, high, 0.12f)).transform;
            Shape(home, PrimitiveType.Cube, exitOpen, new(0, high * 0.86f, 0.1f), new(0.8f, 0.03f, 0.03f));
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(home, false);
            light.transform.localPosition = new(0, high - 0.1f, 0.7f);
            (light.range, light.intensity, light.color) = (6, 3, homeColor);
            Label(home, "MALL", high * 0.72f, font, homeColor);
            Label(door, "DEEPER", high * 0.72f, font, new Color(1, 0.8f, 0.35f));
        }

        // On the front of the door, a little before it.
        static void Label(Transform door, string words, float high, Font font, Color color)
        {
            var sheet = new GameObject("Sign", typeof(Canvas)).GetComponent<Canvas>();
            sheet.renderMode = RenderMode.WorldSpace;
            var place = (RectTransform)sheet.transform;
            place.SetParent(door, false);
            place.sizeDelta = new Vector2(240, 70);
            place.localScale = Vector3.one * 0.005f;
            place.SetLocalPositionAndRotation(new Vector3(0, high, 0.19f), Quaternion.Euler(0, 180, 0));
            var text = sheet.gameObject.AddComponent<Text>();
            text.horizontalOverflow = HorizontalWrapMode.Overflow; // else a line that is a bit too high is not drawn at all
            text.verticalOverflow = VerticalWrapMode.Overflow;
            (text.font, text.fontSize, text.alignment, text.color, text.text) = (font, 60, TextAnchor.MiddleCenter, color, words);
        }

        // True when you have just gone through it.
        bool CheckHome(Vector3 player)
        {
            if (home == null) return false;
            float distance = Flat(home.position - player);
            homeOpening = Mathf.MoveTowards(homeOpening, distance < 1.6f ? 1 : 0, Time.deltaTime * 2.5f);
            homeWing.localPosition = new Vector3(homeOpening * 1.15f, homeWing.localPosition.y, 0);
            if (distance > 0.7f) return false;
            WentHome?.Invoke();
            return true;
        }
    }
}
