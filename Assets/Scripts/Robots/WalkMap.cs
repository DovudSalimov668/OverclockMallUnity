using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace OverclockMall
{
    /// <summary>
    /// Maps of the floor for the robots (Unity calls them NavMesh). They are made from the solid
    /// boxes when the game starts, so they always fit the store. Wide robots need their own map,
    /// or they would try to squeeze through narrow gaps.
    /// </summary>
    [DefaultExecutionOrder(-90)] // before the robots, they need it
    public class WalkMap : MonoBehaviour
    {
        [SerializeField, Tooltip("Where robots may walk")] Bounds all;
        [SerializeField, Tooltip("Where very wide robots may walk")] Bounds hall;
        [SerializeField] float smallRadius = 0.36f, wideRadius = 1;

        readonly List<NavMeshDataInstance> maps = new();
        readonly List<AsyncOperation> work = new();
        int smallType, wideType;

        void OnEnable()
        {
            smallType = Make(all, smallRadius, 1.9f);
            wideType = Make(hall, wideRadius, 3);
        }

        /// <summary>False while the maps are still being made in the background.</summary>
        public bool IsReady => work.TrueForAll(w => w.isDone);

        void OnDisable()
        {
            foreach (var map in maps) map.Remove();
            maps.Clear();
            work.Clear();
            NavMesh.RemoveSettings(smallType);
            NavMesh.RemoveSettings(wideType);
        }

        /// <summary>Which map a robot of this size uses.</summary>
        public int TypeFor(float radius) => radius > smallRadius + 0.05f ? wideType : smallType;

        /// <summary>The closest free place on the floor.</summary>
        public bool FindPlace(Vector3 near, float distance, int type, out Vector3 place)
        {
            var filter = new NavMeshQueryFilter { agentTypeID = type, areaMask = NavMesh.AllAreas };
            bool found = NavMesh.SamplePosition(near, out var hit, distance, filter);
            place = hit.position;
            return found;
        }

        int Make(Bounds area, float radius, float height)
        {
            var settings = NavMesh.CreateSettings();
            settings.agentRadius = radius;
            settings.agentHeight = height;
            settings.agentClimb = 0.2f; // nobody climbs on benches
            settings.agentSlope = 10;

            var solids = new List<NavMeshBuildSource>();
            int layers = Physics.DefaultRaycastLayers; // without the player
            NavMeshBuilder.CollectSources(area, layers, NavMeshCollectGeometry.PhysicsColliders, 0, new List<NavMeshBuildMarkup>(), solids);
            // Other processor cores do this while the game already runs.
            var map = new NavMeshData(settings.agentTypeID);
            maps.Add(NavMesh.AddNavMeshData(map));
            work.Add(NavMeshBuilder.UpdateNavMeshDataAsync(map, settings, solids, area));
            return settings.agentTypeID;
        }
    }
}
