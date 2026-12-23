using System.Linq;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // What is special on every floor, and the big name you see when you arrive.
    public static partial class StoreSceneBuilder
    {
        static void BuildRules(FloorMood mood, PlayerMovement player, Hud hud)
        {
            var rules = new GameObject("Floor Rules").AddComponent<FloorRules>();
            rules.transform.SetParent(store);
            Set(rules, "mood", mood);
            Set(rules, "player", player);
            rules.Pads = pads.ToArray();
            rules.Rules = themes.OrderBy(t => t.floor).Select(t => new FloorRules.Rule
            {
                title = t.name, idea = t.idea, color = PartCatalog.ParseColor(t.neon),
                gravity = t.floor == 8 ? 0.38f : 1, grip = t.floor == 7 ? 0.09f : 1
            }).ToArray();

            var jelly = Loudspeaker("Jelly", rules.transform);
            (jelly.clip, jelly.volume, jelly.pitch) = (Real("weapon_twang_1", null), 0.5f, 0.6f);
            Set(rules, "jelly", jelly);

            var box = new GameObject("Floor Name", typeof(RectTransform), typeof(CanvasGroup));
            box.transform.SetParent(hud.transform, false);
            box.transform.SetAsFirstSibling(); // behind every window
            var area = (RectTransform)box.transform;
            area.anchorMin = area.anchorMax = new(0.5f, 0.78f);
            var group = box.GetComponent<CanvasGroup>();
            (group.blocksRaycasts, group.interactable, group.alpha) = (false, false, 0);
            // On a stroke of black paint, a little aslant.
            area.localRotation = Quaternion.Euler(0, 0, 3);
            Picture(area, "Paint Red", UiPictures.Brush, PartCatalog.ParseColor(Red), new(26, -38), new(1240, 250));
            Picture(area, "Paint", UiPictures.Brush, Faded("#0a0a0a", 0.96f), new(0, -24), new(1240, 230));
            var title = Label(area, "Title", "", 76, "#ffffff", Vector2.one / 2, Vector2.zero, new(1500, 100));
            var idea = Label(area, "Idea", "", 28, "#ffffff", Vector2.one / 2, new(0, -74), new(1200, 44));
            var font = UnityEditor.AssetDatabase.LoadAssetAtPath<Font>(MallFont);
            if (font != null) (title.font, idea.font) = (font, font);
            var line = Picture(area, "Line", UiPictures.Beam, Color.white, new(0, -46), new(520, 4));
            Set(rules, "banner", group);
            Set(rules, "title", title);
            Set(rules, "idea", idea);
            Set(rules, "line", line);
            UnityEditor.EditorUtility.SetDirty(rules);
        }

        // The evening sky over the roof: a picture that goes once around you.
        static void PaintSky()
        {
            const string file = "Assets/Materials/Mall/Evening.mat", picture = "Assets/Materials/Mall/Evening.png";
            var shader = Shader.Find("Skybox/Panoramic");
            if (shader == null) return;
            if (!System.IO.File.Exists(picture)) DrawSky(picture);
            var sky = UnityEditor.AssetDatabase.LoadAssetAtPath<Material>(file);
            if (sky == null) UnityEditor.AssetDatabase.CreateAsset(sky = new Material(shader), file);
            sky.SetTexture("_MainTex", UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(picture));
            sky.SetFloat("_Exposure", 1);
            UnityEditor.EditorUtility.SetDirty(sky);
            RenderSettings.skybox = sky;
            RenderSettings.sun = GameObject.Find("Sun").GetComponent<Light>();
        }

        static void DrawSky(string file)
        {
            const int w = 2048, h = 1024;
            var stops = new[] { (0f, "#5a2a4a"), (0.47f, "#d9604a"), (0.5f, "#ffb45e"), (0.54f, "#ff7a55"), (0.62f, "#d9487a"), (0.74f, "#6a2f8a"), (0.9f, "#1f1a52"), (1f, "#0d0d30") }
                .Select(s => (at: s.Item1, color: PartCatalog.ParseColor(s.Item2))).ToArray();
            var image = new Texture2D(w, h, TextureFormat.RGB24, false);
            var pixels = new Color[w * h];
            var stars = new System.Random(5);
            for (int y = 0; y < h; y++)
            {
                float up = y / (h - 1f);
                int k = 1;
                while (k < stops.Length - 1 && stops[k].at < up) k++;
                var plain = Color.Lerp(stops[k - 1].color, stops[k].color, Mathf.InverseLerp(stops[k - 1].at, stops[k].at, up));
                for (int x = 0; x < w; x++)
                {
                    var color = plain;
                    // Long thin clouds, lit from below. The noise is taken from a circle, so the ends of the picture fit together.
                    float turn = x * Mathf.PI * 2 / w, high = (up - 0.5f) * 2;
                    if (high > 0)
                    {
                        float cx = Mathf.Cos(turn) * 3 + 9, cz = Mathf.Sin(turn) * 3 + 9;
                        float cloud = Mathf.PerlinNoise(cx + high * 3, cz + high * 26) * 0.65f + Mathf.PerlinNoise(cx * 4 + 31, cz * 4 + high * 60) * 0.35f;
                        cloud = Mathf.SmoothStep(0, 1, (cloud - 0.5f) * 4) * Mathf.Clamp01(high * 12) * Mathf.Clamp01(1.3f - high * 2);
                        color = Color.Lerp(color, Color.Lerp(new Color(1, 0.62f, 0.42f), new Color(0.55f, 0.28f, 0.55f), high * 2.4f), cloud * 0.75f);
                        if (high > 0.4f && stars.NextDouble() < 0.0011 * high) color = Color.Lerp(color, Color.white, 0.8f);
                    }
                    var sun = new Vector2((x - w * 0.5f) / 512f, (up - 0.525f) * 2);
                    float far = sun.magnitude;
                    color += new Color(1, 0.55f, 0.25f) * (Mathf.Pow(Mathf.Clamp01(1 - far / 0.9f), 4) * 0.6f);
                    if (far < 0.05f) color = Color.Lerp(new Color(1, 0.97f, 0.8f), color, Mathf.InverseLerp(0.043f, 0.05f, far));
                    pixels[y * w + x] = color;
                }
            }
            image.SetPixels(pixels);
            System.IO.File.WriteAllBytes(file, image.EncodeToPNG());
            Object.DestroyImmediate(image);
            UnityEditor.AssetDatabase.ImportAsset(file);
            var importer = (UnityEditor.TextureImporter)UnityEditor.AssetImporter.GetAtPath(file);
            (importer.mipmapEnabled, importer.maxTextureSize, importer.textureCompression) = (false, 2048, UnityEditor.TextureImporterCompression.CompressedHQ);
            importer.SaveAndReimport();
        }
    }
}
