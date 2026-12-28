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
            public readonly List<Mesh> meshes = new(); // copies of parts that bend
            public readonly List<Mesh> shown = new(); // what is drawn: a copy, or the mesh itself if it is stiff
            public readonly List<Matrix4x4> places = new();
            public int copies;
            public float born = -100, color;
        }

        readonly Ghost[] ghosts = new Ghost[Most];
        readonly List<Renderer> parts = new();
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
            body.GetComponentsInChildren(parts); // each time, because you can change your hair or your model
            var ghost = ghosts[next];
            next = (next + 1) % Most;
            (ghost.born, ghost.color, ghost.copies) = (Time.unscaledTime, made++ * 0.09f, 0);
            ghost.shown.Clear();
            ghost.places.Clear();
            foreach (var part in parts)
            {
                if (!part.enabled || part.forceRenderingOff) continue; // under your own model, the cyborg is not drawn
                Mesh mesh;
                if (part is SkinnedMeshRenderer skin)
                {
                    if (ghost.copies == ghost.meshes.Count) ghost.meshes.Add(new Mesh { name = "Afterimage" });
                    skin.BakeMesh(mesh = ghost.meshes[ghost.copies++], true);
                }
                else if (part is MeshRenderer && part.TryGetComponent<MeshFilter>(out var filter)) mesh = filter.sharedMesh;
                else continue;
                if (mesh == null) continue;
                ghost.shown.Add(mesh);
                ghost.places.Add(part.transform.localToWorldMatrix);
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
            for (int i = 0; i < ghost.shown.Count; i++)
                if (ghost.shown[i] != null) // your model can be gone in the meantime
                    for (int part = 0; part < ghost.shown[i].subMeshCount; part++) Graphics.RenderMesh(draw, ghost.shown[i], part, ghost.places[i]);
        }

        void OnDestroy()
        {
            foreach (var ghost in ghosts) if (ghost != null) foreach (var mesh in ghost.meshes) Destroy(mesh);
        }
    }
}
