using System.IO;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Paint, glass and leather of the realistic cars. All pictures come with the downloaded models.
    public partial class StoreMaterials
    {
        static Texture2D CarPicture(string file) => AssetDatabase.LoadAssetAtPath<Texture2D>(RealCarImporter.Folder + file);

        /// <summary>A car with one set of pictures: color, bumps and shine.</summary>
        public Material ForRealCar(string name)
        {
            Directory.CreateDirectory(Folder + "/Cars");
            var material = Lit("Cars/" + name, "#ffffff", 1);
            SetPictures(material, CarPicture(name + "/diffuse.jpg"), CarPicture(name + "/normal.jpg"), CarPicture(name + "/mask.png"));
            material.SetTexture("_OcclusionMap", CarPicture(name + "/mask.png"));
            return material;
        }

        /// <summary>One of the 29 materials of the concept car. "id" is its name in the model, like "m11".</summary>
        public Material ForConcept(string id)
        {
            Directory.CreateDirectory(Folder + "/Cars");
            var info = JArray.Parse(File.ReadAllText(RealCarImporter.Folder + "Concept/materials.json")).First(m => (string)m["id"] == id);
            Texture2D Load(string kind) => info[kind] == null ? null : CarPicture($"Concept/image{info[kind]["image"]}.png");
            var material = Lit("Cars/Concept " + id, "#ffffff", 1 - (float)info["rough"], (float)info["metal"]);
            SetPictures(material, Load("base"), Load("normal"), null);
            if (info["color"] is JArray c) material.color = new Color((float)c[0], (float)c[1], (float)c[2]).gamma;
            var scale = (info["base"] ?? info["normal"])?["scale"] as JArray;
            material.mainTextureScale = scale != null ? new Vector2((float)scale[0], (float)scale[1]) : Vector2.one;
            if (info["emissive"] is JArray e)
            {
                material.EnableKeyword("_EMISSION");
                material.globalIlluminationFlags = Glows;
                material.SetTexture("_EmissionMap", Load("emissiveMap"));
                material.SetColor("_EmissionColor", new Color((float)e[0], (float)e[1], (float)e[2]));
            }
            return info["glass"] != null ? Transparent(material, 0.22f) : material;
        }
    }
}
