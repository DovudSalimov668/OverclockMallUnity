using System.Collections.Generic;
using OverclockMall.Snow;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The snow of the mountain: a surface made from the formula in SnowSlope, with its own texture.
    public static partial class StoreSceneBuilder
    {
        const string SnowFolder = "Assets/Materials/Snow", SnowMeshPath = "Assets/Scenes/MountainMeshes.asset";

        static void SaveSnowMesh(Mesh mesh) => AssetDatabase.AddObjectToAsset(mesh, SnowMeshPath);

        static void BuildSnowGround(Transform mountain)
        {
            var snow = SnowMaterial();
            // Fine in the middle where you ride, coarse on the walls of the valley.
            var across = new List<float>();
            for (float u = -SnowSlope.SideRoom; u < -60; u += 5) across.Add(u);
            for (float u = -60; u < -32; u += 2.5f) across.Add(u);
            for (float u = -32; u <= 32; u += 1.25f) across.Add(u);
            for (float u = 34.5f; u <= 60; u += 2.5f) across.Add(u);
            for (float u = 65; u <= SnowSlope.SideRoom; u += 5) across.Add(u);

            const float step = 1.5f, piece = 120, from = -60;
            int rows = Mathf.RoundToInt(piece / step);
            for (float start = from; start < SnowSlope.Length; start += piece)
            {
                var points = new List<Vector3>();
                var normals = new List<Vector3>();
                var uvs = new List<Vector2>();
                var triangles = new List<int>();
                for (int row = 0; row <= rows; row++)
                {
                    float z = start + row * step, middle = SnowSlope.Center(z);
                    foreach (float u in across)
                    {
                        float x = middle + u;
                        points.Add(new(x, SnowSlope.Height(x, z), z));
                        normals.Add(SnowSlope.Normal(SnowSlope.Height, x, z, 0.8f));
                        uvs.Add(new Vector2(u, z) / 7);
                    }
                }
                int wide = across.Count;
                for (int row = 0; row < rows; row++)
                    for (int i = 0; i + 1 < wide; i++)
                    {
                        int a = row * wide + i;
                        triangles.AddRange(new[] { a, a + wide, a + 1, a + 1, a + wide, a + wide + 1 });
                    }
                var mesh = new Mesh { name = $"Snow {start}" };
                mesh.SetVertices(points);
                mesh.SetNormals(normals);
                mesh.SetUVs(0, uvs);
                mesh.SetTriangles(triangles, 0);
                mesh.RecalculateTangents();
                mesh.RecalculateBounds();
                SaveSnowMesh(mesh);
                var part = new GameObject(mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = true };
                part.transform.SetParent(mountain, false);
                part.GetComponent<MeshFilter>().sharedMesh = mesh;
                part.GetComponent<MeshRenderer>().sharedMaterial = snow;
            }
        }

        static Material SnowMaterial()
        {
            System.IO.Directory.CreateDirectory(SnowFolder);
            const string file = SnowFolder + "/Run.mat", color = SnowFolder + "/Run.png", bumps = SnowFolder + "/RunNormal.png";
            if (!System.IO.File.Exists(color)) DrawSnow(color, bumps);
            var snow = AssetDatabase.LoadAssetAtPath<Material>(file);
            if (snow == null) AssetDatabase.CreateAsset(snow = new Material(Shader.Find("Universal Render Pipeline/Lit")), file);
            snow.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(color));
            snow.SetTexture("_BumpMap", AssetDatabase.LoadAssetAtPath<Texture2D>(bumps));
            snow.EnableKeyword("_NORMALMAP");
            snow.SetColor("_BaseColor", PartCatalog.ParseColor("#f6f8ff"));
            snow.SetFloat("_Smoothness", 0.42f);
            snow.SetFloat("_BumpScale", 0.9f);
            EditorUtility.SetDirty(snow);
            return snow;
        }

        // Fine grooves down the run, as from a snow groomer, with soft bumps and crystals that sparkle.
        static void DrawSnow(string colorFile, string bumpFile)
        {
            const int size = 1024;
            var random = new System.Random(3);
            var high = new float[size, size];
            var crystal = new float[size, size];
            // Noise that fits together at the edges: four pictures fade into each other.
            float Tiled(float x, float y, float scale)
            {
                float s = size / scale, u = x / scale, v = y / scale, tx = x / size, ty = y / size;
                float b = Mathf.PerlinNoise(u, v) * (1 - tx) + Mathf.PerlinNoise(Mathf.Abs(u - s), v) * tx;
                float d = Mathf.PerlinNoise(u, Mathf.Abs(v - s)) * (1 - tx) + Mathf.PerlinNoise(Mathf.Abs(u - s), Mathf.Abs(v - s)) * tx;
                return b * (1 - ty) + d * ty;
            }
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float worn = Mathf.SmoothStep(0, 1, (Tiled(x, y, 190) - 0.35f) * 3); // where nobody has ridden yet
                    float groove = (Mathf.Sin(x * Mathf.PI * 2 * 56 / size) * 0.5f + 0.5f) * worn;
                    high[x, y] = groove * 0.9f + Tiled(x, y, 64) * 5 + Tiled(x, y, 17) * 1.3f + (float)random.NextDouble() * 0.35f;
                    crystal[x, y] = random.NextDouble() < 0.004 ? 1 : 0;
                }
            var color = new Texture2D(size, size, TextureFormat.RGB24, false);
            var bump = new Texture2D(size, size, TextureFormat.RGB24, false);
            for (int y = 0; y < size; y++)
                for (int x = 0; x < size; x++)
                {
                    float dx = high[(x + 1) % size, y] - high[(x + size - 1) % size, y], dy = high[x, (y + 1) % size] - high[x, (y + size - 1) % size];
                    var way = new Vector3(-dx * 0.5f, -dy * 0.5f, 1);
                    if (crystal[x, y] > 0) way += new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, 0) * 1.6f;
                    way.Normalize();
                    bump.SetPixel(x, y, new Color(way.x * 0.5f + 0.5f, way.y * 0.5f + 0.5f, way.z * 0.5f + 0.5f));
                    float light = Mathf.Clamp01(0.9f + (high[x, y] - 3.4f) * 0.035f + crystal[x, y] * 0.1f);
                    color.SetPixel(x, y, new Color(light * 0.97f, light * 0.985f, light));
                }
            foreach (var (picture, file, isBump) in new[] { (color, colorFile, false), (bump, bumpFile, true) })
            {
                System.IO.File.WriteAllBytes(file, picture.EncodeToPNG());
                Object.DestroyImmediate(picture);
                AssetDatabase.ImportAsset(file);
                var importer = (TextureImporter)AssetImporter.GetAtPath(file);
                if (isBump) importer.textureType = TextureImporterType.NormalMap;
                (importer.anisoLevel, importer.mipmapEnabled) = (8, true);
                importer.SaveAndReimport();
            }
        }
    }
}
