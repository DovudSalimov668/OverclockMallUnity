using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Light: the lamps of the new floors, and the mood of every floor.
    public static partial class StoreSceneBuilder
    {
        // The floors without shops get rows of lamps. A lamp in the plan also becomes a real light.
        static void HangLamps()
        {
            for (int floor = plan.ShopFloors; floor < plan.floors - 1; floor++)
            {
                float y = (floor + 1) * plan.floorHeight - 0.36f;
                foreach (float z in new[] { -28, -20, -11, 11, 20, 28 })
                    for (float x = -62; x <= 62; x += 12.4f)
                        plan.Boxes.Add(new() { kind = "decor", material = "light", color = "#ffffff", use = "decor", min = new(x - 1.8f, y, z - 0.3f), max = new(x + 1.8f, y + 0.06f, z + 0.3f) });
            }
        }

        static void BuildMood(Camera camera)
        {
            var sun = new GameObject("Sun").AddComponent<Light>();
            (sun.type, sun.color, sun.intensity, sun.shadows, sun.enabled) = (LightType.Directional, PartCatalog.ParseColor("#ffb070"), 1.5f, LightShadows.None, false);
            sun.transform.SetParent(store);
            sun.transform.rotation = Quaternion.Euler(5, -65, 0);

            var mood = new GameObject("Floor Mood").AddComponent<FloorMood>();
            mood.transform.SetParent(store);
            Set(mood, "eyes", camera.transform);
            Set(mood, "view", camera);
            Set(mood, "sun", sun);
            mood.Moods = themes.OrderBy(t => t.floor).Select(MoodOf).ToArray();
            UnityEditor.EditorUtility.SetDirty(mood);
        }

        static FloorMood.Mood MoodOf(FloorTheme theme)
        {
            Color lamp = PartCatalog.ParseColor(theme.lamp), neon = PartCatalog.ParseColor(theme.neon), haze = PartCatalog.ParseColor(theme.haze);
            bool isOutside = theme.floor == plan.floors - 1;
            // Mostly the light of the lamps, with a little of the neon in it.
            float strength = theme.floor switch { 8 => 0.5f, 1 or 3 => 0.72f, -1 => 0.6f, _ => 0.85f };
            return new FloorMood.Mood
            {
                above = Color.Lerp(lamp, neon, 0.15f) * strength,
                around = Color.Lerp(lamp, neon, 0.35f) * strength * 0.8f,
                below = Color.Lerp(lamp, neon, 0.5f) * strength * 0.7f,
                haze = haze,
                density = isOutside ? 0.003f : 0.007f,
                isOutside = isOutside
            };
        }
    }
}
