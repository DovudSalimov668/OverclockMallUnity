using UnityEngine;

namespace OverclockMall
{
    /// <summary>A camera, two lamps and one item, far below the mall where nobody sees them.</summary>
    public class PhotoStudio
    {
        readonly GameObject room;
        readonly Camera camera;
        readonly MeshFilter model;

        public RenderTexture Picture { get; }

        Material usual, matte;

        public PhotoStudio(Transform parent, Vector3 place, int width, int height, Material material)
        {
            room = new GameObject("Studio");
            room.transform.SetParent(parent, false);
            room.transform.position = place;
            camera = new GameObject("Camera").AddComponent<Camera>();
            camera.transform.SetParent(room.transform, false);
            camera.transform.localPosition = Vector3.back * 3;
            camera.enabled = false; // only when Render() is called
            camera.orthographic = true;
            camera.farClipPlane = 6;
            camera.allowHDR = false;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = Color.clear;
            Picture = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 };
            camera.targetTexture = Picture;

            model = new GameObject("Model").AddComponent<MeshFilter>();
            model.transform.SetParent(room.transform, false);
            model.gameObject.AddComponent<MeshRenderer>().sharedMaterial = usual = material;
            AddLight(new(-1.5f, 1.8f, -2), 9);
            AddLight(new(1.8f, 0.4f, -1.6f), 4);
            room.SetActive(false);
        }

        void AddLight(Vector3 place, float brightness)
        {
            var light = new GameObject("Light").AddComponent<Light>();
            light.transform.SetParent(room.transform, false);
            light.transform.localPosition = place;
            light.range = 8;
            light.intensity = brightness;
        }

        // There is nothing around the model that real steel could mirror, so it would be black. In the photo it is only half metal.
        Material Matte(Material material)
        {
            if (matte == null) matte = new Material(material);
            matte.CopyPropertiesFromMaterial(material);
            matte.DisableKeyword("_METALLICSPECGLOSSMAP");
            matte.SetFloat("_Metallic", 0.25f);
            matte.SetFloat("_Smoothness", 0.5f);
            return matte;
        }

        /// <summary>Half the height the picture needs for this mesh, turned like this. A wide picture has more room at the sides.</summary>
        public static float Reach(Mesh mesh, Quaternion turn, float aspect = 1)
        {
            float reach = 0;
            for (int i = 0; i < 8; i++) // the farthest corner in each direction
            {
                var corner = turn * Vector3.Scale(mesh.bounds.extents, new((i & 1) * 2 - 1, (i & 2) - 1, (i & 4) / 2 - 1));
                reach = Mathf.Max(reach, Mathf.Abs(corner.x) / aspect, Mathf.Abs(corner.y));
            }
            return reach;
        }

        public void Take(Mesh mesh, Quaternion turn, float reach, Material material = null)
        {
            room.SetActive(true);
            model.sharedMesh = mesh;
            model.GetComponent<MeshRenderer>().sharedMaterial = material == null || material == usual ? usual : Matte(material);
            model.transform.localRotation = turn;
            model.transform.localPosition = -(turn * mesh.bounds.center);
            camera.orthographicSize = reach;
            camera.Render();
            room.SetActive(false); // the lights are only needed for the photo
        }
    }
}
