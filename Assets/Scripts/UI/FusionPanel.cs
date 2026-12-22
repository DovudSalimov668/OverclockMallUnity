using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>The window of the workbench: choose parts on the left, fuse them on the right.</summary>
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
        [SerializeField] Text hint, mix, info, fuseLabel;
        [SerializeField] Button fuseButton;
        [SerializeField] RectTransform progressBar;
        [SerializeField, Tooltip("Copied once for every item in the list")] Button rowTemplate;

        readonly Color Normal = new(0.12f, 0.15f, 0.23f), Chosen = new(0.27f, 0.32f, 0.44f);

        readonly List<Button> rows = new();
        readonly List<Item> chosen = new();
        string resultText; // what the last fusion made or why it stopped, until you choose something new

        void Awake()
        {
            window.SetActive(false);
            rowTemplate.gameObject.SetActive(false);
            fuseButton.onClick.AddListener(StartFusion);
            bench.Finished += OnFinished;
            bench.Cancelled += OnCancelled;
        }

        void Start() => player.Backpack.Changed += Refresh;
        void OnEnable() => openKey.Enable();
        void OnDisable() => openKey.Disable();

        // LateUpdate, so PlayerMovement has already looked at the Esc key in this frame.
        void LateUpdate()
        {
            bool open = window.activeSelf;
            hint.enabled = !open && bench.InReach;
            if (open && (openKey.WasPressedThisFrame() || Keyboard.current?.escapeKey.wasPressedThisFrame == true)) SetOpen(false);
            else if (!open && openKey.WasPressedThisFrame() && bench.InReach) SetOpen(true);
            else if (open && !bench.InReach && !bench.IsFusing) SetOpen(false);
            progressBar.localScale = new Vector3(bench.Progress, 1, 1);
        }

        void SetOpen(bool open)
        {
            window.SetActive(open);
            movement.MouseIsFree = open; // you need the mouse for the buttons
            if (!bench.IsFusing) chosen.Clear();
            if (open && !bench.IsFusing) resultText = null;
            Refresh();
        }

        void StartFusion()
        {
            if (!bench.StartFusion(chosen)) return;
            resultText = null;
            Refresh();
        }

        void OnFinished(FusedItem item, bool tooHeavy)
        {
            chosen.Clear();
            if (!window.activeSelf) hud.ShowMessage($"+ {item.Name}");
            resultText = FusionTexts.Describe(item, data.Catalog.Rarity(item.Tier), data.FusionData);
            if (tooHeavy) resultText += "\n<color=#ffd43b>Your backpack is full. It lies on the workbench.</color>";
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
            if (!chosen.Remove(item) && chosen.Count < data.FusionData.Tables.maxParts) chosen.Add(item);
            resultText = null;
            Refresh();
        }

        // Only runs when something changed, not every frame.
        void Refresh()
        {
            if (!window.activeSelf) return;
            var items = player.Backpack.Items.Where(i => i.CanFuse).OrderByDescending(i => i.Tier).ThenBy(i => i.Name).ToList();
            while (rows.Count < items.Count) rows.Add(Instantiate(rowTemplate, rowTemplate.transform.parent));
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].gameObject.SetActive(i < items.Count);
                if (i < items.Count) FillRow(rows[i], items[i]);
            }

            double power = data.Fusion.PowerScore(chosen);
            mix.text = chosen.Count == 0
                ? items.Count == 0 ? "Collect some parts from the shelves first." : "Click 2 to 4 parts on the left."
                : string.Join("  +  ", chosen.Select(Colored));
            int stars = FusionTexts.Stars(power);
            info.text = resultText ?? $"<size=40><color=#ffd43b>{(chosen.Count < 2 ? "" : new string('★', stars))}</color><color=#3a4358>{(chosen.Count < 2 ? "" : new string('★', 5 - stars))}</color></size>\n\n{FusionTexts.Risk(chosen, power)}";
            fuseButton.interactable = !bench.IsFusing && data.Fusion.IsValid(chosen);
            fuseLabel.text = bench.IsFusing ? "Fusing..." : "FUSE";
        }

        void FillRow(Button row, Item item)
        {
            row.GetComponentInChildren<Text>().text = $"{Colored(item)}   <size=18><color=#a3adb8>{item.WeightKg:0.##} kg</color></size>";
            row.image.color = chosen.Contains(item) ? Chosen : Normal;
            row.onClick.RemoveAllListeners();
            row.onClick.AddListener(() => Toggle(item));
        }

        string Colored(Item item) => $"<color={data.Catalog.Rarity(item.Tier).color}>{item.Name}</color>";
    }
}
