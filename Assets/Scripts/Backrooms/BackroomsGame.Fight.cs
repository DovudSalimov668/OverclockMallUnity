using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    /// <summary>The fights: only when you come from the mall, with your own weapons.</summary>
    public partial class BackroomsGame
    {
        GameData data;
        DamageNumbers numbers;
        PlayerWeapon weapon;
        RobotSpawner robots;
        BossBar bossBar;
        PartSpawner parts;

        void PrepareFight(PlayerMovement you)
        {
            data = FindAnyObjectByType<GameData>();
            numbers = FindAnyObjectByType<DamageNumbers>();
            robots = FindAnyObjectByType<RobotSpawner>(FindObjectsInactive.Include);
            bossBar = FindAnyObjectByType<BossBar>();
            parts = FindAnyObjectByType<PartSpawner>();
            if (robots != null) robots.OtherWay = NextStep;
            weapon = you.GetComponent<PlayerWeapon>();
            weapon.Noise += OnNoise;
        }

        void Arm(Monster monster)
        {
            monster.Arm(player.Health, data.Combat, index);
            monster.WasHurt += (who, amount) => numbers.Add(who, who.Tall, amount);
            monster.Raged += who =>
            {
                bossBar.Show(who.Health, who.Title, true);
                vhs.Burst(0.2f);
            };
            monster.Died += who =>
            {
                monsters.Remove(who);
                bossBar.Show(who.Health, who.Title);
                Reward(who.transform.position, monsters.Count == 0);
                robots.OtherEnemies.Remove(who.Health);
                sound.Startle();
                vhs.Burst(0.25f);
                vhs.Note(monsters.Count == 0 ? "IT IS DEAD.  TAKE WHAT IT GUARDED" : "IT IS DEAD.  THERE ARE MORE", 5);
            };
            robots.OtherEnemies.Add(monster.Health);
        }

        // Parts from every boss, the better the deeper you are. The last one of a level guarded something finished.
        void Reward(Vector3 place, bool isLast)
        {
            int tier = Mathf.Clamp(2 + index / 3, 2, 5);
            var things = new List<Item>();
            var fitting = data.Catalog.Parts.Where(p => p.lootable && p.tierMin <= tier && p.tierMax >= tier).ToList();
            for (int i = 0; i < Mathf.Min(8, 3 + index / 3) && fitting.Count > 0; i++)
                things.Add(new PartInstance(fitting[Random.Range(0, fitting.Count)], tier, Random.Range(40, 101)));
            if (isLast)
            {
                var all = Random.value < 0.15f ? data.FusionData.Jackpots : data.FusionData.Tables.bases;
                things.Add(data.Fusion.Make(all[Random.Range(0, all.Count)], tier, new SeededRandom((uint)Random.Range(1, int.MaxValue))));
            }
            for (int i = 0; i < things.Count; i++)
            {
                var spot = place + Quaternion.Euler(0, 360f * i / things.Count, 0) * Vector3.forward * 0.8f;
                if (!maker.Maze.IsClear(place, spot)) spot = place; // not into a wall
                parts.Drop(things[i], new Vector3(spot.x, 0.02f, spot.z));
            }
            weapon.GetComponent<Health>().Heal(50);
            player.Charge();
        }

        void ShowWayHome(Vector3 way)
        {
            finds.PlaceHome(maker, way, hud.Font);
            FindAnyObjectByType<Compass>().Home = finds.Home;
        }

        // You come out of the door that belongs to this level.
        void GoHome()
        {
            isBusy = true;
            sound.Win();
            BackroomsGate.TryReturn(index);
        }

        // Shots and blades are loud.
        void OnNoise(Vector3 place, float range)
        {
            foreach (var monster in monsters)
                if ((monster.transform.position - place).magnitude < range) monster.Hear(place);
        }

        void ClearMonsters()
        {
            // The dead ones that still lie around are not in the list anymore.
            foreach (var monster in GetComponentsInChildren<Monster>()) Destroy(monster.gameObject);
            monsters.Clear();
            if (robots == null) return;
            robots.OtherEnemies.Clear();
            foreach (var helper in FindObjectsByType<Helper>()) Destroy(helper.gameObject); // the next maze has other walls
        }

        // For your vacuums: straight ahead if nothing is in between, or else to the middle of the next cell.
        Vector3 NextStep(Vector3 from, Vector3 goal)
        {
            var maze = maker.Maze;
            if (maze.IsClear(from, goal)) return goal;
            return Maze.Middle(maze.Next(maze.CellAt(from), maze.CellAt(goal)));
        }

        void OnDestroy()
        {
            if (weapon != null) weapon.Noise -= OnNoise;
            if (robots == null) return;
            robots.OtherEnemies.Clear();
            robots.OtherWay = null;
            foreach (var helper in FindObjectsByType<Helper>()) Destroy(helper.gameObject);
        }
    }
}
