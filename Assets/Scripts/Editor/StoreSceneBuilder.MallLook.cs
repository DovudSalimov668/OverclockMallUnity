using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Light, signs and reflections of the big mall.
    public static partial class StoreSceneBuilder
    {
        const string MallReflectionsFile = "Assets/Materials/MallReflections.exr", MallFont = "Assets/ThirdParty/Rajdhani/Rajdhani-SemiBold.ttf";

        static MallLights BuildMallLights()
        {
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight; // from above, from the side, from below
            RenderSettings.ambientSkyColor = new Color(0.40f, 0.43f, 0.52f);
            RenderSettings.ambientEquatorColor = new Color(0.30f, 0.32f, 0.40f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.24f, 0.30f);
            RenderSettings.fog = true; // the far end of the hall gets a little hazy
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = 0.008f;
            RenderSettings.fogColor = PartCatalog.ParseColor("#1b2440");
            BuildPostProcessing();

            var lights = new GameObject("Lights").AddComponent<MallLights>();
            lights.transform.SetParent(store);
            lights.Lamps = LampGroups().ToArray();
            return lights;
        }

        // Lamps that hang close together become one light in the middle.
        static IEnumerable<MallLights.Lamp> LampGroups()
        {
            var left = plan.Boxes.Where(b => b.material == "light" && b.Size.x > 0.8f && b.Size.z < 1).ToList();
            while (left.Count > 0)
            {
                var first = left[0];
                bool hall = first.Size.x > 3;
                var group = left.Where(b => b.color == first.color && Mathf.Abs(b.min.y - first.min.y) < 1 && (b.Center - first.Center).magnitude < (hall ? 9 : 8.5f)).ToList();
                left.RemoveAll(group.Contains);
                var middle = group.Aggregate(Vector3.zero, (sum, b) => sum + b.Center) / group.Count;
                yield return new MallLights.Lamp
                {
                    position = middle + Vector3.down * 1.9f,
                    color = Color.Lerp(PartCatalog.ParseColor(first.color), Color.white, 0.15f),
                    range = hall ? 15 : 12,
                    intensity = hall ? 17 : 16
                };
            }
        }

        // All texts of one floor share one canvas: that is much cheaper than one canvas per sign.
        static void BuildMallSigns()
        {
            var font = AssetDatabase.LoadAssetAtPath<Font>(MallFont);
            var floors = new Dictionary<int, Transform>();
            foreach (var sign in plan.signs.Concat(plan.wayfinding))
            {
                int floor = plan.FloorOf(sign.y);
                if (!floors.TryGetValue(floor, out var canvas))
                {
                    canvas = floors[floor] = Canvas($"Signs Floor {floor}", RenderMode.WorldSpace).transform;
                    canvas.SetParent(store);
                    canvas.localScale = Vector3.one * 0.01f;
                }
                var label = Label(canvas, sign.text, sign.text, 100, sign.color, Vector2.one / 2, Vector2.zero, new(sign.width * 100, sign.height * 100));
                if (font != null) label.font = font;
                label.resizeTextForBestFit = true;
                label.resizeTextMinSize = 10;
                label.resizeTextMaxSize = Mathf.RoundToInt(sign.height * 95);
                if (sign.text == "CHAIKHANA") sign.facing = -1; // this one hangs above the entrance, on the inside
                // Text is read from behind its arrow, so it looks away from the reader.
                float turn = sign.axis == "z" ? (sign.facing > 0 ? 180 : 0) : (sign.facing > 0 ? -90 : 90);
                label.transform.SetPositionAndRotation(new(sign.x, sign.y, sign.z), Quaternion.Euler(0, turn, 0));
            }
            NeonStrips();
            InfoBoards(font);
        }

        static string FloorName(int floor) => $"{(floor < 0 ? "B" + -floor : floor == 0 ? "G" : floor)}  {FloorTheme.Of(themes, floor).name}";

        // The boards in the halls tell you where you are and which shops this floor has.
        static void InfoBoards(Font font)
        {
            foreach (var board in plan.Boxes.Where(b => b.kind == "infoboard"))
            {
                int floor = plan.FloorOf(board.min.y);
                var canvas = Canvas("Info Board", RenderMode.WorldSpace).transform;
                canvas.SetParent(store);
                canvas.localScale = Vector3.one * 0.0025f; // small steps, so the letters are sharp
                var shops = plan.stores.Where(s => s.floor == floor).OrderBy(s => s.facing).ThenBy(s => s.minX).ToList();
                string Line(MallPlan.Shop s) => $"<color={plan.signs[plan.stores.IndexOf(s)].color}>{s.name}</color>";
                string Column(int facing) => string.Join("\n", shops.Where(s => s.facing == facing).Select(Line)) + (facing == 1 && floor == 2 ? "\n<color=#ffc27a>Food Court</color>" : "");
                string basement = "<color=#ffc27a>Warehouse</color>\n<color=#cfe2ff>Parking</color>\n<color=#3dff7a>Server Room</color>\n<color=#ff6b6b>Maintenance</color>\n<color=#ffb347>Bunker 13</color>";
                foreach (int side in new[] { -1, 1 })
                {
                    float z = side < 0 ? board.min.z - 0.006f : board.max.z + 0.006f;
                    void Words(string name, string text, int size, Vector2 at, Vector2 area)
                    {
                        var label = Label(canvas, name, text, size, "#ffffff", Vector2.one / 2, Vector2.zero, area);
                        if (font != null) label.font = font;
                        // Seen from the other side, left and right change places.
                        label.transform.SetPositionAndRotation(new(board.Center.x - side * at.x, board.min.y + at.y, z), Quaternion.Euler(0, side < 0 ? 0 : 180, 0));
                    }
                    Words("Floor", $"<b>{FloorName(floor)}</b>", 84, new(0, 1.82f), new(800, 110));
                    if (floor < 0) Words("Places", basement, 60, new(0, 1.05f), new(800, 500));
                    else if (floor >= plan.ShopFloors) Words("Idea", FloorTheme.Of(themes, floor).idea, 64, new(0, 1.05f), new(760, 400));
                    else
                    {
                        Words("Left", Column(1), 42, new(-0.5f, 1.02f), new(400, 560));
                        Words("Right", Column(-1), 42, new(0.5f, 1.02f), new(400, 560));
                    }
                }
            }
        }

        // A line of neon light above and below the name of every shop.
        static void NeonStrips()
        {
            foreach (var sign in plan.signs)
            {
                var neon = materials.ForMall("neon", sign.color);
                bool z = sign.axis == "z";
                foreach (float y in new[] { sign.y - sign.height / 2 - 0.06f, sign.y + sign.height / 2 + 0.02f })
                {
                    var size = z ? new Vector3(sign.width + 0.6f, 0.05f, 0.05f) : new Vector3(0.05f, 0.05f, sign.width + 0.6f);
                    mesher.Add(neon, new Vector3(sign.x, y, sign.z), size, Quaternion.identity);
                }
            }
        }

        // A virus scanner may hold a file for a moment. Waits up to five seconds for it.
        static void WaitUntilFree(string file)
        {
            for (int i = 0; i < 25 && System.IO.File.Exists(file); i++)
            {
                try
                {
                    using (System.IO.File.Open(file, System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.None)) return;
                }
                catch (System.IO.IOException) { System.Threading.Thread.Sleep(200); }
            }
        }

        // Shiny floors and metal show a photo of the hall. It is made here, so it costs nothing in the game.
        static void BuildMallReflections()
        {
            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(-37, 2.2f, 3);
            probe.size = Vector3.one * 200;
            probe.resolution = 256;
            probe.hdr = true;
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = PartCatalog.ParseColor("#0b1020");
            probe.nearClipPlane = 0.1f;
            probe.farClipPlane = 100;
            probe.mode = ReflectionProbeMode.Custom;
            probe.renderDynamicObjects = true;
            WaitUntilFree(MallReflectionsFile);
            bool done = Lightmapping.BakeReflectionProbe(probe, MallReflectionsFile);
            Object.DestroyImmediate(probe.gameObject); // the whole scene uses the photo now
            var photo = AssetDatabase.LoadAssetAtPath<Cubemap>(MallReflectionsFile); // if the new one failed, this is still the last one
            if (!done) Debug.LogWarning(photo != null ? "The reflections could not be made again. The mall keeps the old ones." : "The reflections could not be made. The game works, but metal looks dull.");
            if (photo == null) return;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = photo;
            RenderSettings.reflectionIntensity = 0.7f;
        }
    }
}
