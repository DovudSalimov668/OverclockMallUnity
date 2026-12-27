using System;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall.Campus
{
    /// <summary>
    /// The campus as a whole. It knows which room you are in and shows its name, makes the light warmer
    /// inside, and hides the inside of buildings that you can't look into from here.
    /// </summary>
    public class CampusArea : MonoBehaviour
    {
        [Serializable]
        public class Room
        {
            public string name, building, title, note;
            public int level;
            public Vector2[] outline;
            public float floor, height;
            [Tooltip("A good place to stand in it")] public Vector3 place;
            public float turn;
        }

        /// <summary>The inside of one floor of one building.</summary>
        [Serializable]
        public class Zone
        {
            public string name;
            public int level;
            public Rect ground;
            public GameObject walls;
            [NonSerialized] public bool isShown;
            public string Building => name[..1];
        }

        [Serializable]
        public struct Mood { public Color above, around, below; }

        public const string Outside = "X", Gallery = "P";
        const float CheckSeconds = 0.15f, InsideSeen = 62;

        [SerializeField, Tooltip("The smallest first: a room lies inside its floor")] Room[] rooms = { };
        [SerializeField] Zone[] zones = { };
        [SerializeField] CampusThings things;
        [SerializeField] MallLights lamps;
        [SerializeField] Transform arrival, exit;
        [SerializeField, Tooltip("Its children are places for computer parts")] Transform places;
        [SerializeField, Tooltip("Its children are the posts of the robots")] WalkMap map;
        [SerializeField] Mood day, inside;
        [SerializeField] CanvasGroup label;
        [SerializeField] Text title, line;

        Transform eyes;
        float nextCheck, shownAt = -100, warmth;

        public Room[] Rooms { get => rooms; set => rooms = value; }
        public Zone[] Zones { get => zones; set => zones = value; }
        public Mood Day { set => day = value; }
        public Mood Inside { set => inside = value; }
        /// <summary>Where you arrive, and the arch that takes you back.</summary>
        public Transform Arrival => arrival;
        public Transform Exit => exit;
        public Transform Places => places;
        public WalkMap Map => map;
        /// <summary>The room you are in, or null.</summary>
        public Room Here { get; private set; }

        void Awake()
        {
            eyes = Camera.main.transform;
            lamps.Eyes = eyes;
            label.alpha = 0;
            things.Show("ext", true);
            foreach (var zone in zones) Show(zone, false, true);
        }

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckSeconds;
                Look();
            }
            float age = Time.time - shownAt;
            label.alpha = Mathf.Clamp01(age * 4) * Mathf.Clamp01(5 - age);

            bool isInside = Here != null && Here.building != Outside;
            warmth = Mathf.MoveTowards(warmth, isInside ? 1 : 0, Time.deltaTime * 1.5f);
            RenderSettings.ambientSkyColor = Color.Lerp(day.above, inside.above, warmth);
            RenderSettings.ambientEquatorColor = Color.Lerp(day.around, inside.around, warmth);
            RenderSettings.ambientGroundColor = Color.Lerp(day.below, inside.below, warmth);
        }

        void Look()
        {
            Vector3 here = transform.InverseTransformPoint(eyes.position);
            var room = Array.Find(rooms, r => here.y > r.floor && here.y < r.floor + r.height && Contains(r.outline, here.x, here.z));
            if (room != Here)
            {
                Here = room;
                if (room != null)
                {
                    title.text = room.name;
                    line.text = room.building == Outside ? "Outdoors" : room.building is Gallery or "R" or "S" or "T" ? room.title : $"{room.title}, floor {room.level + 1}";
                    shownAt = Time.time;
                }
            }

            bool outside = room == null || room.building == Outside;
            foreach (var zone in zones)
            {
                var ground = zone.ground;
                float dx = Mathf.Max(ground.xMin - here.x, 0, here.x - ground.xMax), dz = Mathf.Max(ground.yMin - here.z, 0, here.z - ground.yMax);
                float far = Mathf.Sqrt(dx * dx + dz * dz);
                bool isShown = far < InsideSeen;
                if (!outside && zone.Building == room.building) isShown = Mathf.Abs(zone.level - room.level) <= 1; // the stairs show the next floor
                else if (!outside) isShown = far < InsideSeen * 0.6f && zone.level <= room.level + 1;
                else if (far > InsideSeen * 0.6f && zone.level > 1) isShown = false;
                Show(zone, isShown);
            }
        }

        void Show(Zone zone, bool isShown, bool always = false)
        {
            if (zone.isShown == isShown && !always) return;
            zone.isShown = isShown;
            zone.walls.SetActive(isShown);
            things.Show(zone.name, isShown);
        }

        static bool Contains(Vector2[] outline, float x, float z)
        {
            bool isIn = false;
            for (int i = 0, j = outline.Length - 1; i < outline.Length; j = i++)
            {
                Vector2 a = outline[i], b = outline[j];
                if (a.y > z != b.y > z && x < (b.x - a.x) * (z - a.y) / (b.y - a.y) + a.x) isIn = !isIn;
            }
            return isIn;
        }
    }
}
