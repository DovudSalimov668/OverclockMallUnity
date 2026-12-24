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
        [Tooltip("The lights in the model itself show the mood: they turn red")] public bool hasLights;
    }

    /// <summary>Picks the animation that fits what the robot is doing.</summary>
    public class RobotLook : MonoBehaviour
    {
        const float Blend = 0.18f, FallSeconds = 2.4f;

        Animation moves;
        Renderer[] skins; // some robots consist of several pieces
        Color[] glows;
        Texture[] glowPictures;
        static readonly int glowColor = Shader.PropertyToID("_EmissionColor"), glowPicture = Shader.PropertyToID("_EmissionMap");
        AnimatedModel kind;
        Vector3 last;
        float speed, busyUntil;
        bool wasHit, wasLit, isRed;

        /// <summary>The Terminator always has red eyes, also when it did not see you yet.</summary>
        public bool HasRedEyes => kind.kind == "terminator";

        public void Setup(AnimatedModel kind, float height)
        {
            this.kind = kind;
            moves = GetComponentInChildren<Animation>();
            moves.cullingType = AnimationCullingType.BasedOnRenderers; // nobody sees it: nothing to compute
            skins = System.Array.FindAll(GetComponentsInChildren<Renderer>(), r => r.name != "Eyes");
            foreach (var skin in skins)
            {
                if (kind.material != null) skin.sharedMaterials = System.Array.ConvertAll(skin.sharedMaterials, _ => kind.material);
                skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }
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
            if (step.sqrMagnitude > 4) step = Vector3.zero; // it was put somewhere else, that is not walking
            speed = Mathf.Lerp(speed, step.magnitude / Time.deltaTime, Time.deltaTime * 8);
            if (Time.time < busyUntil) return;

            string wanted = speed < 0.25f || !CanWalk ? "Idle" : speed < kind.runSpeed ? "Walk" : "Run";
            // The feet should keep up with the floor.
            moves[wanted].speed = wanted == "Idle" ? 1 : speed / (wanted == "Walk" ? kind.walkPace : kind.runPace);
            if (!moves.IsPlaying(wanted)) moves.CrossFade(wanted, Blend);
        }

        bool CanWalk => moves.GetClip("Walk") != null;

        // Every maker gives the movements other names.
        string Known(string clip)
        {
            if (moves.GetClip(clip) != null) return clip;
            string other = clip switch
            {
                "Punch" or "Kick" or "Shoot" or "Cast" => "Attack",
                "Pickup" => "Charge",
                "Charge" => "Charging",
                "Hit" => "HitRecieve_1",
                "HitRecieve_1" => "Hit",
                "Death" => "TurnOff",
                _ => null
            };
            return other != null && moves.GetClip(other) != null ? other : null;
        }

        /// <summary>A shot hit it: it twitches, unless it is doing something important.</summary>
        public void Flinch()
        {
            if (Time.time >= busyUntil + 0.8f) Play("Hit", 0.25f);
        }

        /// <summary>It is broken and doesn't move by itself anymore.</summary>
        public void Freeze()
        {
            moves.Stop();
            enabled = false;
        }

        /// <summary>One movement, like a punch. After that it goes back to walking.</summary>
        public void Play(string clip, float seconds)
        {
            clip = Known(clip);
            if (clip == null) return;
            moves[clip].time = 0;
            moves[clip].speed = moves[clip].length / seconds;
            moves.CrossFade(clip, 0.08f);
            busyUntil = Time.time + seconds;
        }

        /// <summary>It lights up for a moment when you hit it. Robots with lights of their own show their mood with them.</summary>
        public void Show(bool hit, bool angry)
        {
            bool red = kind.hasLights && angry;
            if (hit == wasHit && red == isRed) return;
            (wasHit, isRed) = (hit, red);
            int i = 0;
            if (!wasLit)
            {
                // From now on this robot has its own copies of the materials.
                wasLit = true;
                var first = System.Array.ConvertAll(Own, m => (m.GetColor(glowColor), m.GetTexture(glowPicture)));
                (glows, glowPictures) = (System.Array.ConvertAll(first, p => p.Item1), System.Array.ConvertAll(first, p => p.Item2));
            }
            foreach (var own in Own)
            {
                own.SetTexture(glowPicture, hit ? null : glowPictures[i]); // without the picture, everything glows
                own.SetColor(glowColor, hit ? Color.white * 0.6f : red ? new Color(1, 0.05f, 0.03f) * glows[i].maxColorComponent : glows[i]);
                i++;
            }
        }

        Material[] ownMaterials;
        Material[] Own => ownMaterials ??= System.Linq.Enumerable.ToArray(System.Linq.Enumerable.SelectMany(skins, s => s.materials));

        void OnDestroy()
        {
            if (ownMaterials == null) return;
            foreach (var own in ownMaterials) Destroy(own);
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
