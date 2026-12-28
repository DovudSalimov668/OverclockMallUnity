using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The first missions: a box in the upper left corner and a yellow mark on the compass.
    public static partial class StoreSceneBuilder
    {
        const string MissionYellow = "#ffd23f";

        /// <summary>Works in the open scene, so it can also add the missions to a mall that is already built.</summary>
        public static void BuildMissions()
        {
            var hud = Object.FindAnyObjectByType<Hud>();
            var compass = hud.GetComponent<Compass>();
            var middle = Vector2.one / 2;

            var strip = hud.transform.Find("Compass");
            var mark = Symbol(strip, "Star", MissionYellow, new(0, -38), 30);
            mark.name = "Mission Mark";
            var distance = Label(mark.transform, "Distance", "", 15, MissionYellow, middle, new(0, -24), new(80, 20), true);
            mark.enabled = distance.enabled = false;
            Set(compass, "goalMark", mark);
            Set(compass, "goalDistance", distance);

            var box = Glass(hud.transform, "Mission Box", Vector2.zero, new(480, 118), Blue, 0.8f, false);
            box.GetComponent<UnityEngine.UI.Image>().raycastTarget = false;
            box.anchorMin = box.anchorMax = box.pivot = new(0, 1);
            box.anchoredPosition = new(28, -28);
            box.SetSiblingIndex(hud.transform.Find("Backpack Chip").GetSiblingIndex() + 1); // under the windows
            Symbol(box, "Star", MissionYellow, new(-202, 4), 46);
            var title = Label(box, "Title", "", 19, MissionYellow, middle, new(34, 36), new(380, 28), true);
            var task = Label(box, "Task", "", 22, "#ffffff", middle, new(34, 0), new(380, 56), true);
            title.alignment = task.alignment = TextAnchor.MiddleLeft;
            ShrinkToFit(task);

            var missions = hud.gameObject.AddComponent<Missions>();
            Set(missions, "player", Object.FindAnyObjectByType<PlayerPickup>());
            Set(missions, "gear", Object.FindAnyObjectByType<PlayerGear>());
            Set(missions, "movement", Object.FindAnyObjectByType<PlayerMovement>());
            Set(missions, "parts", Object.FindAnyObjectByType<PartSpawner>());
            Set(missions, "robots", Object.FindAnyObjectByType<RobotSpawner>());
            Set(missions, "bench", Object.FindAnyObjectByType<Workbench>());
            Set(missions, "backpack", Object.FindAnyObjectByType<BackpackPanel>(FindObjectsInactive.Include));
            Set(missions, "compass", compass);
            Set(missions, "box", box);
            Set(missions, "title", title);
            Set(missions, "task", task);
            Set(missions, "bar", Meter(box, "Mission Progress", MissionYellow, new(-156, -42), 380, 8));
        }
    }
}
