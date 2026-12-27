using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // The robots from the free sci-fi kit, and the armored boss.
    public static partial class StoreSceneBuilder
    {
        const string SciFiFolder = RobotImporter.Folder + "SciFi/";

        static AnimatedModel[] RobotLooks() => new[]
        {
            Animated("mech", "George"), Animated("janitor", "Stan"), Terminator(),
            KitRobot("eyedrone", "Enemy_EyeDrone", "MI_Enemies"),
            KitRobot("crawler", "Enemy_QuadShell", "MI_Enemies", runSpeed: 3, walkPace: 1.6f, runPace: 4.5f),
            KitRobot("walker", "Enemy_Trilobite", "MI_Enemies_Large", runSpeed: 2.4f, walkPace: 1.5f, runPace: 3.6f),
            WardenLook()
        }.Concat(PeopleLooks()).ToArray();

        static AnimatedModel KitRobot(string kind, string file, string material, float runSpeed = 99, float walkPace = 1, float runPace = 1)
        {
            var source = AssetDatabase.LoadAssetAtPath<GameObject>(SciFiFolder + file + ".fbx");
            var look = new AnimatedModel { kind = kind, hasLights = true, runSpeed = runSpeed, walkPace = walkPace, runPace = runPace };
            if (source == null) return look;

            // The zero point of the files is in the middle of the body. In the game it should be between the feet.
            var stand = new GameObject(file + " stand");
            try
            {
                var robot = Object.Instantiate(source, stand.transform);
                robot.name = file;
                AssetDatabase.LoadAllAssetsAtPath(SciFiFolder + file + ".fbx").OfType<AnimationClip>().First(c => c.name == "Idle").SampleAnimation(robot, 0);
                var bounds = RealBounds(robot);
                FixBounds(robot);
                robot.transform.localPosition -= Vector3.up * bounds.min.y;
                look.modelHeight = bounds.size.y;
                look.model = PrefabUtility.SaveAsPrefabAsset(stand, SciFiFolder + file + ".prefab");
                look.material = materials.ForSciFi(material);
                return look;
            }
            finally
            {
                Object.DestroyImmediate(stand);
            }
        }

        // Where the corners really are. The bounds that Unity keeps for bodies with bones are only a rough guess.
        internal static Bounds RealBounds(GameObject robot)
        {
            var points = robot.GetComponentsInChildren<SkinnedMeshRenderer>().SelectMany(skin =>
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var corners = mesh.vertices.Select(skin.transform.localToWorldMatrix.MultiplyPoint3x4).ToArray();
                Object.DestroyImmediate(mesh);
                return corners;
            }).ToArray();
            var bounds = new Bounds(points[0], Vector3.zero);
            foreach (var point in points) bounds.Encapsulate(point);
            return bounds;
        }

        static AnimatedModel WardenLook()
        {
            var look = new AnimatedModel { kind = "warden", hasLights = true, runSpeed = 2.8f, walkPace = 1.7f, runPace = 6 };
            Material armor = materials.ForWarden("ShockBot"), gun = materials.ForWarden("Gun");
            look.model = TerminatorMaker.BuildWarden(piece => piece.name.StartsWith("gun") ? gun : armor);
            if (look.model == null) return look;
            var copy = Object.Instantiate(look.model);
            look.modelHeight = RealBounds(copy).size.y;
            Object.DestroyImmediate(copy);
            return look;
        }

        // In these files the size boxes are 100 times too large. Then Unity would draw the robots even when they stand behind you.
        internal static void FixBounds(GameObject robot)
        {
            foreach (var skin in robot.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                var mesh = new Mesh();
                skin.BakeMesh(mesh, true);
                var root = skin.rootBone != null ? skin.rootBone : skin.transform;
                var way = root.worldToLocalMatrix * skin.transform.localToWorldMatrix;
                var corners = mesh.vertices.Select(way.MultiplyPoint3x4).ToArray();
                Object.DestroyImmediate(mesh);
                var bounds = new Bounds(corners[0], Vector3.zero);
                foreach (var corner in corners) bounds.Encapsulate(corner);
                bounds.size *= 1.5f; // room for jumps and long steps
                skin.localBounds = bounds;
            }
        }
    }
}
