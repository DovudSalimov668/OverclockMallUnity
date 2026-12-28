using System.IO;
using OverclockMall.Backrooms;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Makes one material for every photo in the list LevelSurfaces.All.</summary>
    public static class LevelSurfaceMaker
    {
        const string Folder = "Assets/Resources/" + LevelSurfaces.Folder;

        [MenuItem("Overclock Mall/Make Level Surfaces")]
        public static void Make()
        {
            Directory.CreateDirectory(Folder);
            foreach (var surface in LevelSurfaces.All)
            {
                string path = $"{Folder}{surface.name}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Universal Render Pipeline/Lit")), path);
                material.color = Color.white;
                material.SetFloat("_Smoothness", surface.shine);
                if (!StoreMaterials.Cover(material, surface.name, surface.size)) Debug.LogError($"There is no picture for the surface {surface.name}");
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
