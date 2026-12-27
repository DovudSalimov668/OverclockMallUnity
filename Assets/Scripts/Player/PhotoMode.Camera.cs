using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

namespace OverclockMall
{
    // How the camera of the photo mode moves.
    public partial class PhotoMode
    {
        Vector3 focus;

        void LookAt(int which)
        {
            // In a car there is no body to look at.
            var cyborg = view.Vehicle == null ? view.GetComponentInChildren<CyborgBody>() : null;
            var bone = cyborg == null ? null : cyborg.GetComponentsInChildren<Transform>().FirstOrDefault(t => t.name == Spots[which].bone);
            isOnBody = bone != null;
            spot = which;
            if (isOnBody)
            {
                focus = bone.position;
                distance = Spots[which].distance;
                (yaw, pitch) = (view.transform.eulerAngles.y + 180, 8); // from the front
                if (which is 3 or 4) (yaw, pitch) = (yaw + (which == 3 ? 65 : -65), 15);
                eyes.fieldOfView = 45;
            }
            else TakeAngles();
            ShowHelp();
        }

        void TakeAngles()
        {
            var angles = eyes.transform.eulerAngles;
            (yaw, pitch) = (angles.y, angles.x > 180 ? angles.x - 360 : angles.x);
        }

        void Steer(Keyboard keys)
        {
            float time = Mathf.Min(Time.unscaledDeltaTime, 0.05f), fast = keys.shiftKey.isPressed ? FastFactor : 1;
            Vector2 mouse = Mouse.current?.delta.ReadValue() ?? Vector2.zero;
            float wheel = Mathf.Clamp(Mouse.current?.scroll.ReadValue().y ?? 0, -1, 1);
            static float Pair(bool plus, bool minus) => (plus ? 1 : 0) - (minus ? 1 : 0);
            float side = Pair(keys.dKey.isPressed, keys.aKey.isPressed), ahead = Pair(keys.wKey.isPressed, keys.sKey.isPressed);
            float up = Pair(keys.spaceKey.isPressed || keys.eKey.isPressed, keys.ctrlKey.isPressed || keys.qKey.isPressed);
            // Zoomed in, the same movement of the mouse must turn less.
            float turn = TurnSpeed * (isOnBody ? 1.6f : eyes.fieldOfView / 60);
            yaw += mouse.x * turn;
            pitch = Mathf.Clamp(pitch - mouse.y * turn, -89, 89);
            var look = Quaternion.Euler(pitch, yaw, 0);
            // Close to the skin the lamp comes nearer too, and gets weaker, or everything would be white.
            float near = isOnBody ? Mathf.Clamp(distance, 0.1f, 3) : 3;
            lamp.transform.localPosition = new Vector3(0.35f, 0.3f, 0) * near;
            lamp.intensity = 0.55f * near * near;

            if (!isOnBody)
            {
                eyes.fieldOfView = Mathf.Clamp(eyes.fieldOfView * (1 - wheel * 0.1f), 4, 100);
                eyes.transform.SetPositionAndRotation(eyes.transform.position + (look * new Vector3(side, 0, ahead) + Vector3.up * up) * (FlySpeed * fast * time), look);
                return;
            }
            // Near the skin every step is smaller.
            distance = Mathf.Clamp(distance * (1 - wheel * 0.12f) * (1 - ahead * fast * time), Nearest, Farthest);
            focus += (look * Vector3.right * side + Vector3.up * up) * (distance * 0.6f * fast * time);
            Vector3 back = look * Vector3.back;
            float free = distance;
            foreach (var wall in Physics.RaycastAll(focus, back, distance + 0.1f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore))
                if (!wall.collider.transform.IsChildOf(view.transform)) free = Mathf.Min(free, Mathf.Max(Nearest, wall.distance - 0.1f));
            eyes.transform.SetPositionAndRotation(focus + back * free, look);
        }
    }
}
