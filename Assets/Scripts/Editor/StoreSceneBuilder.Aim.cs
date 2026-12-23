using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // The cross in the middle of the screen and the compass at the top.
    public static partial class StoreSceneBuilder
    {
        static void BuildAim(Hud hud, GameObject player, RobotSpawner robots, Transform bench)
        {
            var movement = player.GetComponent<PlayerMovement>();
            var cross = new GameObject("Crosshair", typeof(RectTransform));
            cross.transform.SetParent(hud.transform, false);
            Picture(cross.transform, "Dot", UiPictures.Disc, Color.white, Vector2.zero, new(5, 5));
            var lines = new Object[4];
            for (int i = 0; i < 4; i++)
            {
                var line = Area(cross.transform, "Line", "#ffffff", Vector2.zero, i % 2 == 0 ? new(2.5f, 9) : new(9, 2.5f));
                line.GetComponent<Image>().raycastTarget = false;
                line.gameObject.AddComponent<Shadow>().effectColor = new Color(0, 0, 0, 0.7f); // visible on white walls too
                lines[i] = line;
            }
            var aim = hud.gameObject.AddComponent<Crosshair>();
            Set(aim, "weapon", player.GetComponent<PlayerWeapon>());
            Set(aim, "movement", movement);
            Set(aim, "lines", lines);
            Set(aim, "cross", cross);
            Set(aim, "backpackChip", hud.transform.Find("Backpack Chip").gameObject);
            BuildCompass(hud, movement, robots, bench);
        }

        static void BuildCompass(Hud hud, PlayerMovement movement, RobotSpawner robots, Transform bench)
        {
            Vector2 middle = Vector2.one / 2;
            var strip = Picture(hud.transform, "Compass", UiPictures.Beam, Faded("#05080f", 0.85f), Vector2.zero, new(860, 44)).rectTransform;
            strip.anchorMin = strip.anchorMax = new Vector2(0.5f, 1);
            strip.anchoredPosition = new(0, -34);
            Picture(strip, "Line", UiPictures.Beam, Faded(Blue, 0.8f), new(0, -22), new(700, 2));

            string[] names = { "N", "NE", "E", "SE", "S", "SW", "W", "NW" };
            var marks = new List<Object>();
            for (int i = 0; i < 24; i++) // every third one is a letter, the others are short lines
                marks.Add(i % 3 != 0 ? Picture(strip, "Mark", UiPictures.Round, Faded(Quiet, 0.8f), new(0, -11), new(2, 10))
                    : Label(strip, names[i / 3], names[i / 3], i % 6 == 0 ? 26 : 18, i == 0 ? Red : i % 6 == 0 ? "#ffffff" : Quiet, middle, new(0, 1), new(50, 36), true));

            var robotMarks = new Object[8];
            for (int i = 0; i < 8; i++) robotMarks[i] = Symbol(strip, "Arrow", "#e8001c", new(0, 14), 17);
            var benchMark = Symbol(strip, "Bench", Pink, new(0, -38), 26);
            var distance = Label(benchMark.transform, "Distance", "", 15, Pink, middle, new(0, -22), new(80, 20), true);
            var needle = Symbol(strip, "Arrow", Blue, new(0, 20), 14);
            needle.name = "Needle";

            var compass = hud.gameObject.AddComponent<Compass>();
            Set(compass, "movement", movement);
            Set(compass, "robots", robots);
            Set(compass, "bench", bench);
            Set(compass, "strip", strip.gameObject);
            Set(compass, "marks", marks.ToArray());
            Set(compass, "robotMarks", robotMarks);
            Set(compass, "benchMark", benchMark);
            Set(compass, "benchDistance", distance);
        }
    }
}
