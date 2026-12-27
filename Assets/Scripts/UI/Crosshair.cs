using UnityEngine;

namespace OverclockMall
{
    /// <summary>The cross in the middle. Its lines jump apart when you shoot or run, and it hides while a window is open.</summary>
    public class Crosshair : MonoBehaviour
    {
        const float Calm = 9, ShotJump = 11, MostSpread = 26;

        [SerializeField] PlayerWeapon weapon;
        [SerializeField] PlayerMovement movement;
        [SerializeField, Tooltip("Up, right, down, left")] RectTransform[] lines;
        [SerializeField] GameObject cross, backpackChip;

        CharacterController body;
        ThirdPerson third;
        float jump, shown = -1;

        void Start()
        {
            body = movement.GetComponent<CharacterController>();
            third = movement.GetComponent<ThirdPerson>();
            weapon.Fired += _ => jump = Mathf.Min(MostSpread, jump + ShotJump);
        }

        void SetVisible(bool on)
        {
            cross.SetActive(on);
            backpackChip.SetActive(on);
        }

        void Update()
        {
            if (backpackChip.activeSelf == movement.MouseIsFree) SetVisible(!movement.MouseIsFree);
            bool isUseful = PlayOptions.HasCross && !movement.MouseIsFree && (third == null || third.HasCross);
            if (cross.activeSelf != isUseful) cross.SetActive(isUseful);
            jump = Mathf.MoveTowards(jump, 0, Time.deltaTime * (20 + jump * 6));
            float spread = Calm + jump + Mathf.Min(8, body.velocity.magnitude * 0.9f);
            if (Mathf.Abs(spread - shown) < 0.2f) return;
            shown = spread;
            lines[0].anchoredPosition = new(0, spread);
            lines[1].anchoredPosition = new(spread, 0);
            lines[2].anchoredPosition = new(0, -spread);
            lines[3].anchoredPosition = new(-spread, 0);
        }
    }
}
