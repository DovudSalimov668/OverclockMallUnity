using UnityEngine;

namespace OverclockMall
{
    public enum CameraView { Eyes, Right, Left, Close, Far, Front, Top, Iso, Side, Orbit }

    // Ten places for the camera. V goes to the next one, Shift+V back.
    public partial class ThirdPerson
    {
        const string ViewKey = "cameraView";
        const float OrbitSpeed = 14; // degrees per second

        CameraView view;
        const float CarDistance = 1.7f;

        /// <summary>The car you sit in. The camera goes farther away, and a roof hides you.</summary>
        public Car Vehicle { get; set; }
        bool ShowsBody(float least) => distance > least && Vehicle == null;

        float orbit;

        /// <summary>Where the camera is.</summary>
        public CameraView View
        {
            get => view;
            set
            {
                view = value;
                if (value != CameraView.Eyes) PlayerPrefs.SetInt(ViewKey, (int)value);
                Switch(value != CameraView.Eyes);
            }
        }

        /// <summary>How the camera is turned compared with the eyes. Only some views need that.</summary>
        public Quaternion BaseTurn { get; private set; } = Quaternion.identity;

        /// <summary>Behind the shoulder the cross shows where you shoot. From the top or the side it can't.</summary>
        public bool HasCross => view is CameraView.Eyes or CameraView.Right or CameraView.Left or CameraView.Close or CameraView.Far;

        static CameraView LastView => (CameraView)Mathf.Clamp(PlayerPrefs.GetInt(ViewKey, 1), 1, 9);

        public void NextView(int step = 1)
        {
            View = (CameraView)(((int)view + step + 10) % 10);
            if (FindAnyObjectByType<Hud>() is { } hud) hud.ShowMessage("Camera: " + NameOf(view));
        }

        public static string NameOf(CameraView view) => view switch
        {
            CameraView.Eyes => "FIRST PERSON", CameraView.Right => "RIGHT SHOULDER", CameraView.Left => "LEFT SHOULDER", CameraView.Close => "CLOSE",
            CameraView.Far => "FAR", CameraView.Front => "FRONT", CameraView.Top => "FROM THE TOP", CameraView.Iso => "ISOMETRIC", CameraView.Side => "SIDE", _ => "ORBIT"
        };

        /// <summary>From the eyes to the camera, seen from the eyes.</summary>
        Vector3 ShoulderOf => Vehicle != null ? new(0, 1, view == CameraView.Close ? -5 : -6.5f) : view switch
        {
            CameraView.Left => new(-0.5f, 0.12f, -2), CameraView.Close => new(0.42f, 0.02f, -1.05f), CameraView.Far => new(0, 0.7f, -4.6f), _ => Shoulder
        };

        // These look at you, so they need their own direction.
        void MoveFreeCamera()
        {
            Transform eyes = movement.Eyes;
            orbit += OrbitSpeed * Time.unscaledDeltaTime;
            Vector3 way = view switch
            {
                CameraView.Front => new(0, 0.05f, 2.3f), CameraView.Top => new(0, 9, -0.6f), CameraView.Iso => new(-4, 5.2f, -4), CameraView.Side => new(5.5f, 0.4f, 0),
                _ => Quaternion.Euler(0, orbit - transform.eulerAngles.y, 0) * new Vector3(0, 0.7f, -3.4f)
            };
            way = Quaternion.Euler(0, transform.eulerAngles.y, 0) * way * (Vehicle != null ? CarDistance : 1);
            float free = 1;
            if (Physics.SphereCast(eyes.position, CameraRadius, way, out var wall, way.magnitude, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore)
                && wall.collider != controller) free = wall.distance / way.magnitude;
            distance = Mathf.Min(free, Mathf.MoveTowards(distance, 1, Time.deltaTime * 3));
            camera.transform.position = eyes.position + way * distance;
            Vector3 goal = eyes.position + Vector3.down * 0.35f - camera.transform.position;
            // Straight down "up" would be unclear, so there the way you look is up.
            BaseTurn = Quaternion.Inverse(eyes.rotation) * Quaternion.LookRotation(goal, view == CameraView.Top ? transform.forward : Vector3.up);
            camera.transform.localRotation = BaseTurn;
            movement.Aim.localRotation = Quaternion.identity;
            if (body != null && body.activeSelf != ShowsBody(0.12f)) body.SetActive(ShowsBody(0.12f));
        }
    }
}
