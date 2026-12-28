using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// Another shape for your character, for example a woman. It is only a store: CyborgBody takes the skin, the
    /// pictures and the places of the bones from here. The bones must have the same names.
    /// </summary>
    public class BodyShape : MonoBehaviour
    {
        public const string Woman = "Characters/Woman"; // in the folder Resources

        public SkinnedMeshRenderer skin, eyes, eyebrows;
        [Tooltip("Very short hair that fits this head. Longer hair has it below, too")] public MeshFilter shortHair;
        public Texture2D lightSkin, darkSkin, bumps;
        [Tooltip("How much higher the eyes of the usual body are, in meters")] public Vector3 toUsualHead;
        [Tooltip("The recorded hips are for longer legs. So much lower stands this body, in meters")] public float lower;
    }
}
