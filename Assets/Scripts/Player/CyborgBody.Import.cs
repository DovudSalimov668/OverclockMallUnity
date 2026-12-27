using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Wearing your own 3D model instead of the cyborg. See ImportedBody.
    public partial class CyborgBody
    {
        const float ModelHeight = 1.83f; // of this body, without hair

        Dictionary<string, (Transform bone, Vector3 place, Quaternion turn)> rest;
        ImportedBody guest;
        string guestName = "";
        bool onlyArms;

        /// <summary>After you chose another model. The text says what went wrong, or null.</summary>
        public event Action<string> ModelReady;
        /// <summary>False if your model has no human skeleton: then it can't move its arms and legs.</summary>
        public bool ModelHasBones => guest == null || guest.HasBones;

        // Before the first animation, the body still has the pose of the file.
        void RememberRest() => rest = skin.bones.GroupBy(b => b.name).ToDictionary(g => g.Key, g => g.First())
            .ToDictionary(b => b.Key, b => (b.Value, transform.InverseTransformPoint(b.Value.position), Quaternion.Inverse(transform.rotation) * b.Value.rotation));

        async void WearModel()
        {
            string wanted = MyModels.Current;
            if (wanted == guestName) return;
            guestName = wanted;
            if (guest != null) Destroy(guest.gameObject);
            guest = null;
            ShowGuest();
            if (wanted == "") return;
            string problem = null;
            ImportedBody body = null;
            try
            {
                body = await ImportedBody.Load(wanted, transform, rest, ModelHeight);
                if (body == null) problem = "THIS FILE CAN'T BE READ";
            }
            catch (Exception wrong) // a broken file must not stop the game
            {
                Debug.LogWarning($"Model {wanted}: {wrong.Message}");
                problem = "THIS FILE CAN'T BE READ";
            }
            if (this == null) return; // you left while it was loading
            if (guestName != wanted) // you already chose another one
            {
                if (body != null) Destroy(body.gameObject);
                return;
            }
            guest = body;
            ShowGuest();
            ModelReady?.Invoke(problem);
        }

        // Through your own eyes you see only the arms of your model. If it has none, those of the cyborg.
        void ShowGuest()
        {
            bool isWorn = guest != null && (!onlyArms || guest.HasArms);
            foreach (var part in GetComponentsInChildren<Renderer>(true))
                if (guest == null || !part.transform.IsChildOf(guest.transform)) part.forceRenderingOff = isWorn;
            // Unity stops the movements of a body that it doesn't draw. But your model needs them.
            GetComponent<Animation>().cullingType = isWorn ? AnimationCullingType.AlwaysAnimate : AnimationCullingType.BasedOnRenderers;
            if (guest == null) return;
            guest.gameObject.SetActive(isWorn);
            guest.ShowOnlyArms(onlyArms);
        }

        Vector3? GuestPalm()
        {
            if (guest == null || onlyArms) return null;
            guest.Follow();
            return guest.Palm;
        }
    }
}
