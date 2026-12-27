using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// A car you can drive. A box with weight (Unity's physics moves it) that floats on four springs,
    /// one above every wheel. The tires stop it from sliding sideways. CarDriver handles you.
    /// </summary>
    [RequireComponent(typeof(Rigidbody), typeof(BoxCollider))]
    public class Car : MonoBehaviour
    {
        const float SpringLength = 0.45f, SpringForce = 32, SpringBrake = 4.5f, UprightForce = 5, Uphill = 0.35f;

        [SerializeField, Tooltip("Meters per second")] float topSpeed = 18;
        [SerializeField] float acceleration = 9, turning = 95;
        [SerializeField, Tooltip("Front ones first")] Transform[] wheels;
        [SerializeField] float wheelRadius = 0.43f;
        [SerializeField, Tooltip("Where the driver's eyes are")] Vector3 eyes = new(-0.35f, 1.25f, 0.1f);
        [SerializeField, Tooltip("Seats and dashboard, hidden until you look from the driver's seat")] GameObject inside;

        Rigidbody body;
        Vector3[] corners;
        Quaternion[] wheelTurns;
        float roll, steer, upsideDown;
        int homeLayer;

        public string Title => name;
        public Vector3 EyePoint => transform.TransformPoint(eyes);
        public bool IsDriven { get; private set; }
        /// <summary>x = left and right, y = forward and back.</summary>
        public Vector2 Pedals { get; set; }
        public bool HandBrake { get; set; }
        public float Speed => body.isKinematic ? 0 : Vector3.Dot(body.linearVelocity, transform.forward);
        public float TopSpeed => topSpeed;
        public Bounds Box => GetComponent<BoxCollider>().bounds;

        /// <summary>The scene builder fills in what kind of car this is.</summary>
        public void Setup(float topSpeed, float acceleration, Transform[] wheels, float wheelRadius, Vector3 eyes, GameObject inside) =>
            (this.topSpeed, this.acceleration, this.wheels, this.wheelRadius, this.eyes, this.inside) = (topSpeed, acceleration, wheels, wheelRadius, eyes, inside);

        void Awake()
        {
            body = GetComponent<Rigidbody>();
            body.isKinematic = true; // it is parked: nothing to compute
            body.centerOfMass = new Vector3(0, 0.35f, 0);
            homeLayer = gameObject.layer;
            corners = wheels.Select(w => transform.InverseTransformPoint(w.position)).ToArray();
            wheelTurns = wheels.Select(w => w.localRotation).ToArray();
        }

        public void Drive(bool isDriven)
        {
            IsDriven = isDriven;
            (Pedals, HandBrake) = (Vector2.zero, false);
            if (!isDriven) return; // it rolls until it stands, see FixedUpdate
            // The camera, your shots and its own springs must not hit the car.
            gameObject.layer = LayerMask.NameToLayer("Ignore Raycast");
            body.isKinematic = false;
        }

        /// <summary>The seats and the dashboard, for the view through the driver's eyes.</summary>
        public bool ShowsInside
        {
            set
            {
                if (inside != null && inside.activeSelf != value) inside.SetActive(value);
            }
        }

        void FixedUpdate()
        {
            if (body.isKinematic) return;
            bool touches = Springs();
            Vector3 forward = transform.forward, speed = body.linearVelocity;
            float along = Vector3.Dot(speed, forward), aside = Vector3.Dot(speed, transform.right), step = Time.fixedDeltaTime;
            steer = Mathf.MoveTowards(steer, Pedals.x, step * 4);
            if (touches)
            {
                float push = Pedals.y * acceleration;
                if (Pedals.y * along < 0) push *= 2.2f; // brake
                else if (Mathf.Abs(along) > (Pedals.y < 0 ? topSpeed * 0.4f : topSpeed)) push = 0;
                if (Pedals.y == 0) push = -Mathf.Clamp(along * 0.8f, -4, 4);
                if (HandBrake || !IsDriven) push = -Mathf.Clamp(along * 4, -13, 13);
                body.AddForce(forward * push, ForceMode.Acceleration);
                body.AddForce(-transform.right * (aside * (HandBrake ? 1.8f : 9)), ForceMode.Acceleration); // the tires
                float turn = steer * turning * Mathf.Clamp(along / 5, -1, 1) * Mathf.Lerp(1, 0.55f, Mathf.Abs(along) / topSpeed) * (HandBrake ? 1.35f : 1);
                Vector3 spin = transform.InverseTransformDirection(body.angularVelocity);
                spin.y = Mathf.Lerp(spin.y, turn * Mathf.Deg2Rad, step * 9);
                body.angularVelocity = transform.TransformDirection(spin);
            }
            body.AddTorque(Vector3.Cross(transform.up, Vector3.up) * UprightForce, ForceMode.Acceleration);
            StandUp(step);
            if (!IsDriven && touches && speed.sqrMagnitude < 0.02f) (body.isKinematic, gameObject.layer) = (true, homeLayer);
        }

        bool Springs()
        {
            int touching = 0;
            for (int i = 0; i < corners.Length; i++)
            {
                Vector3 top = transform.TransformPoint(corners[i] + Vector3.up * SpringLength);
                float reach = SpringLength + wheelRadius;
                if (!Physics.Raycast(top, -transform.up, out var floor, reach, Physics.DefaultRaycastLayers & ~(1 << gameObject.layer), QueryTriggerInteraction.Ignore)) continue;
                touching++;
                float pressed = reach - floor.distance;
                float up = Vector3.Dot(body.GetPointVelocity(top), transform.up);
                // The four springs together carry the weight when the wheels just touch the floor.
                float force = 9.81f / corners.Length + pressed * SpringForce / corners.Length * 2 - up * SpringBrake / corners.Length;
                body.AddForceAtPosition(transform.up * Mathf.Max(0, force), top, ForceMode.Acceleration);
            }
            return touching >= 2;
        }

        // On its roof for two seconds: back onto the wheels.
        void StandUp(float step)
        {
            upsideDown = transform.up.y < Uphill ? upsideDown + step : 0;
            if (upsideDown < 2) return;
            upsideDown = 0;
            body.position += Vector3.up * 1.2f;
            body.rotation = Quaternion.Euler(0, transform.eulerAngles.y, 0);
            body.linearVelocity = body.angularVelocity = Vector3.zero;
        }

        void Update()
        {
            if (body.isKinematic) return;
            roll += Speed * Time.deltaTime / wheelRadius * Mathf.Rad2Deg;
            for (int i = 0; i < wheels.Length; i++)
                wheels[i].localRotation = Quaternion.Euler(0, i < 2 ? steer * 28 : 0, 0) * Quaternion.Euler(roll, 0, 0) * wheelTurns[i];
        }
    }
}
