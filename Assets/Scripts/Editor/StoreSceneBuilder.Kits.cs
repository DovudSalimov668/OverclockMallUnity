using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Models from the free packs in Assets/ThirdParty. Without those files the mall is just emptier.
    public static partial class StoreSceneBuilder
    {
        const string Free = "Assets/ThirdParty/";

        /// <summary>A model made ready for the mall: one mesh that stands on its own zero point.</summary>
        class KitModel
        {
            public Mesh mesh, screen; // "screen" is never simplified
            public Material[] looks;
            public Material picture;
            public Vector3 size;
        }

        static readonly Dictionary<string, KitModel> kitModels = new();
        static readonly List<Bounds> occupied = new(); // so that two things never stand in each other
        static Transform props;

        static void StartKits()
        {
            kitModels.Clear();
            occupied.Clear();
            occupied.AddRange(plan.Boxes.Where(b => b.use != "decor").Select(b => new Bounds(b.Center, b.Size)));
            occupied.AddRange(plan.rawLoot.Select(l => new Bounds(new((float)l[1], (float)l[2] + 0.2f, (float)l[3]), Vector3.one * 0.5f)));
            props = new GameObject("Props").transform;
            props.SetParent(store);
        }

        // Many models consist of several pieces, like a car and its wheels. Here they become one mesh.
        // "height" is the wanted height in meters; "stand" turns models that lie on their back.
        static KitModel Kit(string file, float height, string picture = null, Quaternion? stand = null)
        {
            string key = $"{file} {picture} {height}";
            if (kitModels.TryGetValue(key, out var done)) return done;
            // "name#a,b" takes only the pieces whose names contain a or b.
            string[] wanted = file.Contains('#') ? file.Split('#')[1].Split(',') : null;
            file = file.Split('#')[0];
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(Free + file + ".fbx") ?? AssetDatabase.LoadAssetAtPath<GameObject>(Free + file + ".obj");
            bool isCar = file.StartsWith("Cars/");
            if (source == null) return kitModels[key] = null;

            var filters = source.GetComponentsInChildren<MeshFilter>().Where(f => wanted == null || wanted.Any(f.name.EndsWith)).ToArray();
            var turn = Matrix4x4.Rotate(stand ?? Quaternion.identity);
            bool painted = picture != null && !isCar; // all colors come from one picture
            // One group of triangles per material.
            var groups = filters.SelectMany(f => f.GetComponent<MeshRenderer>().sharedMaterials.Select((m, part) => (f, m, part))).GroupBy(p => painted ? (p.m.name.Contains("glass") ? "glass" : "paint") : p.m.name).ToList();
            var pieces = groups.Select(g =>
            {
                var piece = new Mesh { indexFormat = IndexFormat.UInt32 };
                piece.CombineMeshes(g.Select(p => new CombineInstance { mesh = p.f.sharedMesh, subMeshIndex = p.part, transform = turn * p.f.transform.localToWorldMatrix }).ToArray());
                return piece;
            }).ToList();
            var mesh = new Mesh { name = System.IO.Path.GetFileNameWithoutExtension(file), indexFormat = IndexFormat.UInt32 };
            mesh.CombineMeshes(pieces.Select(p => new CombineInstance { mesh = p, transform = Matrix4x4.identity }).ToArray(), false);
            foreach (var piece in pieces) Object.DestroyImmediate(piece);

            var bounds = mesh.bounds;
            float scale = height / bounds.size.y;
            var foot = new Vector3(bounds.center.x, bounds.min.y, bounds.center.z);
            mesh.vertices = mesh.vertices.Select(p => (p - foot) * scale).ToArray();
            mesh.RecalculateBounds();
            if (file.StartsWith("PolyHaven/")) mesh = Lighter(mesh);
            Simplify(mesh);
            AssetDatabase.AddObjectToAsset(mesh, MallMeshPath);
            var looks = groups.Select(g => g.Key == "glass" && painted ? materials.Glass
                : painted ? materials.ForKit(picture)
                : isCar ? materials.ForCar(picture, g.First().m.name)
                : file.StartsWith("PolyHaven/") ? materials.ForProp(mesh.name, g.First().m.name)
                : file.StartsWith("Quaternius/SciFi/") ? materials.ForSciFi(g.First().m.name)
                : file.StartsWith("Bunker/") ? materials.ForBunker(g.First().m.name) ?? materials.Dark
                : file.StartsWith("Kenney/Models/") ? FurnitureMaterial(mesh.name, g.Key)
                : materials.ForKitColor(g.First().m)).ToArray();
            return kitModels[key] = new KitModel { mesh = mesh, looks = looks, size = bounds.size * scale };
        }

        // Unity adds simpler versions of the shape. From far away it draws those, and nobody sees the difference.
        static void Simplify(Mesh mesh)
        {
            const int heavy = 800;
            if (mesh.triangles.Length / 3 > heavy) MeshLodUtility.GenerateMeshLods(mesh, 6);
        }

        /// <summary>A realistic prop from Poly Haven in its real size, or with another height.</summary>
        static KitModel Real(string name, float height, string parts = null) => Kit($"PolyHaven/{name}/{name}" + (parts != null ? "#" + parts : ""), height);

        /// <summary>Puts a model there, unless something is in the way. Returns whether it did.</summary>
        static bool Prop(KitModel kit, Vector3 place, float turn, bool solid = true, bool always = false)
        {
            if (kit == null) return false;
            bool sideways = Mathf.Abs(Mathf.Sin(turn * Mathf.Deg2Rad)) > 0.7f;
            var size = sideways ? new Vector3(kit.size.z, kit.size.y, kit.size.x) : kit.size;
            var room = new Bounds(place + Vector3.up * (size.y / 2 + 0.03f), size - Vector3.one * 0.04f);
            if (!always && occupied.Any(room.Intersects)) return false;
            occupied.Add(room);

            var thing = new GameObject(kit.mesh.name, typeof(MeshFilter), typeof(MeshRenderer)) { layer = LayerMask.NameToLayer(NearLayer), isStatic = true };
            thing.transform.SetParent(props);
            thing.transform.SetPositionAndRotation(place, Quaternion.Euler(0, turn, 0));
            thing.GetComponent<MeshFilter>().sharedMesh = kit.mesh;
            var renderer = thing.GetComponent<MeshRenderer>();
            renderer.sharedMaterials = kit.looks;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            if (kit.screen != null)
            {
                var screen = new GameObject("Screen", typeof(MeshFilter), typeof(MeshRenderer)) { layer = thing.layer, isStatic = true };
                screen.transform.SetParent(thing.transform, false);
                screen.GetComponent<MeshFilter>().sharedMesh = kit.screen;
                screen.GetComponent<MeshRenderer>().sharedMaterial = kit.picture;
            }
            if (solid)
            {
                var box = thing.AddComponent<BoxCollider>();
                box.center = Vector3.up * (kit.size.y / 2);
                box.size = kit.size;
            }
            return true;
        }
    }
}
