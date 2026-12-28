using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace OverclockMall
{
    // Your own colors, clothes, hair and headgear. See CharacterLook for the choices.
    public partial class CyborgBody
    {
        [SerializeField, Tooltip("In the order of the hair choices. The last choice, bald, has none")] GameObject[] hairs = { };
        [SerializeField] GameObject beard;
        [SerializeField] Texture2D lightSkin, darkSkin;
        [SerializeField, Tooltip("In the order of Cloth")] Texture2D[] clothColors = { }, clothBumps = { }, clothMasks = { };

        // How many meters one picture of each cloth covers on the body.
        static readonly float[] ClothMeters = { 0.12f, 0.2f, 0.07f, 0.3f, 0.35f, 0.3f };

        readonly List<Material> own = new(); // copies, so your colors don't change the files
        readonly Dictionary<Material, float> usualShine = new();
        Material skinPaint, hairPaint;
        Quaternion[] samples;
        BodyCutter cutter;
        Mesh coat, machineMesh;
        SkinnedMeshRenderer machinePiece;
        List<Hem> hems;
        (Color metal, Color glow, int gear, CharacterLook.Choice jacket) built;

        Material Copy(Material original)
        {
            var copy = new Material(original);
            own.Add(copy);
            return copy;
        }

        void TakeCopies()
        {
            (jacket, trousers, boots, plate) = (Copy(jacket), Copy(trousers), Copy(boots), Copy(plate));
            (skinPaint, hairPaint) = (Copy(skin.sharedMaterial), Copy(eyebrows.sharedMaterial));
            var straight = Quaternion.Inverse(transform.rotation); // before the first animation, when the head still looks straight ahead
            samples = hairs.Append(beard).Select(h => h == null ? Quaternion.identity : straight * h.GetComponentInChildren<Renderer>(true).transform.rotation).ToArray();
            foreach (var hair in hairs)
                foreach (var part in hair.GetComponentsInChildren<Renderer>(true)) part.sharedMaterial = hairPaint;
            if (beard != null) beard.GetComponentInChildren<Renderer>(true).sharedMaterial = hairPaint;
        }

        public Material HairPaint => hairPaint;

        /// <summary>A hairstyle or the beard, and how to turn it so that it looks at a camera. Null: there is none.</summary>
        public (Mesh mesh, Quaternion turn)? Sample(LookPart part, int number)
        {
            var thing = part == LookPart.Beard ? number == 1 ? beard : null : number < hairs.Length ? hairs[number] : null;
            if (thing == null) return null;
            var filter = thing.GetComponentInChildren<MeshFilter>(true);
            var mesh = filter != null ? filter.sharedMesh : thing.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
            return (mesh, samples[part == LookPart.Beard ? hairs.Length : number]);
        }

        /// <summary>Puts on what is chosen in CharacterLook. Fast enough to call at every click.</summary>
        public void ApplyLook()
        {
            bool isNew = isWoman != CharacterLook.IsWoman || HasOldForm, only = onlyArms;
            if (isNew)
            {
                ShowOnlyArms(false);
                ChangeShape();
            }
            ReadSizes();
            WearModel();
            Dress(jacket, LookPart.Jacket);
            Dress(trousers, LookPart.Trousers);
            Dress(boots, LookPart.Boots);
            plate.color = CharacterLook.Now(LookPart.Metal).color;
            hairPaint.color = CharacterLook.Now(LookPart.HairColor).color;
            skinPaint.color = CharacterLook.Now(LookPart.Skin).color;
            if (lightSkin != null && darkSkin != null) skinPaint.mainTexture = shape != null ? CharacterLook.IsDarkSkin ? shape.darkSkin : shape.lightSkin : CharacterLook.IsDarkSkin ? darkSkin : lightSkin;
            skinPaint.SetTexture("_BumpMap", shape != null ? shape.bumps : usualBumps);
            for (int i = 0; i < hairs.Length; i++) hairs[i].SetActive(i == CharacterLook.Chosen(LookPart.Hair));
            if (beard != null) beard.SetActive(!isWoman && CharacterLook.Chosen(LookPart.Beard) == 1);

            var wanted = (CharacterLook.Now(LookPart.Metal).color, CharacterLook.Now(LookPart.Glow).color, CharacterLook.Chosen(LookPart.HeadGear), CharacterLook.Now(LookPart.Jacket));
            if (machineMesh != null && wanted.Equals(built)) return;
            built = wanted;
            var parts = new CyborgParts(cutter, coat, hems, CharacterLook.Now(LookPart.Jacket), CharacterLook.Now(LookPart.Metal).color, CharacterLook.Now(LookPart.Glow).color, shape != null ? shape.toUsualHead : Vector3.zero);
            var mesh = parts.Build(CharacterLook.Now(LookPart.HeadGear).name);
            if (machinePiece == null) worn.Add(machinePiece = cutter.Wear(mesh, machine));
            else
            {
                mesh.RecalculateBounds();
                machinePiece.sharedMesh = mesh;
                Destroy(machineMesh);
            }
            machineMesh = mesh;
            if (isNew)
            {
                CutArms();
                ShowOnlyArms(only);
            }
            ShowGuest();
        }

        void Dress(Material material, LookPart part)
        {
            var choice = CharacterLook.Now(part);
            if (!usualShine.ContainsKey(material)) usualShine[material] = material.GetFloat("_Smoothness");
            int cloth = (int)choice.cloth;
            material.color = choice.color;
            material.SetFloat("_Metallic", choice.metal);
            // The picture of the cloth knows where it shines. Only your own mixture makes it more or less.
            material.SetFloat("_Smoothness", CharacterLook.IsMixed(part) ? choice.shine : usualShine[material]);
            if (cloth >= clothColors.Length || clothColors[cloth] == null) return;
            material.mainTexture = clothColors[cloth];
            material.mainTextureScale = Vector2.one / ClothMeters[cloth];
            material.SetTexture("_BumpMap", clothBumps[cloth]);
            material.SetTexture("_MetallicGlossMap", clothMasks[cloth]);
        }
    }
}
