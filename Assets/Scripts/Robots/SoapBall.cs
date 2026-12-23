using UnityEngine;

namespace OverclockMall
{
    /// <summary>Soap on its way through the air. A ring on the floor shows where it will land, so you can get away.</summary>
    public class SoapBall : MonoBehaviour
    {
        const float ArcHeight = 2.2f;

        RobotSpawner robots;
        RobotDef.SoapDef soap;
        Vector3 start, goal;
        float startTime;
        Transform mark;

        public static void Throw(RobotSpawner robots, Vector3 from, Vector3 to, RobotDef.SoapDef soap)
        {
            var ball = new GameObject("Soap", typeof(MeshFilter), typeof(MeshRenderer)).AddComponent<SoapBall>();
            (ball.robots, ball.soap, ball.start, ball.goal, ball.startTime) = (robots, soap, from, Ground.Below(to), Time.time);
            ball.transform.position = from;
            ball.transform.localScale = Vector3.one * 2.4f;
            ball.GetComponent<MeshFilter>().sharedMesh = robots.Effects.Ball;
            ball.GetComponent<MeshRenderer>().sharedMaterial = robots.Effects.SoapMaterial;

            var mark = new GameObject("Soap Mark", typeof(MeshFilter), typeof(MeshRenderer));
            mark.transform.position = ball.goal + Vector3.up * 0.03f;
            mark.GetComponent<MeshFilter>().sharedMesh = robots.Effects.Ring;
            mark.GetComponent<MeshRenderer>().sharedMaterial = robots.Effects.WarningMaterial;
            ball.mark = mark.transform;
            ball.Update();
        }

        void Update()
        {
            float way = Mathf.Clamp01((Time.time - startTime) / (float)soap.throwSeconds);
            transform.position = Vector3.Lerp(start, goal, way) + Vector3.up * (4 * ArcHeight * way * (1 - way));
            mark.localScale = new Vector3((float)soap.radius, 1, (float)soap.radius) * Mathf.Lerp(0.3f, 1, way);
            if (way < 1) return;
            EffectArea.Soap(robots.Effects, robots, goal, soap);
            robots.Effects.ShowSparks(goal + Vector3.up * 0.2f, Vector3.up * 1.5f, new Color(0.75f, 0.9f, 1), 30);
            Destroy(gameObject);
        }

        void OnDestroy()
        {
            if (mark != null) Destroy(mark.gameObject);
        }
    }
}
