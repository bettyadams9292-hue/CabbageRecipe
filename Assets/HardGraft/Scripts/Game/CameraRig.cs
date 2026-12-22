using HardGraft.Sim;
using Unity.Cinemachine;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The over-the-shoulder camera's target: follows the player at shoulder height, turned by the mouse or right
    /// stick. A Cinemachine Third Person Follow camera rides it (its Avoid Obstacles pulls in through walls), so the
    /// rig owns yaw and pitch and the character only turns itself (to face where it walks, or who it's squared up
    /// to); the camera never whips round with them.
    ///
    /// Fight framing: squared up in a fight, the arm lengthens and lifts a little and, when you're not steering the
    /// camera, it eases round so whoever you're squared up to stays in view. Z (the web game's zoom key) cycles the
    /// arm near / normal / far; the middle mouse button swaps shoulder.
    /// </summary>
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform follow;
        public float height = 1.55f;
        public float minPitch = -30, maxPitch = 65;
        public float yaw, pitch = 12;

        [Header("Fight framing")]
        public float fightExtraDistance = 1.1f;
        public float fightExtraHeight = 0.15f;
        /// <summary>The foe may sit this far off the camera's centre before it eases round (degrees).</summary>
        public float fightFrameAngle = 35f;
        /// <summary>How long after you last steered before the camera helps (seconds).</summary>
        public float assistDelay = 0.6f;

        [Header("Zoom (Z)")]
        public float[] zoomScale = { 1f, 0.7f, 1.45f };

        CinemachineThirdPersonFollow tpf;
        FightWorld world;
        float baseDistance = -1, baseVertical;
        float fightBlend;
        float lastLook = -99;
        int zoom;
        Vector3 smoothed;
        bool hooked;

        void Start() => Hook();

        void Hook()
        {
            if (tpf == null)
            {
                tpf = FindAnyObjectByType<CinemachineThirdPersonFollow>();
                if (tpf != null && baseDistance < 0)
                {
                    baseDistance = tpf.CameraDistance;
                    baseVertical = tpf.VerticalArmLength;
                }
            }
            if (world == null) world = FindAnyObjectByType<FightWorld>();
            var input = PlayerInput.Current;
            if (!hooked && input != null)
            {
                input.OnMenu += OnMenu;
                hooked = true;
            }
        }

        void OnDestroy()
        {
            if (hooked && PlayerInput.Current != null) PlayerInput.Current.OnMenu -= OnMenu;
        }

        void OnMenu(MenuAction a, InputSource src, bool fightKey)
        {
            if (a == MenuAction.Zoom) zoom = (zoom + 1) % zoomScale.Length;
        }

        public void Look(float dx, float dy)
        {
            if (dx != 0 || dy != 0) lastLook = Time.unscaledTime;
            yaw += dx;
            pitch = Mathf.Clamp(pitch - dy, minPitch, maxPitch);
        }

        public void SwapShoulder()
        {
            if (tpf != null) tpf.CameraSide = tpf.CameraSide > 0.5f ? 0 : 1;
        }

        void LateUpdate() => Follow(Time.deltaTime);

        public void Follow(float dt)
        {
            if (!hooked || tpf == null || world == null) Hook();
            if (follow == null) return;
            if (PlayerInput.Current != null && PlayerInput.Current.ShoulderSwapPressed) SwapShoulder();

            // In a fight and squared up to someone: frame them.
            Fighter p = world != null ? world.Player : null;
            Fighter foe = null;
            if (p != null && world.Sim != null && !p.IsKO && p.SquaredUp && p.vitals.IsInCombat(world.Sim.frame)) foe = p.target;
            fightBlend = Mathf.MoveTowards(fightBlend, foe != null ? 1 : 0, dt / 0.6f);
            // Movement is read relative to the camera, so it never turns while you steer: only when you stand and let go.
            bool steering = PlayerInput.Current != null && PlayerInput.Current.MoveHeld;
            if (foe != null && !steering && Time.unscaledTime - lastLook > assistDelay)
            {
                var me = GameData.ToUnity(p.pos);
                var them = GameData.ToUnity(foe.pos);
                var to = them - me;
                to.y = 0;
                if (to.sqrMagnitude > 0.01f)
                {
                    float want = Quaternion.LookRotation(to).eulerAngles.y;
                    float off = Mathf.DeltaAngle(yaw, want);
                    float over = Mathf.Abs(off) - fightFrameAngle;
                    if (over > 0) yaw += Mathf.Sign(off) * over * (1 - Mathf.Exp(-3f * dt));
                }
            }

            if (tpf != null && baseDistance > 0)
            {
                float target = (baseDistance + fightExtraDistance * fightBlend) * zoomScale[Mathf.Clamp(zoom, 0, zoomScale.Length - 1)];
                tpf.CameraDistance = Mathf.Lerp(tpf.CameraDistance, target, 1 - Mathf.Exp(-6 * dt));
                tpf.VerticalArmLength = baseVertical + fightExtraHeight * fightBlend;
            }

            var wantPos = follow.position + Vector3.up * height;
            // A touch of lag on the follow so knockback and hitstop read, without the camera drifting off the fight.
            smoothed = smoothed == Vector3.zero ? wantPos : Vector3.Lerp(smoothed, wantPos, 1 - Mathf.Exp(-14 * dt));
            transform.SetPositionAndRotation(smoothed, Quaternion.Euler(pitch, yaw, 0));
        }
    }
}
