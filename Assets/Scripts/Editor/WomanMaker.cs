using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Makes Resources/Characters/Woman from the model in ThirdParty/Cyborg.</summary>
    public static class WomanMaker
    {
        [MenuItem("Overclock Mall/Make the Woman's Body")]
        public static void Make()
        {
            T Load<T>(string file) where T : Object => AssetDatabase.LoadAssetAtPath<T>(CyborgImporter.Folder + file);
            var model = Object.Instantiate(Load<GameObject>("BodyWoman.fbx"));
            try
            {
                var shape = model.AddComponent<BodyShape>();
                var skins = model.GetComponentsInChildren<SkinnedMeshRenderer>();
                (shape.eyes, shape.eyebrows) = (skins.First(s => s.name == "Eyes"), skins.First(s => s.name == "Eyebrows"));
                shape.skin = skins.First(s => s != shape.eyes && s != shape.eyebrows);
                // This hair hangs on a skeleton of its own. Only its form is needed, at the same place.
                var file = Object.Instantiate(Load<GameObject>("HairBuzzedWoman.fbx"));
                var stiff = file.GetComponentInChildren<SkinnedMeshRenderer>();
                var place = stiff.bones[0].localToWorldMatrix * stiff.sharedMesh.bindposes[0];
                shape.shortHair = new GameObject("Short Hair").AddComponent<MeshFilter>();
                shape.shortHair.sharedMesh = stiff.sharedMesh;
                shape.shortHair.transform.SetParent(model.transform, false);
                shape.shortHair.transform.SetPositionAndRotation(place.GetColumn(3), place.rotation);
                shape.shortHair.transform.localScale = place.lossyScale;
                Object.DestroyImmediate(file);
                // The materials come from the usual body, only the pictures of the skin are different.
                foreach (var skin in skins) skin.sharedMaterials = new Material[1];
                (shape.lightSkin, shape.darkSkin, shape.bumps) = (Load<Texture2D>("SkinWoman_Color.png"), Load<Texture2D>("SkinWomanDark_Color.png"), Load<Texture2D>("SkinWoman_Normal.png"));

                var usual = Load<GameObject>("Body.fbx").GetComponentsInChildren<SkinnedMeshRenderer>();
                Vector3 Eyes(SkinnedMeshRenderer s) => s.bounds.center;
                shape.toUsualHead = Eyes(usual.First(s => s.name == "Eyes")) - Eyes(shape.eyes);
                shape.toUsualHead.x = 0;
                float Leg(SkinnedMeshRenderer s) => s.bones.First(b => b.name == "thigh_l").position.y - s.bones.First(b => b.name == "foot_l").position.y;
                shape.lower = Leg(usual.First(s => s.name.StartsWith("SuperHero"))) - Leg(shape.skin);
                Directory.CreateDirectory("Assets/Resources/Characters");
                PrefabUtility.SaveAsPrefabAsset(model, $"Assets/Resources/{BodyShape.Woman}.prefab");
                Debug.Log($"Woman: head {shape.toUsualHead:0.000}, legs {shape.lower:0.000} m shorter");
            }
            finally
            {
                Object.DestroyImmediate(model);
            }
        }
    }
}
