using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

namespace OverclockMall.EditorTools
{
    // Weapons, robots, and everything about fights on the screen.
    public static partial class StoreSceneBuilder
    {
        static PlayerWeapon BuildWeapon(GameData data, GameObject player, Transform eyes, Hud hud, ItemIcons icons, out PlayerHealth health, out ShotEffects effects)
        {
            effects = BuildShotEffects();
            var hand = new GameObject("Hand", typeof(MeshFilter), typeof(MeshRenderer));
            hand.transform.SetParent(eyes, false);
            hand.transform.localPosition = new Vector3(0.27f, -0.24f, 0.55f);
            hand.transform.localRotation = Quaternion.Euler(0, -90, 0); // the models point to the right, turn them forward
            hand.transform.localScale = Vector3.one * 0.85f;
            hand.GetComponent<MeshRenderer>().shadowCastingMode = ShadowCastingMode.Off;

            var weapon = player.AddComponent<PlayerWeapon>();
            Set(weapon, "data", data);
            Set(weapon, "hud", hud);
            Set(weapon, "effects", effects);
            Set(weapon, "hand", hand.GetComponent<MeshFilter>());
            health = player.AddComponent<PlayerHealth>();
            Set(health, "data", data);
            Set(health, "hud", hud);
            var gear = player.AddComponent<PlayerGear>();
            Set(gear, "data", data);
            Set(gear, "hud", hud);
            BuildCombatHud(data, hud, icons, weapon, health);
            return weapon;
        }

        // Who lives where. The small ones are in the store, the dangerous ones in the hall.
        static RobotSpawner BuildRobots(GameData data, PartSpawner parts, PlayerHealth player, ShotEffects effects)
        {
            var spawner = new GameObject("Robots").AddComponent<RobotSpawner>();
            var map = spawner.gameObject.AddComponent<WalkMap>();
            if (plan != null) MallPosts(spawner, map);
            else StorePosts(spawner, map);

            Set(spawner, "data", data);
            Set(spawner, "player", player);
            Set(spawner, "weapon", player.GetComponent<PlayerWeapon>());
            Set(spawner, "parts", parts);
            Set(spawner, "effects", effects);
            Set(spawner, "map", map);
            Set(spawner, "calm", materials.RobotCalm);
            Set(spawner, "angry", materials.RobotAngry);
            spawner.Looks = RobotLooks();
            return spawner;
        }

        // Your own character, for the view from behind. Without the file you only see the weapon.
        static void BuildThirdPerson(GameObject player, Transform eyes, Camera camera)
        {
            var view = player.AddComponent<ThirdPerson>();
            Set(view, "camera", camera);
            Set(view, "hand", eyes.Find("Hand").GetComponent<MeshFilter>());
            var body = BuildCyborg(player.transform);
            if (body == null) return;
            Set(view, "body", body);
            view.ModelHeight = 1.82f;
        }

        // From the free Animated Mech Pack. Without the files, "model" stays empty and the simple shapes are used.
        static AnimatedModel Animated(string kind, string file)
        {
            var model = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>($"{RobotImporter.Folder}{file}.fbx");
            // The bone at the top of the head tells how high the model really is.
            float height = model != null ? model.GetComponentsInChildren<Transform>().First(t => t.name == "Head_end").position.y : 1;
            return new() { kind = kind, model = model, material = materials.ForRobot(file), modelHeight = height };
        }

        // A metal skeleton with the movements of your own character.
        static AnimatedModel Terminator()
        {
            var skin = materials.ForTerminator();
            var model = TerminatorMaker.Build(skin, materials.RobotAngry);
            float height = model != null ? model.GetComponentInChildren<UnityEngine.SkinnedMeshRenderer>().bounds.size.y : 1;
            return new() { kind = "terminator", model = model, material = skin, modelHeight = height, runSpeed = 2.6f, walkPace = 1.1f, runPace = 5 };
        }

        static void StorePosts(RobotSpawner spawner, WalkMap map)
        {
            var hall = new Bounds();
            hall.SetMinMax(new Vector3(MallLeft, -0.5f, MallFar), new Vector3(MallRight, 3.5f, -0.3f));
            var all = hall;
            all.Encapsulate(new Vector3(0, 0, Depth));
            SetBounds(map, "all", all);
            SetBounds(map, "hall", hall);

            Post(spawner, "vacuum", 3, new(5, 0, 13), 180);
            Post(spawner, "vacuum", 3, new(-10, 0, -10.5f), 0);
            Post(spawner, "drone", 1, new(-20, 0, -3.5f), 90, new(16, 0, -3.5f), new(16, 0, -10.5f), new(-20, 0, -10.5f));
            Post(spawner, "drone", 1, new(16, 0, -10.5f), -90, new(-20, 0, -10.5f), new(-20, 0, -3.5f), new(16, 0, -3.5f));
            Post(spawner, "terminator", 1, new(-14.4f, 0, -13), 0);
            Post(spawner, "terminator", 1, new(0, 0, -13), 0);
            Post(spawner, "terminator", 1, new(-7.3f, 0, 13), 90);
            Post(spawner, "mech", 1, new(24, 0, -7), 90);
        }

        static void Post(RobotSpawner spawner, string kind, int count, Vector3 position, float turn, params Vector3[] route)
        {
            var post = new GameObject($"Post {kind}").AddComponent<RobotPost>();
            post.transform.SetParent(spawner.transform);
            post.transform.SetPositionAndRotation(position, Quaternion.Euler(0, turn, 0));
            post.kind = kind;
            post.count = count;
            post.route = route;
            // With 32 m of sight, as in robots.json, Terminators would come for you from the other end of the hall.
            if (kind == "terminator") post.sight = plan != null ? 14 : 11;
            if (kind == "warden") post.sight = 17; // you see it first, and can get ready
            if (kind == "crawler") post.sight = 10;
            if (kind == "vacuum") post.sight = 7; // so you can get to the shelves in the front in peace
            if (kind is "drone" or "eyedrone")
            {
                // A drone doesn't fit through the doors, so it stays in the hall of its floor.
                var hall = new Bounds();
                if (plan != null) hall.SetMinMax(new(-plan.width / 2 + 1, position.y, -14), new(plan.width / 2 - 1, position.y + 4.4f, 14));
                else hall.SetMinMax(new(MallLeft, 0, MallFar), new(MallRight, MallHeight, -1.2f));
                post.area = hall;
            }
        }

        static void SetNumber(Object target, string field, float value)
        {
            var edit = new UnityEditor.SerializedObject(target);
            edit.FindProperty(field).floatValue = value;
            edit.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetTexts(Object target, string field, string[] values)
        {
            var serialized = new UnityEditor.SerializedObject(target);
            var list = serialized.FindProperty(field);
            list.arraySize = values.Length;
            for (int i = 0; i < values.Length; i++) list.GetArrayElementAtIndex(i).stringValue = values[i];
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        static void SetBounds(Component component, string field, Bounds value)
        {
            var saved = new UnityEditor.SerializedObject(component);
            saved.FindProperty(field).boundsValue = value;
            saved.ApplyModifiedPropertiesWithoutUndo();
        }

        static void BuildGadget(GameData data, GameObject player, Hud hud, ShotEffects effects, RobotSpawner robots)
        {
            var gadget = player.AddComponent<PlayerGadget>();
            Set(gadget, "data", data);
            Set(gadget, "hud", hud);
            Set(gadget, "effects", effects);
            Set(gadget, "robots", robots);

            var screen = hud.GetComponent<CombatHud>();
            Set(screen, "gadget", gadget);
            Set(screen, "robots", robots);
            var bars = hud.transform.Find("Combat Bars");
            var box = HudBox(bars, "Gadget Box", new(792, 91), new(148, 126), "#e8001c");
            Set(screen, "gadgetBox", box.gameObject);
            Set(screen, "gadgetPunch", box.gameObject.AddComponent<Punch>());
            Set(screen, "gadgetEdge", box.Find("Edge").GetComponent<Image>());
            Set(screen, "gadgetPicture", Photo(box, new(0, 16), 86));
            var wait = Picture(box, "Wait", UiPictures.Disc, new Color(0.02f, 0.03f, 0.06f, 0.82f), new(0, 16), new(92, 92));
            (wait.type, wait.fillMethod, wait.fillOrigin, wait.fillClockwise, wait.fillAmount) = (Image.Type.Filled, Image.FillMethod.Radial360, (int)Image.Origin360.Top, false, 0);
            Set(screen, "gadgetWait", wait);
            Set(screen, "gadgetText", HudName(box, "Gadget", new(0, -46), 134));
            KeyCap(box, "G", new(54, 42), 30);

            // Numbers that jump out of a robot when you hit it.
            var numbers = new List<Text>();
            for (int i = 0; i < 16; i++) numbers.Add(Label(hud.transform, "Damage", "", 32, "#ffffff", Vector2.one / 2, Vector2.zero, new(160, 50), true));
            var jumping = hud.gameObject.AddComponent<DamageNumbers>();
            Set(jumping, "robots", robots);
            Set(jumping, "texts", numbers.ToArray());

            var marks = new List<Text>();
            for (int i = 0; i < 12; i++)
            {
                var mark = Label(hud.transform, "Robot Mark", "", 18, "#ffffff", Vector2.one / 2, Vector2.zero, new(220, 50));
                mark.enabled = false;
                marks.Add(mark);
            }
            Set(screen, "marks", marks.ToArray());
        }

        static void BuildBossBar(Hud hud, RobotSpawner robots)
        {
            var box = Area(hud.transform, "Boss", "#00000000", new(0, -126), new(780, 74));
            box.anchorMin = box.anchorMax = new Vector2(0.5f, 1);
            box.GetComponent<Image>().raycastTarget = false;
            var back = Glass(box, "Back", new(0, 0), new(780, 74), Red, 0.8f, false);
            back.GetComponent<Image>().raycastTarget = false;
            foreach (int side in new[] { -1, 1 }) Symbol(box, "Skull", Red, new(side * 352, 0), 42);
            var bar = Meter(box, "Boss Bar", "#e8001c", new(-315, -16), 630, 16);
            foreach (float share in new[] { 0.3f, 0.6f }) // where the next part of the fight begins
                Area(bar.parent, "Mark", "#0a0a0a", new((share - 0.5f) * 630, 0), new(3, 16)).GetComponent<Image>().raycastTarget = false;
            var title = Label(box, "Boss Name", "", 26, "#ffffff", Vector2.one / 2, new(0, 14), new(640, 40), true);
            var boss = hud.gameObject.AddComponent<BossBar>();
            Set(boss, "robots", robots);
            Set(boss, "box", box.gameObject);
            Set(boss, "bar", bar);
            Set(boss, "title", title);
        }

        static ShotEffects BuildShotEffects()
        {
            var effects = new GameObject("Shot Effects").AddComponent<ShotEffects>();
            var flash = new GameObject("Flash").AddComponent<Light>();
            flash.transform.SetParent(effects.transform);
            flash.type = LightType.Point;
            flash.range = 6;
            flash.shadows = LightShadows.None;

            var sparks = new GameObject("Sparks").AddComponent<ParticleSystem>();
            sparks.transform.SetParent(effects.transform);
            sparks.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = sparks.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.15f, 0.45f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.02f, 0.05f);
            main.gravityModifier = 0.9f;
            main.maxParticles = 400;
            var emission = sparks.emission;
            emission.enabled = false; // only when the game asks for some
            var size = sparks.sizeOverLifetime;
            size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.Linear(0, 1, 1, 0));
            sparks.GetComponent<ParticleSystemRenderer>().sharedMaterial = materials.Shot;

            // Big soft balls that grow and fade.
            var smoke = Object.Instantiate(sparks, effects.transform);
            smoke.name = "Smoke";
            var soft = smoke.main;
            soft.startLifetime = new ParticleSystem.MinMaxCurve(1.6f, 2.4f);
            soft.startSize = new ParticleSystem.MinMaxCurve(1.6f, 2.8f);
            soft.gravityModifier = 0;
            soft.maxParticles = 250; // enough for two clouds
            var grow = smoke.sizeOverLifetime;
            grow.size = new ParticleSystem.MinMaxCurve(1, new AnimationCurve(new Keyframe(0, 0.3f), new Keyframe(0.3f, 0.9f), new Keyframe(0.7f, 1), new Keyframe(1, 0)));
            smoke.GetComponent<ParticleSystemRenderer>().sharedMaterial = materials.Smoke;
            Set(effects, "smoke", smoke);
            Set(effects, "puddleMaterial", materials.Puddle);
            Set(effects, "soapMaterial", materials.Soap);
            Set(effects, "warningMaterial", materials.RobotAngry);

            Set(effects, "material", materials.Shot);
            Set(effects, "sparks", sparks);
            Set(effects, "flash", flash);
            return effects;
        }

        static void BuildCombatHud(GameData data, Hud hud, ItemIcons icons, PlayerWeapon weapon, PlayerHealth health)
        {
            Vector2 middle = Vector2.one / 2;
            var screen = hud.gameObject.AddComponent<CombatHud>();
            var hurt = Cover(hud.transform, "Hurt", "#c00810");
            hurt.sprite = UiPictures.Edges; // clear in the middle, so you can still aim

            var mark = new GameObject("Hit Mark", typeof(RectTransform)).GetComponent<RectTransform>();
            mark.SetParent(hud.transform, false);
            foreach (int x in new[] { -1, 1 })
                foreach (int y in new[] { -1, 1 })
                {
                    var line = Area(mark, "Line", "#ffffff", new(x * 15, y * 15), new(16, 3));
                    line.localRotation = Quaternion.Euler(0, 0, x * y * 45);
                }

            var arrow = Picture(hud.transform, "Hurt Arrow", UiPictures.Arc, PartCatalog.ParseColor("#e8001c"), Vector2.zero, new(420, 420));
            arrow.enabled = false;
            Set(screen, "hurtArrow", arrow);

            // Everything in the lower left corner. It hides while a window is open.
            var bars = new GameObject("Combat Bars", typeof(RectTransform)).GetComponent<RectTransform>();
            bars.SetParent(hud.transform, false);
            bars.anchorMin = bars.anchorMax = bars.pivot = bars.sizeDelta = Vector2.zero;
            Set(screen, "bars", bars.gameObject);
            Set(screen, "icons", icons);

            // It swings a little when you look around, like something you wear.
            var swing = bars.gameObject.AddComponent<Tilt>();
            Set(swing, "head", health.GetComponent<PlayerMovement>().Eyes);
            swing.Rest = new(0, 0, 2.5f);
            swing.Strength = 14;

            var life = HudBox(bars, "Vitals", new(243, 91), new(430, 126), Green);
            foreach (var (color, size) in new[] { ("#ffffff", 128f), (Red, 108f) })
            {
                var star = Picture(life, "Star", UiPictures.Burst, PartCatalog.ParseColor(color), new(-176, 20), Vector2.one * size);
                Deep(star, -20);
            }
            var heart = Symbol(life, "Health", Green, new(-176, 20), 42);
            Deep(heart, -40);
            Set(screen, "healthSymbol", heart);
            var number = Label(life, "Health", "100", 40, "#ffffff", middle, new(-103, 28), new(80, 56), true);
            number.fontStyle = FontStyle.BoldAndItalic;
            Set(screen, "healthText", number);
            var white = Meter(life, "Health Lag", "#ffffff", new(-66, 28), 264, 22);
            Set(screen, "healthLag", white);
            var green = Picture(white.parent, "Health Bar", UiPictures.Fade, PartCatalog.ParseColor("#e8001c"), new(-132, 0), new(264, 22));
            (green.sprite, green.rectTransform.pivot) = (null, new(0, 0.5f));
            Fill(green.transform, "Shine", UiPictures.Fade, new Color(1, 1, 1, 0.35f));
            for (int i = 1; i < 4; i++) // marks at every quarter
                Area(white.parent, "Mark", "#0a0a0a", new(-132 + i * 66, 0), new(2, 22)).GetComponent<Image>().raycastTarget = false;
            Set(screen, "healthBar", green.rectTransform);
            Symbol(life, "Energy", "#ffffff", new(-128, -14), 24);
            Set(screen, "energyBar", Meter(life, "Energy Bar", "#ffffff", new(-106, -14), 304, 11));
            Symbol(life, "Heat", "#9a9a9a", new(-128, -40), 24);
            Set(screen, "heatBar", Meter(life, "Heat Bar", "#9a9a9a", new(-106, -40), 304, 9));

            Set(screen, "lifeBox", life.gameObject.AddComponent<Punch>());
            var card = HudBox(bars, "Weapon Box", new(150, 236), new(244, 126), Blue);
            Set(screen, "weaponBox", card.gameObject.AddComponent<Punch>());
            Set(screen, "weaponEdge", card.Find("Edge").GetComponent<Image>());
            Set(screen, "weaponPicture", Photo(card, new(0, 14), 128));
            Set(screen, "weaponText", HudName(card, "Weapon", new(0, -46), 226));

            var dead = Cover(hud.transform, "Knocked Out", "#05070d");
            dead.color = new Color(0.03f, 0.01f, 0.02f, 0.78f);
            Picture(dead.transform, "Light", UiPictures.Beam, Faded(Red, 0.16f), Vector2.zero, new(1700, 300));
            foreach (int side in new[] { -1, 1 }) Picture(dead.transform, "Line", UiPictures.Beam, Faded(Red, 0.9f), new(0, side * 150), new(1300, 3));
            Symbol(dead.transform, "Skull", Red, new(0, 235), 110);
            Label(dead.transform, "Title", "KNOCKED OUT", 78, Red, middle, new(0, 30), new(1100, 110), true);
            Set(screen, "knockedOutText", Label(dead.transform, "Text", "", 32, "#ffffff", middle, new(0, -55), new(1100, 50)));

            Set(screen, "data", data);
            Set(screen, "player", health);
            Set(screen, "weapon", weapon);
            Set(screen, "hurtColor", hurt);
            Set(screen, "hitMark", mark.gameObject);
            Set(screen, "knockedOut", dead.gameObject);
        }

        // As large as the screen. The mouse must go through it, or no button below it would work.
        static Image Cover(Transform parent, string name, string color)
        {
            var area = Area(parent, name, color, Vector2.zero, Vector2.zero);
            area.anchorMin = Vector2.zero;
            area.anchorMax = Vector2.one;
            var image = area.GetComponent<Image>();
            image.raycastTarget = false;
            return image;
        }

        static RectTransform HudBox(Transform parent, string name, Vector2 position, Vector2 size, string accent)
        {
            var box = Glass(parent, name, position, size, accent, 0.8f, false);
            box.GetComponent<Image>().raycastTarget = false;
            return box;
        }

        static RawImage Photo(Transform parent, Vector2 position, float size)
        {
            var photo = new GameObject("Picture").AddComponent<RawImage>();
            photo.transform.SetParent(parent, false);
            (photo.rectTransform.anchoredPosition, photo.rectTransform.sizeDelta, photo.raycastTarget) = (position, Vector2.one * size, false);
            return photo;
        }

        static Text HudName(Transform box, string name, Vector2 position, float width)
        {
            var text = Label(box, name, "", 19, "#ffffff", Vector2.one / 2, position, new(width, 28), true);
            ShrinkToFit(text);
            text.resizeTextMinSize = 11;
            return text;
        }
    }
}
