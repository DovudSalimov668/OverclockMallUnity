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
            public string shape, model, without, only; // "without" leaves out a part of the file, "only" takes the parts whose names end like this
            public Vector3 tip, edge; // where they point in the downloaded file
            public Vector3 move; // afterward, in meters: x along the weapon
            public float size = 1;
        }

        static readonly Weapon[] Weapons =
        {
            new() { shape = "katana", model = "antique_katana_01", tip = Vector3.up, edge = Vector3.right, move = new(-0.046f, 0.03f, 0) },
            new() { shape = "estoc", model = "antique_estoc", tip = Vector3.up, edge = Vector3.right, size = 0.85f, move = new(-0.19f, 0.03f, 0) },
            new() { shape = "cavalry_saber", model = "wooden_handle_saber", tip = Vector3.up, edge = Vector3.forward, move = new(-0.17f, 0.02f, 0) },
            new() { shape = "machete", model = "machete", tip = Vector3.up, edge = Vector3.forward, move = new(-0.11f, 0.022f, 0) },
            new() { shape = "dagger", model = "ornate_medieval_dagger", without = "scabbard", tip = Vector3.up, edge = Vector3.right, move = new(-0.09f, 0.03f, 0) },
            new() { shape = "war_mace", model = "ornate_medieval_mace", tip = Vector3.up, edge = Vector3.right, move = new(-0.12f, 0.03f, 0) },
            new() { shape = "war_hammer", model = "ornate_war_hammer", tip = Vector3.up, edge = Vector3.right, move = new(-0.04f, 0.03f, 0) },
            new() { shape = "sledgehammer", model = "sledgehammer_01", tip = Vector3.up, edge = Vector3.right, size = 0.9f, move = new(0.33f, 0.03f, 0) },
            new() { shape = "small_hammer", model = "cross_pein_hammer", tip = Vector3.up, edge = Vector3.right, size = 1.3f, move = new(-0.04f, 0.03f, 0) },
            new() { shape = "hatchet", model = "hatchet", tip = Vector3.up, edge = Vector3.forward, size = 1.4f, move = new(-0.1f, 0.03f, 0) },
            new() { shape = "wood_axe", model = "wooden_axe", tip = Vector3.up, edge = Vector3.forward, move = new(-0.02f, 0.03f, 0) },
            new() { shape = "bat", model = "baseball_bat", tip = Vector3.up, edge = Vector3.right, move = new(0, 0.03f, 0) },
            new() { shape = "crowbar", model = "crowbar_01", tip = Vector3.up, edge = Vector3.forward, move = new(0.08f, 0.03f, 0) },
            new() { shape = "pipe_wrench", model = "pipe_wrench", tip = Vector3.up, edge = Vector3.right, size = 1.2f, move = new(0, 0.03f, 0) },
            new() { shape = "pan", model = "brass_pan_01", tip = Vector3.forward, edge = Vector3.up, move = new(0.14f, -0.01f, 0) },
            new() { shape = "fish_knife", model = "fish_knife", tip = Vector3.up, edge = Vector3.left, size = 1.2f, move = new(-0.06f, 0.03f, 0) },
            // The file has two pistols. This is the first one, without the magazines and the bullet that lie beside it.
            new() { shape = "service_pistol", model = "service_pistol", only = "pistol_a,slide_a,trigger_a,hammer_a", tip = Vector3.left, edge = Vector3.up, size = 1.15f, move = new(-0.031f, 0.04f, 0) },
            new() { shape = "stick_grenade", model = "stick_grenade", tip = Vector3.up, edge = Vector3.right },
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
                var parts = model.GetComponentsInChildren<MeshFilter>().Where(p => weapon.without == null || !p.name.Contains(weapon.without)).Where(p => weapon.only == null || weapon.only.Split(',').Any(p.name.EndsWith));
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
