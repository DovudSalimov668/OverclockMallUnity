using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The surfaces of the campus. The names on the left are the ones in the campus file.
    public partial class StoreMaterials
    {
        /// <summary>One surface of the campus. Its colors come from the mesh, so most of these are white.</summary>
        public Material ForCampus(string name) => name switch
        {
            "wall" => Campus(name, "Plaster", 4, 0.12f),
            "paint" or "white" => Campus(name, null, 1, 0.45f),
            "stone" => Campus(name, "ConcreteSmooth", 3, 0.5f, light: 1.5f),
            "wood" => Campus(name, "Parquet", 2.4f, 0.6f, light: 1.25f),
            "carpet" or "carpetU" => Campus(name, "Carpet", 1.6f, 0.05f, light: 1.6f),
            "metal" => Campus(name, "Metal", 1, 0.7f, 0.8f, light: 1.2f),
            "grass" => Campus(name, "Grass", 2.5f, 0.1f, tint: "#dfe8c8", light: 1.35f),
            "asphalt" => Campus(name, "Asphalt", 4, 0.25f, light: 2.2f),
            "dark" => Campus(name, null, 1, 0.1f, tint: "#262424"),
            "glow" => Lamplit(Campus(name, null, 1, 0), null, 2.2f),

            "perf" => TwoSided(Campus(name, "perf", 1.5f, 0.5f)),
            "panel" => Campus(name, "panel", 3.3f, 0.6f),
            "roof" => Campus(name, "roof", 4, 0.05f),
            "slats" => Campus(name, "slats", 1.6f, 0.5f),
            "terrazzo" => Campus(name, "terrazzo", 2.4f, 0.82f),
            "steel" => Campus(name, "steel", 1.6f, 0.5f, 0.3f),
            "city" => Campus(name, "city", 26, 0.1f),
            "pave" => Campus(name, "pave", 1.6f, 0.2f),
            "walk" => Campus(name, "walk", 2, 0.15f),
            "rubber" => Campus(name, "rubber", 0.9f, 0.05f),
            "ceil" => Lamplit(Campus(name, "ceil", 2.4f, 0.05f), "ceilE", 0.9f),
            "gallery" => Lamplit(Campus(name, "gallery", 3, 0.2f), "galleryE", 0.9f),
            "courtIn" => TwoSided(Campus(name, "courtIn", 1, 0.75f)),
            "courtOut" => TwoSided(Campus(name, "courtOut", 1, 0.15f)),
            "sign" => Campus(name, "signs", 1, 0.5f),
            "pic" => Lamplit(Campus(name, "pic", 1, 0.6f), "pic", 0.55f),
            "mesh" => Holes(Campus(name, "mesh", 0.24f, 0.2f), 0.35f, 0),
            "flags" => Holes(Campus(name, "flags", 1, 0.2f), 0, 0),
            "leaf" => Holes(Campus(name, "leaf", 1, 0.1f), 0.4f, 0.012f),
            "thing" => Campus(name, null, 1, 0.45f), // furniture

            "glassIn" => Pane(name, "#cfe4ee", 0.1f, 0),
            "glassOut" => Pane(name, "#2a72b4", 0.8f, 0.55f),
            "glassOut2" => Pane(name, "#3f8fcb", 0.5f, 0.4f),
            "domeOut" => Pane(name, "#4fa3dc", 0.55f, 0.4f),
            "water" => CampusWater(),
            _ => Campus("paint", null, 1, 0.45f)
        };

        static Texture2D CampusPicture(string name)
        {
            foreach (string end in new[] { ".jpg", ".png" })
                if (AssetDatabase.LoadAssetAtPath<Texture2D>(CampusImporter.Folder + name + end) is { } picture) return picture;
            return null;
        }

        // A picture that starts with a capital letter is one of the photos from ambientCG.
        static Material Campus(string name, string picture, float meters, float smoothness, float metal = 0, string tint = "#ffffff", float light = 1)
        {
            Directory.CreateDirectory(Folder + "/Campus");
            var material = LoadOrCreate("Campus/" + name, "Overclock Mall/Campus");
            bool isPhoto = picture != null && char.IsUpper(picture[0]);
            Texture2D color = picture == null ? null : isPhoto ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}/{picture}_Color.jpg") : CampusPicture(picture);
            Texture2D bumps = picture == null ? null : isPhoto ? AssetDatabase.LoadAssetAtPath<Texture2D>($"{Textures}/{picture}_Normal.jpg") : CampusPicture(picture + "N");
            material.SetTexture("_BaseMap", color);
            material.SetTexture("_BumpMap", bumps);
            material.SetTextureScale("_BaseMap", Vector2.one / meters);
            material.SetColor("_BaseColor", PartCatalog.ParseColor(tint) * (color != null ? light : 1));
            material.SetFloat("_Smoothness", smoothness);
            material.SetFloat("_Metallic", metal);
            material.SetFloat("_BumpScale", isPhoto ? 0.7f : 1);
            material.enableInstancing = true;
            EditorUtility.SetDirty(material);
            return material;
        }

        static Material Lamplit(Material material, string where, float strength)
        {
            material.SetTexture("_EmissionMap", where == null ? null : CampusPicture(where));
            material.SetColor("_EmissionColor", Color.white * strength);
            material.globalIlluminationFlags = Glows;
            return material;
        }

        static Material TwoSided(Material material)
        {
            material.SetFloat("_Cull", 0);
            return material;
        }

        static Material Holes(Material material, float cutoff, float sway)
        {
            material.SetFloat("_Cutoff", cutoff);
            material.SetFloat("_Sway", sway);
            return TwoSided(material);
        }

        static Material Pane(string name, string color, float alpha, float metal)
        {
            Directory.CreateDirectory(Folder + "/Campus");
            var glass = Transparent(Lit("Campus/" + name, color, 0.95f, metal), alpha);
            glass.enableInstancing = true;
            EditorUtility.SetDirty(glass);
            return glass;
        }

        static Material CampusWater()
        {
            var water = Pane("water", "#3f9fc4", 0.86f, 0.1f);
            water.SetTexture("_BumpMap", CampusPicture("waterN"));
            water.SetFloat("_BumpScale", 0.5f);
            water.mainTextureScale = Vector2.one / 2.4f;
            water.EnableKeyword("_NORMALMAP");
            return water;
        }
    }
}
