using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// The first steps in the mall: find parts, fuse them into a weapon, fight. One short task stands in the corner, and
    /// a yellow mark on the compass shows the way. Which task it is follows from what you have, so you can't get stuck.
    /// </summary>
    public class Missions : MonoBehaviour
    {
        enum Step { Parts, Backpack, Fuse, Equip, Fight, Done }

        const int PartsNeeded = 3;
        const float LookSeconds = 0.25f, CheerSeconds = 1.6f;
        const string Saved = "missionsDone";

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
        Step step;
        bool hasLooked, isShown;
        float next, cheerUntil, pop;

        /// <summary>Saved: the first steps are only for new players.</summary>
        public static bool AreDone
        {
            get => PlayerPrefs.GetInt(Saved, 0) == 1;
            set => PlayerPrefs.SetInt(Saved, value ? 1 : 0);
        }

        void Start()
        {
            settings = FindAnyObjectByType<GameSettings>();
            benches = bench.GetComponent<MallWorkbenches>();
            step = AreDone ? Step.Done : Step.Parts;
            robots.Broken += OnBroken;
            box.gameObject.SetActive(false);
            Write();
        }

        void OnDestroy() => robots.Broken -= OnBroken;

        void OnBroken(Robot robot)
        {
            if (step != Step.Fight) return;
            AreDone = true;
            PlayerPrefs.Save();
            Enter(Step.Done);
        }

        void Update()
        {
            bool isActive = step != Step.Done || Time.time < cheerUntil;
            // Not in creative mode, and not on a trip to another world.
            isActive &= !settings.CreativeOn && compass.Home == null;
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

        void Look()
        {
            var now = gear.Worn("weapon") != null ? Step.Fight
                : player.Backpack.Items.Any(i => gear.SlotOf(i) == "weapon") ? Step.Equip
                : bench.IsFusing ? Step.Fuse
                : Parts < (step == Step.Parts ? PartsNeeded : 2) ? Step.Parts
                : hasLooked ? Step.Fuse : Step.Backpack;
            if (now != step) Enter(now);
            else if (step == Step.Parts && Time.time >= cheerUntil) Write();
        }

        void Enter(Step now)
        {
            bool isForward = now > step;
            step = now;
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
                _ => "Now the whole mall is yours. Good luck!"
            };
            task.text = Keys.Tell(words);
            bar.localScale = new Vector3((float)step / (int)Step.Done, 1, 1);
        }

        // --- The way ---

        Vector3? Goal()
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
