using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace OverclockMall
{
    /// <summary>A large picture of an item that turns slowly. Drag it with the mouse to look at it from all sides.</summary>
    [RequireComponent(typeof(RawImage))]
    public class ItemPreview : MonoBehaviour, IDragHandler
    {
        const int Size = 512;
        const float TurnSpeed = 28, DragSpeed = 0.5f;

        [SerializeField] GameData data;
        [SerializeField, Tooltip("How far away from the other studios, so their lamps don't mix")] float depth = 520;

        PhotoStudio studio;
        RawImage screen;
        Mesh mesh;
        float turn = 30, tilt = -14, reach, waitUntil;

        Material material;

        public float Depth { set => depth = value; }

        void Awake()
        {
            screen = GetComponent<RawImage>();
            screen.enabled = false;
        }

        public void Show(Item item)
        {
            if (screen == null) Awake();
            var now = item == null ? null : data.Models.GetMesh(item);
            screen.enabled = now != null;
            if (now == mesh) return;
            mesh = now;
            if (item != null) material = data.Models.MaterialOf(item);
            if (mesh == null) return;
            studio ??= new PhotoStudio(null, Vector3.down * depth, Size * 2, Size, data.Models.Material);
            screen.texture = studio.Picture;
            // Enough room for every angle, or it would grow and shrink while it turns.
            reach = 0;
            for (int angle = 0; angle < 180; angle += 30) reach = Mathf.Max(reach, PhotoStudio.Reach(mesh, Turned(angle), 2));
            reach *= 1.05f;
        }

        Quaternion Turned(float angle) => Quaternion.Euler(tilt, 0, 0) * Quaternion.Euler(0, angle, 0);

        void Update()
        {
            if (mesh == null) return;
            if (Time.unscaledTime > waitUntil) turn += TurnSpeed * Time.unscaledDeltaTime;
            studio.Take(mesh, Turned(turn), reach, material);
        }

        public void OnDrag(PointerEventData mouse)
        {
            turn -= mouse.delta.x * DragSpeed;
            tilt = Mathf.Clamp(tilt - mouse.delta.y * DragSpeed, -60, 60);
            waitUntil = Time.unscaledTime + 2;
        }

        void OnDestroy() => studio?.Picture.Release();
    }
}
