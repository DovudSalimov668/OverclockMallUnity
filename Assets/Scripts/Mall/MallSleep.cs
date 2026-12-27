using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Stops the whole mall while you are in another world, and wakes it up again just as it was.
    /// The maps of the robots stay: they would take seconds to make again.
    /// </summary>
    public class MallSleep
    {
        readonly List<GameObject> asleep = new();
        readonly List<Behaviour> paused = new();

        /// <param name="awake">The door itself. It has to stay awake to bring you back.</param>
        /// <param name="alsoAwake">What comes along with you</param>
        public void Begin(GameObject awake, params Component[] alsoAwake)
        {
            foreach (var root in awake.scene.GetRootGameObjects())
            {
                if (root == awake || !root.activeSelf || alsoAwake.Any(c => c != null && c.transform.root == root.transform)) continue;
                if (!root.TryGetComponent<WalkMap>(out _))
                {
                    Sleep(root);
                    continue;
                }
                foreach (Transform child in root.transform) if (child.gameObject.activeSelf) Sleep(child.gameObject);
                foreach (var part in root.GetComponents<Behaviour>())
                {
                    if (part is WalkMap || !part.enabled) continue;
                    part.enabled = false;
                    paused.Add(part);
                }
            }
        }

        void Sleep(GameObject thing)
        {
            thing.SetActive(false);
            asleep.Add(thing);
        }

        public void End()
        {
            foreach (var thing in asleep) if (thing != null) thing.SetActive(true);
            foreach (var part in paused) if (part != null) part.enabled = true;
            asleep.Clear();
            paused.Clear();
        }
    }
}
