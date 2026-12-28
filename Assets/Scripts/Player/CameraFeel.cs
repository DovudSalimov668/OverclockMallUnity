using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Small movements of the camera that let you feel your body: steps, landings, turns, blows and rolls.
    /// All of them come from springs, so nothing ever jumps.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement), typeof(CharacterController))]
    public class CameraFeel : MonoBehaviour
    {
        [SerializeField] Camera view;

        /// <summary>A weight on a spring: push it and it swings back to zero.</summary>
        struct Spring
        {
            public Vector3 now, speed;
            public void Step(float stiff, float damp, float time)
            {
                // Two small steps stay calm even at a low frame rate.
                for (int i = 0; i < 2; i++)
                {
                    speed += (-stiff * now - damp * speed) * (time / 2);
                    now += speed * (time / 2);
                }
            }
        }

        PlayerMovement movement;
        CharacterController body;
        ThirdPerson third;
        Spring place, turn;
        float walked, bob, lean, fallSpeed;
        bool wasGrounded = true;

        void Start()
        {
            (movement, body, third) = (GetComponent<PlayerMovement>(), GetComponent<CharacterController>(), GetComponent<ThirdPerson>());
            GetComponent<Health>().Hurt += (amount, from) =>
            {
                Vector3 side = transform.InverseTransformDirection((transform.position - from).normalized);
                turn.speed += new Vector3(-side.z, 0, -side.x) * Mathf.Clamp(20 + amount * 4, 20, 110);
            };
            movement.Rolled += way =>
            {
                Vector3 local = transform.InverseTransformDirection(way);
                place.speed += Vector3.down * 5.5f;
                turn.speed += new Vector3(local.z * 150, 0, -local.x * 190);
            };
            GetComponent<PlayerWeapon>().Fired += def =>
            {
                if (def.mode != "melee") turn.speed += new Vector3(-Random.Range(16f, 24), Random.Range(-9f, 9), Random.Range(-14f, 14));
            };
        }

        /// <summary>Turns the camera: x = nod, y = to the side, z = tilt. In degrees per second.</summary>
        public void Kick(Vector3 degrees) => turn.speed += degrees;
        /// <summary>Pushes the camera, in meters per second.</summary>
        public void Push(Vector3 way) => place.speed += way;

        void LateUpdate()
        {
            if (Time.timeScale == 0) return;
            float time = Mathf.Min(Time.deltaTime * movement.Hurry, 0.05f);
            Vector3 speed = transform.InverseTransformDirection(body.velocity) / movement.Hurry;
            bool grounded = body.isGrounded;
            if (!grounded) fallSpeed = Mathf.Max(0, -speed.y);
            if (grounded && !wasGrounded && fallSpeed > 2)
            {
                place.speed += Vector3.down * Mathf.Min(fallSpeed * 0.22f, 2.4f);
                turn.speed += Vector3.right * Mathf.Min(fallSpeed * 6, 70);
            }
            wasGrounded = grounded;
            place.Step(170, 17, time);
            turn.Step(150, 16, time);
            place.now = Vector3.ClampMagnitude(place.now, 0.35f);

            float shake = PlayOptions.Shake;
            if (third.IsBehind)
            {
                // From behind the place belongs to ThirdPerson; only the shaking is added.
                view.transform.localRotation = third.BaseTurn * Quaternion.Euler(turn.now * (0.5f * shake));
                return;
            }
            float flat = new Vector2(speed.x, speed.z).magnitude;
            walked += (grounded ? flat : 0) * time;
            bob = Mathf.MoveTowards(bob, grounded ? Mathf.Clamp01(flat / 6) : 0, time * 4);
            lean = Mathf.Lerp(lean, Mathf.Clamp(speed.x / 5, -1, 1), 1 - Mathf.Exp(-7 * time));
            float step = walked * 1.75f;
            var steps = new Vector3(Mathf.Sin(step) * 0.016f, -Mathf.Abs(Mathf.Cos(step)) * 0.026f, 0) * bob;
            view.transform.SetLocalPositionAndRotation((place.now + steps) * shake, Quaternion.Euler(shake * (turn.now + new Vector3(Mathf.Cos(step * 2) * 0.12f * bob, 0, -lean * 1.6f + Mathf.Sin(step) * 0.25f * bob))));
        }
    }
}
