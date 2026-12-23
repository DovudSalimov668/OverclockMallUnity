using UnityEngine;

namespace OverclockMall
{
    /// <summary>A place where robots live. Copy one in the scene to get more robots.</summary>
    public class RobotPost : MonoBehaviour
    {
        [Tooltip("A name from robots.json: vacuum, drone, terminator or mech")] public string kind = "vacuum";
        [Min(1)] public int count = 1;
        [Tooltip("How far it sees, in meters. 0 = as in robots.json")] public float sight;
        [Tooltip("A drone flies around these points. The others don't need any.")] public Vector3[] route = { };
        [Tooltip("A drone never leaves this box. Size 0 = it may fly everywhere")] public Bounds area;

        // Shows the place in the Scene view. You don't see it in the game.
        void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position + Vector3.up * 0.3f, 0.3f);
            if (area.size != Vector3.zero) Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
