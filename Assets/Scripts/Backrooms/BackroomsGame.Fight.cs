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

        void PrepareFight(PlayerMovement you)
        {
            data = FindAnyObjectByType<GameData>();
            numbers = FindAnyObjectByType<DamageNumbers>();
            robots = FindAnyObjectByType<RobotSpawner>(FindObjectsInactive.Include);
            weapon = you.GetComponent<PlayerWeapon>();
            weapon.Noise += OnNoise;
        }

        void Arm(Monster monster)
        {
            monster.Arm(player.Health, data.Combat, index);
            monster.WasHurt += (who, amount) => numbers.Add(who, who.Tall, amount);
            monster.Died += who =>
            {
                monsters.Remove(who);
                robots.OtherEnemies.Remove(who.Health);
                sound.Startle();
                vhs.Burst(0.6f);
                vhs.Note(monsters.Count == 0 ? "NOTHING HUNTS YOU HERE ANYMORE" : "IT IS DEAD.  THERE ARE MORE", 5);
            };
            robots.OtherEnemies.Add(monster.Health);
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
            if (robots != null) robots.OtherEnemies.Clear();
        }

        void OnDestroy()
        {
            if (weapon != null) weapon.Noise -= OnNoise;
            if (robots != null) robots.OtherEnemies.Clear();
        }
    }
}
