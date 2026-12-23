using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.EditorTools
{
    // Metal and smooth tiles only look real when they reflect something.
    public static partial class StoreSceneBuilder
    {
        const string ReflectionsFile = "Assets/Materials/Reflections.exr";

        // A reflection probe photographs the empty store once, in all directions. Shiny surfaces
        // show that photo. It is made here in the Editor, so it costs nothing when the game starts.
        static void BuildReflections()
        {
            const float eyeHeight = 2.4f; // above the shelves, so that they don't hide the room

            var probe = new GameObject("Reflections").AddComponent<ReflectionProbe>();
            probe.transform.position = new Vector3(0, eyeHeight, Depth / 2);
            probe.size = new Vector3(Width, Height, Depth);
            probe.center = Vector3.up * (Height / 2 - eyeHeight);
            probe.boxProjection = true; // the photo is as large as the room, not endlessly far away
            probe.resolution = 256;
            probe.hdr = true; // lamps stay brighter than white
            probe.clearFlags = ReflectionProbeClearFlags.SolidColor;
            probe.backgroundColor = PartCatalog.ParseColor("#0b1020");
            probe.nearClipPlane = 0.1f;
            probe.farClipPlane = 60;
            probe.mode = ReflectionProbeMode.Custom; // we choose the picture ourselves
            probe.renderDynamicObjects = true;       // our boxes are only glued together when the game starts

            if (Lightmapping.BakeReflectionProbe(probe, ReflectionsFile))
                probe.customBakedTexture = AssetDatabase.LoadAssetAtPath<Cubemap>(ReflectionsFile);
            else
                Debug.LogWarning("The reflections could not be made. The game works, but metal looks dull.");
        }
    }
}
