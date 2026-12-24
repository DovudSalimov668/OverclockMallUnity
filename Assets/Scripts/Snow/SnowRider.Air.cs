using System;
using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall.Snow
{
    // In the air: left and right spin, up and down flip, the jump key grabs the board. Land with the board
    // along your way, or you fall.
    public partial class SnowRider
    {
        const float SpinSpeed = 330, FlipSpeed = 340, HardLanding = 17;

        float spin, flip, grabbed, airTime, spinSpeed, flipSpeed;
        bool canSpin, canFlip, canGrab;

        /// <summary>Degrees since the takeoff.</summary>
        public float Spin => spin;
        public float Flip => flip;
        public bool IsGrabbing { get; private set; }
        public float AirTime => airTime;

        /// <summary>After a clean landing: the name of the trick and its points.</summary>
        public event Action<string, int> Landed;

        void ForgetTrick() => (spin, flip, grabbed, airTime, spinSpeed, flipSpeed, IsGrabbing) = (0, 0, 0, 0, 0, 0, false);

        void TakeOff()
        {
            IsGrounded = IsTucked = IsBraking = false;
            charge = 0;
            ForgetTrick();
            // A key that you still hold from riding doesn't start a trick. Let it go first.
            canSpin = canFlip = canGrab = false;
        }

        void Fly(Vector2 input, bool isJump)
        {
            airTime += Step;
            canSpin |= Mathf.Abs(input.x) < 0.3f;
            canFlip |= Mathf.Abs(input.y) < 0.3f;
            canGrab |= !isJump;
            // After a moment in the air a held key counts too, so large jumps don't feel dead.
            if (airTime > 0.45f) canSpin = true;

            spinSpeed = Mathf.MoveTowards(spinSpeed, canSpin ? input.x * SpinSpeed : 0, 1900 * Step);
            flipSpeed = Mathf.MoveTowards(flipSpeed, canFlip ? input.y * FlipSpeed : 0, 1900 * Step);
            spin += spinSpeed * Step;
            flip += flipSpeed * Step;
            heading += spinSpeed * Step;
            // Hands off: you come back to upright, and the board turns to where you fly.
            if (Mathf.Abs(input.y) < 0.1f) flip = Mathf.MoveTowards(flip, Mathf.Round(flip / 360) * 360, 190 * Step);
            if (Mathf.Abs(input.x) < 0.1f) heading = Mathf.MoveTowards(heading, Straight(), 110 * Step);
            IsGrabbing = isJump && canGrab;
            if (IsGrabbing) grabbed += Step;
            Lean = Mathf.MoveTowards(Lean, 0, Step * 3);

            float before = speed.y;
            speed.y -= Gravity * Step;
            Vector3 place = transform.position + new Vector3(speed.x, (before + speed.y) / 2, speed.z) * Step;
            Walls(ref place);
            float ground = Ground(place.x, place.z);
            if (place.y <= ground)
            {
                place.y = ground;
                transform.position = place;
                Land();
            }
            else transform.position = place;
        }

        // The direction in which the board points along the way, forward or backward: whichever is closer.
        float Straight()
        {
            float way = Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg;
            return heading + Mathf.DeltaAngle(heading * 2, way * 2) / 2;
        }

        void Land()
        {
            Vector3 up = SnowSlope.Normal(Ground, transform.position.x, transform.position.z);
            float hard = -Vector3.Dot(speed, up), crooked = Mathf.Abs(Straight() - heading), tilted = Mathf.Abs(Mathf.DeltaAngle(flip, 0));
            IsGrounded = true;
            if (tilted > 70 || crooked > 62 && speed.magnitude > 6 || hard > HardLanding)
            {
                Crash();
                return;
            }
            var (name, points) = Trick();
            speed -= up * Vector3.Dot(speed, up);
            // Backward is fine too: from here on that end of the board is the front.
            float old = heading;
            heading = Mathf.Atan2(speed.x, speed.z) * Mathf.Rad2Deg + Mathf.DeltaAngle(Straight(), heading);
            if (Mathf.Abs(Mathf.DeltaAngle(old, heading)) > 90) IsSwitched = !IsSwitched;
            ForgetTrick();
            LandedHard = hard;
            Landed?.Invoke(name, points);
        }

        /// <summary>You ride with the other foot in front.</summary>
        public bool IsSwitched { get; private set; }

        /// <summary>How hard the last landing was, in meters per second.</summary>
        public float LandedHard { get; private set; }

        (string name, int points) Trick()
        {
            var parts = new List<string>();
            int points = 0, halves = Mathf.RoundToInt(Mathf.Abs(spin) / 180), flips = Mathf.RoundToInt(Mathf.Abs(flip) / 360);
            if (flips > 0)
            {
                parts.Add((flips switch { 1 => "", 2 => "DOUBLE ", 3 => "TRIPLE ", _ => flips + "x " }) + (flip > 0 ? "FRONT FLIP" : "BACK FLIP"));
                points += flips * 600;
            }
            if (halves > 0)
            {
                parts.Add($"SPIN {halves * 180}");
                points += halves * 150 + (halves - 1) * 60;
            }
            if (grabbed > 0.25f)
            {
                parts.Add("GRAB");
                points += Mathf.RoundToInt(grabbed * 20) * 10;
            }
            if (airTime > 1.1f)
            {
                if (parts.Count == 0) parts.Add("BIG AIR");
                points += Mathf.RoundToInt(airTime * 10) * 10;
            }
            // Two things in one jump are worth more than one after the other.
            if (parts.Count > 1) points = Mathf.RoundToInt(points * (0.5f + parts.Count * 0.5f) / 10) * 10;
            return (string.Join(" + ", parts), points);
        }
    }
}
