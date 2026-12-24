using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall.Snow
{
    /// <summary>
    /// Rides the board down the mountain. The snow pulls you down, the edge of the board grips when you turn,
    /// and you take off by yourself where the ground falls away faster than you do.
    /// Everything about flying and tricks is in SnowRider.Air.cs.
    /// </summary>
    public partial class SnowRider : MonoBehaviour
    {
        const float Gravity = 11, Step = 1 / 120f, Grip = 3.4f, Drag = 0.0033f, TuckDrag = 0.0021f, Rub = 0.3f;
        const float BrakeForce = 11, StickForce = 16, PopSpeed = 5.2f, WallAt = 38;

        SnowSlope.Ramp[] ramps;
        InputAction move, jump;
        Vector3 speed;
        float heading, late, charge, downUntil;

        /// <summary>False while you wait at the start, or when a window is open.</summary>
        public bool IsRiding { get; set; }
        public bool IsGrounded { get; private set; } = true;
        public bool IsDown => Time.time < downUntil;
        public Vector3 Velocity => speed;
        public float Heading => heading;
        /// <summary>-1 to 1: how far you lean into the turn.</summary>
        public float Lean { get; private set; }
        /// <summary>0 to 1: how low you crouch before a jump.</summary>
        public float Crouch => Mathf.Max(charge, IsTucked ? 0.75f : 0);
        public bool IsTucked { get; private set; }
        public bool IsBraking { get; private set; }
        /// <summary>For tests: steers instead of the keys.</summary>
        public Func<(Vector2 move, bool jump)> Autopilot { get; set; }

        public event Action<float> Crashed;

        void Awake()
        {
            ramps = SnowSlope.Ramps();
            move = InputSystem.actions.FindAction("Player/Move", true);
            jump = InputSystem.actions.FindAction("Player/Jump", true);
        }

        /// <summary>The height of the ground here, with the jumps.</summary>
        public float Ground(float x, float z)
        {
            float high = SnowSlope.Height(x, z);
            foreach (var ramp in ramps)
                if (z <= ramp.z && z > ramp.z - ramp.length) high += SnowSlope.OnRamp(ramp, x, z);
            return high;
        }

        public void PutAt(float x, float z)
        {
            transform.position = new Vector3(x, Ground(x, z), z);
            (speed, heading, charge, downUntil, IsGrounded) = (Vector3.zero, 0, 0, 0, true);
            ForgetTrick();
        }

        void Update()
        {
            if (!IsRiding || Time.timeScale == 0) return;
            var (input, isJump) = Autopilot != null ? Autopilot() : (move.ReadValue<Vector2>(), jump.IsPressed());
            if (IsDown) (input, isJump) = (Vector2.zero, false);
            // Small steps of the same length, so the ride is the same at every frame rate.
            late = Mathf.Min(late + Time.deltaTime, 0.1f);
            while (late >= Step)
            {
                late -= Step;
                if (IsGrounded) Ride(input, isJump);
                else Fly(input, isJump);
            }
        }

        void Ride(Vector2 input, bool isJump)
        {
            Vector3 place = transform.position;
            Vector3 up = SnowSlope.Normal(Ground, place.x, place.z);
            (IsTucked, IsBraking) = (input.y > 0.3f, input.y < -0.3f);

            // Does the ground fall away faster than you can follow? Then you fly.
            float leaves = Vector3.Dot(speed, up);
            if (leaves > (Gravity + StickForce) * Step)
            {
                TakeOff();
                return;
            }
            speed -= up * leaves;

            float fast = speed.magnitude;
            Lean = Mathf.MoveTowards(Lean, input.x * Mathf.Clamp01(fast / 12), Step * 5);
            heading += input.x * Mathf.Lerp(125, 62, fast / 32) * Step;
            if (Mathf.Abs(input.x) < 0.1f && fast > 3) // the board turns back to where you slide
                heading = Mathf.MoveTowardsAngle(heading, Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg, 40 * Step);

            Vector3 ahead = Vector3.ProjectOnPlane(Quaternion.Euler(0, heading, 0) * Vector3.forward, up).normalized;
            speed += Vector3.ProjectOnPlane(Vector3.down * Gravity, up) * Step;
            // The edge stops you from sliding sideways and turns most of that into speed along the board.
            float along = Vector3.Dot(speed, ahead);
            Vector3 aside = speed - ahead * along, less = aside * Mathf.Exp(-Grip * Step);
            along += (aside.magnitude - less.magnitude) * 0.5f * Mathf.Sign(along);
            speed = ahead * along + less;
            fast = speed.magnitude;
            float slower = Rub + fast * fast * (IsTucked ? TuckDrag : Drag) + (IsBraking ? BrakeForce : 0);
            speed = Vector3.MoveTowards(speed, Vector3.zero, slower * Step);

            // Hold the jump key to crouch, let go to jump.
            if (isJump) charge = Mathf.MoveTowards(charge, 1, Step * 2.6f);
            else if (charge > 0)
            {
                speed += (up + Vector3.up).normalized * (PopSpeed * Mathf.Lerp(0.55f, 1, charge));
                TakeOff();
                return;
            }

            place += speed * Step;
            Walls(ref place);
            float ground = Ground(place.x, place.z);
            if (place.y - ground > 0.3f) TakeOff(); // over the edge of a jump
            else place.y = ground;
            transform.position = place;
        }

        // Too far beside the run: the mountain leads you back.
        void Walls(ref Vector3 place)
        {
            float middle = SnowSlope.Center(place.z), most = SnowSlope.HalfWidth(place.z) + WallAt, away = place.x - middle;
            if (Mathf.Abs(away) <= most) return;
            place.x = middle + Mathf.Sign(away) * most;
            if (speed.x * away > 0) speed.x *= -0.3f;
        }

        /// <summary>You hit something, or landed badly. You lie in the snow for a moment and then go on.</summary>
        public void Crash()
        {
            if (IsDown) return;
            float hard = speed.magnitude;
            downUntil = Time.time + 1.5f;
            (speed, charge, Lean) = (speed * 0.25f, 0, 0);
            heading = 0;
            ForgetTrick();
            Crashed?.Invoke(hard);
        }

        /// <summary>Pushes you out of a tree or a rock.</summary>
        public void Bump(Vector3 middle, float radius)
        {
            Vector3 away = transform.position - middle;
            away.y = 0;
            if (away.sqrMagnitude < 1e-4f) away = Vector3.right;
            away.Normalize();
            float into = Vector3.Dot(speed, away);
            if (into < -6.5f) Crash();
            into = Vector3.Dot(speed, away);
            if (into < 0) speed -= away * into * 1.2f;
            Vector3 place = middle + away * radius;
            place.y = Mathf.Max(transform.position.y, Ground(place.x, place.z));
            transform.position = place;
        }
    }
}
