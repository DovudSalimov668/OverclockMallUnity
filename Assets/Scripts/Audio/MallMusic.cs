using UnityEngine;

namespace OverclockMall
{
    /// <summary>Music in the background: one piece for the mall, one for the basement, and one while robots are after you.</summary>
    public class MallMusic : MonoBehaviour
    {
        const float FadeSeconds = 2.5f, CalmAfterSeconds = 6, BasementBelow = -2.5f;

        [SerializeField] AudioSource mall, basement, fight;
        [SerializeField, Tooltip("The ventilation, upstairs and downstairs")] AudioSource mallAir, basementAir;
        [SerializeField] Transform player;
        [SerializeField] RobotSpawner robots;
        [SerializeField, Range(0, 1)] float volume = 0.22f, airVolume = 0.16f;

        float fightUntil, nextCheck;

        void Awake() => PlayOptions.Prepare(mall, basement, fight);

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + 0.5f;
                if (robots.IsOn)
                    foreach (var robot in robots.Robots)
                        if (robot.IsAngry && robot.isActiveAndEnabled) fightUntil = Time.time + CalmAfterSeconds;
            }
            var now = Time.time < fightUntil ? fight : player.position.y < BasementBelow ? basement : mall;
            float loud = volume * PlayOptions.Music;
            Fade(mall, now, loud);
            Fade(basement, now, loud);
            Fade(fight, now, loud);
            var air = player.position.y < BasementBelow ? basementAir : mallAir;
            Fade(mallAir, air, airVolume);
            Fade(basementAir, air, airVolume);
        }

        // One gets louder while the others get quieter. A silent one stops, that costs nothing.
        static void Fade(AudioSource source, AudioSource now, float volume)
        {
            if (source.clip == null) return;
            float goal = source == now ? volume : 0;
            source.volume = Mathf.MoveTowards(source.volume, goal, 0.22f * Time.unscaledDeltaTime / FadeSeconds);
            if (source.volume > 0 && !source.isPlaying) source.Play();
            else if (source.volume == 0 && source.isPlaying) source.Pause(); // it goes on from there next time
        }
    }
}
