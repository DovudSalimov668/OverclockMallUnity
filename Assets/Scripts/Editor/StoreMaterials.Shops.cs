using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Every kind of shop has its own floor and walls, and the basement is made of real concrete.
    public partial class StoreMaterials
    {
        /// <summary>A surface with one of the pictures from ambientCG. "width" is how many meters one picture covers.</summary>
        Material Covered(string name, string picture, float width, float height, string tint, float shine = 1)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            var material = Lit("Mall/" + name, tint, 0.3f);
            Surface(material, picture, width, height, tint);
            if (material.GetTexture("_MetallicGlossMap") != null) material.SetFloat("_Smoothness", shine);
            Detail(material);
            EditorUtility.SetDirty(material);
            return material;
        }

        static Texture2D Bumps(string picture) => AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/ThirdParty/ambientCG/{picture}_Normal.jpg");

        // Fine grain that you see from close by, where the large picture gets blurry.
        static void Detail(Material material)
        {
            var bumps = Bumps("Powder");
            if (bumps == null) return;
            material.SetTexture("_DetailNormalMap", bumps);
            material.SetTextureScale("_DetailAlbedoMap", Vector2.one / 0.4f);
            material.SetFloat("_DetailNormalMapScale", 0.45f);
            material.EnableKeyword("_DETAIL_MULX2");
        }

        // Only bumps, for things with a single color.
        static void Grain(Material material, string picture, float meters, float strength)
        {
            var bumps = Bumps(picture);
            if (bumps == null) return;
            material.SetTexture("_BumpMap", bumps);
            material.SetFloat("_BumpScale", strength);
            material.mainTextureScale = Vector2.one / meters;
            material.EnableKeyword("_NORMALMAP");
            EditorUtility.SetDirty(material);
        }

        public Material ShopFloor(string zone) => zone switch
        {
            "pc" => Covered("Floor pc", "Carpet", 1.6f, 1.6f, "#3d5384", 0.4f),
            "arcade" => Covered("Floor arcade", "Carpet", 1.6f, 1.6f, "#68429c", 0.4f),
            "audio" => Covered("Floor audio", "Planks", 2.4f, 2.4f, "#d8c4b4", 0.8f),
            "solar" => Covered("Floor solar", "Parquet", 2.4f, 2.4f, "#e6e2d6", 0.8f),
            "repair" => Covered("Floor repair", "ConcreteSmooth", 5, 2.5f, "#8f8a84", 0.8f),
            "drones" => Covered("Floor drones", "ConcreteSmooth", 5, 2.5f, "#7f8ea3", 0.9f),
            "mobile" => Covered("Floor mobile", "TilesWhite", 2.4f, 2.4f, "#c4ccd8", 0.85f),
            "appliances" => Covered("Floor appliances", "TilesWhite", 2.4f, 2.4f, "#9aa6ae", 0.8f),
            "supermarket" => Covered("Floor supermarket", "TilesWhite", 1.6f, 1.6f, "#b9cbbd", 0.8f),
            _ => Covered("Floor food", "Parquet", 2.4f, 2.4f, "#c79d7a", 0.85f)
        };

        public Material ShopWall(string zone) => zone switch
        {
            "pc" => Covered("Wall pc", "ConcreteSmooth", 4, 2, "#6f7f9f", 0.6f),
            "arcade" => Covered("Wall arcade", "Plaster", 4, 2, "#6d4a94", 0.5f),
            "audio" => Covered("Wall audio", "Planks", 2.4f, 2.4f, "#ffffff", 0.6f),
            "solar" => Covered("Wall solar", "Bricks", 2.4f, 1.2f, "#f3efe6", 0.6f),
            "repair" => Covered("Wall repair", "Bricks", 2.4f, 1.2f, "#c9b8ac", 0.6f),
            "drones" => Covered("Wall drones", "Corrugated", 2.2f, 2.2f, "#c9d0d8", 0.6f),
            "mobile" => Covered("Wall mobile", "Plaster", 4, 2, "#dfe6f2", 0.6f),
            "appliances" => Covered("Wall appliances", "Plaster", 4, 2, "#cfd8d6", 0.6f),
            "supermarket" => Covered("Wall supermarket", "TilesWhite", 1.6f, 1.6f, "#dfeee4", 0.75f),
            _ => Covered("Wall food", "Bricks", 2.4f, 1.2f, "#ffffff", 0.6f)
        };

        public Material BasementFloor => Covered("Basement floor", "ConcreteSmooth", 6, 3, "#b4b9c0", 0.85f);
        public Material BasementWall => Covered("Basement wall", "ConcreteOld", 3.2f, 3.2f, "#ffffff", 0.6f);
        public Material Asphalt
        {
            get
            {
                var asphalt = Covered("Asphalt", "Asphalt", 3, 3, "#ffffff", 0.7f);
                asphalt.color = Color.white * 2.4f; // the picture is almost black
                return asphalt;
            }
        }

        /// <summary>A screen with a picture of our own game.</summary>
        public Material GameScreen(int number)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            var material = Unlit("Mall/Game screen " + number, "#ffffff");
            var picture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/Textures/Game{number}.jpg");
            material.mainTexture = picture != null ? picture : StorePictures.Show();
            material.color = Color.white * 1.3f;
            return material;
        }

        public Material PoolTiles => Covered("Pool tiles", "TilesBlue", 0.8f, 0.8f, "#ffffff", 0.9f);
    }
}
