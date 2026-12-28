using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Put this on a bone that should bounce: chest, belly, hips. After the animation it looks how its parent (spine or
    /// pelvis) has moved. The bone is a weight on a spring: it stays behind, swings and comes back to its resting pose.
    /// The soft places of CyborgBody use it too, and set the sliders from the share of fat.
    /// </summary>
    [DefaultExecutionOrder(5001)] // after the animation and after everything else that moves the body
    public class BouncyBone : MonoBehaviour
    {
        const float Step = 1 / 120f, TooFar = 0.5f;

        [Header("Spring")]
        [Range(20, 2500), Tooltip("How strongly it is pulled back. More = faster and smaller swings")] public float stiffness = 500;
        [Range(0, 60), Tooltip("How soon it comes to rest. 0 = it never stops")] public float damping = 9;
        [Range(0, 2), Tooltip("How much it hangs down when the body bends or lies. 1 = like in reality. Standing still changes nothing")] public float gravityWeight = 0.6f;
        [Header("Limits, against skin that goes through skin")]
        [Range(0, 0.2f), Tooltip("In meters")] public float mostMove = 0.04f;
        [Range(0, 45), Tooltip("In degrees")] public float mostTurn = 10;
        [Header("Only if the animation moves this bone too")]
        [Tooltip("On: it rests where the animation puts it. Off: where it was at the start")] public bool followsAnimation;

        Vector3 place, at, speed, lastGoal, restDown; // place and restDown as the parent sees them
        Quaternion turn;
        bool isReady, hasRest;

        void Awake()
        {
            if (!hasRest) Rest();
        }

        void OnEnable() => isReady = false;

        /// <summary>From now on this is the resting pose. Call it while the body stands straight.</summary>
        public void Rest()
        {
            (place, turn) = (transform.localPosition, transform.localRotation);
            restDown = transform.parent.InverseTransformDirection(Vector3.down);
            (hasRest, isReady) = (true, false);
        }

        /// <param name="softness">0 = firm, 1 = as much fat as possible</param>
        public void Soften(float softness)
        {
            // More weight swings slower, farther and longer.
            float beats = Mathf.Lerp(6.5f, 2.9f, softness), circle = beats * 2 * Mathf.PI;
            (stiffness, damping) = (circle * circle, 2 * circle * Mathf.Lerp(0.45f, 0.13f, softness));
            float loose = Mathf.Pow(softness, 1.6f); // a slim body is firm, only a lot of fat really wobbles
            (mostMove, mostTurn, gravityWeight) = (Mathf.Lerp(0.002f, 0.085f, loose), Mathf.Lerp(1, 14, loose), Mathf.Lerp(0.3f, 1, softness));
        }

        void LateUpdate()
        {
            float time = Mathf.Min(Time.deltaTime, 0.05f);
            if (time <= 0) return;
            if (followsAnimation) (place, turn) = (transform.localPosition, transform.localRotation);
            var parent = transform.parent;
            Vector3 goal = parent.TransformPoint(place);
            if (!isReady || (goal - lastGoal).sqrMagnitude > TooFar * TooFar) // the first moment, or you jumped to another place
            {
                (at, lastGoal, speed, isReady) = (goal, goal, Vector3.zero, true);
                transform.SetLocalPositionAndRotation(place, turn);
                return;
            }

            // The pose of the model already hangs as it should. Only what is different now pulls: a bent back, a roll.
            Vector3 pull = (Vector3.down - parent.TransformDirection(restDown)) * (9.81f * gravityWeight);
            // The goal moves with the parent, so when the parent speeds up, stops or turns, the weight stays behind.
            Vector3 from = lastGoal, goalSpeed = (goal - from) / time;
            int steps = Mathf.CeilToInt(time / Step);
            float dt = time / steps;
            for (int i = 1; i <= steps; i++)
            {
                speed += ((Vector3.Lerp(from, goal, (float)i / steps) - at) * stiffness - (speed - goalSpeed) * damping + pull) * dt;
                at += speed * dt;
            }
            lastGoal = goal;

            // Skin only stretches so far. Close to the limit it holds back more and more, so it never stops hard.
            Vector3 way = at - goal;
            float far = way.magnitude;
            if (far < 1e-5f || mostMove <= 0)
            {
                transform.SetLocalPositionAndRotation(place, turn);
                return;
            }
            if (far > mostMove * 4) (at, way, far) = (goal + way / far * (mostMove * 4), way / far * (mostMove * 4), mostMove * 4);
            Vector3 move = way / far * (mostMove * (1 - Mathf.Exp(-far / (mostMove * 2)))), arm = goal - parent.position;
            var tilt = arm.sqrMagnitude > 1e-6f ? Quaternion.RotateTowards(Quaternion.identity, Quaternion.FromToRotation(arm, arm + move), mostTurn) : Quaternion.identity;
            transform.SetPositionAndRotation(goal + move, tilt * (parent.rotation * turn));
        }
    }
}
