using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    public partial class StoreMaterials
    {
        /// <summary>One piece of a person, like "m005_head". Its pictures lie next to the model.</summary>
        public Material ForPerson(string folder, string piece)
        {
            Directory.CreateDirectory(Folder + "/People");
            var files = Directory.GetFiles(folder, piece + "_*").Where(f => !f.EndsWith(".meta")).ToArray();
            Texture2D Load(string what)
            {
                string file = files.FirstOrDefault(f => f.Contains(what));
                return file == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(file.Replace('\\', '/'));
            }
            bool isHair = piece.EndsWith("opacity");
            var material = Lit("People/" + piece, "#ffffff", isHair ? 0.15f : piece.EndsWith("head") ? 0.35f : 0.25f);
            SetPictures(material, Load("_color"), Load("_normal"), null);
            material.EnableKeyword("_EMISSION"); // they light up when you hit them
            material.globalIlluminationFlags = Glows;
            material.SetColor("_EmissionColor", Color.black);
            if (!isHair) return material;
            if (piece is "m111_opacity" or "m157_opacity") // no hair, but the window of a helmet
            {
                SetPictures(material, null, null, null);
                (material.color, material.renderQueue) = (new Color(0.3f, 0.33f, 0.36f), -1);
                material.SetFloat("_Smoothness", 0.95f);
                return Transparent(material, 0.3f);
            }
            // Hair and eyelashes are flat pictures with holes.
            material.SetFloat("_AlphaClip", 1);
            material.SetFloat("_Cutoff", 0.35f);
            material.SetFloat("_Cull", 0);
            material.EnableKeyword("_ALPHATEST_ON");
            material.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
            return material;
        }
    }
}
