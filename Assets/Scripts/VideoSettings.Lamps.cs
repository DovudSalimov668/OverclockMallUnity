using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // The line LAMPS: only the lamps closest to you shine. On a phone they cost more than anything else.
    public static partial class VideoSettings
    {
        static LampLimit lamps;

        static void ApplyLamps()
        {
            int most = Get("lamps") switch { 0 => IsWeak ? 2 : 4, 1 => 10, _ => int.MaxValue };
            if (lamps == null && most == int.MaxValue) return; // as built: nothing to do
            if (lamps == null) lamps = look.gameObject.AddComponent<LampLimit>();
            lamps.Most = most;
        }
    }

    /// <summary>Switches off all lamps but the closest ones, and on again when you come closer.</summary>
    public class LampLimit : MonoBehaviour
    {
        const float Seconds = 0.4f;

        readonly HashSet<Light> off = new();
        float next;

        /// <summary>How many lamps may shine.</summary>
        public int Most { get; set; }

        void Update()
        {
            if (Time.unscaledTime < next) return;
            next = Time.unscaledTime + Seconds;
            off.RemoveWhere(l => l == null);
            var eyes = Camera.main;
            if (Most == int.MaxValue || eyes == null)
            {
                foreach (var lamp in off) lamp.enabled = true;
                off.Clear();
                return;
            }
            // The sun always shines, and a flash or a flashlight belongs to somebody who moves.
            var all = FindObjectsByType<Light>().Where(l => l.type != LightType.Directional && (l.enabled || off.Contains(l)) && l.GetComponentInParent<PlayerMovement>() == null);
            int number = 0;
            foreach (var lamp in all.OrderBy(l => (l.transform.position - eyes.transform.position).sqrMagnitude - l.range * l.range).ToList())
            {
                bool shines = number++ < Most;
                if (shines == lamp.enabled) continue;
                lamp.enabled = shines;
                if (shines) off.Remove(lamp);
                else off.Add(lamp);
            }
        }
    }
}
