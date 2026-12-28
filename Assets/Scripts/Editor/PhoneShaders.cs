using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Unity only builds the kinds of a shader that some material uses. The game changes to "Simple Lit" while it runs,
    /// so here is one material for every kind it needs. See SimpleMaterials.
    /// </summary>
    public static class PhoneShaders
    {
        // Unity works out the keywords of a material from these numbers whenever it imports the file.
        static readonly (string number, string word)[][] Surfaces =
        {
            new (string, string)[0], new[] { ("_AlphaClip", "_ALPHATEST_ON") }, new[] { ("_Surface", "_SURFACE_TYPE_TRANSPARENT") },
            new[] { ("_Surface", "_SURFACE_TYPE_TRANSPARENT"), ("_BlendModePreserveSpecular", "_ALPHAPREMULTIPLY_ON") }
        };

        [MenuItem("Overclock Mall/Phone: make the simple shaders")]
        public static void Make()
        {
            const string folder = "Assets/Resources/" + SimpleMaterials.Folder;
            if (!AssetDatabase.IsValidFolder(folder)) AssetDatabase.CreateFolder("Assets/Resources", SimpleMaterials.Folder);
            for (int i = 0; i < Surfaces.Length * 2; i++)
            {
                string file = $"{folder}/Simple {i}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(file);
                if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Universal Render Pipeline/Simple Lit")), file);
                material.SetFloat("_BlendModePreserveSpecular", 0);
                foreach (var (number, word) in Surfaces[i / 2])
                {
                    material.SetFloat(number, 1);
                    material.EnableKeyword(word);
                }
                if (i % 2 == 1)
                {
                    material.EnableKeyword("_EMISSION");
                    material.SetColor("_EmissionColor", Color.white);
                    material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
                }
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
