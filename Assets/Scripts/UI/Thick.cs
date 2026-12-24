using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// Makes a flat picture look like a thick piece: many copies behind it form its side,
    /// and the front is lit from above. It only changes the mesh, so it costs one draw call as before.
    /// </summary>
    public class Thick : BaseMeshEffect
    {
        [SerializeField, Tooltip("How far the side reaches, in pixels")] Vector2 depth = new(7, -9);
        [SerializeField] Color side = Color.black;
        [SerializeField, Range(0, 1), Tooltip("How much darker the bottom of the front is")] float shade = 0.35f;
        [SerializeField, Tooltip("How wide the bright edge around the front is, in pixels")] float rim;
        [SerializeField] Color rimColor = Color.white;

        float pressed;

        /// <summary>The color of the side.</summary>
        public Color Side
        {
            get => side;
            set
            {
                side = value;
                if (graphic != null) graphic.SetVerticesDirty();
            }
        }

        /// <summary>0: stands out. 1: pushed all the way in.</summary>
        public float Pressed
        {
            get => pressed;
            set
            {
                if (Mathf.Approximately(pressed, value)) return;
                pressed = value;
                graphic.SetVerticesDirty();
            }
        }

        public Thick SetUp(Vector2 newDepth, Color newSide, float newShade)
        {
            (depth, side, shade) = (newDepth, newSide, newShade);
            return this;
        }

        public Thick Rim(float width, Color color)
        {
            (rim, rimColor) = (width, color);
            return this;
        }

        public override void ModifyMesh(VertexHelper mesh)
        {
            int count = mesh.currentVertCount;
            if (!IsActive() || count == 0 || count > 64) return;
            var front = new UIVertex[count];
            float low = float.MaxValue, high = float.MinValue, left = float.MaxValue, right = float.MinValue;
            for (int i = 0; i < count; i++)
            {
                mesh.PopulateUIVertex(ref front[i], i);
                low = Mathf.Min(low, front[i].position.y);
                high = Mathf.Max(high, front[i].position.y);
                left = Mathf.Min(left, front[i].position.x);
                right = Mathf.Max(right, front[i].position.x);
            }
            mesh.Clear();
            Vector3 way = depth, sunk = way * (pressed * 0.8f);
            int steps = Mathf.Clamp(Mathf.CeilToInt(depth.magnitude / 1.5f), 1, 12);
            var center = new Vector3((left + right) / 2, (low + high) / 2);
            for (int step = steps; step >= -1; step--) // the side, the bright edge (0), the front (-1)
            {
                if (step == 0 && rim <= 0) continue;
                float far = Mathf.Max(0, (float)step / steps);
                int first = mesh.currentVertCount;
                for (int i = 0; i < count; i++)
                {
                    var corner = front[i];
                    if (step >= 0) corner.position += new Vector3(Mathf.Sign(corner.position.x - center.x), Mathf.Sign(corner.position.y - center.y)) * rim;
                    corner.position += Vector3.Lerp(sunk, way, far);
                    Color color = corner.color;
                    if (step > 0)
                    {
                        // The side gets darker towards the back.
                        var dark = side * Mathf.Lerp(1, 0.55f, far);
                        dark.a = side.a * color.a;
                        color = dark;
                    }
                    else if (step == 0)
                    {
                        color = new Color(rimColor.r, rimColor.g, rimColor.b, rimColor.a * color.a);
                    }
                    else
                    {
                        float light = Mathf.Lerp(1 - shade, 1, Mathf.InverseLerp(low, high, front[i].position.y));
                        color = new Color(color.r * light, color.g * light, color.b * light, color.a);
                    }
                    corner.color = color;
                    mesh.AddVert(corner);
                }
                for (int i = 0; i + 3 < count; i += 4)
                {
                    mesh.AddTriangle(first + i, first + i + 1, first + i + 2);
                    mesh.AddTriangle(first + i + 2, first + i + 3, first + i);
                }
            }
        }
    }
}
