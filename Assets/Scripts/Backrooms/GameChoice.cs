using UnityEngine;

namespace OverclockMall.Backrooms
{
    public enum GameMode { Menu, Mall, Creative, Escape, Endless, Blackout, TimeAttack, Explore, Visit }

    /// <summary>What you chose in the menu. PlayerPrefs keeps it while Unity loads another scene.</summary>
    public static class GameChoice
    {
        public const string MallScene = "Mall", StartScene = "Backrooms";

        public static GameMode Mode
        {
            get => (GameMode)PlayerPrefs.GetInt("mode", 0);
            set => PlayerPrefs.SetInt("mode", (int)value);
        }

        /// <summary>The level to begin with.</summary>
        public static int Level
        {
            get => PlayerPrefs.GetInt("level", 0);
            set => PlayerPrefs.SetInt("level", value);
        }

        /// <summary>The farthest level you have reached. The menu begins with it.</summary>
        public static int Reached
        {
            get => PlayerPrefs.GetInt("reached", 0);
            set => PlayerPrefs.SetInt("reached", Mathf.Max(Reached, value));
        }

        public static int Best(GameMode mode) => PlayerPrefs.GetInt("best" + mode, 0);

        /// <summary>Returns true for a new record.</summary>
        public static bool Score(GameMode mode, int score)
        {
            if (score <= Best(mode)) return false;
            PlayerPrefs.SetInt("best" + mode, score);
            return true;
        }
    }
}
