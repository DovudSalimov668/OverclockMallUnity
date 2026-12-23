using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// A samovar, a tandoor or a small fridge in your backpack makes food by itself. The Golden
    /// Kazan does it on your back.
    /// </summary>
    [RequireComponent(typeof(PlayerPickup), typeof(PlayerGear))]
    public class PlayerMakers : MonoBehaviour
    {
        const float CheckSeconds = 0.5f, TryAgainSeconds = 10, TwiceChance = 0.25f;

        [SerializeField] GameData data;
        [SerializeField] Hud hud;

        // When each maker is done, by its serial number.
        readonly Dictionary<string, float> readyAt = new();
        PlayerPickup player;
        PlayerGear gear;
        float nextCheck;

        public event Action<FoodItem> Made;

        void Awake()
        {
            player = GetComponent<PlayerPickup>();
            gear = GetComponent<PlayerGear>();
        }

        /// <summary>Seconds until this maker has something, or -1 if it isn't cooking.</summary>
        public float SecondsLeft(FusedItem maker) => readyAt.TryGetValue(maker.Serial, out float at) ? Mathf.Max(0, at - Time.time) : -1;

        void Update()
        {
            if (Time.time < nextCheck) return;
            nextCheck = Time.time + CheckSeconds;

            var makers = player.Backpack.Items.OfType<FusedItem>().Append(gear.Worn("back"))
                .Where(i => i?.Def.produces is { Length: > 0 } && i.Stats.ContainsKey("produceEvery")).ToList();
            foreach (string gone in readyAt.Keys.Except(makers.Select(m => m.Serial)).ToList()) readyAt.Remove(gone);

            foreach (var maker in makers)
            {
                float seconds = (float)maker.Stats["produceEvery"];
                if (!readyAt.TryGetValue(maker.Serial, out float at)) readyAt[maker.Serial] = Time.time + seconds;
                else if (Time.time >= at) readyAt[maker.Serial] = Time.time + (Cook(maker) ? seconds : TryAgainSeconds);
            }
        }

        bool Cook(FusedItem maker)
        {
            string what = maker.Def.produces[UnityEngine.Random.Range(0, maker.Def.produces.Length)];
            int count = maker.Has("double_food") && UnityEngine.Random.value < TwiceChance ? 2 : 1;
            var food = new FoodItem(data.Loot.Food[what]);
            if (!player.Backpack.TryAdd(food)) return false; // too heavy: later again
            if (count == 2) player.Backpack.TryAdd(new FoodItem(food.Def));
            hud.ShowMessage($"Your {maker.Def.name} made {(count == 2 ? "two " : "")}{food.Name}");
            Made?.Invoke(food);
            return true;
        }
    }
}
