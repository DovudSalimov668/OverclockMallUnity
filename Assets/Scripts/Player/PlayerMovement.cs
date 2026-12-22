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
        const float StickToGround = 2f; // a small push down, so isGrounded stays true while walking

        CharacterController body;
        InputAction move, look, jump, sprint;
        Vector3 velocity;
        float pitch;

        bool mouseIsFree;

        public Transform Eyes => eyes;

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

        void Awake()
        {
            body = GetComponent<CharacterController>();
            // The key bindings are in Assets/InputSystem_Actions (double-click it to change them).
            move = InputSystem.actions.FindAction("Player/Move", true);
            look = InputSystem.actions.FindAction("Player/Look", true);
            jump = InputSystem.actions.FindAction("Player/Jump", true);
            sprint = InputSystem.actions.FindAction("Player/Sprint", true);
        }

        void OnEnable() => Cursor.lockState = CursorLockMode.Locked;
        void OnDisable() => Cursor.lockState = CursorLockMode.None;

        // Unity calls Update once per frame.
        void Update()
        {
            UpdateCursor();
            if (Cursor.lockState == CursorLockMode.Locked) Look(look.ReadValue<Vector2>() * mouseSensitivity);
            Move(Time.deltaTime);
        }

        // Esc frees the mouse, a click captures it again.
        void UpdateCursor()
        {
            if (mouseIsFree) return;
            if (Keyboard.current?.escapeKey.wasPressedThisFrame == true) Cursor.lockState = CursorLockMode.None;
            else if (Mouse.current?.leftButton.wasPressedThisFrame == true) Cursor.lockState = CursorLockMode.Locked;
        }

        void Look(Vector2 degrees)
        {
            // Left/right turns the whole body, up/down only the camera.
            transform.Rotate(0, degrees.x, 0);
            pitch = Mathf.Clamp(pitch - degrees.y, -89f, 89f);
            eyes.localRotation = Quaternion.Euler(pitch, 0, 0);
        }

        void Move(float deltaTime)
        {
            // ClampMagnitude: without it, W+D together would be 1.41 times faster than W alone.
            Vector2 input = Vector2.ClampMagnitude(move.ReadValue<Vector2>(), 1);
            bool grounded = body.isGrounded;
            float speed = sprint.IsPressed() && input.y > 0.1f ? sprintSpeed : walkSpeed;
            Vector3 target = (transform.right * input.x + transform.forward * input.y) * speed;

            float vertical = velocity.y;
            velocity.y = 0;
            float acceleration = grounded ? groundAcceleration : airAcceleration;
            velocity = Vector3.MoveTowards(velocity, target, acceleration * deltaTime);

            if (grounded && jump.IsPressed()) vertical = jumpSpeed;
            else if (grounded) vertical = -StickToGround;
            float newVertical = Mathf.Max(vertical - gravity * deltaTime, -MaxFallSpeed);

            // The average of old and new speed gives the same jump height at any frame rate.
            velocity.y = (vertical + newVertical) / 2;
            CollisionFlags hit = body.Move(velocity * deltaTime);
            velocity.y = (hit & CollisionFlags.Above) != 0 ? Mathf.Min(newVertical, 0) : newVertical;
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
