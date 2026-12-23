using System.Linq;
using UnityEditor;
using UnityEngine;

namespace OverclockMall.EditorTools
{
    /// <summary>
    /// Kenney's models have plain colors and no usable texture coordinates. Unity calls this
    /// while it imports a model, and we add coordinates in meters.
    /// </summary>
    public class FurnitureImporter : AssetPostprocessor
    {
        // Change this number when the code below changes: then Unity imports the models again.
        public override uint GetVersion() => 2;

        void OnPostprocessModel(GameObject model)
        {
            if (!assetPath.StartsWith(StoreSceneBuilder.Models)) return;
            foreach (var filter in model.GetComponentsInChildren<MeshFilter>())
            {
                var mesh = filter.sharedMesh;
                var place = filter.transform.localToWorldMatrix;
                var points = mesh.vertices.Select(p => place.MultiplyPoint3x4(p) * StoreSceneBuilder.ModelScale).ToArray();
                var directions = mesh.normals.Select(n => place.MultiplyVector(n)).ToArray();
                var uv = points.Select((p, i) => StoreSceneBuilder.UvInMeters(p, directions[i])).ToArray();

                // A screen shows one whole picture, from edge to edge.
                var materials = filter.GetComponent<MeshRenderer>().sharedMaterials;
                for (int part = 0; part < mesh.subMeshCount; part++)
                {
                    if (!StoreSceneBuilder.IsScreen(model.name, materials[part].name)) continue;
                    var corners = mesh.GetIndices(part).Distinct().ToArray();
                    float left = corners.Min(i => points[i].x), right = corners.Max(i => points[i].x);
                    float bottom = corners.Min(i => points[i].y), top = corners.Max(i => points[i].y);
                    foreach (int i in corners)
                        uv[i] = new Vector2(Mathf.InverseLerp(left, right, points[i].x), Mathf.InverseLerp(bottom, top, points[i].y));
                }
                mesh.uv = uv;
                mesh.RecalculateTangents(); // the bumps need to know which way the picture runs
            }
        }
    }
}
