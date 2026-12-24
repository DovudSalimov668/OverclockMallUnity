using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>Music, the hum of the lamps, a deep dread, and a heart that beats faster when something is near.</summary>
    public class BackroomsSound : MonoBehaviour
    {
        const float MusicVolume = 0.42f;

        [SerializeField] AudioSource music, hum, dread, heart, chase, once;
        [SerializeField] AudioClip find, win;
        [SerializeField, Tooltip("The first one is for the menu and the end, the others for the levels")] AudioClip[] songs;

        [SerializeField, Tooltip("Recordings. Where one is missing, SynthSounds computes a sound")] AudioClip lampHum, deepAir, heartbeat, growl, knock, whisper;
        [SerializeField] AudioClip[] screams, groans;

        AudioClip nextSong;
        float fear, nextNoise;
        bool isHunted, isSilent;

        /// <summary>True while the start menu shows another place than the Backrooms.</summary>
        public bool IsSilent
        {
            set
            {
                isSilent = value;
                foreach (var source in new[] { music, hum, dread, heart, chase, once }) source.mute = value;
            }
        }

        void Awake()
        {
            // "== null" and not "??": Unity's missing objects only look like null.
            hum.clip = lampHum == null ? SynthSounds.Hum() : lampHum;
            dread.clip = deepAir == null ? SynthSounds.Dread() : deepAir;
            heart.clip = heartbeat == null ? SynthSounds.Heartbeat() : heartbeat;
            chase.clip = growl == null ? SynthSounds.Strings() : growl;
            if (knock == null) knock = SynthSounds.Knock();
            if (whisper == null) whisper = SynthSounds.Whisper();
            if (screams.Length == 0) screams = new[] { SynthSounds.Scream() };
            if (groans.Length == 0) groans = new[] { SynthSounds.Groan() };
        }

        /// <param name="level">-1 is the menu</param>
        public void Play(LevelLook look, int level)
        {
            hum.pitch = look.humPitch;
            hum.volume = 0.13f * Mathf.Clamp01(look.lampsOn + 0.15f);
            foreach (var source in new[] { hum, dread, heart, chase })
                if (!source.isPlaying) source.Play();
            if (songs.Length > 0) nextSong = level < 0 || songs.Length == 1 ? songs[0] : songs[1 + level % (songs.Length - 1)];
            nextNoise = Time.time + Random.Range(12f, 25f);
        }

        public void Ending()
        {
            SetFear(0, false);
            if (songs.Length > 0) nextSong = songs[0];
        }

        void Update()
        {
            // The old song fades out first. While something hunts you, the music makes room for the strings.
            bool changes = nextSong != music.clip;
            music.volume = Mathf.MoveTowards(music.volume, changes ? 0 : isHunted ? MusicVolume * 0.35f : MusicVolume, Time.deltaTime * 0.35f);
            if (changes && music.volume < 0.01f)
            {
                music.clip = nextSong;
                music.Play();
            }
            chase.volume = Mathf.MoveTowards(chase.volume, isHunted ? 0.25f + fear * 0.4f : 0, Time.deltaTime * (isHunted ? 1.2f : 0.3f));
            chase.pitch = 0.9f + fear * 0.25f;
            heart.volume = Mathf.MoveTowards(heart.volume, fear * 0.9f, Time.deltaTime);
            heart.pitch = Mathf.Lerp(0.9f, 1.9f, fear);
            dread.volume = Mathf.MoveTowards(dread.volume, 0.2f + fear * 0.5f, Time.deltaTime * 0.4f);
            if (Time.time < nextNoise || isSilent) return;

            // Something far away, or somebody very close. So you never feel alone.
            nextNoise = Time.time + Random.Range(16f, 38f);
            int kind = Random.Range(0, 3);
            Once(kind == 0 ? Any(groans) : kind == 1 ? knock : whisper, kind == 2 ? 0.5f : 0.35f, Random.Range(0.7f, 1.15f), Random.value < 0.5f ? -0.85f : 0.85f);
        }

        static AudioClip Any(AudioClip[] clips) => clips[Random.Range(0, clips.Length)];

        void Once(AudioClip clip, float volume, float pitch = 1, float side = 0)
        {
            (once.pitch, once.panStereo) = (pitch, side);
            once.PlayOneShot(clip, volume);
        }

        public void SetFear(float amount, bool hunted) => (fear, isHunted) = (hunted ? Mathf.Max(0.35f, amount) : amount * 0.5f, hunted);
        public void Find() => Once(find, 0.7f);
        public void Tape() => Once(find, 0.8f, 0.85f);
        public void Win() => Once(win, 0.7f);
        public void Startle() => Once(Any(groans), 0.8f, 1.7f);
        public void Grab() => Once(Any(screams), 0.7f, 1.25f);
        public void Scream() => Once(Any(screams), 1);
        public void Knock() => Once(knock, 1);
        public void Whisper() => Once(whisper, 0.8f, 1, Random.value < 0.5f ? -0.9f : 0.9f);
    }
}
