using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The big mall uses the same surfaces in many colors: one shelf color per kind of shop, for example.
    public partial class StoreMaterials
    {
        readonly Dictionary<string, Material> tinted = new();

        /// <summary>The surface for one kind of box from mall.json, in the color it asks for.</summary>
        public Material ForMall(string kind, string color)
        {
            bool plain = color == "#ffffff";
            return kind switch
            {
                "glass" => Glass,
                "light" => Tint("Light", Lamp, color),
                "neon" => Tint("Neon", RobotCalm, color, 2.2f), // brighter than white, so it glows
                "water" => Tint("Water", Puddle, color),
                "shelf" => Tint("Shelf", ShelfBoard, color),
                "dark" => Tint("Dark", Dark, color),
                "metal" => plain ? Metal : Tint("Metal", PlasticGrey, color),
                "wood" => color == "#7b5630" || color == "#8a5a34" ? WoodDark : color == "#a9743f" ? WoodLight : Wood,
                "container" => Tint("Container", Shutter, Brighter(color)),
                "cushion" => Tint("Cushion", Fabric, color),
                "plant" => Leaves,
                "concrete" => Tint("Concrete", Wall, plain ? "#8f96a3" : color),
                "floor" => MallFloor,
                "tile" => Tint("Tile", Floor, Brighter(color)),
                _ => Tint("Paint", Wall, color)
            };
        }

        // Pictures darken a color, so dark ones get some extra light.
        static string Brighter(string color)
        {
            Color.RGBToHSV(PartCatalog.ParseColor(color), out float h, out float s, out float v);
            return "#" + ColorUtility.ToHtmlStringRGB(Color.HSVToRGB(h, s * 0.8f, Mathf.Clamp01(v * 1.5f + 0.1f)));
        }

        /// <summary>For models that get all their colors from one picture.</summary>
        public Material ForKit(string picture)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>($"Assets/ThirdParty/{picture}.png");
            var material = Lit("Mall/Kit " + Path.GetFileName(picture), "#ffffff", 0.45f);
            material.mainTexture = texture;
            if (picture.StartsWith("Arcade"))
            {
                // Arcade machines shine a little by themselves, so you find them in the dark.
                material.EnableKeyword("_EMISSION");
                material.SetTexture("_EmissionMap", texture);
                material.SetColor("_EmissionColor", Color.white * 0.45f);
            }
            return material;
        }

        /// <summary>For the animated robots. The emission is black: it only lights up when you hit the robot.</summary>
        public Material ForRobot(string name)
        {
            Directory.CreateDirectory(Folder + "/Mall");
            var material = Lit("Mall/Robot " + name, "#ffffff", 0.5f, 0.25f);
            material.mainTexture = AssetDatabase.LoadAssetAtPath<Texture2D>($"{RobotImporter.Folder}{name}_Texture.png");
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", Color.black);
            return material;
        }

        /// <summary>Dark steel. The pictures came with the model.</summary>
        public Material ForTerminator()
        {
            Directory.CreateDirectory(Folder + "/Mall");
            Texture2D Load(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(CyborgImporter.TerminatorFolder + file);
            var material = Lit("Mall/Terminator", "#ffffff", 0.62f, 0.55f);
            SetPictures(material, Load("Terminator_Color.tga"), Load("Terminator_Normal.png"), null);
            material.color = new Color(2.3f, 2.4f, 2.6f); // the picture is very dark
            material.EnableKeyword("_EMISSION");
            material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            material.SetColor("_EmissionColor", Color.black);
            return material;
        }

        /// <summary>Skin, hair and eyes of your own character: NAME_Color and NAME_Normal.</summary>
        public Material ForCyborg(string name, float smoothness, string tint = "#ffffff")
        {
            var material = Lit("Mall/Cyborg " + name, tint, smoothness);
            Texture2D Load(string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>($"{CyborgImporter.Folder}{name}_{kind}.png");
            SetPictures(material, Load("Color"), Load("Normal"), null);
            material.SetFloat("_Cull", 0); // hair is as thin as paper, so both sides are drawn
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>Clothes and metal of your own character, with one of our textures.</summary>
        public Material ForCyborg(string name, string texture, float size, string tint, float smoothness, float metallic = 0)
        {
            var material = Lit("Mall/Cyborg " + name, tint, smoothness, metallic);
            Surface(material, texture, size, size, tint);
            material.SetFloat("_Cull", 0); // you can look into a sleeve
            EditorUtility.SetDirty(material);
            return material;
        }

        /// <summary>For models without a picture: every material of theirs is one plain color.</summary>
        public Material ForKitColor(Material original)
        {
            var color = original.HasProperty("_BaseColor") ? original.GetColor("_BaseColor") : Color.grey;
            string name = original.name.Replace('.', ' ');
            return Lit("Mall/Kit " + name, "#" + ColorUtility.ToHtmlStringRGB(color), 0.4f);
        }

        // A copy of a material with another color. It is a file too, so the scene can point to it.
        Material Tint(string name, Material original, string color, float light = 1)
        {
            string key = $"{name} {color.TrimStart('#')}";
            if (tinted.TryGetValue(key, out var done)) return done;
            Directory.CreateDirectory(Folder + "/Mall");
            var material = LoadOrCreate("Mall/" + key, original.shader.name);
            material.CopyPropertiesFromMaterial(original);
            material.renderQueue = original.renderQueue;
            var wanted = PartCatalog.ParseColor(color);
            wanted *= light;
            wanted.a = original.color.a;
            material.color = wanted;
            EditorUtility.SetDirty(material);
            return tinted[key] = material;
        }
    }
}
