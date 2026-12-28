using System.Collections;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>
    /// Now and then something happens that is not dangerous: the lamps go out, a note appears on
    /// the tape, or a figure stands at the end of the corridor and is gone when you come closer.
    /// </summary>
    public class Scares : MonoBehaviour
    {
        static readonly string[] notes = { "IT HEARS YOU RUN", "TURN AROUND", "YOU HAVE BEEN HERE BEFORE", "DO NOT TRUST THE LIGHT", "WHO IS HOLDING THE CAMERA?", "IT IS COUNTING YOUR STEPS", "THIS TAPE HAS NO END" };

        [SerializeField] BackroomsGame game;
        [SerializeField] LevelLights lights;
        [SerializeField] PlayerBody player;
        public PlayerBody Player { set => player = value; }
        [SerializeField] VhsScreen vhs;
        [SerializeField] BackroomsSound sound;
        [SerializeField] MonsterBody figureModel;

        MonsterBody figure;
        float next, figureUntil;
        bool isBehind;

        void Update()
        {
            if (!game.IsPlaying)
            {
                next = Time.time + Random.Range(18f, 30f);
                Vanish();
                return;
            }
            if (isBehind && figure != null && player.CanSee(figure.transform.position + Vector3.up * 1.6f))
            {
                isBehind = false;
                sound.Grab();
                figureUntil = Time.time + 0.35f;
            }
            bool isClose = figure != null && !isBehind && (figure.transform.position - player.transform.position).magnitude < (figureUntil - Time.time < 0.4f ? 0 : 7);
            if (figure != null && (Time.time > figureUntil || isClose)) Vanish();
            if (Time.time < next) return;
            next = Time.time + Random.Range(16f, 36f);
            switch (Random.Range(0, 7))
            {
                case 0:
                    lights.GoOut(Random.Range(1.5f, 4f));
                    sound.Startle();
                    break;
                case 1:
                    vhs.Note(notes[Random.Range(0, notes.Length)], 3);
                    vhs.Burst(0.45f);
                    break;
                case 2: StartCoroutine(Knock()); break;
                case 3: Behind(); break;
                case 4: // dark, and when the lamps come back somebody stands there
                    lights.GoOut(1.6f);
                    Invoke(nameof(Appear), 1.3f);
                    break;
                default: Appear(); break;
            }
        }

        // The way Mika and Daniel knocked as children: three times, then once.
        IEnumerator Knock()
        {
            for (int i = 0; i < 4; i++)
            {
                yield return new WaitForSeconds(i == 3 ? 1.2f : 0.4f);
                sound.Knock();
            }
        }

        // It breathes into your neck. When you turn around you see it for a moment.
        void Behind()
        {
            Vector3 back = -player.transform.forward;
            back.y = 0;
            var place = player.transform.position + back.normalized * 1.9f;
            if (!game.Level.Maze.IsClear(player.transform.position, place)) return;
            Vanish();
            sound.Whisper();
            vhs.Note("BEHIND YOU", 3);
            Stand(place, -back, 9);
            isBehind = true;
        }

        void Stand(Vector3 place, Vector3 looksTo, float seconds)
        {
            place.y = 0;
            figure = Instantiate(figureModel, place, Quaternion.LookRotation(looksTo), transform);
            figure.gameObject.SetActive(true);
            foreach (var part in figure.GetComponents<MonoBehaviour>())
                if (part != figure) part.enabled = false; // it only stands there
            figure.Build(Random.value < 0.6f ? MonsterKind.Shadow : MonsterKind.Guest, Mathf.Min(game.Level.Look.height - 0.2f, 2.6f));
            figureUntil = Time.time + seconds;
            isBehind = false;
        }

        // In a straight line in front of you, as far away as you can see.
        void Appear()
        {
            Vanish();
            var maze = game.Level.Maze;
            Vector3 way = player.Eyes.forward;
            way.y = 0;
            way = Mathf.Abs(way.x) > Mathf.Abs(way.z) ? new Vector3(Mathf.Sign(way.x), 0, 0) : new Vector3(0, 0, Mathf.Sign(way.z));
            var here = maze.CellAt(player.transform.position);
            var step = new Vector2Int((int)way.x, (int)way.z);
            int far = 0;
            while (far < 6 && !maze.HasWall(here, step))
            {
                here += step;
                far++;
            }
            if (far < 3) return;
            Stand(Maze.Middle(here), -way, 5);
        }

        void Vanish()
        {
            if (figure == null) return;
            Destroy(figure.gameObject);
            figure = null;
            vhs.Burst(0.5f);
        }
    }
}
