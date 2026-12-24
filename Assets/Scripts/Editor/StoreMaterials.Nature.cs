using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Grass, forest ground, rock, snow and lava.
    public partial class StoreMaterials
    {
        public Material Meadow => Nature("Grass", 2.5f, "#dfe8c8", 1.25f, "#3f8f3a");
        public Material ForestGround => Nature("Forest", 4, "#a9c48a", 0.9f, "#3f8f3a");
        public Material Rock => Nature("Rock", 4, "#c9ada2", 1.3f, "#5f4c49");
        public Material Snow => Nature("Snow", 3, "#f1f8ff", 1.25f, "#f4fbff");

        /// <summary>It glows by itself, brighter than white, so the light spreads on the screen.</summary>
        public Material Lava
        {
            get
            {
                var material = Nature("Lava", 3, "#ffffff", 0.5f, "#ff5a1f");
                var glow = AssetDatabase.LoadAssetAtPath<Texture2D>(Textures + "/Lava_Glow.jpg");
                material.SetTexture("_EmissionMap", glow);
                material.SetColor("_EmissionColor", glow != null ? new Color(4, 6, 3) : new Color(2, 0.6f, 0.1f));
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = Glows;
                return material;
            }
        }

        // "plain" is the color without the downloaded picture. "light" makes a dark picture brighter.
        Material Nature(string picture, float meters, string tint, float light, string plain)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            var material = Lit("Mall/Nature " + picture, plain, 0.15f);
            if (Surface(material, picture, meters, meters, tint)) material.color = PartCatalog.ParseColor(tint) * light;
            EditorUtility.SetDirty(material);
            return material;
        }
    }
}
