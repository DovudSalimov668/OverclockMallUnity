using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Merges the meshes of everything below this object when the game starts. In the Editor
    /// you still have separate boxes to edit, but the graphics card gets a few big ones.
    /// The merged objects can't move anymore, so only use it for the building.
    /// </summary>
    public class StaticStore : MonoBehaviour
    {
        void Awake() => StaticBatchingUtility.Combine(gameObject);
    }
}
