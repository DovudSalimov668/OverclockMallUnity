using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    /// <summary>T gets in and out of a car. W, A, S, D drive, Space is the hand brake.</summary>
    [DefaultExecutionOrder(-50)] // the seat moves first, then the camera
    public class CarDriver : MonoBehaviour
    {
        const float Reach = 3.2f, EyesInSeat = 1.15f, HitSpeed = 4, HitAgain = 0.6f, Fall = 60;

        readonly InputAction enter = new("Car", InputActionType.Button, "<Keyboard>/t"), brake = new("Hand Brake", InputActionType.Button, "<Keyboard>/space");
        readonly InputAction pedals = new("Pedals", InputActionType.Value);
        readonly Dictionary<Robot, float> hitAt = new();

        PlayerMovement movement;
        ThirdPerson view;
        PlayerHealth health;
        RobotSpawner robots;
        Hud hud;
        Car[] cars = { };
        Car near;
        float nextLook, turn, startHeight;
        Vector3 seat;

        public Car Car { get; private set; }

        void Awake()
        {
            (movement, view, health) = (GetComponent<PlayerMovement>(), GetComponent<ThirdPerson>(), GetComponent<PlayerHealth>());
            pedals.AddCompositeBinding("2DVector").With("Up", "<Keyboard>/w").With("Down", "<Keyboard>/s").With("Left", "<Keyboard>/a").With("Right", "<Keyboard>/d");
        }

        void Start() => (robots, hud) = (FindAnyObjectByType<RobotSpawner>(), FindAnyObjectByType<Hud>());

        void OnEnable()
        {
            foreach (var key in new[] { enter, brake, pedals }) Keys.Follow(key).Enable();
        }

        void OnDisable()
        {
            foreach (var key in new[] { enter, brake, pedals }) key.Disable();
        }

        void Update()
        {
            if (Time.timeScale == 0) return;
            bool canPress = !movement.MouseIsFree && !movement.IsTyping;
            if (Car == null)
            {
                LookForCars();
                if (near != null && canPress && !health.IsDead && enter.WasPressedThisFrame()) GetIn(near);
                return;
            }
            // Something else moved you, like a door to another place. Then the car stays behind.
            if ((transform.position - seat).sqrMagnitude > 4) Leave();
            else if (health.IsDead || Car.transform.position.y < startHeight - Fall || canPress && enter.WasPressedThisFrame()) GetOut();
            else Ride(canPress);
        }

        void LookForCars()
        {
            if (Time.time < nextLook) return;
            nextLook = Time.time + 0.25f;
            // Another place may bring its own cars.
            if (Time.frameCount % 8 == 0 || cars.Length == 0 || cars.Any(c => c == null)) cars = FindObjectsByType<Car>();
            var closest = cars.Where(c => c != null && c.isActiveAndEnabled && (c.Box.ClosestPoint(transform.position + Vector3.up) - transform.position - Vector3.up).magnitude < Reach)
                .OrderBy(c => (c.transform.position - transform.position).sqrMagnitude).FirstOrDefault();
            if (closest != null && closest != near && hud != null) hud.ShowMessage(Keys.Tell($"[T] Drive the {closest.Title}"));
            near = closest;
        }

        public void GetIn(Car car)
        {
            if (!movement.Stance.Change(Stance.Drive)) return;
            Car = car;
            car.Drive(true);
            (turn, startHeight) = (car.transform.eulerAngles.y, car.transform.position.y);
            transform.rotation = Quaternion.Euler(0, turn, 0);
            view.Vehicle = car;
            Sit();
            if (hud != null) hud.ShowMessage(Keys.Tell("[W] [A] [S] [D] drive   [Space] hand brake   [V] camera   [T] get out"));
        }

        void Ride(bool canPress)
        {
            Car.Pedals = canPress ? pedals.ReadValue<Vector2>() : Vector2.zero;
            Car.HandBrake = canPress && brake.IsPressed();
            // You turn together with the car, and can still look around with the mouse.
            float now = Car.transform.eulerAngles.y;
            transform.Rotate(0, Mathf.DeltaAngle(turn, now), 0);
            turn = now;
            Sit();
            Car.ShowsInside = view.View == CameraView.Eyes;
            RunOver();
        }

        void Sit() => transform.position = seat = Car.EyePoint + Vector3.down * EyesInSeat;

        void RunOver()
        {
            float speed = Mathf.Abs(Car.Speed);
            if (robots == null || speed < HitSpeed) return;
            Vector3 front = Car.transform.position + Vector3.up * 0.8f + Car.transform.forward * (Mathf.Sign(Car.Speed) * 1.7f);
            foreach (var robot in robots.Near(front, 1.5f))
            {
                if (hitAt.TryGetValue(robot, out float last) && Time.time < last + HitAgain) continue;
                hitAt[robot] = Time.time;
                robot.GetComponent<Health>().Hit(speed * 14, transform.position);
            }
        }

        void GetOut()
        {
            var car = Car;
            Leave();
            // Beside the driver's door, or wherever there is room.
            Transform t = car.transform;
            foreach (Vector3 way in new[] { -t.right * 1.9f, t.right * 1.9f, -t.forward * 3.2f, t.forward * 3.2f, Vector3.up * 2.4f })
            {
                Vector3 place = t.position + way + Vector3.up * 0.3f;
                if (way.y < 1 && Physics.CheckCapsule(place + Vector3.up * 0.4f, place + Vector3.up * 1.4f, 0.32f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)) continue;
                movement.JumpTo(place);
                return;
            }
        }

        void Leave()
        {
            Car.Drive(false);
            Car.ShowsInside = false;
            (Car, near, view.Vehicle) = (null, null, null);
            hitAt.Clear();
            movement.Stance.Change(Stance.Stand);
        }
    }
}
