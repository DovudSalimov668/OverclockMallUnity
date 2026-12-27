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

        float nextRefresh;
        int shownDistance = -1;

        void LateUpdate()
        {
            bool show = !movement.MouseIsFree;
            if (strip.activeSelf != show) strip.SetActive(show);
            if (!show) return;

            float look = movement.transform.eulerAngles.y;
            for (int i = 0; i < marks.Length; i++) Put(marks[i], i * 360f / marks.Length - look, false);

            Vector3 me = movement.transform.position;
            // In another world there is no workbench.
            bool isHere = bench.gameObject.activeInHierarchy;
            if (isHere) Put(benchMark, Angle(bench.position - me) - look, true);
            else benchMark.enabled = false;
            if (benchDistance.enabled != isHere) benchDistance.enabled = isHere;
            int used = 0;
            foreach (var robot in robots.Robots)
            {
                if (used == robotMarks.Length) break;
                if (robot != null && robot.IsAngry && robot.isActiveAndEnabled) Put(robotMarks[used++], Angle(robot.transform.position - me) - look, true);
            }
            for (int i = used; i < robotMarks.Length; i++) robotMarks[i].enabled = false;

            if (Time.time < nextRefresh) return;
            nextRefresh = Time.time + RefreshSeconds;
            int distance = Mathf.RoundToInt(Vector3.Distance(bench.position, me));
            if (distance != shownDistance) benchDistance.text = $"{shownDistance = distance} m";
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
