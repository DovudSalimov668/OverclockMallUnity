using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>Copies of you that stay in the air while the Sandevistan runs. Their color goes from cyan to pink.</summary>
    [RequireComponent(typeof(Sandevistan), typeof(ThirdPerson))]
    public class Afterimages : MonoBehaviour
    {
        const int Most = 14;
        const float Step = 0.4f, LiveSeconds = 0.9f;

        [SerializeField] GameObject body;
        [SerializeField, Tooltip("With the shader Overclock Mall/Afterimage")] Material material;

        class Ghost
        {
            public readonly List<Mesh> meshes = new();
            public readonly List<Matrix4x4> places = new();
            public int count;
            public float born = -100, color;
        }

        readonly Ghost[] ghosts = new Ghost[Most];
        SkinnedMeshRenderer[] skins;
        MaterialPropertyBlock paint;
        Sandevistan implant;
        ThirdPerson view;
        Vector3 lastPlace;
        int next, made;

        void Start()
        {
            (implant, view, paint) = (GetComponent<Sandevistan>(), GetComponent<ThirdPerson>(), new MaterialPropertyBlock());
            for (int i = 0; i < Most; i++) ghosts[i] = new Ghost();
        }

        // After the arms are bent, so the copy has the same pose.
        void OnBeforeRender()
        {
            if (body == null || Time.timeScale == 0) return;
            if (implant.IsOn && view.IsBehind && body.activeInHierarchy && (transform.position - lastPlace).sqrMagnitude > Step * Step) Take();
            foreach (var ghost in ghosts) if (ghost != null) Draw(ghost);
        }

        void OnEnable() => Application.onBeforeRender += OnBeforeRender;
        void OnDisable() => Application.onBeforeRender -= OnBeforeRender;

        void Take()
        {
            lastPlace = transform.position;
            skins ??= body.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            var ghost = ghosts[next];
            next = (next + 1) % Most;
            (ghost.born, ghost.color, ghost.count) = (Time.unscaledTime, made++ * 0.09f, 0);
            foreach (var skin in skins)
            {
                if (!skin.enabled || !skin.gameObject.activeInHierarchy) continue;
                if (ghost.count == ghost.meshes.Count)
                {
                    ghost.meshes.Add(new Mesh { name = "Afterimage" });
                    ghost.places.Add(default);
                }
                skin.BakeMesh(ghost.meshes[ghost.count], true);
                ghost.places[ghost.count++] = skin.transform.localToWorldMatrix;
            }
        }

        void Draw(Ghost ghost)
        {
            float age = (Time.unscaledTime - ghost.born) / LiveSeconds;
            if (age is < 0 or > 1) return;
            var color = Color.HSVToRGB(Mathf.Repeat(0.48f + Mathf.PingPong(ghost.color, 0.42f), 1), 0.85f, 1) * 1.5f;
            color.a = (1 - age) * (1 - age);
            paint.SetColor("_Color", color);
            var draw = new RenderParams(material) { matProps = paint };
            for (int i = 0; i < ghost.count; i++) Graphics.RenderMesh(draw, ghost.meshes[i], 0, ghost.places[i]);
        }

        void OnDestroy()
        {
            foreach (var ghost in ghosts) if (ghost != null) foreach (var mesh in ghost.meshes) Destroy(mesh);
        }
    }
}
