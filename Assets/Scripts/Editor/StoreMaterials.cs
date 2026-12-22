using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Creates the materials of the store as assets in Assets/Materials. A material says how a
    /// surface looks. All objects with the same look share one, so Unity can draw them together.
    /// </summary>
    public class StoreMaterials
    {
        const string Folder = "Assets/Materials";

        public readonly Material Floor, Wall, Ceiling, Shelf, ShelfBoard, Wood, Dark, Metal, Glass, Lamp, Neon, Part, Glow;

        public StoreMaterials()
        {
            Directory.CreateDirectory(Folder);

            // Colors from generateMall.ts, tint and neon of the "pc" store from storeZones.json.
            Floor = Lit("Floor", "#aeb6c6", 0.55f);
            Floor.mainTexture = TileTexture();
            Floor.mainTextureScale = new Vector2(StoreSceneBuilder.Width, StoreSceneBuilder.Depth); // 1 m tiles
            Wall = Lit("Wall", "#e7e9f0", 0.1f);
            Ceiling = Lit("Ceiling", "#5a6270", 0.1f);
            Shelf = Lit("Shelf", "#7f93b8", 0.3f);
            ShelfBoard = Lit("ShelfBoard", "#d7dbe3", 0.4f);
            Wood = Lit("Wood", "#b98352", 0.35f);
            Dark = Lit("Dark", "#1a1f2e", 0.4f);
            Metal = Lit("Metal", "#8a94a6", 0.6f, 0.6f);
            Glass = Transparent(Lit("Glass", "#9fc8ff", 0.95f), 0.18f);
            Lamp = Unlit("Lamp", "#cfe2ff");
            Neon = Unlit("Neon", "#b8329a");
            Part = Lit("Part", "#ffffff", 0.35f);
            Part.EnableKeyword("_EMISSION"); // a little light of its own, so parts stand out on the shelves
            Part.SetColor("_EmissionColor", new Color(0.02f, 0.02f, 0.02f));
            Glow = Unlit("Glow", "#ffffff");
        }

        static Material Lit(string name, string color, float smoothness, float metallic = 0)
        {
            var material = LoadOrCreate(name, "Universal Render Pipeline/Lit");
            material.color = PartCatalog.ParseColor(color);
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metallic);
            return material;
        }

        // Unlit = always the same brightness, whatever the lights do. Good for lamps, and very cheap.
        static Material Unlit(string name, string color)
        {
            var material = LoadOrCreate(name, "Universal Render Pipeline/Unlit");
            material.color = PartCatalog.ParseColor(color);
            return material;
        }

        // The same switches the Inspector flips when you set Surface Type to Transparent.
        static Material Transparent(Material material, float alpha)
        {
            var color = material.color;
            color.a = alpha;
            material.color = color;
            material.SetFloat("_Surface", 1);
            material.SetFloat("_SrcBlend", (float)BlendMode.One);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            material.renderQueue = (int)RenderQueue.Transparent;
            return material;
        }

        // Reusing the existing file keeps its ID, so everything that points to it stays connected.
        static Material LoadOrCreate(string name, string shaderName)
        {
            string path = $"{Folder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material != null) return material;
            material = new Material(Shader.Find(shaderName));
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        // One white floor tile with a darker joint around it.
        static Texture2D TileTexture()
        {
            string path = $"{Folder}/FloorTile.png";
            if (!File.Exists(path))
            {
                const int size = 128;
                var tile = new Texture2D(size, size, TextureFormat.RGB24, false);
                for (int y = 0; y < size; y++)
                    for (int x = 0; x < size; x++)
                    {
                        bool joint = x < 2 || y < 2;
                        tile.SetPixel(x, y, joint ? new Color(0.62f, 0.64f, 0.68f) : Color.white);
                    }
                File.WriteAllBytes(path, tile.EncodeToPNG());
                Object.DestroyImmediate(tile);
                AssetDatabase.ImportAsset(path);
                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.anisoLevel = 8; // keeps the lines sharp when you look along the floor
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
        }
    }
}
