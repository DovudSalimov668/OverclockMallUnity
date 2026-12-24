using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Movement for the robots without a skeleton. A drone leans the way it flies and bobs up and
    /// down, a vacuum rattles over the floor. When they break, they tumble to the ground.
    /// </summary>
    public class RobotSway : MonoBehaviour
    {
        const float WreckSeconds = 3;

        Transform[] parts; // they all turn together around the middle of the robot
        bool flies;
        Vector3 last, speed, before;
        float phase;

        public void Setup(bool flies)
        {
            this.flies = flies;
            // The brush of a vacuum turns by itself and stays flat on the floor.
            parts = System.Array.FindAll(new[] { transform.Find("Body"), transform.Find("Eyes"), flies ? transform.Find("Spinning") : null }, p => p != null);
            phase = Random.value * 10;
        }

        void OnEnable() => (last, speed, before) = (transform.position, Vector3.zero, Vector3.zero);

        void LateUpdate()
        {
            if (Time.deltaTime == 0) return;
            Vector3 now = transform.InverseTransformDirection((transform.position - last) / Time.deltaTime);
            last = transform.position;
            speed = Vector3.Lerp(speed, now, Time.deltaTime * 5);
            Vector3 push = Vector3.ClampMagnitude((speed - before) / Time.deltaTime, 12); // it nods when it starts and stops
            before = speed;

            float time = Time.time + phase;
            Quaternion turn;
            float up = 0;
            if (flies)
            {
                turn = Quaternion.Euler(Mathf.Clamp(speed.z * 4.5f, -24, 24) + Mathf.Sin(time * 1.7f) * 1.5f, 0, Mathf.Clamp(-speed.x * 5, -24, 24) + Mathf.Sin(time * 1.3f) * 2);
                up = Mathf.Sin(time * 2.1f) * 0.05f;
            }
            else
            {
                float rattle = Mathf.Clamp01(speed.magnitude / 4);
                turn = Quaternion.Euler(-push.z * 0.5f + Mathf.Sin(time * 31) * rattle * 1.2f, 0, Mathf.Sin(time * 23) * rattle * 1.6f);
                up = Mathf.Abs(Mathf.Sin(time * 27)) * rattle * 0.008f;
            }
            foreach (var part in parts)
            {
                part.localRotation = Quaternion.Slerp(part.localRotation, turn, Time.deltaTime * 10);
                part.localPosition = Vector3.up * up;
            }
        }

        /// <summary>The robot is gone, but what is left of it falls down and rolls away.</summary>
        public void Fall()
        {
            if (GetComponentInChildren<RobotLook>() is { } look && look != null) look.Freeze();
            var wreck = new GameObject("Wreck") { layer = LayerMask.NameToLayer("Ignore Raycast") };
            wreck.transform.SetPositionAndRotation(transform.position, transform.rotation);
            foreach (var part in parts)
                if (part.name != "Eyes") part.SetParent(wreck.transform, true); // the lights go out
            var box = wreck.AddComponent<BoxCollider>();
            box.center = Vector3.up * 0.15f;
            box.size = flies ? new(0.8f, 0.2f, 0.8f) : new(0.5f, 0.2f, 0.5f);
            var body = wreck.AddComponent<Rigidbody>();
            body.linearVelocity = transform.TransformDirection(speed) + (flies ? Vector3.zero : Vector3.up * 3.2f);
            body.angularVelocity = Random.insideUnitSphere * 8;
            enabled = false;
            Destroy(wreck, WreckSeconds);
        }
    }
}
