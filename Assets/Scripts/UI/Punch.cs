using UnityEngine;

namespace OverclockMall
{
    /// <summary>Part of the screen that jumps when something happens to it, and shakes when it is something bad.</summary>
    public class Punch : MonoBehaviour
    {
        const float Stiff = 380, Damp = 17;

        float size, speed, shake;
        Vector3 home;
        bool isMoving;

        void Awake() => home = transform.localPosition;

        /// <param name="strength">1 = clearly visible</param>
        public void Hit(float strength, bool isBad = false)
        {
            (speed, isMoving) = (speed + strength * 7, true);
            if (isBad) shake = Mathf.Min(1, shake + strength * 0.6f);
        }

        void Update()
        {
            if (!isMoving) return;
            float time = Mathf.Min(Time.unscaledDeltaTime, 0.033f);
            speed += (-size * Stiff - speed * Damp) * time;
            size += speed * time;
            shake = Mathf.MoveTowards(shake, 0, time * 3);
            if (shake == 0 && Mathf.Abs(size) < 0.002f && Mathf.Abs(speed) < 0.03f) (size, speed, isMoving) = (0, 0, false);
            transform.localScale = Vector3.one * (1 + size);
            transform.localPosition = home + new Vector3(Mathf.Sin(Time.unscaledTime * 91), Mathf.Cos(Time.unscaledTime * 77), 0) * (shake * shake * 11);
        }

        void OnDisable()
        {
            (size, speed, shake, isMoving) = (0, 0, 0, false);
            transform.localScale = Vector3.one;
            transform.localPosition = home;
        }
    }
}
