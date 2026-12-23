using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    public static partial class StoreSceneBuilder
    {
        const string NearLayer = MallView.NearLayer;

        // Adds our layer to the project, like Edit > Project Settings > Tags and Layers.
        static void AddLayer(string name)
        {
            if (LayerMask.NameToLayer(name) >= 0) return;
            var settings = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = settings.FindProperty("layers");
            for (int i = 8; i < layers.arraySize; i++) // the first eight belong to Unity
            {
                var layer = layers.GetArrayElementAtIndex(i);
                if (layer.stringValue != "") continue;
                layer.stringValue = name;
                settings.ApplyModifiedPropertiesWithoutUndo();
                return;
            }
        }
    }
}
