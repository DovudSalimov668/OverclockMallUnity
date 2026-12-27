using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>Makes a mesh and a material for every downloaded weapon, ready for the hand.</summary>
    public static class RealWeaponMaker
    {
        const string Folder = "Assets/Resources/" + RealWeapons.Folder;

        class Weapon
        {
            public string shape, model;
            public Vector3 tip, edge; // where they point in the downloaded file
            public Vector3 move; // afterward, in meters: x along the weapon
            public float size = 1;
        }

        static readonly Weapon[] Weapons =
        {
            new() { shape = "katana", model = "antique_katana_01", tip = Vector3.up, edge = Vector3.right, move = new(-0.046f, 0.03f, 0) },
        };

        [MenuItem("Overclock Mall/Make Real Weapons")]
        public static void Make()
        {
            Directory.CreateDirectory(Folder);
            foreach (var weapon in Weapons)
            {
                string path = $"{PropImporter.Weapons}/{weapon.model}/{weapon.model}";
                var model = AssetDatabase.LoadAssetAtPath<GameObject>(path + ".fbx");
                // The sharp side should look up and the tip to the right.
                var turn = Matrix4x4.TRS(weapon.move, Quaternion.LookRotation(Vector3.right, Vector3.up) * Quaternion.Inverse(Quaternion.LookRotation(weapon.tip, weapon.edge)), Vector3.one * weapon.size);
                var parts = model.GetComponentsInChildren<MeshFilter>();
                Save(parts.Select(p => new CombineInstance { mesh = p.sharedMesh, transform = turn * p.transform.localToWorldMatrix }).ToArray(), $"{Folder}{weapon.shape} mesh.asset");

                string file = $"{Folder}{weapon.shape}.mat";
                var material = AssetDatabase.LoadAssetAtPath<Material>(file);
                if (material == null) AssetDatabase.CreateAsset(material = new Material(Shader.Find("Universal Render Pipeline/Lit")), file);
                Texture2D Load(string kind) => AssetDatabase.LoadAssetAtPath<Texture2D>(path + kind);
                StoreMaterials.SetPictures(material, Load("_Color.jpg"), Load("_Normal.jpg"), Load("_Mask.png"));
                EditorUtility.SetDirty(material);
            }
            AssetDatabase.SaveAssets();
        }

        static void Save(CombineInstance[] parts, string path)
        {
            var mesh = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            bool isNew = mesh == null;
            if (isNew) mesh = new Mesh();
            mesh.Clear();
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(parts);
            mesh.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(mesh, path);
            else EditorUtility.SetDirty(mesh);
        }
    }
}
