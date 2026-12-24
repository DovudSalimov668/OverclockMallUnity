using System;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall.Snow
{
    /// <summary>The rules of the run: gates, coins, trees in the way, the time, the points and the medal.</summary>
    public class SnowGame : MonoBehaviour
    {
        public enum Stage { Ready, Riding, Finished }

        const float CoinReach = 1.7f, CoinView = 190, GateHalf = 3.4f, TreeHigh = 5;
        const int CoinPoints = 25, GatePoints = 60;
        static readonly int[] MedalAt = { 3000, 6000, 10000 };

        [SerializeField] SnowRider rider;
        [SerializeField] SnowLook look;
        [SerializeField, Tooltip("x and z = the place, y = the radius. Sorted by z")] Vector3[] trees = { };
        [SerializeField, Tooltip("Sorted by z")] Vector3[] coins = { };
        [SerializeField, Tooltip("The middle between two poles. Sorted by z")] Vector3[] gates = { };
        [SerializeField] Mesh coinMesh;
        [SerializeField] Material coinMaterial;
        [SerializeField] AudioSource sound;
        [SerializeField] AudioClip coinSound, gateSound, trickSound, goalSound;

        InputAction jump, move;
        bool[] taken = { };
        int firstTree, nextGate;
        float lastZ;

        public Stage Now { get; private set; }
        public int Score { get; private set; }
        public int Coins { get; private set; }
        public int GatesPassed { get; private set; }
        public int GateCount => gates.Length;
        public int CoinCount => coins.Length;
        public float Seconds { get; private set; }
        public float Progress => Mathf.Clamp01(rider.transform.position.z / SnowSlope.Finish);
        public float Kmh => rider.Velocity.magnitude * 3.6f;
        public int BestScore { get => PlayerPrefs.GetInt("snowBestScore", 0); private set => PlayerPrefs.SetInt("snowBestScore", value); }
        public float BestSeconds { get => PlayerPrefs.GetFloat("snowBestTime", 0); private set => PlayerPrefs.SetFloat("snowBestTime", value); }
        public bool IsRecord { get; private set; }
        /// <summary>0 = none, 1 = bronze, 2 = silver, 3 = gold.</summary>
        public int Medal { get; private set; }

        public Vector3[] Trees { set => trees = value; }
        public Vector3[] CoinPlaces { get => coins; set => coins = value; }
        public Vector3[] GatePlaces { get => gates; set => gates = value; }

        /// <summary>Something worth showing: its name and its points.</summary>
        public event Action<string, int> Scored;
        public event Action Changed;

        void Start()
        {
            jump = InputSystem.actions.FindAction("Player/Jump", true);
            move = InputSystem.actions.FindAction("Player/Move", true);
            rider.Landed += (name, points) =>
            {
                if (points <= 0) return;
                Add(name, points);
                sound.PlayOneShot(trickSound, 0.5f);
            };
            rider.Crashed += _ => Scored?.Invoke("WIPEOUT", 0);
            Restart();
        }

        public void Restart()
        {
            Time.timeScale = 1;
            taken = new bool[coins.Length];
            (Now, Score, Coins, GatesPassed, Seconds, firstTree, nextGate, lastZ, IsRecord, Medal) = (Stage.Ready, 0, 0, 0, 0, 0, 0, 0, false, 0);
            rider.IsRiding = false;
            rider.PutAt(0, 4);
            look.Snap();
            Changed?.Invoke();
        }

        void Add(string name, int points)
        {
            Score += points;
            Scored?.Invoke(name, points);
        }

        void Update()
        {
            DrawCoins();
            if (Time.timeScale == 0) return;
            if (Now == Stage.Ready && (jump.WasPressedThisFrame() || move.ReadValue<Vector2>().y > 0.5f)) Go();
            if (Now != Stage.Riding) return;
            Seconds += Time.deltaTime;
            Vector3 place = rider.transform.position;
            HitTrees(place);
            TakeCoins(place);
            PassGates(place);
            lastZ = place.z;
            if (place.z > SnowSlope.Finish) Finish();
        }

        public void Go()
        {
            Now = Stage.Riding;
            rider.IsRiding = true;
            Changed?.Invoke();
        }

        void HitTrees(Vector3 place)
        {
            while (firstTree < trees.Length && trees[firstTree].z < place.z - 6) firstTree++;
            for (int i = firstTree; i < trees.Length && trees[i].z < place.z + 4; i++)
            {
                var tree = trees[i];
                float x = place.x - tree.x, z = place.z - tree.z, reach = tree.y + 0.35f;
                if (x * x + z * z > reach * reach || place.y > SnowSlope.Height(tree.x, tree.z) + TreeHigh) continue;
                rider.Bump(new Vector3(tree.x, 0, tree.z), reach + 0.05f);
                return;
            }
        }

        void TakeCoins(Vector3 place)
        {
            for (int i = 0; i < coins.Length; i++)
            {
                if (taken[i] || Mathf.Abs(coins[i].z - place.z) > 3 || (coins[i] - place - Vector3.up * 0.8f).sqrMagnitude > CoinReach * CoinReach) continue;
                taken[i] = true;
                Coins++;
                Score += CoinPoints;
                sound.pitch = 1 + Coins % 8 * 0.06f; // a row of coins plays a small scale
                sound.PlayOneShot(coinSound, 0.45f);
            }
        }

        void PassGates(Vector3 place)
        {
            while (nextGate < gates.Length && place.z > gates[nextGate].z)
            {
                var gate = gates[nextGate++];
                if (lastZ > gate.z || Mathf.Abs(place.x - gate.x) > GateHalf) continue;
                GatesPassed++;
                Add($"GATE {GatesPassed}", GatePoints);
                sound.pitch = 1;
                sound.PlayOneShot(gateSound, 0.5f);
            }
        }

        void Finish()
        {
            Now = Stage.Finished;
            rider.IsRiding = false;
            // Fast riders get up to 3000 points more.
            Score += Mathf.RoundToInt(Mathf.Clamp(120 - Seconds, 0, 60) * 50 / 10) * 10;
            while (Medal < MedalAt.Length && Score >= MedalAt[Medal]) Medal++;
            IsRecord = Score > BestScore;
            if (IsRecord) BestScore = Score;
            if (BestSeconds == 0 || Seconds < BestSeconds) BestSeconds = Seconds;
            sound.pitch = 1;
            sound.PlayOneShot(goalSound, 0.7f);
            Changed?.Invoke();
        }

        void DrawCoins()
        {
            float from = rider.transform.position.z - 12, turn = Time.time * 170;
            var draw = new RenderParams(coinMaterial) { worldBounds = new Bounds(rider.transform.position, Vector3.one * 600) };
            for (int i = 0; i < coins.Length; i++)
            {
                if (taken[i] || coins[i].z < from || coins[i].z > from + CoinView) continue;
                Graphics.RenderMesh(draw, coinMesh, 0, Matrix4x4.TRS(coins[i] + Vector3.up * (Mathf.Sin(Time.time * 2 + i) * 0.08f), Quaternion.Euler(0, turn + i * 24, 0), Vector3.one));
            }
        }
    }
}
