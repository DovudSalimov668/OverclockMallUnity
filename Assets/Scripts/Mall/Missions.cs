using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// The way into the game: find parts, fuse them into a weapon, fight, and then see more of the mall. One short task stands in the corner, and
    /// a yellow mark on the compass shows the way. Which task it is follows from what you have, so you can't get stuck.
    /// </summary>
    public class Missions : MonoBehaviour
    {
        enum Step { Parts, Backpack, Fuse, Equip, Fight, Eat, Floor, Janitor, Server, Backrooms, Done }

        const int PartsNeeded = 3;
        const float LookSeconds = 0.25f, CheerSeconds = 1.6f;
        const string Saved = "missionStep", Switch = "missions", Card = "server_keycard";

        [SerializeField] PlayerPickup player;
        [SerializeField] PlayerGear gear;
        [SerializeField] PlayerMovement movement;
        [SerializeField] PartSpawner parts;
        [SerializeField] RobotSpawner robots;
        [SerializeField] Workbench bench;
        [SerializeField] BackpackPanel backpack;
        [SerializeField] Compass compass;

        [Header("The box in the corner")]
        [SerializeField] RectTransform box;
        [SerializeField] Text title, task;
        [SerializeField] RectTransform bar;

        GameSettings settings;
        MallWorkbenches benches;
        SecretDoor door;
        BackroomsGate gate;
        FloorMood mood;
        Elevator[] elevators;
        PlayerFood food;
        Step step;
        bool hasLooked, isShown;
        float next, cheerUntil, pop;

        /// <summary>You can switch the missions off in the settings. Switching them on after the last one starts them again.</summary>
        public static bool AreOn
        {
            get => PlayerPrefs.GetInt(Switch, 1) == 1;
            set
            {
                PlayerPrefs.SetInt(Switch, value ? 1 : 0);
                if (!value || !AreDone) return;
                PlayerPrefs.SetInt(Saved, 0);
                foreach (var missions in FindObjectsByType<Missions>()) missions.Enter(Step.Parts);
            }
        }

        public static bool AreDone => PlayerPrefs.GetInt(Saved, 0) >= (int)Step.Done;

        void Start()
        {
            settings = FindAnyObjectByType<GameSettings>();
            benches = bench.GetComponent<MallWorkbenches>();
            door = FindAnyObjectByType<SecretDoor>();
            gate = FindAnyObjectByType<BackroomsGate>();
            mood = FindAnyObjectByType<FloorMood>();
            elevators = FindObjectsByType<Elevator>();
            food = player.GetComponent<PlayerFood>();
            food.Finished += OnEaten;
            // The mall begins anew each time, without your weapon. So the first five missions do too.
            step = (Step)Mathf.Clamp(PlayerPrefs.GetInt(Saved, 0), 0, (int)Step.Done);
            if (step <= Step.Fight) step = Step.Parts;
            robots.Broken += OnBroken;
            box.gameObject.SetActive(false);
            Write();
        }

        void OnDestroy()
        {
            robots.Broken -= OnBroken;
            food.Finished -= OnEaten;
        }

        void OnEaten(FoodItem snack)
        {
            if (step == Step.Eat) Enter(Step.Floor);
        }

        void OnBroken(Robot robot)
        {
            if (step == Step.Fight) Enter(Step.Eat);
            else if (step == Step.Janitor && robot is Janitor) Enter(Step.Server);
        }

        void Update()
        {
            bool isActive = step != Step.Done || Time.time < cheerUntil;
            // Not in creative mode, and not on a trip to another world.
            if (step == Step.Backrooms && gate != null && gate.IsAway) Enter(Step.Done);
            isActive &= AreOn && !settings.CreativeOn && (compass.Home == null || step == Step.Done);
            bench.PromisesWeapon = isActive && step <= Step.Fuse;
            bool show = isActive && !movement.MouseIsFree;
            if (show != isShown) box.gameObject.SetActive(isShown = show);
            if (step == Step.Backpack && backpack.IsOpen) hasLooked = true;
            if (!isActive) compass.Goal = null;
            else if (Time.time >= next)
            {
                next = Time.time + LookSeconds;
                if (step != Step.Done) Look();
                compass.Goal = Goal();
            }
            if (pop <= 0) return;
            pop = Mathf.Max(0, pop - Time.unscaledDeltaTime * 3);
            box.localScale = Vector3.one * (1 + pop * pop * 0.16f);
        }

        int Parts => player.Backpack.Items.Count(i => i.CanFuse);

        bool HasCard => player.Backpack.Items.Any(i => i.Id == Card);

        void Look()
        {
            if (step > Step.Fight)
            {
                LookAround();
                return;
            }
            var now = gear.Worn("weapon") != null ? Step.Fight
                : player.Backpack.Items.Any(i => gear.SlotOf(i) == "weapon") ? Step.Equip
                : bench.IsFusing ? Step.Fuse
                : Parts < (step == Step.Parts ? PartsNeeded : 2) ? Step.Parts
                : hasLooked ? Step.Fuse : Step.Backpack;
            if (now != step) Enter(now);
            else if (step == Step.Parts && Time.time >= cheerUntil) Write();
        }

        void LookAround()
        {
            if (step == Step.Floor && mood.Floor != 0) Enter(Step.Janitor);
            else if (step == Step.Janitor && (door == null || door.IsOpen || HasCard)) Enter(Step.Server);
            else if (step == Step.Server && (door == null || door.IsOpen)) Enter(Step.Backrooms);
            // The card is gone, for example because you started the game again: the Janitor has another one.
            else if (step == Step.Server && !HasCard && CardOnFloor() == null && Time.time >= cheerUntil) Enter(Step.Janitor);
        }

        PartItem CardOnFloor() => parts.Items.FirstOrDefault(p => p != null && p.Item.Id == Card);

        void Enter(Step now)
        {
            bool isForward = now > step;
            step = now;
            if (step == Step.Parts || step > Step.Fight) PlayerPrefs.SetInt(Saved, (int)step);
            if (isForward) (cheerUntil, pop) = (Time.time + CheerSeconds, 1);
            Write();
        }

        void Write()
        {
            int number = Mathf.Min((int)step + 1, (int)Step.Done);
            title.text = step == Step.Done ? "WELL DONE!" : $"MISSION {number} / {(int)Step.Done}";
            string words = step switch
            {
                Step.Parts => $"Pick up computer parts with [E]   {Mathf.Min(Parts, PartsNeeded)} / {PartsNeeded}",
                Step.Backpack => "Open your backpack with [Tab]",
                Step.Fuse => "Go to the workbench, press [F] and fuse your parts into a weapon",
                Step.Equip => "Open your backpack with [Tab], click your weapon and press [E]",
                Step.Fight => "Destroy a robot. Attack with the left mouse button",
                Step.Eat => "Eating heals you. Pick up some food with [E], then press [H]",
                Step.Floor => "Take the elevator or the escalators to another floor",
                Step.Janitor => "Beat the Janitor in the basement. He has a keycard",
                Step.Server => "Pick up the keycard and open the locked door in the basement",
                Step.Backrooms => "Take the elevator to the lowest floor and walk through a door to the Backrooms",
                _ => "Now the whole mall is yours. Good luck!"
            };
            task.text = Keys.Tell(words);
            bar.localScale = new Vector3((float)step / (int)Step.Done, 1, 1);
        }

        // --- The way ---

        // On another floor? Then the star first shows the way to the elevator.
        Vector3? Goal()
        {
            var goal = Place();
            Vector3 me = player.transform.position;
            if (goal is not { } place || Mathf.Abs(place.y - me.y) < 3.5f || elevators.Length == 0) return goal;
            return Nearest(elevators.Select(e => Level(e.Place, me.y)), me);
        }

        static Vector3 Level(Vector3 place, float height) => new(place.x, height, place.z);

        Vector3? Place()
        {
            Vector3 me = player.transform.position;
            switch (step)
            {
                case Step.Parts:
                    return Nearest(parts.Items.Where(p => p != null && p.Item.CanFuse).Select(p => p.transform.position), me);
                case Step.Fuse:
                    return Nearest(benches != null && benches.Tables.Length > 0 ? benches.Tables : new[] { bench.transform.position }, me);
                case Step.Fight:
                    return Nearest(robots.Robots.Where(r => r != null && r is not Boss).Select(r => r.transform.position), me);
                case Step.Eat:
                    return Nearest(parts.Items.Where(p => p != null && p.Item is FoodItem).Select(p => p.transform.position), me);
                case Step.Floor:
                    return Nearest(elevators.Select(e => Level(e.Place, me.y)), me);
                case Step.Janitor:
                    return Nearest(robots.Robots.Where(r => r is Janitor).Select(r => r.transform.position), me);
                case Step.Server:
                    return !HasCard && CardOnFloor() is { } card ? card.transform.position : door != null ? door.transform.position : null;
                case Step.Backrooms:
                    return gate != null ? Nearest(gate.Doors.Select(d => d.position), me) : null;
                default: return null;
            }
        }

        // Something on another floor is far away, even if it is right below you.
        static Vector3? Nearest(System.Collections.Generic.IEnumerable<Vector3> places, Vector3 me)
        {
            Vector3? best = null;
            float least = float.MaxValue;
            foreach (var place in places)
            {
                Vector3 way = place - me;
                float far = new Vector2(way.x, way.z).magnitude + (Mathf.Abs(way.y) > 2.5f ? 200 : 0);
                if (far < least) (best, least) = (place, far);
            }
            return best;
        }
    }
}
