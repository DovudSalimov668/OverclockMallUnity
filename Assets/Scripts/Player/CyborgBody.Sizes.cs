using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // The sizes of your body. Each bone gets larger or smaller, and everything that hangs on it too.
    public partial class CyborgBody
    {
        readonly List<(Transform bone, Vector3 size)> sizes = new();
        const float LegLength = 0.86f;
        Vector3 usualSize = Vector3.zero, usualPlace;

        /// <summary>1 = usual height.</summary>
        public float Tallness => usualSize.y > 0 ? transform.localScale.y / usualSize.y : 1;

        void ReadSizes()
        {
            if (usualSize == Vector3.zero) (usualSize, usualPlace) = (transform.localScale, transform.localPosition);
            float Of(BodySize what) => CharacterLook.SizeOf(what);
            float height = Of(BodySize.Height), build = Of(BodySize.Build);
            transform.localScale = Vector3.Scale(usualSize, new Vector3(height * build, height, height * build));

            // Longer legs lift the body, so the feet stay on the floor.
            transform.localPosition = usualPlace + Vector3.up * ((LegLength * (Of(BodySize.Legs) - 1) - (shape != null ? shape.lower : 0)) * transform.localScale.y);

            foreach (var (bone, _) in sizes) bone.localScale = Vector3.one;
            sizes.Clear();
            // A bone hands its size on to the next one. So the next one takes it back, where only this one should change.
            float head = Of(BodySize.Head), arms = Of(BodySize.Arms), hands = Of(BodySize.Hands), chestSize = Of(BodySize.Chest), shoulders = Of(BodySize.Shoulders), legs = Of(BodySize.Legs);
            Add("spine_03", chestSize);
            Add("neck_01", 1 / chestSize);
            Add("Head", head);
            foreach (string side in new[] { "_l", "_r" })
            {
                Add("clavicle" + side, shoulders / chestSize);
                Add("upperarm" + side, arms / shoulders);
                Add("hand" + side, hands / arms);
                Add("thigh" + side, legs);
                Add("foot" + side, 1 / legs);
            }

            void Add(string name, float size)
            {
                var bone = skin.bones.FirstOrDefault(b => b.name == name);
                if (bone != null && Mathf.Abs(size - 1) > 0.004f) sizes.Add((bone, Vector3.one * size));
            }
        }

        // After the animation, because that sets the bones anew in every frame.
        void LateUpdate()
        {
            foreach (var (bone, size) in sizes) bone.localScale = size;
        }
    }
}
