using UnityEngine;

namespace OverclockMall
{
    /// <summary>How bright it is where you stand, from 0 (dark) to 1. Some items like the light, some the dark.</summary>
    public class LightMeter : MonoBehaviour
    {
        const float CheckSeconds = 0.4f;

        Light[] lights;
        float nextCheck, searchAt;

        public float Brightness { get; private set; } = 1;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;
            if (lights == null || Time.time > searchAt)
            {
                lights = FindObjectsByType<Light>();
                searchAt = Time.time + 20; // looking for all of them is slow, so not often
            }

            Vector3 here = transform.position + Vector3.up;
            float sum = 0;
            foreach (var light in lights)
            {
                if (light == null || !light.isActiveAndEnabled || light.type == LightType.Directional || light.transform.IsChildOf(transform)) continue;
                float near = 1 - Vector3.Distance(light.transform.position, here) / light.range;
                if (near > 0) sum += near * near * Mathf.Min(light.intensity, 4);
            }
            Brightness = Mathf.Clamp01(sum);
        }
    }
}
