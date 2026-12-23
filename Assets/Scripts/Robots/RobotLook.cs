using System;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>An animated model for one kind of robot. Without one, the robot gets a body of simple shapes.</summary>
    [Serializable]
    public class AnimatedModel
    {
        public string kind;
        public GameObject model;
        public Material material;
        [Tooltip("How high the model is before we change its size")] public float modelHeight = 1;
        [Tooltip("Above this speed it runs instead of walking")] public float runSpeed = 3;
        [Tooltip("How fast the feet move in the walk and in the run, in meters per second")] public float walkPace = 1.6f, runPace = 4;
    }

    /// <summary>Picks the animation that fits what the robot is doing.</summary>
    public class RobotLook : MonoBehaviour
    {
        const float Blend = 0.18f, FallSeconds = 2.4f;

        Animation moves;
        SkinnedMeshRenderer skin;
        AnimatedModel kind;
        Vector3 last;
        float speed, busyUntil;
        bool wasHit, wasLit;

        /// <summary>The Terminator always has red eyes, also when it did not see you yet.</summary>
        public bool HasRedEyes => kind.kind == "terminator";

        public void Setup(AnimatedModel kind, float height)
        {
            this.kind = kind;
            moves = GetComponentInChildren<Animation>();
            moves.cullingType = AnimationCullingType.BasedOnRenderers; // nobody sees it: nothing to compute
            skin = GetComponentInChildren<SkinnedMeshRenderer>();
            skin.sharedMaterials = System.Array.ConvertAll(skin.sharedMaterials, _ => kind.material);
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            transform.localScale *= height / kind.modelHeight;
            moves.Play("Idle");
        }

        void OnEnable() => last = transform.position;

        void LateUpdate()
        {
            if (Time.deltaTime == 0) return;
            Vector3 step = transform.position - last;
            last = transform.position;
            step.y = 0;
            speed = Mathf.Lerp(speed, step.magnitude / Time.deltaTime, Time.deltaTime * 8);
            if (Time.time < busyUntil) return;

            string wanted = speed < 0.25f ? "Idle" : speed < kind.runSpeed ? "Walk" : "Run";
            // The feet should keep up with the floor.
            moves[wanted].speed = wanted == "Idle" ? 1 : speed / (wanted == "Walk" ? kind.walkPace : kind.runPace);
            if (!moves.IsPlaying(wanted)) moves.CrossFade(wanted, Blend);
        }

        /// <summary>One movement, like a punch. After that it goes back to walking.</summary>
        public void Play(string clip, float seconds)
        {
            if (moves.GetClip(clip) == null) return;
            moves[clip].time = 0;
            moves[clip].speed = moves[clip].length / seconds;
            moves.CrossFade(clip, 0.08f);
            busyUntil = Time.time + seconds;
        }

        /// <summary>It lights up for a moment when you hit it.</summary>
        public void Show(bool hit)
        {
            if (hit == wasHit) return;
            wasHit = hit;
            wasLit = true;
            foreach (var own in skin.materials) own.SetColor("_EmissionColor", hit ? Color.white * 0.6f : Color.black); // ".materials" are this robot's own copies
        }

        void OnDestroy()
        {
            if (skin == null || !wasLit) return;
            foreach (var own in skin.materials) Destroy(own);
        }

        /// <summary>The robot is gone, but its body still falls over.</summary>
        public void Fall()
        {
            transform.SetParent(null);
            Play("Death", 1.3f);
            busyUntil = float.MaxValue;
            Destroy(gameObject, FallSeconds);
        }
    }
}
