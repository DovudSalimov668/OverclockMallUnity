using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Steps, rotors and motors of the robots close to you. A few loudspeakers move to the nearest robots, so a hundred robots cost no more than six.</summary>
    public class RobotNoise : MonoBehaviour
    {
        const float Range = 24, CheckSeconds = 0.25f;

        [SerializeField] RobotSpawner robots;
        [SerializeField] Transform player;
        [SerializeField, Tooltip("Each one follows one robot")] AudioSource[] speakers;
        [SerializeField] AudioClip rotor, motor;
        [SerializeField] AudioClip[] steps, heavySteps;

        /// <summary>One loudspeaker, and the robot it follows.</summary>
        class Follower
        {
            public Robot robot;
            public Vector3 last;
            public float walked, speed;
        }

        readonly List<Robot> near = new();
        Follower[] followers;
        float nextCheck;

        /// <summary>How many robots you can hear right now.</summary>
        public int Heard { get; private set; }

        void Awake() => followers = System.Array.ConvertAll(speakers, _ => new Follower());

        void LateUpdate()
        {
            if (Time.deltaTime == 0) return;
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckSeconds;
                Choose();
            }
            for (int i = 0; i < followers.Length; i++) Follow(followers[i], speakers[i]);
        }

        // The nearest robots. One that is already heard keeps its loudspeaker.
        void Choose()
        {
            near.Clear();
            if (robots.IsOn)
                foreach (var robot in robots.Robots)
                    if (robot != null && robot.isActiveAndEnabled && Distance(robot) < Range * Range) near.Add(robot);
            near.Sort((a, b) => Distance(a).CompareTo(Distance(b)));
            if (near.Count > speakers.Length) near.RemoveRange(speakers.Length, near.Count - speakers.Length);
            Heard = near.Count;

            for (int i = 0; i < followers.Length; i++)
                if (followers[i].robot == null || !near.Remove(followers[i].robot)) Let(followers[i], speakers[i]);
            for (int i = 0; i < followers.Length && near.Count > 0; i++)
            {
                if (followers[i].robot != null) continue;
                Take(followers[i], speakers[i], near[0]);
                near.RemoveAt(0);
            }
        }

        float Distance(Robot robot) => (robot.transform.position - player.position).sqrMagnitude;

        static void Let(Follower follower, AudioSource speaker)
        {
            follower.robot = null;
            speaker.Stop();
        }

        void Take(Follower follower, AudioSource speaker, Robot robot)
        {
            (follower.robot, follower.last, follower.walked, follower.speed) = (robot, robot.transform.position, 0, 0);
            var loop = robot is Drone ? rotor : robot is Mech or Terminator or Crawler or Walker ? null : motor;
            (speaker.clip, speaker.loop, speaker.volume) = (loop, true, loop == null ? 1 : 0);
            if (loop == null) return;
            speaker.time = Random.Range(0, loop.length * 0.9f); // two drones never sound in step
            speaker.Play();
        }

        void Follow(Follower follower, AudioSource speaker)
        {
            var robot = follower.robot;
            if (robot == null) { if (speaker.isPlaying) speaker.Stop(); return; }
            Vector3 place = robot.transform.position, way = place - follower.last;
            follower.last = place;
            speaker.transform.position = place;
            way.y = 0;
            float moved = way.magnitude;
            if (moved > 3) return; // it was put somewhere else
            follower.speed = Mathf.Lerp(follower.speed, moved / Time.deltaTime, Time.deltaTime * 6);

            if (speaker.clip != null)
            {
                // The faster it goes, the higher the motor sounds.
                speaker.volume = Mathf.MoveTowards(speaker.volume, robot is Drone ? 0.5f : 0.3f, Time.deltaTime);
                speaker.pitch = (robot is Drone ? 0.95f : 0.85f) + Mathf.Min(follower.speed, 8) * 0.05f + (robot.IsAngry ? 0.12f : 0);
                return;
            }
            follower.walked += moved;
            bool heavy = robot is Mech or Walker;
            var clips = heavy ? heavySteps : steps;
            if (clips.Length == 0 || follower.walked < (heavy ? 1.5f : 0.75f) + follower.speed * 0.17f) return;
            follower.walked = 0;
            speaker.pitch = Random.Range(0.93f, 1.07f) * (robot is Boss ? 0.8f : robot is Crawler ? 1.4f : 1);
            speaker.PlayOneShot(clips[Random.Range(0, clips.Length)], heavy ? 1 : robot.IsAngry ? 0.75f : 0.5f);
        }
    }
}
