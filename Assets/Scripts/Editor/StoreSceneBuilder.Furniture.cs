using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Furniture from Kenney's Furniture Kit (CC0). Without those files the store is just emptier.
    public static partial class StoreSceneBuilder
    {
        public const string Models = "Assets/ThirdParty/Kenney/Models";
        public const float ModelScale = 0.195f; // the kit is about five times as big as real life

        static void BuildFurniture()
        {
            // Most models face the entrance when you turn them by 0 degrees.
            // The checkout, on the counter from BuildCounter().
            Furniture("computerScreen", new(-3.95f, 1, 2.6f), 0, false);
            Furniture("computerKeyboard", new(-3.95f, 1, 2.22f), 0, false);
            Furniture("computerMouse", new(-4.35f, 1, 2.22f), 0, false);
            Furniture("chairDesk", new(-4.6f, 0, 1.2f), 20);
            Furniture("trashcan", new(-7.4f, 0, 2.4f), 90);

            // A corner to try things out, right of the entrance.
            Furniture("cabinetTelevision", new(7.6f, 0, 2.6f), 90);
            Furniture("televisionModern", new(7.6f, 0.6f, 2.6f), 90, false);
            Furniture("speaker", new(7.65f, 0, 1.4f), 90);
            Furniture("speaker", new(7.65f, 0, 3.8f), 90);
            Furniture("desk", new(5.5f, 0, 0.6f), 180);
            Furniture("laptop", new(5.5f, 0.75f, 0.6f), 180, false);
            Furniture("chairDesk", new(5.4f, 0, 1.35f), 160);

            Furniture("pottedPlant", new(-0.75f, 0, 0.5f), 0);
            Furniture("pottedPlant", new(7.5f, 0, 17.6f), 90);
            Furniture("cardboardBoxClosed", new(7.4f, 0, 16.3f), 8);
            Furniture("cardboardBoxClosed", new(7.45f, 0.55f, 16.35f), -14, false);
            Furniture("cardboardBoxOpen", new(6.7f, 0, 16.4f), -25);

            // Things on display on top of the shelves, 1.9 m high. Out of reach, so not solid.
            string[] shown = { "televisionVintage", "speakerSmall", "radio", "cardboardBoxClosed", "televisionModern", "speakerSmall", "computerScreen", "cardboardBoxClosed" };
            int next = 0;
            for (float z = 5.5f; z <= Depth - 3; z += 3)
                foreach (float x in new[] { -5.6f, -3.4f, -1.2f, 5.1f })
                {
                    Furniture(shown[next % shown.Length], new(x, 1.9f, z), next * 47 % 50 - 25, false);
                    next++;
                }
        }

        static void Furniture(string name, Vector3 position, float turn, bool solid = true)
        {
            var model = AssetDatabase.LoadAssetAtPath<GameObject>($"{Models}/{name}.fbx");
            if (model == null) return;

            var root = new GameObject(name).transform;
            var copy = Object.Instantiate(model, root);
            copy.transform.localScale *= ModelScale;

            // The kit's models lie far from their own zero point. Put their middle over ours.
            var renderers = copy.GetComponentsInChildren<MeshRenderer>();
            var bounds = renderers[0].bounds;
            foreach (var renderer in renderers) bounds.Encapsulate(renderer.bounds);
            copy.transform.position -= new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);

            foreach (var renderer in renderers)
            {
                renderer.sharedMaterials = renderer.sharedMaterials.Select(m => FurnitureMaterial(name, m.name)).ToArray();
                renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
            if (solid)
            {
                var box = root.gameObject.AddComponent<BoxCollider>();
                box.center = Vector3.up * bounds.extents.y;
                box.size = bounds.size;
            }
            root.SetParent(store);
            root.SetPositionAndRotation(position, Quaternion.Euler(0, turn, 0));
        }

        // The store's own materials, so that everything matches and Unity can draw it together.
        static Material FurnitureMaterial(string model, string name) => name switch
        {
            _ when IsScreen(model, name) => model.StartsWith("television") ? materials.ScreenShow : materials.Screen,
            "wood" or "woodDark" when model.StartsWith("cardboard") => materials.Cardboard,
            "wood" when model is "pottedPlant" or "radio" or "televisionVintage" => materials.WoodDark,
            "wood" when model is "cabinetTelevision" => materials.Wood,
            "wood" => materials.WoodLight,
            "woodDark" => materials.WoodDark,
            "metalMedium" => materials.PlasticGrey,
            "metalDark" => materials.PlasticDark,
            "carpet" => materials.Fabric,
            "plant" => materials.Leaves,
            _ => materials.Plastic
        };

        public static bool IsScreen(string model, string material) =>
            material == "metal" && model is "computerScreen" or "laptop" or "televisionModern" or "televisionVintage";
    }
}
