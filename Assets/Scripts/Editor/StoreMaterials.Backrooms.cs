using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Walls, floors and glowing things for the Backrooms.
    public partial class StoreMaterials
    {
        /// <summary>A surface with one of our textures. "size" says how many meters one picture covers.</summary>
        public Material ForLevel(string name, string texture, float size, string tint, float smoothness = 0.2f)
        {
            Directory.CreateDirectory(Folder + "/Backrooms");
            var material = Lit("Backrooms/" + name, tint, smoothness);
            Surface(material, texture, size, size, tint);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Puts a photo on a material that lies somewhere else. False if there is no such photo.</summary>
        public static bool Cover(Material material, string texture, float size) => Surface(material, texture, size, size);

        /// <summary>The same with a picture that we draw ourselves.</summary>
        public Material ForLevel(string name, Texture2D picture, float width, float height, string tint)
        {
            Directory.CreateDirectory(Folder + "/Backrooms");
            var material = Lit("Backrooms/" + name, tint, 0.1f);
            material.mainTexture = picture;
            material.mainTextureScale = new Vector2(1 / width, 1 / height);
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>The skin of a downloaded monster: NAME_Color, NAME_Normal, NAME_Orm.</summary>
        public Material Horror(string file, float smoothness, string tint = "#ffffff")
        {
            Directory.CreateDirectory(Folder + "/Backrooms");
            var material = Lit("Backrooms/" + Path.GetFileName(file), tint, smoothness);
            Texture2D Load(string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{HorrorImporter.Folder}{file}_{kind}.png");
            SetPictures(material, Load("Color"), Load("Normal"), null);
            EditorUtility.SetDirty(material);
            return material;
        }

        public Material Glowing(string name, string color, float light)
        {
            Directory.CreateDirectory(Folder + "/Backrooms");
            var material = Unlit("Backrooms/" + name, color);
            material.color *= light;
            EditorUtility.SetDirty(material);
            return material;
        }

        public Material LevelWater()
        {
            Directory.CreateDirectory(Folder + "/Backrooms");
            return Transparent(Lit("Backrooms/Water", "#4fd8d0", 0.97f), 0.35f);
        }

        public Material Tape()
        {
            Directory.CreateDirectory(Folder + "/Backrooms");
            return LoadOrCreate("Backrooms/Tape", "Overclock Mall/Vhs");
        }
    }
}
