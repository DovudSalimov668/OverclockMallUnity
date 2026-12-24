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

        /// <summary>Shiny paint. The wheels and the number plates have pictures of their own.</summary>
        public Material ForCar(string picture, string original)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            string file = original.StartsWith("Wheel") ? "Cars/UazWheel" : original.StartsWith("Pixelly") || original.StartsWith("License") ? "Cars/UazPalette" : picture;
            bool isRusty = picture.EndsWith("Rust");
            var material = Lit("Mall/" + file.Replace('/', ' '), "#ffffff", isRusty ? 0.15f : file == picture ? 0.78f : 0.4f);
            material.mainTexture = Find<Texture2D>($"Assets/ThirdParty/{file}.png");
            material.SetFloat("_Metallic", isRusty ? 0 : 0.25f);
            return material;
        }

        /// <summary>The kit with the small robots. "MI_Enemies_Large" finds Enemies_Large_Color and so on.</summary>
        public Material ForSciFi(string original)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            string set = original.Split('.')[0].Replace("MI_", ""), start = RobotImporter.Folder + "SciFi/" + set;
            var material = Lit("Mall/SciFi " + set, "#ffffff", 0.5f);
            SetPictures(material, Find<Texture2D>(start + "_Color.jpg"), Find<Texture2D>(start + "_Normal.jpg"), Find<Texture2D>(start + "_Mask.png"));
            Shine(material, Find<Texture2D>(start + "_Glow.jpg"), 3);
            return material;
        }

        /// <summary>The armor and the weapon of the boss. Their lights are bright, so you see it from far away.</summary>
        public Material ForWarden(string piece)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            string start = CyborgImporter.BossFolder + piece;
            var material = Lit("Mall/Warden " + piece, "#ffffff", 0.5f, 0.4f);
            SetPictures(material, Find<Texture2D>(start + "_Color.jpg"), Find<Texture2D>(start + "_Normal.jpg"), Find<Texture2D>(start + "_Mask.png"));
            material.color = new Color(1.7f, 1.7f, 1.8f); // the pictures are very dark
            Shine(material, Find<Texture2D>(start + "_Glow.jpg"), 4);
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
            material.globalIlluminationFlags = glow != null ? Glows : MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }
    }
}
