using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// There are many workbenches in the mall, but you can only use one at a time. So there is only
    /// one real Workbench object, and it is always at the table closest to you.
    /// </summary>
    [RequireComponent(typeof(Workbench))]
    public class MallWorkbenches : MonoBehaviour
    {
        [SerializeField] Transform player;
        [SerializeField, Tooltip("The middle of every table")] Vector3[] tables = { };

        Workbench bench;
        float next;

        public Vector3[] Tables { get => tables; set => tables = value; }

        void Awake()
        {
            bench = GetComponent<Workbench>();
            gameObject.AddComponent<SafeField>(); // it moves along to the table where you are
        }

        void Update()
        {
            if (Time.time < next || bench.IsFusing || tables.Length == 0) return;
            next = Time.time + 0.25f;
            var best = tables[0];
            foreach (var table in tables)
                if (Distance(table) < Distance(best)) best = table;
            // Only when you are close: the last item you made stays above its table until then.
            if (best == transform.position || Distance(best) > 6) return;
            transform.position = best;
            bench.ClearDisplay();
        }

        // A table on another floor is far away, even if it is right below you.
        float Distance(Vector3 table)
        {
            Vector3 way = table - player.position;
            return new Vector2(way.x, way.z).magnitude + (Mathf.Abs(way.y) > 2.5f ? 100 : 0);
        }
    }
}
