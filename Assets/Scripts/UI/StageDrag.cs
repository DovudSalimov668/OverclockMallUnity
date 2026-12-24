using OverclockMall.Backrooms;
using UnityEngine;
using UnityEngine.EventSystems;

namespace OverclockMall
{
    /// <summary>Lies behind the menu. Drag with the mouse, and your character turns.</summary>
    public class StageDrag : MonoBehaviour, IDragHandler
    {
        const float Degrees = 0.35f;

        [SerializeField] MenuStage stage;

        public void OnDrag(PointerEventData mouse) => stage.Turn(-mouse.delta.x * Degrees);
    }
}
