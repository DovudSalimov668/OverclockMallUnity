using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall.Snow
{
    /// <summary>What you see of the ride: the board and the body on it, the snow that flies up, the camera and the sounds.</summary>
    public class SnowLook : MonoBehaviour
    {
        static readonly Quaternion HomeTurn = Quaternion.Euler(0, 180, 0); // the model looks backward

        [SerializeField] SnowRider rider;
        [SerializeField, Tooltip("Tilts and flips. The board and the body are in it")] Transform tilt;
        [SerializeField, Tooltip("On the snow. Blue arrow = front")] Transform board;
        [SerializeField] Transform body;
        [SerializeField] Camera camera;
        [SerializeField] ParticleSystem spray, puff;
        [SerializeField] AudioSource wind, carve, voice;
        [SerializeField] AudioClip landing, crash, jump;
        [SerializeField] InputAction switchKey = new("Change view", InputActionType.Button, "<Keyboard>/v");

        CyborgBody cyborg;
        Quaternion ground = Quaternion.identity;
        Vector3 behind = Vector3.back, eye;
        float grab, crouch, lean, shake, lookYaw, fall;
        bool isClose, wasGrounded = true;

        public Camera Camera => camera;

        void Start()
        {
            cyborg = body.GetComponentInChildren<CyborgBody>();
            rider.Landed += (_, _) =>
            {
                shake = Mathf.Max(shake, rider.LandedHard * 0.012f);
                Puff(Mathf.RoundToInt(8 + rider.LandedHard * 4));
                voice.PlayOneShot(landing, Mathf.Clamp01(0.25f + rider.LandedHard / 18));
            };
            rider.Crashed += _ =>
            {
                shake = 0.35f;
                Puff(90);
                voice.PlayOneShot(crash, 0.8f);
            };
            Snap();
        }

        void OnEnable() => Keys.Follow(switchKey).Enable();
        void OnDisable() => switchKey.Disable();

        /// <summary>The camera goes to its place at once.</summary>
        public void Snap()
        {
            behind = Vector3.back;
            Place(1000);
        }

        void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            if (switchKey.WasPressedThisFrame()) isClose = !isClose;
            Place(Time.deltaTime);
        }

        void Place(float time)
        {
            float soft(float speed) => 1 - Mathf.Exp(-speed * time);
            Vector3 place = rider.transform.position, speed = rider.Velocity;
            float fast = speed.magnitude;
            if (wasGrounded && !rider.IsGrounded && !rider.IsDown) voice.PlayOneShot(jump, 0.35f);
            wasGrounded = rider.IsGrounded;

            // The board lies on the snow. In the air it follows the way you fly.
            Vector3 up = rider.IsGrounded ? SnowSlope.Normal(rider.Ground, place.x, place.z)
                : Vector3.Slerp(Vector3.up, Vector3.Cross(speed, Vector3.Cross(Vector3.up, speed)).normalized, 0.5f);
            ground = Quaternion.Slerp(ground, Quaternion.FromToRotation(Vector3.up, up), soft(rider.IsGrounded ? 16 : 5));
            lean = Mathf.Lerp(lean, rider.Lean, soft(9));
            crouch = Mathf.Lerp(crouch, rider.Crouch, soft(10));
            grab = Mathf.Lerp(grab, rider.IsGrabbing ? 1 : 0, soft(12));
            fall = rider.IsDown ? Mathf.Min(1, fall + time * 3) : Mathf.Max(0, fall - time * 2.2f);

            float brake = rider.IsBraking && fast > 1 ? 62 : 0;
            lookYaw = Mathf.Lerp(lookYaw, brake, soft(8));
            tilt.position = place;
            tilt.rotation = ground * Quaternion.Euler(0, rider.Heading + (rider.IsSwitched ? 180 : 0) + lookYaw, 0);
            // A flip turns you around your middle, not around your feet.
            Vector3 middle = tilt.position + tilt.up * 0.8f;
            tilt.RotateAround(middle, tilt.right, rider.Flip * (rider.IsSwitched ? -1 : 1));
            tilt.RotateAround(place, tilt.forward, -lean * 24 * (rider.IsSwitched ? -1 : 1));
            if (fall > 0) tilt.RotateAround(place, tilt.forward, -Mathf.SmoothStep(0, 1, fall) * 78);
            body.SetPositionAndRotation(board.position, Quaternion.LookRotation(board.right, board.up) * HomeTurn);
            if (cyborg != null)
            {
                cyborg.Move(0, false, false);
                cyborg.Ride(board, Mathf.Max(crouch, fall * 0.8f), lean * (rider.IsSwitched ? -1 : 1), grab, !rider.IsGrounded);
            }

            MoveCamera(place, speed, fast, time);
            Snow(fast);
            Sound(fast);
        }

        void MoveCamera(Vector3 place, Vector3 speed, float fast, float time)
        {
            if (fast > 2) behind = Vector3.Slerp(behind, -new Vector3(speed.x, 0, speed.z).normalized, 1 - Mathf.Exp(-3.2f * time)).normalized;
            float far = 4.6f + fast * 0.045f;
            Vector3 goal = isClose ? tilt.position + tilt.up * 1.5f - behind * 0.1f : place + behind * far + Vector3.up * (1.9f + fast * 0.012f);
            goal.y = Mathf.Max(goal.y, rider.Ground(goal.x, goal.z) + 0.7f);
            eye = isClose || time > 1 ? goal : new Vector3(goal.x, Mathf.Lerp(eye.y, goal.y, 1 - Mathf.Exp(-11 * time)), goal.z);
            shake = Mathf.MoveTowards(shake, 0, time * 0.7f);
            float t = Time.time * 23;
            var tremble = new Vector3(Mathf.PerlinNoise(t, 0) - 0.5f, Mathf.PerlinNoise(0, t) - 0.5f, 0) * (shake + Mathf.Clamp01((fast - 22) / 20) * 0.05f);
            Vector3 look = isClose ? eye - behind * 5 + Vector3.up * (speed.y * 0.12f) : place + Vector3.up * 1.15f - behind * (2.2f + fast * 0.12f);
            camera.transform.SetPositionAndRotation(eye + tremble, Quaternion.LookRotation(look - eye) * Quaternion.Euler(0, 0, -lean * 4));
            camera.fieldOfView = Mathf.Lerp(camera.fieldOfView, 60 + Mathf.Clamp(fast, 0, 38) * 0.75f, 1 - Mathf.Exp(-4 * time));
        }

        // The harder you turn or brake, the more snow flies.
        void Snow(float fast)
        {
            float hard = rider.IsGrounded ? Mathf.Clamp01(fast / 14) * (0.12f + Mathf.Abs(lean) + (rider.IsBraking ? 1.2f : 0)) : 0;
            var rate = spray.emission;
            rate.rateOverTime = hard * 260;
            spray.transform.position = board.position - rider.Velocity.normalized * 0.5f;
        }

        void Puff(int count)
        {
            puff.transform.position = rider.transform.position;
            puff.Emit(count);
        }

        void Sound(float fast)
        {
            wind.volume = Mathf.Clamp01(fast / 34) * 0.55f;
            wind.pitch = 0.75f + fast * 0.016f;
            carve.volume = rider.IsGrounded ? Mathf.Clamp01(fast / 20) * (0.1f + Mathf.Abs(lean) * 0.35f + (rider.IsBraking ? 0.35f : 0)) : 0;
            carve.pitch = 0.8f + fast * 0.012f;
        }
    }
}
