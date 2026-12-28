using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    // Calculates once what you can see from every place in the mall (occlusion culling). While playing,
    // Unity then skips everything behind walls and floors.
    public static partial class StoreSceneBuilder
    {
        // Smaller things than this don't hide others, and you can look through gaps larger than this (in meters).
        const float SmallestWall = 2.5f, SmallestGap = 0.2f;

        [MenuItem("Overclock Mall/Calculate What Is Visible")]
        public static void CalculateVisibility()
        {
            var scene = EditorSceneManager.OpenScene(MallScenePath);
            int walls = 0, things = 0;
            foreach (var renderer in Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include))
            {
                var flags = GameObjectUtility.GetStaticEditorFlags(renderer.gameObject);
                if ((flags & StaticEditorFlags.OccludeeStatic) == 0) continue; // it can move
                bool isWall = renderer.enabled && renderer.gameObject.activeInHierarchy && renderer.sharedMaterials.All(IsSolid);
                flags = isWall ? flags | StaticEditorFlags.OccluderStatic : flags & ~StaticEditorFlags.OccluderStatic;
                GameObjectUtility.SetStaticEditorFlags(renderer.gameObject, flags);
                things++;
                if (isWall) walls++;
            }
            (StaticOcclusionCulling.smallestOccluder, StaticOcclusionCulling.smallestHole, StaticOcclusionCulling.backfaceThreshold) = (SmallestWall, SmallestGap, 100);
            var clock = System.Diagnostics.Stopwatch.StartNew();
            bool isDone = StaticOcclusionCulling.Compute();
            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene);
            Debug.Log($"What is visible: {(isDone ? "calculated" : "FAILED")} for {things} things, {walls} of them can hide others, " +
                $"{StaticOcclusionCulling.umbraDataSize / 1024f:0} KB, {clock.Elapsed.TotalSeconds:0} s.");
        }

        // You can look through glass, and through the holes of leaves and fences.
        static bool IsSolid(Material look) => look != null && look.renderQueue < 2450 && !look.IsKeywordEnabled("_ALPHATEST_ON");
    }
}
