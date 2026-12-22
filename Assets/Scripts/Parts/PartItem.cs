using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// One thing lying in the store. It only stores data and has no Update():
    /// PartSpawner animates all parts in a single loop, which is cheaper.
    /// </summary>
    public class PartItem : MonoBehaviour
    {
        const float CenterHeight = 0.16f; // aim and reach are measured to this point

        Transform model;
        float phase, scale = 1;

        public Item Item { get; private set; }
        public RarityTier Rarity { get; private set; }
        public Vector3 Center => transform.position + Vector3.up * CenterHeight;

        public void Setup(Item item, RarityTier rarity, Transform model, float phase)
        {
            Item = item;
            Rarity = rarity;
            this.model = model;
            this.phase = phase;
            name = $"{item.Name} ({rarity.name})";
        }

        /// <summary>Turns and bobs the part. The one you look at grows a little.</summary>
        public void Animate(float time, float deltaTime, bool isTarget)
        {
            scale = Mathf.MoveTowards(scale, isTarget ? 1.18f : 1f, 1.5f * deltaTime);
            float height = 0.03f + Mathf.Sin(time * 2 + phase) * 0.02f;
            model.SetLocalPositionAndRotation(
                Vector3.up * height,
                Quaternion.Euler(0, (time * 0.9f + phase) * Mathf.Rad2Deg, 0));
            model.localScale = Vector3.one * scale;
        }
    }
}
