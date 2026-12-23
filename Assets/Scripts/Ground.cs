using UnityEngine;

namespace OverclockMall
{
    /// <summary>The mall has several floors, so the floor isn't always at height 0.</summary>
    public static class Ground
    {
        /// <summary>The floor below a place. If there is none, the place itself.</summary>
        public static Vector3 Below(Vector3 place)
        {
            bool found = Physics.Raycast(place + Vector3.up * 0.5f, Vector3.down, out var floor, 12, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
            if (found && floor.collider.GetComponentInParent<Health>() == null) place.y = floor.point.y;
            return place;
        }
    }
}
