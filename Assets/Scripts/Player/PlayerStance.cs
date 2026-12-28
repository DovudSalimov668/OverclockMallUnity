using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    public enum Stance { Stand, Crouch, Slide, Crawl, Sit, SitOnFloor, Lie, Kneel, Dance, Drive }

    /// <summary>
    /// Crouching (Ctrl), sliding (Ctrl while you run), crawling (Z), sitting (J), lying (L), kneeling (N)
    /// and dancing (K). The body gets lower too, so you fit under things.
    /// </summary>
    [RequireComponent(typeof(PlayerMovement), typeof(CharacterController))]
    public class PlayerStance : MonoBehaviour
    {
        const float SlideSeconds = 0.85f, SlideSpeed = 10.5f, SlideEnd = 3, EyeSpeed = 4.5f, SeatHip = 0.5f;

        readonly InputAction crouch = new("Crouch", InputActionType.Button, "<Keyboard>/leftCtrl"), crawl = new("Crawl", InputActionType.Button, "<Keyboard>/z"),
            sit = new("Sit", InputActionType.Button, "<Keyboard>/j"), lie = new("Lie", InputActionType.Button, "<Keyboard>/l"),
            kneel = new("Kneel", InputActionType.Button, "<Keyboard>/n"), dance = new("Dance", InputActionType.Button, "<Keyboard>/k");

        PlayerMovement movement;
        CharacterController body;
        float fullHeight, slideLeft, drop;
        Vector3 slideWay;

        public Stance Now { get; private set; }
        /// <summary>How far the eyes are below their usual place.</summary>
        public float EyeDrop => drop;
        /// <summary>How high the seat under you is.</summary>
        public float SeatHeight { get; private set; }
        public bool IsStill => Now is Stance.Sit or Stance.SitOnFloor or Stance.Lie or Stance.Kneel or Stance.Dance or Stance.Drive;
        public float SpeedFactor => Now switch { Stance.Crouch => 0.5f, Stance.Crawl => 0.3f, Stance.Stand or Stance.Slide => 1, _ => 0 };

        /// <summary>While you slide: where to and how fast.</summary>
        public Vector3? SlideVelocity => Now == Stance.Slide ? slideWay * Mathf.Lerp(SlideEnd, SlideSpeed, slideLeft / SlideSeconds) : null;

        static float HeightOf(Stance stance) => stance switch
        {
            Stance.Crouch or Stance.Kneel => 1.15f, Stance.Slide => 0.8f, Stance.Crawl or Stance.Lie => 0.62f, Stance.SitOnFloor => 0.95f, Stance.Sit or Stance.Drive => 1.3f, _ => 1.75f
        };

        void Awake()
        {
            movement = GetComponent<PlayerMovement>();
            body = GetComponent<CharacterController>();
            fullHeight = body.height;
        }

        void OnEnable()
        {
            foreach (var key in new[] { crouch, crawl, sit, lie, kneel, dance }) Keys.Follow(key).Enable();
        }

        void OnDisable()
        {
            foreach (var key in new[] { crouch, crawl, sit, lie, kneel, dance }) key.Disable();
        }

        /// <summary>The movement calls this at the start of its Update.</summary>
        public void Think(Vector2 input, bool isGrounded, bool wantsJump, bool isSprinting, float deltaTime)
        {
            float eyes = Now is Stance.Dance or Stance.Stand ? 0 : fullHeight - HeightOf(Now) - (Now == Stance.Sit ? SeatHeight - SeatHip : 0);
            drop = Mathf.MoveTowards(drop, eyes, EyeSpeed * deltaTime);
            if (Now == Stance.Drive) return; // the car decides when you get out

            if (movement.IsFlying || movement.IsFrozen)
            {
                Change(Stance.Stand);
                return;
            }
            if (Now == Stance.Slide)
            {
                slideLeft -= deltaTime;
                if (slideLeft <= 0 || body.velocity.sqrMagnitude < 2 && slideLeft < SlideSeconds - 0.2f) Change(crouch.IsPressed() ? Stance.Crouch : Stance.Stand);
                else if (wantsJump) Change(Stance.Stand); // jump out of a slide and keep the speed
                return;
            }
            if (movement.IsTyping || movement.MouseIsFree) return;
            if (IsStill && (input.sqrMagnitude > 0.2f || wantsJump) || Now == Stance.Crawl && wantsJump) Change(Stance.Stand);

            if (crawl.WasPressedThisFrame()) Change(Now == Stance.Crawl ? Stance.Stand : Stance.Crawl);
            else if (!isGrounded && !IsStill) return;
            else if (sit.WasPressedThisFrame()) SitDown();
            else if (lie.WasPressedThisFrame()) Change(Now == Stance.Lie ? Stance.Stand : Stance.Lie);
            else if (kneel.WasPressedThisFrame()) Change(Now == Stance.Kneel ? Stance.Stand : Stance.Kneel);
            else if (dance.WasPressedThisFrame()) Change(Now == Stance.Dance ? Stance.Stand : Stance.Dance);
            else if (crouch.WasPressedThisFrame() && isSprinting && input.y > 0.1f) Slide(input);
            else if (Now is Stance.Stand or Stance.Crouch) Change(crouch.IsPressed() ? Stance.Crouch : Stance.Stand);
        }

        void Slide(Vector2 input)
        {
            if (!Change(Stance.Slide)) return;
            slideLeft = SlideSeconds;
            slideWay = (transform.right * input.x + transform.forward * input.y).normalized;
        }

        /// <summary>Looks for a chair, bench or box in front of you. Without one you sit on the floor.</summary>
        public void SitDown()
        {
            if (Now is Stance.Sit or Stance.SitOnFloor)
            {
                Change(Stance.Stand);
                return;
            }
            Vector3 feet = transform.position;
            for (float ahead = 0.4f; ahead < 1.3f; ahead += 0.15f)
            {
                Vector3 above = feet + transform.forward * ahead + Vector3.up * 0.95f;
                if (!Physics.Raycast(above, Vector3.down, out var seat, 0.7f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore) || seat.normal.y < 0.9f) continue;
                if (seat.collider.GetComponentInParent<Health>() != null || !Change(Stance.Sit)) return;
                SeatHeight = seat.point.y - feet.y;
                movement.JumpTo(new Vector3(seat.point.x, feet.y, seat.point.z));
                transform.Rotate(0, 180, 0); // your back to the backrest
                return;
            }
            Change(Stance.SitOnFloor);
        }

        /// <summary>To another stance, if there is room for it. A car uses it too.</summary>
        public bool Change(Stance wanted)
        {
            if (wanted == Now) return true;
            float height = Mathf.Min(HeightOf(wanted), fullHeight);
            if (height > body.height && Now is not (Stance.Sit or Stance.Drive) && IsBlocked(height))
            {
                if (wanted != Stance.Stand || Now is Stance.Crouch or Stance.Crawl) return false; // something is above your head
                (wanted, height) = (Stance.Crawl, HeightOf(Stance.Crawl));
            }
            // From a seat you stand up in front of it.
            if (Now == Stance.Sit) movement.JumpTo(transform.position + transform.forward * 0.65f);
            Now = wanted;
            body.height = height;
            body.center = Vector3.up * height / 2;
            body.detectCollisions = wanted != Stance.Drive;
            return true;
        }

        bool IsBlocked(float height)
        {
            float radius = body.radius * 0.9f;
            Vector3 from = transform.position + Vector3.up * (body.height - radius);
            foreach (var hit in Physics.SphereCastAll(from, radius, Vector3.up, height - body.height, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (hit.collider != body && !hit.collider.transform.IsChildOf(transform)) return true;
            return false;
        }
    }
}
