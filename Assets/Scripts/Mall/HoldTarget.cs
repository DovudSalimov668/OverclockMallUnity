using UnityEngine;

namespace OverclockMall
{
    /// <summary>Something you open by holding E for a while: a sealed box or a locked door.</summary>
    public abstract class HoldTarget : MonoBehaviour
    {
        [SerializeField, Tooltip("How large it is, around its position")] Vector3 size = Vector3.one;
        [SerializeField] AudioClip sound;
        [SerializeField, Tooltip("How long you hold E")] float seconds = 2;
        [SerializeField, Tooltip("Robots within this distance hear it")] float noise = 26;

        public float Seconds => seconds;
        public float Noise => noise;
        public AudioClip Sound => sound;

        /// <summary>Already open.</summary>
        public abstract bool IsOpen { get; }
        /// <summary>What the screen says while you stand in front of it.</summary>
        public abstract string Prompt(Backpack backpack);
        public virtual bool CanOpen(Backpack backpack) => true;
        public abstract void Open(Backpack backpack);

        /// <summary>The point of it that is closest to you.</summary>
        public Vector3 Closest(Vector3 place) => new Bounds(transform.position, size).ClosestPoint(place);
    }
}
