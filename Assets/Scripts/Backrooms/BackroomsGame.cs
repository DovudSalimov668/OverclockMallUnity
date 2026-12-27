using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace OverclockMall.Backrooms
{
    /// <summary>The rules: which level comes next, when you have won it, and what happens when something gets you.</summary>
    public partial class BackroomsGame : MonoBehaviour
    {
        const float SafeSeconds = 5, SecondsPerCell = 5.5f, LooseSeconds = 14;

        [SerializeField] LevelMaker maker;
        [SerializeField] LevelLights lights;
        [SerializeField] PlayerBody player;
        [SerializeField] Finds finds;
        [SerializeField] VhsScreen vhs;
        [SerializeField] BackroomsHud hud;
        [SerializeField] BackroomsSound sound;
        [SerializeField] StoryVoice voice;
        [SerializeField, Tooltip("Copied for every monster")] Monster monsterModel;
        [SerializeField] LevelLook[] levels;

        readonly List<Monster> monsters = new();
        GameMode mode;
        int index, done, tries;
        float timeLeft = -1, played, looseUntil;
        int tapesFound;
        LevelLook now;
        bool isBusy = true, isLate;

        public LevelLook[] Levels { get => levels; set => levels = value; }
        public IReadOnlyList<Monster> Monsters => monsters;
        public LevelMaker Level => maker;
        public Finds Finds => finds;
        public int Index => index;
        /// <summary>False during titles, scares and the menu.</summary>
        public bool IsPlaying => !isBusy;

        /// <summary>Before the first level: you come from the mall as yourself.</summary>
        public void Bring(PlayerMovement you)
        {
            player = PlayerBody.Bring(you, player);
            hud.Player = player;
            GetComponent<Scares>().Player = player;
            PrepareFight(you);
        }

        void Start()
        {
            // The choice of the last time must not count when the game starts anew.
            mode = BackroomsGate.IsVisit ? GameChoice.Mode : GameMode.Menu;
            finds.FoundFuse += OnFuse;
            finds.FoundBattery += () =>
            {
                player.Charge();
                sound.Find();
                vhs.Note("BATTERY FULL");
            };
            finds.FoundTape += () =>
            {
                sound.Tape();
                vhs.Burst(0.4f);
                voice.Say(Story.Tapes[index][tapesFound++]);
            };
            finds.Escaped += () => StartCoroutine(Leave());
            finds.WentHome += GoHome;
            if (mode is GameMode.Escape or GameMode.Endless or GameMode.Blackout or GameMode.TimeAttack or GameMode.Explore or GameMode.Visit) Begin(mode, GameChoice.Level);
            else ShowBackground();
        }

        /// <summary>The menu has its own scenery, see MenuStage. Here only the music starts.</summary>
        void ShowBackground()
        {
            sound.Play(levels[0], -1);
            hud.IsVisible = false;
            vhs.Corner = "";
        }

        public void Begin(GameMode newMode, int level)
        {
            mode = newMode; // first: it decides how deep you can go
            (index, done, tries, played) = (Mathf.Clamp(level, 0, Deepest), 0, 1, 0);
            isLate = false;
            player.BatteryUse = mode == GameMode.Blackout ? 2 : 1;
            StartLevel();
        }

        // The story and its two harder versions end after the ten levels. All others go on into the random ones.
        int Deepest => mode is GameMode.Escape or GameMode.Blackout or GameMode.TimeAttack ? levels.Length - 1 : RandomLevels.Last;

        void StartLevel()
        {
            ClearMonsters();
            RandomLevels.Forget(now);
            var look = now = index < levels.Length ? levels[index] : RandomLevels.Make(index);
            maker.Build(look, System.Environment.TickCount);
            lights.StayOut = mode == GameMode.Blackout;
            if (lights.StayOut) RenderSettings.ambientLight *= 0.12f;
            lights.Restart();

            // Look into the corridor and not at a wall.
            bool isVisit = mode == GameMode.Visit;
            var next = maker.Maze.Next(maker.StartCell, maker.ExitCell) - maker.StartCell;
            player.Begin(Maze.Middle(maker.StartCell) + Vector3.up * 0.05f, Mathf.Atan2(next.x, next.y) * Mathf.Rad2Deg, SafeSeconds);
            if (parts != null) parts.Gather(player.transform.position);
            player.SetLight(mode == GameMode.Blackout || look.lampsOn < 0.4f);

            int fuses = look.isChase || isVisit ? 0 : look.fuses + (mode == GameMode.Endless ? done / 4 : 0);
            finds.Place(maker, fuses, look.lampsOn < 0.4f || mode == GameMode.Blackout ? 4 : 2, mode == GameMode.Escape ? Story.Tapes[index].Length : 0);
            if (isVisit) ShowWayHome(new Vector3(next.x, 0, next.y));
            if (mode != GameMode.Explore) PlaceMonsters(look);

            timeLeft = mode == GameMode.TimeAttack ? SecondsPerCell * (look.width + look.depth) * (1 + fuses * 0.5f) : -1;
            hud.IsVisible = true;
            hud.ShowFuses(0, isVisit ? -1 : fuses);
            hud.ShowClock(timeLeft);
            sound.Play(look, index);
            vhs.SetStatic(0);
            vhs.Corner = Words();
            vhs.Announce("LEVEL " + look.number, look.title);
            vhs.Note(isVisit ? "THE DOOR BEHIND YOU LEADS BACK TO THE MALL" : look.isChase ? "DO NOT LOOK BACK" : look.warning, 8);
            tapesFound = 0;
            looseUntil = 0;
            player.BreathUse = look.isChase ? 0.45f : 1;
            voice.Silence();
            if (mode == GameMode.Escape)
                foreach (string line in Story.Arrivals[index]) voice.Say(line);
            isBusy = false;
        }

        string Words() => mode switch
        {
            GameMode.Endless => $"ENDLESS\nDEPTH {done + 1}   BEST {GameChoice.Best(GameMode.Endless)}",
            GameMode.Blackout => $"BLACKOUT\nTAPE {tries}",
            GameMode.Visit => "THE BACKROOMS\nLEVEL " + now.number,
            GameMode.TimeAttack => "TIME ATTACK",
            GameMode.Explore => "EXPLORE\nNOTHING IS HERE",
            _ => $"STORY\nCHAPTER {index + 1} OF {levels.Length}"
        };

        void PlaceMonsters(LevelLook look)
        {
            int count = look.monsters + (mode == GameMode.Endless ? done / 3 : 0);
            float speed = (1 + (mode == GameMode.Endless ? Mathf.Min(0.25f, done * 0.02f) : 0)) * (mode == GameMode.Blackout ? 0.92f : 1);
            var start = maker.StartCell;
            var cells = new List<Vector2Int>(maker.FreeCells);
            // Far away from you. In the chase it stands right behind you.
            cells.Sort((a, b) => maker.Maze.Distance(b, start).CompareTo(maker.Maze.Distance(a, start)));
            for (int i = 0; i < count; i++)
            {
                var cell = look.isChase ? cells[cells.Count - 1 - i] : cells[Mathf.Min(i * 9 + 3, cells.Count - 1)];
                var monster = Instantiate(monsterModel, transform);
                monster.gameObject.SetActive(true);
                monster.Setup(maker.Maze, player, look, cell, speed);
                monster.Noticed += _ =>
                {
                    vhs.Burst(player.IsFromMall ? 0.2f : 0.5f);
                    sound.Startle();
                };
                monster.Caught += OnCaught;
                monsters.Add(monster);
                if (player.Health != null) Arm(monster);
            }
        }

        void Update()
        {
            if (isBusy || Time.timeScale == 0) return;
            played += Time.deltaTime;
            finds.Check(player.transform.position);
            if (isBusy) return; // you have just escaped

            float nearest = float.MaxValue;
            bool hunted = false;
            foreach (var monster in monsters)
            {
                nearest = Mathf.Min(nearest, monster.Distance);
                hunted |= monster.IsHunting;
                if (monster.IsHunting && monster.IsFighter) bossBar.Show(monster.Health, monster.Title);
            }
            player.Nearest = nearest;
            float fear = Mathf.Clamp01(1 - (nearest - 2) / (hunted ? 16 : 9));
            hud.Fear = hunted ? fear : fear * 0.45f;
            sound.SetFear(fear, hunted);
            vhs.SetStatic(nearest < 5 ? (5 - nearest) * (player.IsFromMall ? 0.012f : 0.05f) : 0); // in a fight you must see something

            if (timeLeft < 0) return;
            timeLeft = Mathf.Max(0, timeLeft - Time.deltaTime);
            hud.ShowClock(timeLeft);
            if (timeLeft > 0) return;
            timeLeft = -1;
            isLate = true;
            vhs.Note("TIME IS UP.  NOW THEY ALL KNOW WHERE YOU ARE", 6);
            sound.Startle();
            lights.GoOut(6);
            foreach (var monster in monsters) monster.Hear(player.transform.position);
        }

        void OnFuse()
        {
            sound.Find();
            hud.ShowFuses(finds.FusesNeeded - finds.FusesLeft, finds.FusesNeeded);
            vhs.Burst(0.25f);
            HearNearest();
            if (finds.FusesLeft > 0) return;
            vhs.Note("THE EXIT IS OPEN.  FIND THE GREEN LIGHT", 6);
            sound.Startle();
            lights.GoOut(2.5f);
        }

        // The nearest one heard the fuse click, so you should not stay where you are.
        void HearNearest()
        {
            Monster nearest = null;
            foreach (var monster in monsters)
                if (nearest == null || monster.Distance < nearest.Distance) nearest = monster;
            if (nearest != null) nearest.Hear(player.transform.position);
        }

        IEnumerator Leave()
        {
            if (isBusy) yield break;
            isBusy = true;
            done++;
            sound.Win();
            vhs.SetStatic(1);
            hud.Fear = 0;
            yield return new WaitForSeconds(0.9f);
            GameChoice.Reached = index + 1;
            if (mode == GameMode.Endless)
            {
                GameChoice.Score(mode, done);
                index = Random.Range(0, Deepest + 1);
            }
            else if (++index > Deepest)
            {
                if (mode == GameMode.Visit)
                {
                    index--;
                    GoHome(); // there is nothing deeper
                    yield break;
                }
                yield return Finish();
                yield break;
            }
            StartLevel();
        }

        IEnumerator Finish()
        {
            if (!isLate) GameChoice.Score(mode, 1);
            player.Freeze();
            vhs.Corner = "";
            hud.IsVisible = false;
            sound.Ending();
            vhs.SetStatic(0.12f);
            if (mode == GameMode.Escape)
            {
                vhs.SetStatic(0.5f);
                voice.Silence();
                voice.Say(Story.Ending);
                yield return new WaitWhile(() => voice.IsTalking);
                for (int i = 0; i < 4; i++) // three knocks, then one
                {
                    yield return new WaitForSeconds(i == 3 ? 1.3f : 0.45f);
                    sound.Knock();
                }
                yield return new WaitForSeconds(1.5f);
            }
            vhs.Announce("YOU ARE OUT", $"{Mathf.FloorToInt(played / 60)} MIN {Mathf.FloorToInt(played % 60):00} SEC   ·   {(tries == 1 ? "NEVER CAUGHT" : $"CAUGHT {tries - 1} TIMES")}", 6);
            yield return new WaitForSeconds(9);
            ToMenu();
        }

        // The first time you tear yourself loose. Only when it gets you again soon after, it has you.
        void OnCaught(Monster monster)
        {
            if (isBusy) return;
            if (Time.time < looseUntil)
            {
                StartCoroutine(Lose(monster));
                return;
            }
            looseUntil = Time.time + LooseSeconds;
            monster.Stun(3.5f);
            player.Panic(5);
            sound.Grab();
            vhs.Burst(0.8f);
            vhs.Note("YOU TORE YOURSELF LOOSE.  RUN", 3);
            if (mode == GameMode.Escape) voice.Say(Pick(Story.Grabbed));
        }

        static string Pick(string[] lines) => lines[Random.Range(0, lines.Length)];

        // It turns you around to look into its face. Then the tape breaks, and you wake up somewhere
        // else. You keep your fuses: you can't lose, but you don't know where you are.
        IEnumerator Lose(Monster monster)
        {
            isBusy = player.IsCaught = true;
            tries++;
            looseUntil = 0;
            voice.Silence();
            sound.Scream();
            player.Nearest = 0;
            yield return monster.GetComponent<MonsterBody>().Scare(player);
            vhs.SetStatic(1);
            hud.Fear = 0;
            sound.SetFear(0, false);
            yield return new WaitForSeconds(0.7f);

            var look = now;
            var here = maker.Maze.CellAt(player.transform.position);
            var bed = look.isChase ? here : maker.FreeCells[Random.Range(0, maker.FreeCells.Count)];
            var far = new List<Vector2Int>(maker.Maze.Cells());
            far.Sort((a, b) => maker.Maze.Distance(b, bed).CompareTo(maker.Maze.Distance(a, bed)));
            // In the chase it only falls back a bit. Else it is as far away as possible.
            if (look.isChase) far.RemoveAll(c => c.y >= bed.y || maker.Maze.Distance(c, bed) > 8);
            for (int i = 0; i < monsters.Count && far.Count > 0; i++) monsters[i].SendTo(far[Mathf.Min(i * 7, far.Count - 1)]);
            var next = maker.Maze.Next(bed, maker.ExitCell) - bed;
            player.Begin(Maze.Middle(bed) + Vector3.up * 0.05f, Mathf.Atan2(next.x, next.y) * Mathf.Rad2Deg, SafeSeconds + 3);
            player.WakeUp();
            vhs.SetStatic(0);
            vhs.Corner = Words();
            vhs.Announce("", look.isChase ? "GET UP" : "SOME TIME LATER", 1.5f);
            if (mode == GameMode.Escape) voice.Say(Pick(Story.Awake));
            isBusy = false;
        }

        public void ToMenu()
        {
            if (BackroomsGate.TryReturn()) return;
            GameChoice.Mode = GameMode.Menu;
            PlayerPrefs.Save();
            SceneManager.LoadScene(GameChoice.StartScene);
        }
    }
}
