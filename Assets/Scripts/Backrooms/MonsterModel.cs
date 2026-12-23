using System.Linq;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>A downloaded, animated monster. The names of its movements are the names of the files.</summary>
    [RequireComponent(typeof(Animation))]
    public class MonsterModel : MonoBehaviour
    {
        [SerializeField, Tooltip("How fast it walks and runs in the animation, in meters per second")] float walkPace = 0.5f, runPace = 2.6f;
        [SerializeField] float height = 1.8f;
        [SerializeField] SkinnedMeshRenderer skin;
        [SerializeField] Transform head, hips;

        Animation moves;

        float busyUntil;

        public Transform Head => head;
        public SkinnedMeshRenderer Skin => skin;

        public void Begin(float wantedHeight, Material[] other)
        {
            gameObject.SetActive(true);
            moves = GetComponent<Animation>();

            transform.localScale *= wantedHeight / height;
            (walkPace, runPace) = (walkPace * wantedHeight / height, runPace * wantedHeight / height);
            if (other is { Length: > 0 }) skin.sharedMaterials = skin.sharedMaterials.Select(_ => other[0]).ToArray();
            skin.updateWhenOffscreen = true; // its box is too small for the wide arms
            Play("Idle", 0);
            foreach (AnimationState state in moves) state.time = Random.value * state.length; // not all at the same moment
        }

        // The movements were made while walking forward. Here the game moves the monster, so its hips stay in the middle.
        void LateUpdate()
        {
            var place = transform.InverseTransformPoint(hips.position);
            hips.position = transform.TransformPoint(0, place.y, 0);
        }

        void Play(string move, float fade)
        {
            if (moves[move] != null && !moves.IsPlaying(move)) moves.CrossFade(move, fade);
        }

        public void Once(string move, float speed, float seconds)
        {
            if (moves[move] == null) return;
            (moves[move].time, moves[move].speed) = (0, speed);
            moves.CrossFade(move, 0.1f);
            busyUntil = Time.time + seconds;
        }

        public void Animate(float speed, bool isFrozen)
        {
            foreach (string name in new[] { "Walk", "Running", "Idle" })
                if (moves[name] != null) moves[name].speed = isFrozen ? 0 : name == "Walk" ? Mathf.Clamp(speed / walkPace, 0.5f, 3) : name == "Running" ? speed / runPace : 1;
            if (Time.time < busyUntil || isFrozen) return;
            Play(speed < 0.2f ? "Idle" : speed < walkPace * 3.4f ? "Walk" : "Running", 0.25f);
        }
    }
}
