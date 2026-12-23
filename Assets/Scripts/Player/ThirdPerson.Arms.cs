using UnityEngine;

namespace OverclockMall
{
    // First person: your own arms hold the weapon in front of the camera.
    public partial class ThirdPerson
    {
        // The feet when no gun holds the arms in place, seen from the eyes.
        static readonly Vector3 EmptyPlace = new(0, -1.62f, -0.12f);

        void ShowArms()
        {
            if (cyborg == null) return;
            bool isDead = health.IsDead;
            if (body.activeSelf == isDead) body.SetActive(!isDead);
            if (isDead) return;
            bool hasWeapon = hand.sharedMesh != null, isGun = hasWeapon && !HoldsBlade;
            cyborg.Move(0, false, false);
            cyborg.Hold(isGun ? true : null);
            Transform eyes = movement.Eyes, all = body.transform;
            all.rotation = eyes.rotation * HomeTurn;
            if (isGun)
            {
                all.position = eyes.position;
                all.position += hand.transform.TransformPoint(GunGrip) - cyborg.Palm; // the arms follow the gun
                return;
            }
            all.position = eyes.TransformPoint(EmptyPlace);
            Vector3 speed = controller.velocity;
            cyborg.RaiseFists(eyes, controller.isGrounded ? new Vector2(speed.x, speed.z).magnitude : 0, hasWeapon);
            if (!hasWeapon) return;
            // The blade follows the fist.
            var turn = Quaternion.LookRotation(cyborg.FistUp, cyborg.FistForward) * Quaternion.Euler(0, -90, 0);
            hand.transform.SetPositionAndRotation(cyborg.Palm - turn * (BladeGrip * hand.transform.lossyScale.x), turn);
        }
    }
}
