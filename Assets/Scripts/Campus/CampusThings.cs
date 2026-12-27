using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace OverclockMall.Campus
{
    /// <summary>
    /// Thousands of chairs, desks and trees. They are no objects in the scene: the graphics card gets one
    /// mesh and a list of places, and draws all of them at once.
    /// </summary>
    public class CampusThings : MonoBehaviour
    {
        [Serializable]
        public class Batch
        {
            public string zone;
            public Mesh mesh;
            public Material material;
            [Tooltip("x, y, z and how it is turned, in degrees")] public Vector4[] places;
            [Tooltip("Empty: everything has its normal size")] public Vector3[] sizes;
            public Color32[] colors;
            public bool hasShadow;

            [NonSerialized] public bool isShown;
            [NonSerialized] public Matrix4x4[] matrices;
            [NonSerialized] public RenderParams how;
        }

        [SerializeField] Batch[] batches = { };

        static readonly int tintId = Shader.PropertyToID("_Tint");

        public Batch[] Batches { get => batches; set => batches = value; }

        void OnEnable()
        {
            var home = transform.localToWorldMatrix;
            foreach (var batch in batches)
            {
                int count = batch.places.Length;
                batch.matrices = new Matrix4x4[count];
                var tints = new Vector4[count];
                var bounds = new Bounds();
                float reach = batch.mesh.bounds.extents.magnitude + batch.mesh.bounds.center.magnitude;
                for (int i = 0; i < count; i++)
                {
                    var place = batch.places[i];
                    Vector3 size = batch.sizes.Length > 0 ? batch.sizes[i] : Vector3.one;
                    batch.matrices[i] = home * Matrix4x4.TRS(place, Quaternion.Euler(0, place.w, 0), size);
                    tints[i] = (Color)batch.colors[i];
                    var around = new Bounds(batch.matrices[i].GetColumn(3), 2 * reach * Mathf.Max(size.x, size.y) * Vector3.one);
                    if (i == 0) bounds = around;
                    else bounds.Encapsulate(around);
                }
                var block = new MaterialPropertyBlock();
                block.SetVectorArray(tintId, tints);
                batch.how = new RenderParams(batch.material)
                {
                    worldBounds = bounds,
                    matProps = block,
                    receiveShadows = true,
                    shadowCastingMode = batch.hasShadow ? ShadowCastingMode.On : ShadowCastingMode.Off
                };
            }
        }

        /// <summary>Shows or hides the furniture of one floor of a building.</summary>
        public void Show(string zone, bool isShown)
        {
            foreach (var batch in batches) if (batch.zone == zone) batch.isShown = isShown;
        }

        void LateUpdate()
        {
            foreach (var batch in batches)
                if (batch.isShown) Graphics.RenderMeshInstanced(batch.how, batch.mesh, 0, batch.matrices);
        }
    }
}
