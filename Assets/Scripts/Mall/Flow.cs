using UnityEngine;

namespace OverclockMall
{
    /// <summary>Lets the picture of a surface flow, like lava. Costs nothing while nobody sees it.</summary>
    [RequireComponent(typeof(Renderer))]
    public class Flow : MonoBehaviour
    {
        [SerializeField, Tooltip("How many pictures pass by per second, sideways and upwards")] Vector2 speed = new(0.02f, 0);

        static readonly int Place = Shader.PropertyToID("_BaseMap_ST");

        Renderer surface;
        MaterialPropertyBlock own; // changes only this object, not the material file
        Vector4 place;

        public Vector2 Speed { get => speed; set => speed = value; }

        void Awake()
        {
            surface = GetComponent<Renderer>();
            own = new MaterialPropertyBlock();
            place = surface.sharedMaterial.GetVector(Place);
        }

        void Update()
        {
            if (!surface.isVisible) return;
            (place.z, place.w) = (Mathf.Repeat(Time.time * speed.x, 1), Mathf.Repeat(Time.time * speed.y, 1));
            own.SetVector(Place, place);
            surface.SetPropertyBlock(own);
        }
    }
}
