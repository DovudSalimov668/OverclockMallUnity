using System;
using UnityEngine;

namespace OverclockMall.Backrooms
{
    public enum Decor { None, Crates, Pipes, Machines, Office, Hotel, Pools, Servers, Shops }
    public enum MonsterKind { None, Shadow, Smiler, Statue, Hound, Guest }

    /// <summary>Everything that makes one level different from the others. The scene builder fills these in.</summary>
    [Serializable]
    public class LevelLook
    {
        public string number, title, warning;
        [Tooltip("Cells of 4 m")] public int width = 14, depth = 14;
        [Range(0, 1), Tooltip("0 = narrow maze, 1 = almost no walls")] public float open = 0.4f;
        public float height = 3;

        public Material floor, wall, ceiling;
        /// <summary>Only in the random levels: noise mixes these over the level.</summary>
        [NonSerialized] public Material[] floors, walls;
        public Color lampColor = Color.white, ambient = Color.grey, fog = Color.black;
        public float lampBrightness = 6, fogDensity = 0.03f;
        [Range(0, 1), Tooltip("How many of the lamps work")] public float lampsOn = 1;
        [Range(0, 1), Tooltip("How many of them flicker")] public float flicker = 0.1f;

        public Decor decor;
        public MonsterKind monster;
        public int monsters = 1;
        [Tooltip("Meters per second when it hunts. You run 7.2")] public float monsterSpeed = 5.5f;
        [Tooltip("Fuses you must find to open the exit")] public int fuses = 3;
        [Tooltip("The hum of the level, 1 is normal")] public float humPitch = 1;
        [Tooltip("A level in which you only run: it hunts you from the first second")] public bool isChase;
    }
}
