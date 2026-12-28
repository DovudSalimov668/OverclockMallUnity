using UnityEngine;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>
    /// The strip at the top: which way you look, where the nearest workbench is, and red marks for
    /// robots that are after you.
    /// </summary>
    public class Compass : MonoBehaviour
    {
        const float PixelsPerDegree = 4.2f, Half = 320, RefreshSeconds = 0.2f;

        [SerializeField] PlayerMovement movement;
        [SerializeField] RobotSpawner robots;
        [SerializeField] Transform bench;
        [SerializeField] GameObject strip;
        [SerializeField, Tooltip("One every 15 degrees, beginning in the north")] Graphic[] marks;
        [SerializeField] Graphic benchMark;
        [SerializeField] Text benchDistance;
        [SerializeField] Graphic[] robotMarks;
        [SerializeField, Tooltip("Yellow: where the mission is")] Graphic goalMark;
        [SerializeField] Text goalDistance;

        /// <summary>In another world: the door back to the mall. The mark of the workbench shows it instead.</summary>
        public Transform Home { get; set; }

        /// <summary>Where your mission is, or null.</summary>
        public Vector3? Goal { get; set; }

        bool isShining;
        Color colorBefore;
        float nextRefresh;
        int shownDistance = int.MinValue, shownGoal = int.MinValue;

        void LateUpdate()
        {
            bool show = PlayOptions.HasCompass && !movement.MouseIsFree;
            if (strip.activeSelf != show) strip.SetActive(show);
            if (!show) return;

            float look = movement.transform.eulerAngles.y;
            for (int i = 0; i < marks.Length; i++) Put(marks[i], i * 360f / marks.Length - look, false);

            Vector3 me = movement.transform.position;
            var goal = Home != null ? Home : bench;
            bool isHere = goal.gameObject.activeInHierarchy && !(Goal is { } star && (star - goal.position).sqrMagnitude < 4); // the star already shows that place
            if (isHere) Put(benchMark, Angle(goal.position - me) - look, true);
            else benchMark.enabled = false;
            // The way home shines, whatever color the display has.
            if (Home != null)
            {
                if (!isShining) (isShining, colorBefore) = (true, benchMark.color);
                benchMark.color = benchDistance.color = Color.white;
            }
            else if (isShining)
            {
                isShining = false;
                benchMark.color = benchDistance.color = colorBefore;
            }
            if (benchDistance.enabled != isHere) benchDistance.enabled = isHere;
            if (goalMark != null) goalMark.enabled = goalDistance.enabled = Goal != null;
            if (goalMark != null && Goal is { } place) Put(goalMark, Angle(place - me) - look, true);
            int used = 0;
            foreach (var robot in robots.Robots)
            {
                if (used == robotMarks.Length) break;
                if (robot != null && robot.IsAngry && robot.isActiveAndEnabled) Put(robotMarks[used++], Angle(robot.transform.position - me) - look, true);
            }
            for (int i = used; i < robotMarks.Length; i++) robotMarks[i].enabled = false;

            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            int far = Goal is { } aim ? Mathf.RoundToInt(Vector3.Distance(aim, me)) : 0;
            if (goalMark != null && far != shownGoal) goalDistance.text = $"{shownGoal = far} m";
            int distance = Mathf.RoundToInt(Vector3.Distance(goal.position, me) * (Home != null ? -1 : 1));
            if (distance != shownDistance) benchDistance.text = (shownDistance = distance) < 0 ? $"MALL {-distance} m" : $"{distance} m"; // below 0: the way home
        }

        static float Angle(Vector3 way) => Mathf.Atan2(way.x, way.z) * Mathf.Rad2Deg;

        // "stays" keeps it at the end of the strip when it is outside.
        static void Put(Graphic mark, float angle, bool stays)
        {
            float x = Mathf.DeltaAngle(0, angle) * PixelsPerDegree;
            bool isOut = Mathf.Abs(x) > Half;
            mark.enabled = stays || !isOut;
            if (!mark.enabled) return;
            x = Mathf.Clamp(x, -Half, Half);
            var place = mark.rectTransform.anchoredPosition;
            mark.rectTransform.anchoredPosition = new Vector2(x, place.y);
            // Weaker towards the ends.
            mark.canvasRenderer.SetAlpha(stays && isOut ? 0.6f : Mathf.Clamp01((Half - Mathf.Abs(x)) / 90 + (stays ? 0.6f : 0)));
        }
    }
}
