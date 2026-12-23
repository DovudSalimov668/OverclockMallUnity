using UnityEngine;

namespace OverclockMall
{
    /// <summary>Plays a footstep after every stride. The same rules as StepTimer in the browser game.</summary>
    [RequireComponent(typeof(CharacterController))]
    public class Footsteps : MonoBehaviour
    {
        [SerializeField] AudioSource source;
        [SerializeField] AudioClip[] clips;
        [SerializeField, Range(0, 1)] float stepVolume = 0.25f, landVolume = 0.5f;

        CharacterController body;
        float walked, airTime;
        int last = -1;

        void Awake() => body = GetComponent<CharacterController>();

        // LateUpdate, so PlayerMovement has already moved the body.
        void LateUpdate()
        {
            if (Time.timeScale == 0) return; // the pause menu is open
            Vector3 velocity = body.velocity;
            float speed = new Vector2(velocity.x, velocity.z).magnitude;
            bool grounded = body.isGrounded, landed = grounded && airTime > 0.15f; // a tiny bump is no landing
            airTime = grounded ? 0 : airTime + Time.deltaTime;

            if (landed)
            {
                walked = 0;
                Play(landVolume);
            }
            else if (!grounded || speed < 0.4f)
            {
                walked = 0.6f; // so the first step comes soon after you start
            }
            else
            {
                walked += speed * Time.deltaTime;
                float stride = 0.9f + speed * 0.19f; // the faster you run, the longer your steps
                if (walked < stride) return;
                walked %= stride;
                Play(stepVolume);
            }
        }

        void Play(float volume)
        {
            if (clips.Length == 0) return;
            // Never the same clip twice in a row: that sounds like a machine.
            int index = Random.Range(0, clips.Length);
            if (index == last) index = (index + 1) % clips.Length;
            last = index;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(clips[index], volume);
        }
    }
}
