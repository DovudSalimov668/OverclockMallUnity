using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>
    /// Walking, sprinting, jumping and looking around. The numbers come from
    /// MOVEMENT in the browser game's shared/src/logic/movement.ts.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public class PlayerMovement : MonoBehaviour
    {
        // [SerializeField] shows a private field in the Inspector, so you can change it there.
        [SerializeField] Transform eyes;
        [SerializeField] float walkSpeed = 4.6f;
        [SerializeField] float sprintSpeed = 7.2f;
        [SerializeField] float groundAcceleration = 45f;
        [SerializeField] float airAcceleration = 9f;
        [SerializeField] float gravity = 18f;
        [SerializeField] float jumpSpeed = 5.8f;
        [SerializeField, Tooltip("Degrees per pixel of mouse movement")] float mouseSensitivity = 0.1f;

        const float MaxFallSpeed = 40f;
        const float LiftNeeded = 4f, HoverAcceleration = 30f; // from the browser game
        const float FlySpeed = 9, FlySprint = 2.2f, DoublePressSeconds = 0.3f;
        const float StickToGround = 2f; // a small push down, so isGrounded stays true while walking

        CharacterController body;
        InputAction move, look, jump, sprint, crouch;
        Vector3 velocity;
        float pitch, eyeHeight, lying, lastJump = -1, bounce;
        PlayerWeapon weapon;

        const float RollSpeed = 9.5f, RollSeconds = 0.62f, RollBreak = 0.35f;
        float rolling, rollWait;
        Vector3 rollWay;

        /// <summary>You dive to the side or forward. Nothing can hurt you meanwhile.</summary>
        public bool IsRolling => rolling > 0;
        public event System.Action<Vector3> Rolled;

        bool mouseIsFree;

        public Transform Eyes => eyes;
        /// <summary>Crouching, crawling, sitting and so on.</summary>
        public PlayerStance Stance { get; private set; }
        /// <summary>At the eyes too, but looks exactly at what the cross is on. In first person that is the same.</summary>
        public Transform Aim { get; private set; }

        /// <summary>From the pause menu: 1 is normal, 2 turns twice as fast.</summary>
        public float SensitivityFactor { get; set; } = 1;

        /// <summary>1 is normal, 0.6 is 40% slower. A taser does that.</summary>
        public float SpeedFactor { get; set; } = 1;
        /// <summary>The same, from what you wear: heavy plates make you slower.</summary>
        public float GearFactor { get; set; } = 1;
        /// <summary>From the injector, only for a few seconds.</summary>
        public float BoostFactor { get; set; } = 1;
        /// <summary>How much faster your time runs than the world's. Only the Sandevistan changes it.</summary>
        public float Hurry { get; set; } = 1;
        /// <summary>From food. While you eat you are slower.</summary>
        public float FoodFactor { get; set; } = 1;
        /// <summary>Only when you run.</summary>
        public float SprintFactor { get; set; } = 1;
        /// <summary>From a hover pack or wings: hold the jump key in the air. 0 means you can't fly.</summary>
        public float Lift { get; set; }
        /// <summary>How much energy that needs per second.</summary>
        public float LiftEnergy { get; set; }
        public bool IsHovering { get; private set; }
        public bool IsSprinting => sprint.IsPressed() && body.isGrounded && new Vector2(velocity.x, velocity.z).sqrMagnitude > 20;
        /// <summary>From the floor you are on: 0.4 on the space station, so you jump higher and fall slowly.</summary>
        public float GravityFactor { get; set; } = 1;
        /// <summary>How well your feet hold the ground. On ice it is almost nothing.</summary>
        public float Grip { get; set; } = 1;
        /// <summary>For creative mode: press the jump key twice quickly to fly, and again to stop.</summary>
        public bool CanFly { get; set; }
        public bool IsFlying { get; private set; }
        /// <summary>True while you are knocked out: you fall over and can't move.</summary>
        public bool IsFrozen { get; set; }

        /// <summary>True while you write in a field: then the letters must not move you.</summary>
        public bool IsTyping { get; set; }

        /// <summary>True while a window is open: you can still walk, but the mouse clicks buttons.</summary>
        public bool MouseIsFree
        {
            get => mouseIsFree;
            set
            {
                mouseIsFree = value;
                Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            }
        }

        /// <summary>True while the mouse, or your finger, turns you and attacks.</summary>
        public bool HasMouse => !mouseIsFree && (TouchControls.IsOn || Cursor.lockState == CursorLockMode.Locked);

        void Awake()
        {
            body = GetComponent<CharacterController>();
            eyeHeight = eyes.localPosition.y;
            Stance = TryGetComponent<PlayerStance>(out var old) ? old : gameObject.AddComponent<PlayerStance>();
            if (!TryGetComponent<CarDriver>(out _)) gameObject.AddComponent<CarDriver>();
            Aim = new GameObject("Aim").transform;
            Aim.SetParent(eyes, false);
            weapon = GetComponent<PlayerWeapon>();
            // The key bindings are in Assets/InputSystem_Actions (double-click it to change them).
            move = InputSystem.actions.FindAction("Player/Move", true);
            look = InputSystem.actions.FindAction("Player/Look", true);
            jump = InputSystem.actions.FindAction("Player/Jump", true);
            sprint = InputSystem.actions.FindAction("Player/Sprint", true);
            crouch = InputSystem.actions.FindAction("Player/Crouch", true);
        }

        void OnEnable() => Cursor.lockState = CursorLockMode.Locked;
        void OnDisable() => Cursor.lockState = CursorLockMode.None;

        // Unity calls Update once per frame.
        void Update()
        {
            if (Time.timeScale == 0) return; // the pause menu is open
            UpdateCursor();
            LieDown();
            if (IsFrozen) return;
            if (HasMouse) Look((TouchControls.IsOn ? TouchControls.Look : look.ReadValue<Vector2>()) * (mouseSensitivity * SensitivityFactor));
            UpdateFlying();
            Stance.Think(move.ReadValue<Vector2>(), body.isGrounded, jump.WasPressedThisFrame(), sprint.IsPressed(), Time.deltaTime * Hurry);
            if (lying == 0) eyes.localPosition = Vector3.up * (eyeHeight - Stance.EyeDrop);
            if (Stance.Now is OverclockMall.Stance.Sit or OverclockMall.Stance.Drive) return; // the seat holds you
            if (IsFlying) Fly(Time.deltaTime * Hurry);
            else Move(Time.deltaTime * Hurry);
        }

        void UpdateFlying()
        {
            if (!CanFly) IsFlying = false;
            else if (jump.WasPressedThisFrame())
            {
                if (Time.time - lastJump < DoublePressSeconds) (IsFlying, lastJump) = (!IsFlying, -1);
                else lastJump = Time.time;
            }
        }

        // Up with the jump key, down with the crouch key. Walls still stop you.
        void Fly(float deltaTime)
        {
            if (IsTyping) return;
            Vector2 input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            float up = (jump.IsPressed() ? 1 : 0) - (crouch.IsPressed() ? 1 : 0);
            Vector3 way = transform.right * input.x + transform.forward * input.y + Vector3.up * up;
            velocity = Vector3.MoveTowards(velocity, way * (FlySpeed * (sprint.IsPressed() ? FlySprint : 1)), 60 * deltaTime);
            body.Move(velocity * deltaTime);
            if (body.isGrounded && up < 0) IsFlying = false; // you landed
        }

        // The mouse gets free when you switch to another program. A click captures it again.
        void UpdateCursor()
        {
            if (mouseIsFree) return;
            if (Mouse.current?.leftButton.wasPressedThisFrame == true) Cursor.lockState = CursorLockMode.Locked;
        }

        /// <summary>To another place at once. Unity's CharacterController would undo that, so it is off for a moment.</summary>
        public void JumpTo(Vector3 place)
        {
            body.enabled = false;
            transform.position = place;
            body.enabled = true;
            velocity = Vector3.zero;
        }

        /// <summary>Something under your feet moves, like an elevator or an escalator.</summary>
        public void Carry(Vector3 step)
        {
            if (body.enabled) body.Move(step);
        }

        /// <summary>A jump pad throws you up.</summary>
        public void Bounce(float speed) => bounce = speed;

        /// <summary>Throws you back, for example when the mech runs into you.</summary>
        public void Push(Vector3 speed) => velocity += speed;

        // The camera sinks to the floor and turns to the side, and gets up again afterward.
        void LieDown()
        {
            if (IsFrozen == false && lying == 0) return;
            lying = Mathf.MoveTowards(lying, IsFrozen ? 1 : 0, Time.deltaTime * 2.5f);
            eyes.localPosition = Vector3.up * Mathf.Lerp(eyeHeight - Stance.EyeDrop, 0.35f, lying);
            eyes.localRotation = Quaternion.Euler(pitch, 0, lying * 55);
        }

        void Look(Vector2 degrees)
        {
            // Left/right turns the whole body, up/down only the camera.
            transform.Rotate(0, degrees.x, 0);
            pitch = Mathf.Clamp(pitch - (PlayOptions.IsLookInverted ? -degrees.y : degrees.y), -89f, 89f);
            eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        void Move(float deltaTime)
        {
            // ClampMagnitude: without it, W+D together would be 1.41 times faster than W alone.
            Vector2 input = IsTyping ? Vector2.zero : Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            bool grounded = body.isGrounded;
            float speed = (sprint.IsPressed() && input.y > 0.1f ? sprintSpeed * SprintFactor : walkSpeed) * SpeedFactor * GearFactor * BoostFactor * FoodFactor * Stance.SpeedFactor;
            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;

            Roll(ref target, input, grounded, deltaTime);
            if (Stance.SlideVelocity is { } slide) target = slide;
            float vertical = velocity.y;
            velocity.y = 0;
            if (IsRolling || Stance.SlideVelocity != null) velocity = target;
            float acceleration = grounded ? groundAcceleration * Grip : airAcceleration;
            velocity = Vector3.MoveTowards(velocity, target, acceleration * deltaTime);

            if (grounded && jump.IsPressed() && !IsTyping && Stance.Now is (OverclockMall.Stance.Stand or OverclockMall.Stance.Slide)) vertical = jumpSpeed;
            else if (grounded) vertical = -StickToGround;
            if (bounce > 0) (vertical, bounce) = (bounce, 0);
            float newVertical = Mathf.Max(vertical - gravity * GravityFactor * deltaTime, -MaxFallSpeed);

            IsHovering = !grounded && Lift > 0 && jump.IsPressed() && weapon.UseEnergy(LiftEnergy * deltaTime);
            // A pack with 7 m/s lift climbs with 3, wings with 3 let you sink slowly.
            if (IsHovering) newVertical = Mathf.MoveTowards(vertical, Mathf.Min(Lift - LiftNeeded, 8), HoverAcceleration * deltaTime);

            // The average of old and new speed gives the same jump height at any frame rate.
            velocity.y = (vertical + newVertical) / 2;
            CollisionFlags hit = body.Move(velocity * deltaTime);
            velocity.y = (hit & CollisionFlags.Above) != 0 ? Mathf.Min(newVertical, 0) : newVertical;
        }

        // The crouch key (C) while you walk.
        void Roll(ref Vector3 target, Vector2 input, bool grounded, float deltaTime)
        {
            rollWait = Mathf.Max(0, rollWait - deltaTime);
            if (rolling > 0)
            {
                rolling -= deltaTime;
                target = rollWay * (RollSpeed * Mathf.Lerp(0.45f, 1, Mathf.Clamp01(rolling / RollSeconds * 1.6f)));
                if (rolling <= 0) rollWait = RollBreak;
                return;
            }
            if (!grounded || rollWait > 0 || Stance.Now != OverclockMall.Stance.Stand || !crouch.WasPressedThisFrame() || input.sqrMagnitude < 0.05f || mouseIsFree) return;
            rolling = RollSeconds;
            rollWay = (transform.right * input.x + transform.forward * input.y).normalized;
            Rolled?.Invoke(rollWay);
        }

        // Unity calls this for everything the body bumps into. Remove the speed that points
        // into a wall, so you slide along it.
        void OnControllerColliderHit(ControllerColliderHit hit)
        {
            if (Mathf.Abs(hit.normal.y) > 0.3f) return; // floor or ceiling
            float into = velocity.x * hit.normal.x + velocity.z * hit.normal.z;
            if (into >= 0) return;
            velocity.x -= hit.normal.x * into;
            velocity.z -= hit.normal.z * into;
        }
    }
}
