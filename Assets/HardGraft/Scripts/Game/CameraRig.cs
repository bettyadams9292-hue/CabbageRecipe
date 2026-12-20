using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The over-the-shoulder camera's target: follows the player at shoulder height, turned by the mouse or right
    /// stick. A Cinemachine Third Person Follow camera rides it, so the rig owns yaw and pitch and the character only
    /// turns itself (to face where it walks, or who it's squared up to); the camera never whips round with them.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform follow;
        public float height = 1.55f;
        public float minPitch = -35, maxPitch = 60;
        public float yaw, pitch = 12;
        Vector3 smoothed;

        public void Look(float dx, float dy)
        {
            yaw += dx;
            pitch = Mathf.Clamp(pitch - dy, minPitch, maxPitch);
        }

        void LateUpdate() => Follow(Time.deltaTime);

        public void Follow(float dt)
        {
            if (follow == null) return;
            var want = follow.position + Vector3.up * height;
            // A touch of lag on the follow so knockback and hitstop read, without the camera drifting off the fight.
            smoothed = smoothed == Vector3.zero ? want : Vector3.Lerp(smoothed, want, 1 - Mathf.Exp(-14 * dt));
            transform.SetPositionAndRotation(smoothed, Quaternion.Euler(pitch, yaw, 0));
        }
    }
}
