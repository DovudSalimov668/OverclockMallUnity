using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>Everything about the fight that you see on the screen.</summary>
    public class CombatHud : MonoBehaviour
    {
        const float HitSeconds = 0.15f, HurtSeconds = 0.5f;

        [SerializeField] GameData data;
        [SerializeField] PlayerHealth player;
        [SerializeField] PlayerWeapon weapon;
        [SerializeField] PlayerGadget gadget;
        [SerializeField] RobotSpawner robots;

        [Header("Parts of the screen")]
        [SerializeField] GameObject bars;
        [SerializeField] RectTransform healthBar;
        [SerializeField] RectTransform healthLag, energyBar, heatBar;
        [SerializeField, Tooltip("A dark circle over the gadget that shrinks while you wait")] Image gadgetWait;
        [SerializeField] GameObject gadgetBox;
        [SerializeField] RawImage weaponPicture, gadgetPicture;
        [SerializeField] Graphic weaponEdge, gadgetEdge, healthSymbol;
        [SerializeField] ItemIcons icons;
        [SerializeField] Text healthText, weaponText, gadgetText;
        [SerializeField, Tooltip("The scanner shows one of these for each robot")] List<Text> marks;
        [SerializeField, Tooltip("Covers the whole screen: red when you are hurt")] Image hurtColor;
        [SerializeField, Tooltip("Points to whoever hit you")] Graphic hurtArrow;
        [SerializeField, Tooltip("A cross around the middle when you hit something")] GameObject hitMark;
        [SerializeField] GameObject knockedOut;
        [SerializeField] Text knockedOutText;

        [Header("Parts that jump")]
        [SerializeField] Punch lifeBox;
        [SerializeField] Punch weaponBox, gadgetPunch;

        float hitUntil, hurtUntil;
        int shownHealth = -1, shownSeconds = -1;
        Image[] hitLines;
        PlayerMovement movement;
        Vector3 hurtFrom;
        float lag = 1;

        void Start()
        {
            movement = player.GetComponent<PlayerMovement>();
            hitLines = hitMark.GetComponentsInChildren<Image>();
            hitMark.SetActive(false);
            knockedOut.SetActive(false);
            weapon.Changed += ShowNames;
            gadget.GetComponent<PlayerGear>().Changed += ShowNames;
            weapon.HitTarget += last =>
            {
                hitUntil = Time.time + HitSeconds;
                foreach (var line in hitLines) line.color = last ? new Color(1, 0.3f, 0.3f) : Color.white;
            };
            player.Hurt += (amount, from) =>
            {
                (hurtUntil, hurtFrom) = (Time.time + HurtSeconds, from);
                lifeBox.Hit(Mathf.Clamp(amount / 20, 0.3f, 1), true);
            };
            weapon.Changed += () => weaponBox.Hit(1);
            weapon.Overheated += () => weaponBox.Hit(0.8f, true);
            gadget.Used += _ => gadgetPunch.Hit(0.9f);
            player.KnockedOut += () => knockedOut.SetActive(true);
            player.CameBack += () => knockedOut.SetActive(false);
            ShowNames();
        }

        void ShowNames()
        {
            weaponText.text = weapon.Item == null ? "Fists" : Colored(weapon.Item);
            ShowPicture(weaponPicture, weaponEdge, weapon.Item);
            gadgetText.text = gadget.Item == null ? "" : Colored(gadget.Item);
            ShowPicture(gadgetPicture, gadgetEdge, gadget.Item);
            gadgetBox.SetActive(gadget.Item != null);
        }

        void ShowPicture(RawImage picture, Graphic edge, Item item)
        {
            picture.enabled = item != null;
            if (item != null) picture.texture = icons.Get(item);
            edge.color = item == null ? new Color(1, 1, 1, 0.25f) : PartCatalog.ParseColor(data.Catalog.Rarity(item.Tier).color);
        }

        string Colored(Item item) => $"<color={data.Catalog.Rarity(item.Tier).color}>{item.Name}</color>";

        // The scanner: a name and the distance on top of every robot, even behind walls.
        void ShowMarks()
        {
            int used = 0;
            if (Time.time < robots.ScanUntil)
            {
                var camera = Camera.main;
                foreach (var robot in robots.Near(player.transform.position, robots.ScanRange))
                {
                    if (used == marks.Count) break;
                    Vector3 place = camera.WorldToScreenPoint(robot.transform.position + Vector3.up * (float)robot.Kind.height);
                    if (place.z <= 0) continue; // behind you
                    var mark = marks[used++];
                    mark.enabled = true;
                    mark.transform.position = new Vector3(place.x, place.y, 0);
                    mark.text = $"<color={(robot.IsAngry ? "#ff3348" : "#ffffff")}>{robot.Kind.name}\n{place.z:0} m</color>";
                }
            }
            for (int i = used; i < marks.Count; i++) marks[i].enabled = false;
        }

        void ShowHurtArrow()
        {
            float left = Mathf.Clamp01((hurtUntil - Time.time) / HurtSeconds);
            hurtArrow.enabled = left > 0 && !player.IsDead;
            if (!hurtArrow.enabled) return;
            Vector3 way = player.transform.InverseTransformPoint(hurtFrom);
            hurtArrow.transform.localRotation = Quaternion.Euler(0, 0, -Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg);
            hurtArrow.canvasRenderer.SetAlpha(left);
        }

        void Update()
        {
            if (bars.activeSelf == movement.MouseIsFree) bars.SetActive(!movement.MouseIsFree);
            float health = player.Current / Mathf.Max(1, player.Max);
            healthBar.localScale = new Vector3(health, 1, 1);
            // The white bar behind it follows slowly, so you see how much a hit has cost.
            lag = health >= lag ? health : Mathf.MoveTowards(lag, health, Time.deltaTime * (0.1f + (lag - health) * 2));
            healthLag.localScale = new Vector3(lag, 1, 1);
            float beat = health < 0.35f && !player.IsDead ? 1 + 0.18f * Mathf.Pow(Mathf.Abs(Mathf.Sin(Time.time * 5)), 4) : 1;
            healthSymbol.transform.localScale = Vector3.one * beat;
            energyBar.localScale = new Vector3(weapon.Energy / weapon.MaxEnergy, 1, 1);
            gadgetWait.fillAmount = gadget.Item == null ? 0 : gadget.Waiting;
            ShowHurtArrow();
            ShowMarks();
            heatBar.localScale = new Vector3(weapon.IsBlocked ? 1 : weapon.Heat / 100, 1, 1);

            // Making a new text costs memory, so only when the number changes.
            int now = Mathf.CeilToInt(player.Current);
            if (now != shownHealth) healthText.text = (shownHealth = now).ToString();
            int seconds = Mathf.CeilToInt(player.SecondsLeft);
            if (player.IsDead && seconds != shownSeconds) knockedOutText.text = $"Back in {shownSeconds = seconds} ...";

            bool hit = Time.time < hitUntil;
            if (hitMark.activeSelf != hit) hitMark.SetActive(hit);

            // Stays a little red while you are almost knocked out.
            float weak = player.IsDead ? 0.35f : Mathf.Clamp01(1 - player.Current / 30) * 0.45f;
            float red = Mathf.Max(weak, 0.8f * Mathf.Clamp01((hurtUntil - Time.time) / HurtSeconds));
            hurtColor.enabled = red > 0.001f;
            hurtColor.color = player.IsProtected ? new Color(0.3f, 0.7f, 1, red) : new Color(0.75f, 0.03f, 0.05f, red);
        }
    }
}
