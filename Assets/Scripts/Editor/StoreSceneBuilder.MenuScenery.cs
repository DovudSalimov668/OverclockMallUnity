using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The four backgrounds of the start menu. -Z is away from the camera, -X is right.
    public static partial class StoreSceneBuilder
    {
        // A model straight from its file, without the mesh file of the mall: that one is written anew with every rebuild.
        static void Stand(Transform parent, string file, float height, Vector3 place, float turn, System.Func<string, Material> paint, Quaternion? stand = null)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Free + file + ".fbx");
            if (source == null) return;
            var holder = new GameObject(source.name).transform;
            holder.SetParent(parent, false);
            var model = Object.Instantiate(source, holder);
            model.transform.localRotation = (stand ?? Quaternion.identity) * model.transform.localRotation;
            foreach (var part in model.GetComponentsInChildren<Renderer>()) part.sharedMaterials = part.sharedMaterials.Select(m => paint(m.name)).ToArray();
            Bounds Size() => model.GetComponentsInChildren<Renderer>().Select(r => r.bounds).Aggregate((a, b) => { a.Encapsulate(b); return a; });
            model.transform.localScale *= height / Size().size.y;
            var box = Size();
            model.transform.position -= new Vector3(box.center.x, box.min.y, box.center.z) - holder.position;
            holder.SetLocalPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
        }

        static void Realistic(Transform parent, string name, float height, Vector3 place, float turn) =>
            Stand(parent, $"PolyHaven/{name}/{name}", height, place, turn, m => materials.ForProp(name, m));

        const float Ground = -0.22f; // the platform stands on it

        // A shopping street at night: gates of neon light, one behind the other, and arcade machines.
        static void BuildNeonStreet(Transform parent)
        {
            Block(parent, "Floor", materials.Plain("#0c0b14", 0.92f, 0.5f), new(0, Ground - 0.05f, -9), new(24, 0.1f, 30));
            Block(parent, "Ceiling", materials.Plain("#14101f", 0.4f, 0.2f), new(0, 4.6f, -10), new(12, 0.1f, 24));
            string[] colors = { "#ff2d8e", "#19d8ff", "#ff8a1f", "#8f4dff", "#ff2d8e", "#19d8ff" };
            for (int i = 0; i < 6; i++)
            {
                float z = -2.2f - i * 2.9f, wide = 3.5f, high = 3.9f;
                var light = materials.Shine(colors[i], 2.6f);
                Block(parent, "Gate Top", light, new(0, high, z), new(wide * 2, 0.07f, 0.07f));
                foreach (int side in new[] { -1, 1 })
                {
                    Block(parent, "Gate Side", light, new(side * wide, (high + Ground) / 2, z), new(0.07f, high - Ground, 0.07f));
                    Block(parent, "Pillar", materials.Plain("#1b1826", 0.6f, 0.3f), new(side * (wide + 0.35f), 2.1f, z), new(0.55f, 4.8f, 0.5f));
                    Block(parent, "Line", materials.Shine(colors[(i + 1) % 6], 1.8f), new(side * 1.9f, Ground + 0.012f, z - 1.4f), new(0.045f, 0.02f, 2.3f));
                }
            }
            Block(parent, "Back Wall", materials.Plain("#120d1d", 0.3f), new(0, 2, -21), new(14, 7, 0.2f));
            void Game(string file, string picture, float height, float x, float z, float turn) =>
                Stand(parent, Arcade + file, height, new(x, Ground, z), turn, _ => materials.ForKit(Arcade + picture), Upright);
            foreach (var (x, z) in new[] { (-2.9f, -5.4f), (2.75f, -4.4f), (-2.75f, -8.6f) }) Realistic(parent, "potted_plant_04", 1.1f, new(x, Ground, z), x * 40);
            Game("DriverFBX", "DriverRageRacer", 1.95f, -2.5f, -3.6f, 35);
            Game("GunCadeFBX", "GunCadeZap", 2.05f, 2.7f, -2.8f, -40);
            Game("WideStandardFBX", "WideStandardOranges", 1.95f, 2.6f, -6.1f, -40);
            Game("DriverFBX", "DriverRageRacer", 1.95f, -2.6f, -7.2f, 35);
            Realistic(parent, "boombox", 0.34f, new(1.55f, Ground, -0.5f), -28);
        }

        // Pieces of ground that float in the sky, like in a building game.
        static void BuildBlockSky(Transform parent)
        {
            var earth = materials.Plain("#8d6242", 0.1f);
            var random = new System.Random(4);
            float Any(float a, float b) => a + (float)random.NextDouble() * (b - a);
            void Island(Vector3 place, float size)
            {
                float turn = Any(-6, 6);
                Block(parent, "Grass", materials.Meadow, place, new(size, size * 0.18f, size), turn);
                Block(parent, "Earth", earth, place + Vector3.down * size * 0.36f, new(size * 0.82f, size * 0.55f, size * 0.82f), turn);
                Block(parent, "Rock", materials.Rock, place + Vector3.down * size * 0.8f, new(size * 0.45f, size * 0.4f, size * 0.45f), turn);
            }
            Island(new(0, Ground - 0.42f, -1.2f), 4.4f);
            foreach (var (x, y, z, size) in new[] { (-4.4f, 0.5f, -5.5f, 1.8f), (4.2f, 1.4f, -7f, 2.2f), (-6.5f, 3.4f, -13f, 3f), (7f, 3.9f, -15f, 3.4f), (-1.8f, 3.1f, -12f, 1.5f), (2.6f, -0.6f, -10f, 2.4f), (-10f, 0.2f, -17f, 4f) })
                Island(new(x, y, z), size);
            var cloud = materials.Shine("#ffffff", 0.85f);
            foreach (var (x, y, z) in new[] { (-7f, 5.6f, -20f), (1.5f, 6.4f, -24f), (9f, 6.2f, -22f), (-13f, 4f, -26f) })
                for (int i = 0; i < 4; i++) Block(parent, "Cloud", cloud, new(x + i * 1.1f - 1.6f, y + (i % 2) * 0.35f, z + i * 0.2f), new(1.7f, 0.5f + (i % 3) * 0.3f, 1.4f));
            // Loose blocks of light and gold
            string[] colors = { "#ffd23c", "#ff5fae", "#35e0ff", "#7dff5a", "#ffffff" };
            for (int i = 0; i < 34; i++)
            {
                float z = Any(-14, -2.5f), wide = 2.4f - z * 0.5f;
                Block(parent, "Loose Block", i % 3 == 0 ? materials.Shine(colors[i % 5], 1.5f) : materials.Plain(colors[i % 5], 0.7f), new(Any(-wide, wide), Any(-0.6f, 4.6f), z), Vector3.one * Any(0.1f, 0.34f), Any(0, 90));
            }
        }

        // The first level of the Backrooms.
        static void BuildYellowRoom(Transform parent)
        {
            var look = BackroomsLevels.All(materials)[0];
            float high = look.height + Ground;
            Block(parent, "Carpet", look.floor, new(0, Ground - 0.05f, -9), new(22, 0.1f, 30));
            Block(parent, "Ceiling", look.ceiling, new(0, high + 0.05f, -9), new(22, 0.1f, 30));
            void Wall(float x, float z, float wide, float deep) => Block(parent, "Wall", look.wall, new(x, (Ground + high) / 2, z), new(wide, high - Ground, deep));
            Wall(-4.1f, -3, 0.3f, 4);
            Wall(4.3f, -4.5f, 0.3f, 5);
            Wall(-2.9f, -5.2f, 2.6f, 0.3f);
            Wall(3.1f, -8, 2.6f, 0.3f);
            Wall(-1.4f, -10.5f, 0.9f, 0.9f);
            Wall(-5, -12, 4, 0.3f);
            Wall(1.9f, -14.5f, 5, 0.3f);
            Wall(0, -23.8f, 22, 0.3f);
            var lamp = materials.Glowing("Menu lamp", "#fff3c4", 2.4f);
            for (int x = -1; x <= 1; x++)
                for (int z = 0; z < 6; z++)
                    if ((x * 3 + z * 5) % 7 != 0) Block(parent, "Lamp", lamp, new(x * 2.6f, high - 0.01f, -1.6f - z * 3.1f), new(1.1f, 0.04f, 0.55f));
            Realistic(parent, "Television_01", 0.5f, new(-1.9f, Ground, -1.3f), 24);
            Realistic(parent, "cardboard_box_01", 0.42f, new(2.3f, Ground, -2.6f), 15);
        }

        // For changing clothes: a quiet dark room with a large ring of light in the color of the menus.
        static void BuildStudio(Transform parent, Material shine, out Object circle)
        {
            Block(parent, "Floor", materials.Plain("#15161d", 0.86f, 0.3f), new(0, Ground - 0.05f, -4), new(24, 0.1f, 20));
            Block(parent, "Back Wall", materials.Plain("#1a1c25", 0.35f, 0.1f), new(0, 3, -5.2f), new(24, 8, 0.2f));
            circle = RingOfLight(parent, shine, new(-0.35f, 1.35f, -4.6f), 1.75f, 0.035f, ModelKit.AlongZ);
            for (int i = -7; i <= 7; i++)
                if (Mathf.Abs(i) > 2) Block(parent, "Rib", materials.Plain("#262935", 0.5f, 0.4f), new(i * 0.75f, 2.4f, -5), new(0.14f, 6, 0.2f));
        }
    }
}
