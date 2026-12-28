using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// Phones only. Unity keeps the models of a scene twice: for the graphics chip and for scripts that want to read them.
    /// Nobody reads the walls and shelves, so their second copy goes. In the mall that is about 100 MB.
    /// </summary>
    public static class SpareMemory
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (!Application.isMobilePlatform) return;
            SceneManager.sceneLoaded += (_, _) =>
            {
                foreach (var mesh in Spare()) mesh.UploadMeshData(true); // true = free the copy in normal memory
            };
        }

        /// <summary>The models nobody reads. Characters change their shape, and photo mode reads the machine parts, so those stay.</summary>
        public static HashSet<Mesh> Spare()
        {
            HashSet<Mesh> spare = new(), needed = new();
            foreach (var filter in Object.FindObjectsByType<MeshFilter>(FindObjectsInactive.Include))
            {
                var mesh = filter.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                bool isRead = mesh.GetVertexAttributeDimension(VertexAttribute.TexCoord0) > 2 || filter.GetComponentInParent<CyborgBody>(true) != null
                              || filter.GetComponentInParent<PlayerMovement>(true) != null;
                (isRead ? needed : spare).Add(mesh);
            }
            foreach (var collider in Object.FindObjectsByType<MeshCollider>(FindObjectsInactive.Include)) needed.Add(collider.sharedMesh);
            spare.ExceptWith(needed);
            return spare;
        }
    }
}
