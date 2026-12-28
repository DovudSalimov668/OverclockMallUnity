using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The window of the workbench: fuse parts, take a fused item apart, or reroll its special properties.</summary>
    public class FusionPanel : MonoBehaviour
    {
        [SerializeField] GameData data;
        [SerializeField] Workbench bench;
        [SerializeField] PlayerPickup player;
        [SerializeField] PlayerMovement movement;
        [SerializeField] Hud hud;
        [SerializeField] InputAction openKey = new("Use workbench", InputActionType.Button, "<Keyboard>/f");

        [Header("Parts of the window")]
        [SerializeField] GameObject window;
        [SerializeField] ItemList list;
        [SerializeField, Tooltip("Fuse, take apart, reroll. The same order as Mode below")] TabRow modes;
        [SerializeField] Text hint, mix, info, goLabel;
        [SerializeField] Button goButton;
        [SerializeField] RectTransform progressBar;

        [Header("Shown while you choose")]
        [SerializeField] GameObject mixArea;
        [SerializeField, Tooltip("One card for each place on the workbench")] ItemCard[] places;
        [SerializeField] Graphic[] stars;
        [SerializeField] ItemIcons icons;
        [SerializeField, Tooltip("Shown when an item is ready")] ItemDetails details;

        static Color starOn => Accent.Now;
        readonly Color starOff = new(0.25f, 0.25f, 0.25f), free = new(0.6f, 0.6f, 0.6f);
        readonly List<Item> chosen = new();
        FusedItem result;
        string resultText; // what happened last, until you choose something new

        enum Mode { Fuse, TakeApart, Reroll }
        Mode Now => (Mode)modes.Chosen;

        FusedItem ChosenItem => chosen.OfType<FusedItem>().FirstOrDefault();
        PartInstance ChosenPart => chosen.OfType<PartInstance>().FirstOrDefault();

        void Awake()
        {
            window.SetActive(false);
            goButton.onClick.AddListener(Go);
            list.Clicked += Toggle;
            modes.Changed += StartOver;
            bench.Finished += OnFinished;
            bench.Cancelled += OnCancelled;
            bench.TakenApart += OnTakenApart;
            bench.Rerolled += OnRerolled;
        }

        void Start() => player.Backpack.Changed += Refresh;
        void OnEnable() => Keys.Follow(openKey).Enable();
        public bool IsOpen => window.activeSelf;

        void OnDisable() => openKey.Disable();

        // LateUpdate, so the pause menu has already looked at the Esc key in this frame.
        void LateUpdate()
        {
            bool open = window.activeSelf;
            hint.enabled = !movement.MouseIsFree && bench.InReach;
            if (open && (openKey.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame == true)) SetOpen(false);
            else if (!open && openKey.WasPressedThisFrame() && bench.InReach && !movement.MouseIsFree) SetOpen(true); // one window at a time
            else if (open && !bench.InReach && !bench.IsFusing) SetOpen(false);
            progressBar.localScale = new Vector3(bench.Progress, 1, 1);
        }

        void SetOpen(bool open)
        {
            window.SetActive(open);
            movement.MouseIsFree = open; // you need the mouse for the buttons
            if (bench.IsFusing) Refresh();
            else StartOver();
        }

        void StartOver()
        {
            chosen.Clear();
            ForgetResult();
            Refresh();
        }

        void Go()
        {
            if (Now == Mode.TakeApart)
            {
                if (ChosenItem != null) bench.TakeApart(ChosenItem);
            }
            else if (Now == Mode.Reroll) bench.Reroll(ChosenItem, ChosenPart);
            else if (bench.StartFusion(chosen))
            {
                ForgetResult();
                Refresh();
            }
        }

        void OnFinished(FusedItem item, bool tooHeavy)
        {
            chosen.Clear();
            if (!window.activeSelf) hud.ShowMessage($"+ {item.Name}");
            ShowResult(item, tooHeavy);
        }

        void OnRerolled(FusedItem item, bool tooHeavy)
        {
            chosen.Clear();
            if (!tooHeavy) chosen.Add(item); // so you only need another part to try again
            ShowResult(item, tooHeavy);
        }

        void ShowResult(FusedItem item, bool tooHeavy)
        {
            result = item;
            resultText = tooHeavy ? "<color=#ffd43b>Your backpack is full. It lies on the floor in front of you.</color>" : null;
            Refresh();
        }

        void OnTakenApart(FusedItem item, IReadOnlyList<PartInstance> parts, int onFloor)
        {
            chosen.Clear();
            resultText = $"{list.Colored(item)}\ncame apart into:\n\n{PartNames(parts)}";
            if (onFloor > 0) resultText += "\n\n<color=#ffd43b>Your backpack is full: some of it fell on the floor.</color>";
            Refresh();
        }

        void OnCancelled(string reason)
        {
            resultText = reason;
            hud.ShowMessage(reason);
            Refresh();
        }

        void Toggle(Item item)
        {
            if (bench.IsFusing) return;
            // One item at a time, and one part as the price. A new click replaces the old choice.
            if (Now != Mode.Fuse && !chosen.Contains(item)) chosen.RemoveAll(c => c is FusedItem == item is FusedItem);
            if (!chosen.Remove(item) && chosen.Count < data.FusionData.Tables.maxParts) chosen.Add(item);
            ForgetResult();
            Refresh();
        }

        void ForgetResult() => (result, resultText) = (null, null);

        // Only runs when something changed, not every frame.
        void Refresh()
        {
            if (!window.activeSelf) return;
            var items = player.Backpack.Items.Where(i => Now switch
                {
                    Mode.TakeApart => i is FusedItem,
                    Mode.Reroll => i is PartInstance ? i.CanFuse : i.Category != "junk",
                    _ => i.CanFuse
                })
                .OrderByDescending(i => Now == Mode.Reroll && i is FusedItem).ThenByDescending(i => i.Tier).ThenBy(i => i.Name).ToList();
            list.Show(items, chosen.Contains);
            list.GetComponent<CanvasGroup>().alpha = bench.IsFusing ? 0.4f : 1;
            modes.SetInteractable(!bench.IsFusing);
            if (Now == Mode.TakeApart) ShowTakeApart(items.Count == 0);
            else if (Now == Mode.Reroll) ShowReroll(items);
            else ShowFuse(items.Count == 0);

            mixArea.SetActive(result == null);
            details.gameObject.SetActive(result != null);
            if (result != null) details.Show(result, null, resultText);
            else ShowPlaces();
        }

        void ShowPlaces()
        {
            for (int i = 0; i < places.Length; i++)
            {
                var item = i < chosen.Count ? chosen[i] : null;
                bool needed = Now == Mode.Fuse || i < (Now == Mode.Reroll ? 2 : 1);
                places[i].gameObject.SetActive(needed);
                if (item == null) places[i].Show(null, "", "empty", free, icons, false);
                else places[i].Show(item, list.Colored(item), "", PartCatalog.ParseColor(data.Catalog.Rarity(item.Tier).color), icons, false);
            }
            int bright = Now == Mode.Fuse && chosen.Count > 1 ? FusionTexts.Stars(data.Fusion.PowerScore(chosen)) : 0;
            for (int i = 0; i < stars.Length; i++)
            {
                stars[i].enabled = Now == Mode.Fuse;
                stars[i].color = i < bright ? starOn : starOff;
            }
        }

        void ShowFuse(bool nothing)
        {
            double power = data.Fusion.PowerScore(chosen);
            mix.text = chosen.Count == 0
                ? nothing ? "Collect some parts from the shelves first." : "Click 2 to 4 parts on the left."
                : chosen.Count == 1 ? "Add 1 to 3 more parts." : $"{chosen.Count} parts are ready.";
            info.text = resultText ?? FusionTexts.Risk(chosen, power);
            goButton.interactable = !bench.IsFusing && data.Fusion.IsValid(chosen);
            goLabel.text = bench.IsFusing ? "Fusing..." : "FUSE";
        }

        void ShowTakeApart(bool nothing)
        {
            var item = chosen.FirstOrDefault() as FusedItem;
            mix.text = item != null ? list.Colored(item) : nothing ? "You have no fused items yet." : "Click an item on the left.";
            info.text = resultText ?? (item == null
                ? "You get back 1 or 2 of the parts that went in, with lower quality."
                : "It will break into 1 or 2 of its parts, a bit worn.\n\n<color=#a3adb8>It was made of</color>\n" + PartNames(item.Parts));
            goButton.interactable = item != null;
            goLabel.text = "TAKE APART";
        }

        void ShowReroll(List<Item> items)
        {
            FusedItem item = ChosenItem;
            PartInstance price = ChosenPart;
            mix.text = item != null && price != null ? $"{list.Colored(item)}\nfor  {list.Colored(price)}"
                : !items.Any(i => i is FusedItem) || !items.Any(i => i is PartInstance) ? "You need a fused item and a spare part."
                : item == null ? "Click a fused item on the left." : $"{list.Colored(item)}\nNow click a part as the price.";
            info.text = resultText ?? (item == null
                ? "The item gets new special properties. Everything else stays the same. The part is used up."
                : "It will lose these special properties and get new ones:\n\n" + FusionTexts.Affixes(item) +
                  "\n\n<color=#a3adb8>The new ones can be worse. The part is used up.</color>");
            goButton.interactable = Fusion.CanReroll(item, price);
            goLabel.text = "REROLL";
        }

        string PartNames(IEnumerable<Item> parts) => string.Join("\n", parts.Select(p =>
            list.Colored(p) + (p is PartInstance part ? $"  (quality {part.Quality})" : "")));
    }
}
