using System.Collections.Generic;
using System.Linq;
using OverclockMall.Campus;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Light, the arch back to the mall, robots, parts and the name of the room.
    public static partial class StoreSceneBuilder
    {
        static void FinishCampus(CampusArea area)
        {
            LightCampus(area);
            BuildCampusFlags();
            Set(area, "exit", Arch(campusRoot, new(0, 0.1f, -70.5f), 0, "BACK TO THE MALL", "#19e6ff"));
            var arrival = CampusHolder("Arrival");
            arrival.localPosition = new(0, 0.1f, -64);
            Set(area, "arrival", arrival);
            CampusRobots(area);
            CampusCars();
            CampusLoot(area);

            var canvas = Canvas("Campus Label", RenderMode.ScreenSpaceOverlay).transform;
            canvas.SetParent(campusRoot, false);
            var label = canvas.gameObject.AddComponent<CanvasGroup>();
            label.blocksRaycasts = false;
            Set(area, "label", label);
            Set(area, "title", Label(canvas, "Room", "", 40, "#ffffff", new(0.5f, 1), new(0, -150), new(900, 56)));
            Set(area, "line", Label(canvas, "Building", "", 22, "#ffd23f", new(0.5f, 1), new(0, -194), new(900, 34)));
        }

        static void LightCampus(CampusArea area)
        {
            var sun = new GameObject("Campus Sun").AddComponent<Light>();
            sun.transform.SetParent(campusRoot, false);
            sun.transform.rotation = Quaternion.LookRotation(new Vector3(0.46f, -0.62f, 0.64f));
            (sun.type, sun.color, sun.intensity, sun.shadows, sun.shadowStrength) = (LightType.Directional, PartCatalog.ParseColor("#fff0d8"), 2.1f, LightShadows.Soft, 0.92f);
            RenderSettings.sun = sun;
            RenderSettings.skybox = CampusSky();
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.fog = true;
            (RenderSettings.fogMode, RenderSettings.fogColor, RenderSettings.fogDensity) = (FogMode.ExponentialSquared, PartCatalog.ParseColor("#c4d9e8"), 0.0016f);
            var day = new CampusArea.Mood { above = new(0.50f, 0.60f, 0.76f), around = new(0.44f, 0.48f, 0.54f), below = new(0.30f, 0.29f, 0.26f) };
            area.Day = day;
            area.Inside = new() { above = new(0.50f, 0.49f, 0.47f), around = new(0.46f, 0.45f, 0.43f), below = new(0.36f, 0.34f, 0.31f) };
            (RenderSettings.ambientSkyColor, RenderSettings.ambientEquatorColor, RenderSettings.ambientGroundColor) = (day.above, day.around, day.below);
            RenderSettings.reflectionIntensity = 0.8f; // the shine of glass comes from the sky

            // A lamp in the middle of every room, more of them in long ones
            var lamps = new List<MallLights.Lamp>();
            foreach (var room in campusFile.rooms.Where(r => r.building != CampusArea.Outside))
            {
                var o = Outline(room.pts);
                int half = o.Length / 2, count = Mathf.Max(1, Mathf.RoundToInt((o[0] - o[half - 1]).magnitude / 9));
                float high = Mathf.Min(room.h, 3.3f) - 0.6f;
                for (int i = 0; i < count; i++)
                {
                    // The first half of the outline runs along one side, the second half back along the other.
                    float at = (i + 0.5f) / count * (half - 1);
                    int k = Mathf.Min((int)at, Mathf.Max(0, half - 2));
                    Vector2 a = Vector2.Lerp(o[k], o[k + 1], at - k), b = Vector2.Lerp(o[^(k + 1)], o[^(k + 2)], at - k), middle = o.Length > 30 ? o.Aggregate((p, q) => p + q) / o.Length : (a + b) / 2;
                    lamps.Add(new() { position = campusPlace + new Vector3(middle.x, room.y + high, middle.y), color = PartCatalog.ParseColor("#fff3df"), range = 11, intensity = 7 });
                }
            }
            var lights = CampusHolder("Lights").gameObject.AddComponent<MallLights>();
            lights.Lamps = lamps.ToArray();
            Set(area, "lamps", lights);
        }

        // A clear day with white clouds. In the north there are mountains with snow.
        static Material CampusSky()
        {
            const string file = "Assets/Materials/Campus/Day.mat", picture = "Assets/Materials/Campus/Day.png";
            if (!System.IO.File.Exists(picture)) DrawCampusSky(picture);
            var sky = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (sky == null) AssetDatabase.CreateAsset(sky = new Material(Shader.Find("Skybox/Panoramic")), file);
            sky.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            EditorUtility.SetDirty(sky);
            return sky;
        }

        static void DrawCampusSky(string file)
        {
            const int w = 2048, h = 1024;
            var pixels = new Color[w * h];
            Vector3 sun = new Vector3(-0.46f, 0.62f, -0.64f).normalized;
            float Noise(float x, float y, int steps = 5)
            {
                float sum = 0, part = 0.5f;
                for (int i = 0; i < steps; i++, part /= 2, x = x * 2.03f + 7.1f, y = y * 2.03f + 7.1f) sum += part * Mathf.PerlinNoise(x + 100, y + 100);
                return sum;
            }
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    // The middle of the picture is where Unity's panorama looks along +z.
                    float up = (y / (h - 1f) - 0.5f) * Mathf.PI, turn = (x / (float)w - 0.5f) * Mathf.PI * 2;
                    var way = new Vector3(Mathf.Cos(up) * Mathf.Sin(turn), Mathf.Sin(up), Mathf.Cos(up) * Mathf.Cos(turn));
                    float high = Mathf.Max(way.y, 0), glare = Mathf.Max(Vector3.Dot(way, sun), 0);
                    var color = Color.Lerp(new(0.70f, 0.83f, 0.94f), new(0.22f, 0.44f, 0.78f), Mathf.Pow(high, 0.5f));
                    color += new Color(1, 0.85f, 0.6f) * (Mathf.Pow(glare, 8) * 0.12f + Mathf.Pow(glare, 90) * 0.5f);
                    if (glare > 0.9994f) color = Color.white;
                    if (way.y > 0)
                    {
                        float cx = way.x / (way.y + 0.16f) * 1.25f, cz = way.z / (way.y + 0.16f) * 1.25f, cloud = Noise(cx, cz);
                        float thick = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.47f, 0.68f, cloud)) * Mathf.InverseLerp(0.03f, 0.2f, way.y);
                        float lit = Mathf.Clamp01(0.6f + (cloud - Noise(cx + sun.x * 0.16f, cz + sun.z * 0.16f)) * 4);
                        color = Color.Lerp(color, Color.Lerp(new(0.74f, 0.79f, 0.86f), Color.white, lit), thick * 0.9f);
                    }
                    // Around a circle, so the ends of the picture fit together
                    float rx = Mathf.Sin(turn) * 3, rz = Mathf.Cos(turn) * 3, north = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(-0.55f, 0.35f, way.z));
                    float top = 0.03f + 0.2f * north * Noise(rx * 1.6f, rz * 1.6f, 6);
                    if (way.y < top)
                    {
                        float snow = Mathf.SmoothStep(0, 1, Mathf.InverseLerp(0.07f, 0.11f, way.y + 0.03f * Noise(rx * 9, rz * 9 + way.y * 40, 3)));
                        var rock = Color.Lerp(new(0.36f, 0.47f, 0.60f), new(0.93f, 0.96f, 1), snow) * (0.84f + 0.3f * Noise(rx * 12, rz * 12 + way.y * 60, 3));
                        color = Color.Lerp(rock, new(0.70f, 0.82f, 0.92f), 0.4f);
                    }
                    if (way.y < 0) color = Color.Lerp(new(0.66f, 0.76f, 0.80f), new(0.42f, 0.44f, 0.38f), -way.y * 3);
                    color.a = 1;
                    pixels[y * w + x] = color;
                }
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            image.SetPixels(pixels);
            System.IO.File.WriteAllBytes(file, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            AssetDatabase.ImportAsset(file);
            var importer = (TextureImporter)AssetImporter.GetAtPath(file);
            (importer.mipmapEnabled, importer.textureCompression) = (false, TextureImporterCompression.CompressedHQ);
            importer.SaveAndReimport();
        }
    }
}
