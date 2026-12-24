using System.Collections;
using OverclockMall.Snow;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall
{
    /// <summary>
    /// The arch on Ice World. Walk through it and you stand on top of the mountain with a snowboard.
    /// The mall waits meanwhile. For a medal you get computer parts when you come back.
    /// </summary>
    public class SnowGate : MonoBehaviour
    {
        const float Reach = 1.1f;
        const string MountainScene = "Mountain";

        [SerializeField] PlayerMovement player;
        [SerializeField] Hud hud;
        [SerializeField, Tooltip("Blue arrow = where you come out")] Transform arch;
        [SerializeField] AudioSource sound;

        readonly MallSleep mall = new();
        int bestMedal;

        public bool IsAway { get; private set; }
        public Transform Arch => arch;

        /// <summary>You came back. The number says which medal you won (0 = none).</summary>
        public event System.Action<int> CameBack;

        void Update()
        {
            if (!IsAway && Time.timeScale > 0 && (player.transform.position - arch.position).sqrMagnitude < Reach * Reach) Enter();
        }

        public void Enter()
        {
            if (IsAway) return;
            (IsAway, bestMedal) = (true, 0);
            if (sound.clip != null) sound.Play();
            mall.Begin(gameObject);
            StartCoroutine(Load());
        }

        IEnumerator Load()
        {
            yield return SceneManager.LoadSceneAsync(MountainScene, LoadSceneMode.Additive);
            SceneManager.SetActiveScene(SceneManager.GetSceneByName(MountainScene));
            var game = FindAnyObjectByType<SnowGame>();
            game.Changed += () => bestMedal = Mathf.Max(bestMedal, game.Medal);
        }

        /// <summary>Back to the mall. False if the mountain was started on its own.</summary>
        public static bool TryReturn()
        {
            var gate = FindAnyObjectByType<SnowGate>();
            if (gate == null || !gate.IsAway) return false;
            gate.StartCoroutine(gate.Return());
            return true;
        }

        IEnumerator Return()
        {
            var mountain = SceneManager.GetActiveScene();
            SceneManager.SetActiveScene(gameObject.scene);
            yield return SceneManager.UnloadSceneAsync(mountain);
            mall.End();
            player.JumpTo(arch.position + arch.forward * 2.2f);
            player.transform.rotation = Quaternion.Euler(0, arch.eulerAngles.y, 0);
            IsAway = false;
            hud.ShowMessage("Back on Ice World. Walk through the arch to ride again.");
            CameBack?.Invoke(bestMedal);
        }
    }
}
