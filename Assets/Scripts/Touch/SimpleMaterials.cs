using System.Collections.Generic;
using UnityEngine;

namespace OverclockMall
{
    /// <summary>
    /// For weak phones: all things get a much cheaper kind of light, without shine, reflections and bumps.
    /// The colors, the glow and the glass stay. Only the loaded copies change, never the files.
    /// </summary>
    public class SimpleMaterials : MonoBehaviour
    {
        /// <summary>The kinds we need are in Resources/PhoneShaders. Without them Unity would leave the shader out of the game.</summary>
        public const string Folder = "PhoneShaders";
        const string Full = "Universal Render Pipeline/Lit", Bumps = "_NORMALMAP";
        const float Seconds = 2; // new things appear while you play

        static SimpleMaterials now;

        readonly List<(Material material, bool hadBumps)> changed = new();
        readonly HashSet<Material> known = new();
        Shader full, simple;
        float next;

        public static bool IsOn
        {
            get => now != null;
            set
            {
                if (value == IsOn) return;
                if (value)
                {
                    now = new GameObject("Simple Materials").AddComponent<SimpleMaterials>();
                    DontDestroyOnLoad(now.gameObject);
                }
                else
                {
                    now.PutBack();
                    Destroy(now.gameObject);
                    now = null;
                }
            }
        }

        void Awake()
        {
            var kinds = Resources.LoadAll<Material>(Folder);
            if (kinds.Length > 0) simple = kinds[0].shader;
            full = Shader.Find(Full);
        }

        void Update()
        {
            if (Time.unscaledTime < next || simple == null) return;
            next = Time.unscaledTime + Seconds;
            foreach (var material in Resources.FindObjectsOfTypeAll<Material>())
            {
                if (!known.Add(material) || material.shader != full) continue;
                int queue = material.renderQueue;
                changed.Add((material, material.IsKeywordEnabled(Bumps)));
                material.shader = simple;
                material.DisableKeyword(Bumps);
                material.renderQueue = queue;
            }
        }

        void PutBack()
        {
            foreach (var (material, hadBumps) in changed)
            {
                if (material == null) continue;
                int queue = material.renderQueue;
                material.shader = full;
                if (hadBumps) material.EnableKeyword(Bumps);
                material.renderQueue = queue;
            }
            changed.Clear();
        }
    }
}
