using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// An elevator. It comes when you stand in front of one of its doors. Inside, E takes you up
    /// and Q takes you down.
    /// </summary>
    [DefaultExecutionOrder(-20)] // before the player moves
    public class Elevator : MonoBehaviour
    {
        const float Speed = 8, DoorSeconds = 0.5f, Acceleration = 6;

        [SerializeField] PlayerMovement player;
        [SerializeField] Hud hud;
        [SerializeField] Transform cabin;
        [SerializeField, Tooltip("Two halves per floor, from the bottom up")] Transform[] doors = { };
        [SerializeField, Tooltip("One text per floor")] Text[] displays = { };
        [SerializeField, Tooltip("What every floor is called, from the bottom up")] string[] names = { };
        [SerializeField] float floorHeight = 5;
        [SerializeField] int lowestFloor = -1;
        [SerializeField, Tooltip("How far in front of the door you call it")] float callDistance = 2.4f;
        [SerializeField] float size = 2.8f;

        InputAction down, up;
        float[] open;
        float speed, nextHint;
        int goal, shown = int.MinValue;

        public int Floors => doors.Length / 2;
        /// <summary>The floor it is at or passing, counted from the lowest one.</summary>
        public int Here => Mathf.Clamp(Mathf.RoundToInt((cabin.position.y - LevelOf(0)) / floorHeight), 0, Floors - 1);
        public Vector3 Place => cabin.position;
        public bool IsMoving => Mathf.Abs(cabin.position.y - LevelOf(goal)) > 0.001f;
        public bool HasPlayer { get; private set; }

        float LevelOf(int floor) => (floor + lowestFloor) * floorHeight;

        void Awake()
        {
            open = new float[Floors];
            goal = -lowestFloor; // the ground floor
            cabin.position = new Vector3(cabin.position.x, LevelOf(goal), cabin.position.z);
            up = InputSystem.actions.FindAction("Player/Interact", true);
            down = new InputAction(binding: "<Keyboard>/q");
        }

        void OnEnable() => Keys.Follow(down).Enable();
        void OnDisable() => down.Disable();
        void OnDestroy() => down.Dispose();

        void Update()
        {
            if (Time.timeScale == 0) return;
            Vector3 way = player.transform.position - cabin.position;
            float half = size / 2;
            HasPlayer = Mathf.Abs(way.x) < half && Mathf.Abs(way.z) < half && way.y > -0.6f && way.y < 2.4f;

            if (HasPlayer) Ride();
            else Call();
            MoveDoors();
            if (DoorsClosed) MoveCabin();
            else speed = 0;
            ShowFloor();
        }

        void Ride()
        {
            // You can press again on the way: every press is one floor more.
            if (up.WasPressedThisFrame() && goal < Floors - 1) goal++;
            else if (down.WasPressedThisFrame() && goal > 0) goal--;
            else if (Time.time >= nextHint)
            {
                nextHint = Time.time + 0.4f;
                hud.ShowMessage(Keys.Tell($"{(IsMoving ? "▶ " : "")}{NameOf(goal)}   ·   {(goal < Floors - 1 ? "<b>[E]</b> up   " : "")}{(goal > 0 ? "<b>[Q]</b> down" : "")}"));
            }
        }

        // Somebody waits at a door: go there.
        void Call()
        {
            if (IsMoving) return;
            for (int floor = 0; floor < Floors; floor++)
            {
                Vector3 way = player.transform.position - DoorOf(floor);
                if (Mathf.Abs(way.y) < 1.5f && new Vector2(way.x, way.z).magnitude < callDistance) goal = floor;
            }
        }

        Vector3 DoorOf(int floor)
        {
            Vector3 middle = doors[floor * 2].parent.position;
            middle.y = LevelOf(floor);
            return middle;
        }

        bool DoorsClosed
        {
            get
            {
                foreach (float o in open) if (o > 0) return false;
                return true;
            }
        }

        void MoveDoors()
        {
            for (int floor = 0; floor < Floors; floor++)
            {
                bool wanted = floor == goal && !IsMoving;
                float now = Mathf.MoveTowards(open[floor], wanted ? 1 : 0, Time.deltaTime / DoorSeconds);
                if (now == open[floor]) continue;
                open[floor] = now;
                for (int side = 0; side < 2; side++)
                {
                    var door = doors[floor * 2 + side];
                    float width = door.localScale.x;
                    door.localPosition = new Vector3((side == 0 ? -1 : 1) * (width / 2 + now * width * 0.7f), door.localPosition.y, door.localPosition.z);
                }
            }
        }

        void MoveCabin()
        {
            float left = LevelOf(goal) - cabin.position.y;
            if (Mathf.Abs(left) < 0.001f) { speed = 0; return; }
            // As fast as possible, but slow enough to stop softly.
            float wanted = Mathf.Min(Speed, Mathf.Sqrt(2 * Acceleration * Mathf.Abs(left)) + 0.05f);
            speed = Mathf.MoveTowards(speed, wanted, Acceleration * Time.deltaTime);
            var step = Vector3.up * Mathf.Clamp(left, -speed * Time.deltaTime, speed * Time.deltaTime);
            // Up: first you, then the floor. Down: the other way round. So nobody gets stuck in it.
            if (HasPlayer && step.y > 0) player.Carry(step);
            cabin.position += step;
            if (HasPlayer && step.y < 0) player.Carry(step);
        }

        string NameOf(int floor)
        {
            return floor < names.Length ? names[floor] : $"Floor {floor + lowestFloor}";
        }

        void ShowFloor()
        {
            if (Here == shown) return;
            shown = Here;
            int number = Here + lowestFloor;
            foreach (var display in displays) display.text = number < 0 ? "B" + -number : number == 0 ? "G" : number.ToString();
        }
    }
}
