using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Two heavy steel leaves that slide into the walls when you come close. They have no
    /// colliders: long before you reach them, they are open.
    /// </summary>
    public class SlidingDoor : MonoBehaviour
    {
        const float OpenDistance = 6, CheckSeconds = 0.15f;

        [SerializeField] Transform left, right, player;
        [SerializeField] AudioSource sound;
        [SerializeField, Tooltip("How far each leaf moves, in meters")] float way = 1.7f;
        [SerializeField, Tooltip("Meters per second")] float speed = 2.6f;

        Vector3 leftClosed, rightClosed;
        float open, nextCheck; // open: 0 is closed, 1 is open
        bool wantsOpen;

        void Awake() => (leftClosed, rightClosed) = (left.localPosition, right.localPosition);

        void Update()
        {
            if (Time.time >= nextCheck)
            {
                nextCheck = Time.time + CheckSeconds;
                Vector3 toPlayer = player.position - transform.position;
                bool isNear = Mathf.Abs(toPlayer.y) < 4 && new Vector2(toPlayer.x, toPlayer.z).magnitude < OpenDistance;
                if (isNear != wantsOpen && sound != null && sound.clip != null) sound.Play();
                wantsOpen = isNear;
            }

            float goal = wantsOpen ? 1 : 0;
            if (open == goal) return;
            open = Mathf.MoveTowards(open, goal, speed / way * Time.deltaTime);
            // It starts slowly and stops slowly, like something very heavy.
            Vector3 step = Vector3.right * (way * Mathf.SmoothStep(0, 1, open));
            left.localPosition = leftClosed - step;
            right.localPosition = rightClosed + step;
        }
    }
}
