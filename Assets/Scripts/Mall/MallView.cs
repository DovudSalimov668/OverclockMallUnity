using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Small things, like products and parts, are only drawn when they are near. From far away you
    /// couldn't see them anyway. They are on the layer "Near Only".
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public class MallView : MonoBehaviour
    {
        public const string NearLayer = "Near Only";

        [SerializeField, Min(5)] float nearDistance = 45;

        void Awake()
        {
            var distances = new float[32]; // one per layer; 0 means: as far as the camera sees
            distances[LayerMask.NameToLayer(NearLayer)] = VideoSettings.IsWeak ? nearDistance * 0.45f : nearDistance;
            var view = GetComponent<Camera>();
            view.layerCullDistances = distances;
            if (VideoSettings.IsLeast) view.farClipPlane = Mathf.Min(view.farClipPlane, 90);
        }
    }
}
