using UnityEngine;

namespace OverclockMall
{
    /// <summary>Paper that is moved by hand: it jumps a few times a second instead of gliding. It can also turn slowly.</summary>
    public class Jitter : MonoBehaviour
    {
        [SerializeField] float degrees = 1.6f, timesPerSecond = 5;
        [SerializeField, Tooltip("Degrees per second")] float spin;

        Quaternion rest;
        float next, turned;

        public void SetUp(float newDegrees, float newTimes, float newSpin = 0) => (degrees, timesPerSecond, spin) = (newDegrees, newTimes, newSpin);

        void Awake() => rest = transform.localRotation;

        void Update()
        {
            float now = Time.unscaledTime;
            if (now < next) return;
            next = now + 1 / timesPerSecond * Random.Range(0.7f, 1.3f);
            turned += spin / timesPerSecond;
            transform.localRotation = rest * Quaternion.Euler(0, 0, turned + Random.Range(-degrees, degrees));
        }
    }
}
