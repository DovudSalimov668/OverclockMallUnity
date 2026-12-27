using System.Collections.Generic;
using System.Linq;
using OverclockMall.Campus;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Builds Assets/Scenes/Campus.unity from Assets/Data/Campus.bytes. Menu: Overclock Mall > Rebuild Campus Scene.
    /// The scene has no player: the one from the mall comes to visit.
    /// </summary>
    public static partial class StoreSceneBuilder
    {
        const string CampusScenePath = "Assets/Scenes/Campus.unity", CampusMeshPath = "Assets/Scenes/CampusMeshes.asset";
        static readonly Vector3 campusPlace = new(3000, 0, 0); // far away from the mall, both are loaded at the same time

        static CampusFile campusFile;
        static Transform campusRoot;

        [MenuItem("Overclock Mall/Rebuild Campus Scene")]
        public static void BuildCampusScene()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            boxes.Clear();
            materials = new StoreMaterials();
            campusFile = CampusFile.Read("Assets/Data/Campus.bytes");
            if (AssetDatabase.LoadAssetAtPath<MeshFile>(CampusMeshPath) == null) AssetDatabase.CreateAsset(ScriptableObject.CreateInstance<MeshFile>(), CampusMeshPath);
            foreach (var old in AssetDatabase.LoadAllAssetsAtPath(CampusMeshPath).OfType<Mesh>()) Object.DestroyImmediate(old, true);

            // Everything is built around the middle. At the end the whole campus moves to its place.
            campusRoot = store = new GameObject("Campus").transform;
            var area = campusRoot.gameObject.AddComponent<CampusArea>();
            area.Zones = DrawCampus();
            area.Rooms = CampusRooms();
            BuildCampusSolids();
            Set(area, "things", BuildCampusThings());
            BuildCampusDoors();
            FinishCampus(area);

            campusRoot.position = campusPlace;
            AssetDatabase.SaveAssets();
            EditorSceneManager.SaveScene(scene, CampusScenePath);
            AddToBuild();
            Debug.Log($"Campus built: {campusFile.meshes.Length} meshes, {campusFile.rooms.Length} rooms, {campusFile.doors.Length} doors.");
        }

        static Mesh SaveCampusMesh(Mesh mesh)
        {
            AssetDatabase.AddObjectToAsset(mesh, CampusMeshPath);
            return mesh;
        }

        static Transform CampusHolder(string name)
        {
            var holder = new GameObject(name).transform;
            holder.SetParent(campusRoot, false);
            return holder;
        }

        static CampusArea.Zone[] DrawCampus()
        {
            var holders = new Dictionary<string, Transform>();
            foreach (var piece in campusFile.meshes)
            {
                if (!holders.TryGetValue(piece.zone, out var holder)) holders[piece.zone] = holder = CampusHolder(piece.zone == "ext" ? "Outside" : "Inside " + piece.zone);
                var thing = new GameObject(piece.mat, typeof(MeshFilter), typeof(MeshRenderer)) { isStatic = true };
                thing.transform.SetParent(holder, false);
                thing.GetComponent<MeshFilter>().sharedMesh = SaveCampusMesh(campusFile.Next(piece));
                var renderer = thing.GetComponent<MeshRenderer>();
                renderer.sharedMaterial = materials.ForCampus(piece.mat);
                bool isFlat = piece.mat is "grass" or "pave" or "walk" or "asphalt" or "rubber" or "water" or "sign" or "pic" or "glow" or "courtIn" or "courtOut" or "city";
                renderer.shadowCastingMode = isFlat || piece.mat.StartsWith("glass") || piece.mat == "domeOut" ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            // How large every building is, for hiding its inside.
            var grounds = campusFile.rooms.Where(r => r.building != CampusArea.Outside).GroupBy(r => r.building).ToDictionary(g => g.Key, g =>
            {
                var x = g.SelectMany(r => r.pts.Where((_, i) => i % 2 == 0)).ToArray();
                var z = g.SelectMany(r => r.pts.Where((_, i) => i % 2 == 1)).ToArray();
                return Rect.MinMaxRect(x.Min(), z.Min(), x.Max(), z.Max());
            });
            return holders.Where(h => h.Key != "ext").Select(h => new CampusArea.Zone { name = h.Key, level = h.Key[1] - '0', ground = grounds[h.Key[..1]], walls = h.Value.gameObject }).ToArray();
        }

        static Vector2[] Outline(float[] pts) => Enumerable.Range(0, pts.Length / 2).Select(i => new Vector2(pts[i * 2], pts[i * 2 + 1])).ToArray();

        static float AreaOf(Vector2[] o) => Mathf.Abs(o.Select((p, i) => p.x * o[(i + 1) % o.Length].y - o[(i + 1) % o.Length].x * p.y).Sum()) / 2;

        static CampusArea.Room[] CampusRooms() => campusFile.rooms.Select(r => new CampusArea.Room
        {
            name = r.name, building = r.building, title = r.title, note = r.note, level = r.level, outline = Outline(r.pts),
            floor = r.y, height = r.h, place = new(r.at[0], r.y, r.at[1]), turn = r.turn
        }).OrderBy(r => AreaOf(r.outline)).ToArray();

        // What you walk on and bump into. The visible meshes have far too many details for that.
        static void BuildCampusSolids()
        {
            var holder = CampusHolder("Solid").gameObject;
            int[] sides = { 0, 1, 2, 0, 2, 3, 7, 6, 5, 7, 5, 4, 0, 4, 5, 0, 5, 1, 1, 5, 6, 1, 6, 2, 2, 6, 7, 2, 7, 3, 3, 7, 4, 3, 4, 0 };
            foreach (var cell in campusFile.colliders.GroupBy(c => (Mathf.Floor(c[0] / 50), Mathf.Floor(c[1] / 50))))
            {
                var points = new List<Vector3>();
                var triangles = new List<int>();
                foreach (var c in cell)
                {
                    int first = points.Count;
                    var turn = Quaternion.Euler(0, c[4], 0);
                    foreach (float y in new[] { c[5], c[6] })
                        foreach (var (x, z) in new[] { (-1, -1), (1, -1), (1, 1), (-1, 1) })
                            points.Add(new Vector3(c[0], y, c[1]) + turn * new Vector3(x * Mathf.Max(c[2], 0.05f), 0, z * Mathf.Max(c[3], 0.05f)));
                    triangles.AddRange(sides.Select(s => first + s));
                }
                AddCampusSolid(holder, "Walls", points, triangles);
            }

            var floor = new List<Vector3>();
            var corners = new List<int>();
            foreach (var s in campusFile.surfaces)
            {
                var o = Outline(s.pts);
                if (AreaOf(o) > 50000) continue; // the ground is a box, see below
                bool isUp = o.Select((p, i) => p.x * o[(i + 1) % o.Length].y - o[(i + 1) % o.Length].x * p.y).Sum() < 0; // seen from above
                float HeightOf(int i) => s.y[s.y.Length > 1 ? i : 0];
                foreach (float down in HeightOf(0) > 1 ? new[] { 0, 0.15f } : new[] { 0f }) // upper floors also have an underside
                {
                    int first = floor.Count;
                    for (int i = 0; i < o.Length; i++) floor.Add(new(o[i].x, HeightOf(i) - down, o[i].y));
                    for (int i = 1; i < o.Length - 1; i++) corners.AddRange(isUp == (down == 0) ? new[] { first, first + i, first + i + 1 } : new[] { first, first + i + 1, first + i });
                }
            }
            AddCampusSolid(holder, "Floors", floor, corners);

            var ground = holder.AddComponent<BoxCollider>();
            (ground.center, ground.size) = (new(0, -0.5f, 24), new(400, 1, 320));

            // Invisible walls at the end of the streets
            foreach (var (center, size) in new[] { (new Vector3(-152, 50, 24), new Vector3(2, 120, 280)), (new Vector3(152, 50, 24), new Vector3(2, 120, 280)), (new Vector3(0, 50, 161), new Vector3(306, 120, 2)), (new Vector3(0, 50, -113), new Vector3(306, 120, 2)) })
            {
                var wall = holder.AddComponent<BoxCollider>();
                (wall.center, wall.size) = (center, size);
            }
        }

        static void AddCampusSolid(GameObject holder, string name, List<Vector3> points, List<int> triangles)
        {
            var mesh = new Mesh { name = "Campus " + name, indexFormat = points.Count > 65535 ? IndexFormat.UInt32 : IndexFormat.UInt16 };
            mesh.SetVertices(points);
            mesh.SetTriangles(triangles, 0);
            holder.AddComponent<MeshCollider>().sharedMesh = SaveCampusMesh(mesh);
        }
    }
}
