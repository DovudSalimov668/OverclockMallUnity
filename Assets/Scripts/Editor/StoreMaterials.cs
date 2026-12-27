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
    public partial class StoreMaterials
    {
        const string Folder = "Assets/Materials";
        public const string Textures = "Assets/ThirdParty/ambientCG";

        // Without this mark, Unity 6.7 switches the glow of a material off when you press Play.
        const MaterialGlobalIlluminationFlags Glows = MaterialGlobalIlluminationFlags.RealtimeDirectEmission;

        public readonly Material Floor, Wall, Ceiling, MallFloor, Shelf, ShelfBoard, PriceTags, Drawer, Dark, Metal, Shutter,
            Wood, WoodLight, WoodDark, Cardboard, Fabric, Plastic, PlasticGrey, PlasticDark, Leaves,
            Glass, Lamp, Neon, Screen, ScreenShow, Glow, Part, Shot, Smoke, Puddle, RobotCalm, RobotAngry, Warning, Products, Soap, Light, Afterimage;

        public StoreMaterials()
        {
            Directory.CreateDirectory(Folder);

            // Colors from generateMall.ts, tint and neon of the "pc" store from storeZones.json.
            // Surface() then adds pictures. Its numbers say how many meters one picture covers.
            Floor = Lit("Floor", "#aeb6c6", 0.55f);
            if (!Surface(Floor, "Floor", 4, 4, "#c8cedb")) Floor.mainTexture = TileTexture();
            Wall = Lit("Wall", "#e7e9f0", 0.1f);
            Surface(Wall, "Wall", 3, 1.5f, "#e7e9f0");
            Ceiling = Lit("Ceiling", "#5a6270", 0.1f);
            Surface(Ceiling, "Ceiling", 3.6f, 3.6f, "#98a1b0");
            MallFloor = Lit("MallFloor", "#1a1f2e", 0.4f);
            Surface(MallFloor, "MallTiles", 5, 5, "#9aa3b5");

            // Painted metal: the picture only has the bumps of the paint, the color is ours.
            Shelf = Lit("Shelf", "#7f93b8", 0.3f);
            Surface(Shelf, "Powder", 0.8f, 0.8f);
            Picture(Shelf, StorePictures.Pegboard(), 0.8f, 0.8f);
            PriceTags = Picture(Lit("PriceTags", "#ffffff", 0.6f), StorePictures.PriceTags(), 0.64f, 0.04f);
            ShelfBoard = Lit("ShelfBoard", "#d7dbe3", 0.4f);
            Surface(ShelfBoard, "Powder", 0.4f, 0.4f);
            Drawer = Picture(Lit("Drawer", "#ffffff", 0.45f, 0.3f), StorePictures.Drawer(), 0.6f, 0.29f);
            Dark = Lit("Dark", "#1a1f2e", 0.4f);
            Surface(Dark, "Powder", 0.4f, 0.4f);
            Metal = Lit("Metal", "#8a94a6", 0.6f, 0.6f);
            Surface(Metal, "Metal", 1, 1, "#d5dcea");
            Shutter = Lit("Shutter", "#8a94a6", 0.6f, 0.6f);
            Surface(Shutter, "Shutter", 2, 1, "#d5dcea");

            Wood = Lit("Wood", "#b98352", 0.35f);
            Surface(Wood, "Wood", 1.2f, 1.2f, "#ffffff");
            WoodLight = Lit("WoodLight", "#b98352", 0.35f);
            Surface(WoodLight, "WoodLight", 1, 1, "#ffffff");
            WoodDark = Lit("WoodDark", "#8a5c38", 0.3f);
            Surface(WoodDark, "WoodDark", 0.8f, 0.8f, "#ffffff");
            Cardboard = Lit("Cardboard", "#c89b66", 0.1f);
            Surface(Cardboard, "Cardboard", 0.6f, 0.6f, "#ffffff");
            Fabric = Lit("Fabric", "#3f5a94", 0.05f);
            Surface(Fabric, "Fabric", 0.3f, 0.3f, "#6f92e0");
            Plastic = Lit("Plastic", "#c3cad6", 0.5f);
            Surface(Plastic, "Plastic", 0.3f, 0.3f);
            PlasticGrey = Lit("PlasticGrey", "#6d7788", 0.45f);
            Surface(PlasticGrey, "Plastic", 0.3f, 0.3f);
            PlasticDark = Lit("PlasticDark", "#262c3c", 0.5f);
            Surface(PlasticDark, "Plastic", 0.3f, 0.3f);
            Leaves = Picture(Lit("Leaves", "#86ad8c", 0.3f), StorePictures.Leaves(), 0.25f, 0.25f);

            Glass = Transparent(Lit("Glass", "#9fc8ff", 0.95f), 0.18f);
            Lamp = Picture(Unlit("Lamp", "#dbe9ff"), StorePictures.Lamp(), 1.6f, 0.5f);
            Neon = Picture(Unlit("Neon", "#d83cb4"), StorePictures.Rings(), 0.4f, 0.4f);
            Screen = Unlit("Screen", "#ffffff");
            Screen.mainTexture = StorePictures.Desktop();
            ScreenShow = Unlit("ScreenShow", "#ffffff");
            ScreenShow.mainTexture = StorePictures.Show();
            Glow = Unlit("Glow", "#ffffff");
            // Brighter than white, so the camera's glow effect catches them.
            Shot = LoadOrCreate("Shot", "Universal Render Pipeline/Particles/Unlit");
            Shot.color = new Color(2.2f, 2.2f, 2.2f);
            // Covers what is behind it only a little and is brighter than white, so it glows.
            Light = Transparent(LoadOrCreate("Light", "Universal Render Pipeline/Particles/Unlit"), 1);
            Light.SetFloat("_Cull", (float)CullMode.Off);
            Light.SetTexture("_BaseMap", AssetDatabase.LoadAssetAtPath<Texture2D>(AssetDatabase.GetAssetPath(UiPictures.Shine)));
            Light.color = new Color(2.1f, 2.1f, 2.1f);
            Afterimage = LoadOrCreate("Afterimage", "Overclock Mall/Afterimage");
            Smoke = Transparent(LoadOrCreate("Smoke", "Universal Render Pipeline/Particles/Unlit"), 1);
            Smoke.mainTexture = StorePictures.Puff();
            // The edge of the picture fades out. This is the plain way to do that, without the
            // extra brightness that glass has.
            Smoke.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            Smoke.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            Puddle = Transparent(Lit("Puddle", "#3fe06a", 0.95f), 0.55f);
            Soap = Transparent(Lit("Soap", "#cfe8ff", 0.98f), 0.6f);
            RobotCalm = Unlit("RobotCalm", "#3fe0ff");
            RobotAngry = Unlit("RobotAngry", "#ff3b3b");
            RobotAngry.color *= 2;
            Warning = Lit("Warning", "#ffc93c", 0.3f);
            Products = LoadOrCreate("Products", "Universal Render Pipeline/Particles/Lit");
            Products.mainTexture = StorePictures.Products();
            Products.color = Color.white;
            Products.SetFloat("_Smoothness", 0.35f);
            Part = LoadOrCreate("Part", "Overclock Mall/Item"); // Assets/Shaders/Item.shader
            Part.SetTexture("_Colors", ItemPictures.Colors());
            Part.SetTexture("_Bumps", ItemPictures.Bumps());
            Part.SetTexture("_Masks", ItemPictures.Mask());
            Part.SetFloat("_Glow", 2);
            // A little light of its own, so parts stand out on the shelves.
            Part.SetColor("_EmissionColor", new Color(0.02f, 0.02f, 0.02f));
        }

        // Up to three pictures: the color, the bumps, and a mask that says where the surface is
        // metal and how smooth it is. Returns false if there is no color picture: then the
        // material keeps its own color. "tint" replaces that color when there is one.
        static bool Surface(Material material, string name, float width, float height, string tint = null)
        {
            // Names with a small first letter are the surfaces from Poly Haven.
            string folder = char.IsLower(name[0]) ? PropImporter.Surfaces : Textures;
            Texture2D Load(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{folder}/{name}_{file}");
            Texture2D color = Load("Color.jpg"), bumps = Load("Normal.jpg"), mask = Load("Mask.png");

            material.mainTextureScale = bumps != null ? new Vector2(1 / width, 1 / height) : Vector2.one;
            SetPictures(material, color, bumps, mask);
            if (color != null && tint != null) material.color = PartCatalog.ParseColor(tint);
            return color != null;
        }

        internal static void SetPictures(Material material, Texture2D color, Texture2D bumps, Texture2D mask)
        {
            material.mainTexture = color;
            material.SetTexture("_BumpMap", bumps);
            SetKeyword(material, "_NORMALMAP", bumps != null);
            material.SetTexture("_MetallicGlossMap", mask);
            SetKeyword(material, "_METALLICSPECGLOSSMAP", mask != null);
            if (mask != null) material.SetFloat("_Smoothness", 1); // the mask decides now
        }

        // One of our own pictures. Its middle lies in the middle of the box.
        static Material Picture(Material material, Texture2D picture, float width, float height)
        {
            material.mainTexture = picture;
            material.mainTextureScale = new Vector2(1 / width, 1 / height);
            material.mainTextureOffset = Vector2.one / 2;
            return material;
        }

        // A keyword switches a part of the shader on. Without it, Unity ignores the picture.
        static void SetKeyword(Material material, string keyword, bool on)
        {
            if (on) material.EnableKeyword(keyword);
            else material.DisableKeyword(keyword);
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
            if (material != null)
            {
                if (material.shader.name != shaderName) material.shader = Shader.Find(shaderName);
                return material;
            }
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
