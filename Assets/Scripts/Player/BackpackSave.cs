using System;
using System.Collections;
using System.IO;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Keeps your backpack and what you wear between two starts of the game. PlayerGear adds this in the mall.
    /// Creative mode has a file of its own, so free items never get into the normal game.
    /// </summary>
    public class BackpackSave : MonoBehaviour
    {
        const float WaitSeconds = 1; // several changes at once are written only once

        GameData data;
        PlayerPickup player;
        PlayerGear gear;
        CreativeMode creative;
        bool isReady, isChanged, wasCreative;
        float writeAt;

        /// <summary>The switch in the settings.</summary>
        public static bool IsOn
        {
            get => PlayerPrefs.GetInt("keepBackpack", 1) == 1;
            set => PlayerPrefs.SetInt("keepBackpack", value ? 1 : 0);
        }

        string FilePath => Path.Combine(Application.persistentDataPath, wasCreative ? "backpack-creative.json" : "backpack.json");

        public void Begin(GameData data) => this.data = data;

        IEnumerator Start()
        {
            player = GetComponent<PlayerPickup>();
            gear = GetComponent<PlayerGear>();
            creative = GetComponent<CreativeMode>();
            yield return null; // now everything else is ready too
            wasCreative = creative != null && creative.IsOn;
            if (IsOn) Load();
            player.Backpack.Changed += Remember;
            gear.Changed += Remember;
            isReady = true;
        }

        void Remember() => (isChanged, writeAt) = (true, Time.unscaledTime + WaitSeconds);

        void Update()
        {
            if (!isReady) return;
            if (!wasCreative && creative != null && creative.IsOn)
            {
                if (isChanged) Save(); // the last state of the normal game
                wasCreative = true;
            }
            if (isChanged && Time.unscaledTime >= writeAt) Save();
        }

        void OnDestroy()
        {
            if (isReady && isChanged) Save();
        }

        void Save()
        {
            isChanged = false;
            if (!IsOn) return;
            try
            {
                var saved = new SavedItems();
                foreach (var item in player.Backpack.Items) saved.backpack.Add(SavedItems.Write(item));
                foreach (string slot in PlayerGear.Slots)
                    if (gear.Worn(slot) is { } item) saved.worn[slot] = SavedItems.Write(item);
                // First into a second file: if the PC goes off in the middle, the old one is still whole.
                string next = FilePath + ".new";
                File.WriteAllText(next, saved.ToText());
                if (File.Exists(FilePath)) File.Replace(next, FilePath, null);
                else File.Move(next, FilePath);
            }
            catch (Exception problem) when (problem is IOException or UnauthorizedAccessException)
            {
                Debug.LogWarning("The backpack could not be saved: " + problem.Message);
            }
        }

        void Load()
        {
            if (!File.Exists(FilePath)) return;
            try
            {
                var saved = SavedItems.FromText(File.ReadAllText(FilePath));
                foreach (var (slot, one) in saved.worn)
                    if (SavedItems.Read(one, data) is FusedItem item && gear.SlotOf(item) == slot) gear.Restore(slot, item);
                bool hadNoLimit = player.Backpack.HasNoLimit;
                player.Backpack.HasNoLimit = true; // you could carry it before, so nothing may get lost now
                foreach (var one in saved.backpack)
                    if (SavedItems.Read(one, data) is { } item) player.Backpack.TryAdd(item);
                player.Backpack.HasNoLimit = hadNoLimit;
            }
            catch (Exception problem)
            {
                // Keep the broken file, so it can still be looked at, and start with nothing.
                Debug.LogWarning("The saved backpack could not be read: " + problem.Message);
                File.Copy(FilePath, FilePath + ".broken", true);
            }
        }
    }
}
