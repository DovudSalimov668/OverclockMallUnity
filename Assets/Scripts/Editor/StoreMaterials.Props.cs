using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Materials for the realistic props and for the bunker. Both came with pictures for every surface.
    public partial class StoreMaterials
    {
        const string Bunker = "Assets/ThirdParty/Bunker/T_";

        static T Find<T>(string path) where T : Object => AssetDatabase.LoadAssetAtPath<T>(path);

        /// <summary>A material of a Poly Haven model. The pictures carry the name of the material.</summary>
        public Material ForProp(string model, string original)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            string start = $"{PropImporter.Folder}{model}/{original.Split('.')[0]}";
            var color = Find<Texture2D>(start + "_Color.jpg");
            if (color == null)
            {
                // Glass, or a second part that shares the pictures of the whole model.
                if (original.Contains("glass")) return Glass;
                start = $"{PropImporter.Folder}{model}/{model}";
                color = Find<Texture2D>(start + "_Color.jpg");
            }
            else if (original.EndsWith("_glass")) return Glass;
            var material = Lit("Mall/Prop " + Path.GetFileName(start), "#ffffff", 0.4f);
            SetPictures(material, color, Find<Texture2D>(start + "_Normal.jpg"), Find<Texture2D>(start + "_Mask.png"));
            Shine(material, Find<Texture2D>(start + "_Glow.jpg"), 2);
            return material;
        }

        /// <summary>A material of the bunker pieces, or null for things we leave out, like stickers and fake light.</summary>
        public Material ForBunker(string original)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            if (original == "M_Glass") return Glass;
            if (original == "M_Black") return Dark;
            if (original == "M_Light") return Tint("Neon", RobotCalm, "#e6f1ff", 2.2f);
            if (original == "M_Decal_Screen") return Tint("Neon", RobotCalm, "#3dffa0", 0.8f);
            if (original.Contains("Decal") || original.Contains("LightFade")) return null;

            bool padded = original == "MI_PaddedWall";
            string set = padded ? "PaddedWall" : original.Substring(3, 7); // MI_Trim_01_Something -> Trim_01
            string tint = original.EndsWith("Dark") ? "#767d88" : original.EndsWith("Cables_Blue") ? "#4d78c4" : original.EndsWith("Cables") ? "#4a4f58" : "#ffffff";
            var material = Lit("Mall/Bunker " + original.Substring(3), tint, 0.5f);
            SetPictures(material, Find<Texture2D>($"{Bunker}{set}_BaseColor.png"), Find<Texture2D>($"{Bunker}{set}_Normal.png"), Find<Texture2D>($"{Bunker}{set}_Mask.png"));
            Shine(material, Find<Texture2D>(padded ? Bunker + "PaddingWall_Emissive.png" : $"{Bunker}{set}_Emissive.png"), 2.5f);
            return material;
        }

        static void Shine(Material material, Texture2D glow, float strength)
        {
            SetKeyword(material, "_EMISSION", glow != null);
            material.SetTexture("_EmissionMap", glow);
            material.SetColor("_EmissionColor", glow != null ? Color.white * strength : Color.black);
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        }
    }
}
