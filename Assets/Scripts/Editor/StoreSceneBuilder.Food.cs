using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // Eating, makers, and what the special properties of your things do.
    public static partial class StoreSceneBuilder
    {
        static void BuildFood(GameData data, GameObject player, Hud hud)
        {
            var food = player.AddComponent<PlayerFood>();
            Set(food, "hud", hud);
            var makers = player.AddComponent<PlayerMakers>();
            Set(makers, "data", data);
            Set(makers, "hud", hud);

            var glow = new GameObject("RGB Glow").AddComponent<Light>();
            glow.transform.SetParent(player.transform, false);
            glow.transform.localPosition = new Vector3(0, 1.1f, 0.3f);
            (glow.type, glow.range, glow.intensity, glow.shadows, glow.enabled) = (LightType.Point, 4, 1.6f, LightShadows.None, false);
            var special = player.AddComponent<PlayerEffects>(); // brings its light meter with it
            Set(special, "data", data);
            Set(special, "hud", hud);
            Set(special, "glow", glow);

            // While you eat: the name and a bar below the middle of the screen.
            var box = Glass(hud.transform, "Eating", new(0, -262), new(360, 70), Gold, 0.85f, false);
            box.GetComponent<Image>().raycastTarget = false;
            Symbol(box, "Food", Gold, new(-142, 0), 40);
            var name = Label(box, "Name", "", 22, "#ffffff", Vector2.one / 2, new(24, 12), new(270, 34), true);
            var bar = Meter(box, "Bar", Gold, new(-108, -16), 264, 10);

            var bars = hud.transform.Find("Combat Bars");
            var list = Label(bars, "Boosts", "", 22, "#ffffff", Vector2.zero, new(32, 164), new(520, 220));
            (list.alignment, list.supportRichText, list.rectTransform.pivot) = (TextAnchor.LowerLeft, true, Vector2.zero);

            var screen = hud.gameObject.AddComponent<FoodHud>();
            Set(screen, "food", food);
            Set(screen, "eatingBox", box.gameObject);
            Set(screen, "eatingBar", bar);
            Set(screen, "eatingText", name);
            Set(screen, "boostText", list);
        }
    }
}
