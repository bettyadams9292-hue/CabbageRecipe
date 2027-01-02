using HardGraft.Sim;
using Unity.Cinemachine;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The over-the-shoulder camera. The rig owns yaw and pitch (mouse or right stick) and works out the camera's
    /// whole pose itself every frame; the scene's CinemachineCamera just carries it (its Third Person Follow is
    /// switched off at start and only read for its distance and shoulder offset). The character only turns itself;
    /// the camera never whips round with them, and it never steers movement.
    ///
    /// Keeping the player in the picture, whatever is round them:
    /// - Only real walls count. The camera is held off things on the camera's layers (Default, not Props) that are
    ///   taller than CAMERA_HEIGHT_CLEAR and wider than THIN; bins, posts, bollards, signs and parked cars are seen
    ///   through instead of pushing the camera into the player's head.
    /// - It never comes closer than MIN_FRAME to the head (at 55° that keeps him under about 70% of the picture).
    ///   Squeezed by a wall, it first tries the other shoulder, then swings up over the player (looking down more),
    ///   up to a top-down view in a narrow alley.
    /// - Pulling in is quick, easing back out is slow, the shoulder slides across, and the lift eases in and out.
    ///
    /// Fight framing: squared up in a fight the arm lengthens and lifts a little, and when you neither steer nor look
    /// for a moment it eases round so your man stays in view. Z (the web game's zoom key) cycles the arm normal / near /
    /// far; the middle mouse button swaps shoulder.
    /// </summary>
    [DefaultExecutionOrder(-200)]
    public sealed class CameraRig : MonoBehaviour
    {
        public Transform follow;
        public float height = 1.55f;
        public float minPitch = -30, maxPitch = 65;
        public float yaw, pitch = 12;

        [Header("Arm")]
        public float distance = 3.6f;
        public Vector3 shoulder = new Vector3(0.55f, 0.05f, 0);
        public float verticalArm = 0.25f;
        public float fieldOfView = 55;

        [Header("Fight framing")]
        public float fightExtraDistance = 1.1f;
        public float fightExtraHeight = 0.15f;
        /// <summary>The foe may sit this far off the camera's centre before it eases round (degrees).</summary>
        public float fightFrameAngle = 35f;
        /// <summary>And never dead ahead, where you'd be stood in front of him: it eases round if it's nearer his line than this (degrees).</summary>
        public float fightOffLine = 26f;
        /// <summary>How long after you last steered before the camera helps (seconds).</summary>
        public float assistDelay = 0.6f;

        [Header("Zoom (Z)")]
        public float[] zoomScale = { 1f, 0.78f, 1.45f };

        /// <summary>Nearest the camera may come to the head (m): about 70% of a 55° picture for a 1.8 m man.</summary>
        public const float MIN_FRAME = 2.6f;
        /// <summary>Under any squeeze, never closer than this (m).</summary>
        public const float MIN_HEAD = 1.0f;
        /// <summary>Obstacles thinner than this (m, widest side) or lower than CAMERA_HEIGHT_CLEAR are seen through.</summary>
        public const float THIN = 1.0f, CAMERA_HEIGHT_CLEAR = 1.9f;
        /// <summary>The Props layer (street furniture, bins, lamps, vehicles): never pushes the camera.</summary>
        public const int PROPS_LAYER = 8;
        const float RADIUS = 0.2f;
        static readonly float[] Lifts = { 0, 12, 24, 36, 50, 64 };

        /// <summary>What the camera keeps off: everything but Props, Ignore Raycast and UI.</summary>
        public LayerMask solid = ~((1 << PROPS_LAYER) | (1 << 2) | (1 << 5));

        CinemachineCamera vcam;
        FightWorld world;
        float fightBlend;
        float lastLook = -99;
        int zoom;
        Vector3 smoothed;
        bool hooked, haveState;
        // Eased state: arm length, shoulder side (-1 left .. 1 right), extra pitch (degrees).
        float armNow, sideNow = 1, sideWant = 1, liftNow;
        /// <summary>The shoulder a fight wants (0: yours to choose), and how far off his line it stands to have room.</summary>
        float fightSide, fightOff, fightLookAt;
        static readonly float[] FightOffs = { 40, 52, 64, 28, 78 };
        // Knocks and pushes from the fight (Feel/CombatFeel).
        float shake, shakeAt, punch, closeNow, closeWant;

        /// <summary>A knock, on top of any still dying away. It turns the camera and never moves it, so it can't put it in a wall.</summary>
        public void AddShake(float amount) => shake = Mathf.Min(0.35f, shake + amount);
        /// <summary>A quick push in on a big hit (0..1).</summary>
        public void AddPunch(float amount) => punch = Mathf.Max(punch, Mathf.Clamp01(amount));
        /// <summary>Close in and stay there (the last blow); 0 lets go.</summary>
        public void CloseIn(float amount) => closeWant = Mathf.Clamp01(amount);
        readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>The camera pose worked out this frame.</summary>
        public Vector3 CameraPosition { get; private set; }
        public Quaternion CameraRotation { get; private set; }
        /// <summary>The head the camera frames this frame.</summary>
        public Vector3 HeadPoint { get; private set; }

        void Start() => Hook();

        void Hook()
        {
            if (vcam == null)
            {
                vcam = FindAnyObjectByType<CinemachineCamera>();
                if (vcam != null)
                {
                    fieldOfView = vcam.Lens.FieldOfView;
                    var tpf = vcam.GetComponent<CinemachineThirdPersonFollow>();
                    if (tpf != null)
                    {
                        distance = tpf.CameraDistance;
                        shoulder = tpf.ShoulderOffset;
                        verticalArm = tpf.VerticalArmLength;
                        sideNow = sideWant = tpf.CameraSide > 0.5f ? 1 : -1;
                        tpf.enabled = false;   // the rig places the camera
                    }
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

        public void SwapShoulder() => sideWant = -sideWant;

        void LateUpdate() => Follow(Time.deltaTime);

        public void Follow(float dt)
        {
            if (!hooked || vcam == null || world == null) Hook();
            if (follow == null) return;
            if (PlayerInput.Current != null && PlayerInput.Current.ShoulderSwapPressed) SwapShoulder();

            // In a fight and squared up to someone: frame them.
            Fighter p = world != null ? world.Player : null;
            Fighter foe = null;
            if (p != null && world.Sim != null && !p.IsKO && p.SquaredUp && p.vitals.IsInCombat(world.Sim.frame)) foe = p.target;
            fightBlend = Mathf.MoveTowards(fightBlend, foe != null ? 1 : 0, dt / 0.6f);
            // Movement is read relative to the camera, so it never turns while you steer: only when you stand and let go.
            bool steering = PlayerInput.Current != null && PlayerInput.Current.MoveHeld;
            if (foe == null) fightSide = 0;
            // Locked on, they stay in front of you whatever you're doing, so the stick takes you in, out and round them.
            if (LockOn.On != null && LockOn.Yaw is float face && Time.unscaledTime - lastLook > 0.35f) { float off = Mathf.DeltaAngle(yaw, face); if (Mathf.Abs(off) > 4) yaw += (off - Mathf.Sign(off) * 4) * (1 - Mathf.Exp(-5f * dt)); foe = null; }
            if (foe != null && !steering && Time.unscaledTime - lastLook > assistDelay)
            {
                var to = GameData.ToUnity(foe.pos) - GameData.ToUnity(p.pos);
                to.y = 0;
                if (to.sqrMagnitude > 0.01f)
                {
                    float want = Quaternion.LookRotation(to).eulerAngles.y;
                    float off = Mathf.DeltaAngle(yaw, want);
                    if (Time.unscaledTime >= fightLookAt) { fightLookAt = Time.unscaledTime + 0.25f; PickFightSide(want, off); }
                    // Close up, stand off his line on the side there's room, with him across the picture from you. Further
                    // apart, only make sure he's in it. A dead zone, so it isn't for ever fidgeting.
                    float at = to.magnitude < 3f ? fightOff * fightSide : Mathf.Clamp(off, -fightFrameAngle, fightFrameAngle);
                    float turn = off - at;
                    if (to.magnitude >= 3f || Mathf.Abs(turn) > 6f || Mathf.Abs(off) < fightOffLine * 0.6f) yaw += turn * (1 - Mathf.Exp(-2.2f * dt));
                }
            }

            Solve(follow.position, dt);
            if (vcam != null) vcam.transform.SetPositionAndRotation(CameraPosition, Knocked(CameraRotation, Time.unscaledDeltaTime));
        }

        /// <summary>
        /// Which side of the line to him has room to stand back at eye level, and how far round. Beside a wall the way that's
        /// "right" can be inside it, and the camera used to climb over your head instead of going to the other side.
        /// </summary>
        void PickFightSide(float want, float off)
        {
            float keep = yaw, arm = Mathf.Min(MIN_FRAME + 0.6f, (distance + fightExtraDistance) * zoomScale[Mathf.Clamp(zoom, 0, zoomScale.Length - 1)]);
            float v = verticalArm + fightExtraHeight, bestFree = -1;
            // The side it's on already goes first, so it only crosses over when it has to.
            float first = fightSide != 0 ? fightSide : Mathf.Abs(off) > 3 ? Mathf.Sign(off) : sideWant;
            float side = first, angle = FightOffs[0];
            for (int i = 0; i < FightOffs.Length * 2; i++)
            {
                float s = (i & 1) == 0 ? first : -first, a = FightOffs[i >> 1];
                yaw = want - a * s;
                float free = Free(smoothed, s, 0, v, arm);
                if (free <= bestFree + 0.05f) continue;
                bestFree = free; side = s; angle = a;
                if (free >= arm - 0.01f) break;
            }
            yaw = keep;
            fightSide = side; fightOff = angle;
        }

        /// <summary>How the fight's being framed, in words (for the tests).</summary>
        public string FightView => (fightSide == 0 ? "not framed" : "round " + (fightOff * fightSide).ToString("0") + "°") + ", shoulder " + sideNow.ToString("0.0") + ", arm " + armNow.ToString("0.0") + ", lift " + liftNow.ToString("0") + ", blend " + fightBlend.ToString("0.0");

        Quaternion Knocked(Quaternion rot, float real)
        {
            shakeAt += real * 60;
            float x = shake * (Mathf.Sin(shakeAt * 1.7f) + 0.5f * Mathf.Sin(shakeAt * 3.1f)), y = shake * 0.7f * Mathf.Cos(shakeAt * 2.3f);
            shake = Mathf.Max(0, shake - real * 1.6f);
            punch = Mathf.Max(0, punch - real * 4.5f);
            closeNow = Mathf.MoveTowards(closeNow, closeWant, real / (closeWant > closeNow ? 0.22f : 0.5f));
            float ease = closeNow * closeNow * (3 - 2 * closeNow);
            var lens = vcam.Lens;
            lens.FieldOfView = fieldOfView * (1 - 0.07f * punch * punch - 0.2f * ease);
            vcam.Lens = lens;
            return shake <= 0 ? rot : rot * Quaternion.Euler(y * 4.5f, x * 4.5f, x * 2f);
        }

        /// <summary>
        /// Work out the camera's pose for a player standing at `feet` (also used by the acceptance tests, which have
        /// no Cinemachine). Moves the rig to the smoothed head and sets CameraPosition / CameraRotation.
        /// </summary>
        public void Solve(Vector3 feet, float dt)
        {
            var wantPivot = feet + Vector3.up * height;
            // A touch of lag on the follow so knockback and hitstop read, without drifting off the fight. It never
            // trails more than 0.4 m (a sprint or a teleport doesn't leave the camera behind).
            if (!haveState) smoothed = wantPivot;
            smoothed = Vector3.Lerp(smoothed, wantPivot, 1 - Mathf.Exp(-14 * dt));
            if ((smoothed - wantPivot).magnitude > 0.4f) smoothed = wantPivot + (smoothed - wantPivot).normalized * 0.4f;
            var pivot = smoothed;
            HeadPoint = pivot;
            transform.SetPositionAndRotation(pivot, Quaternion.Euler(pitch, yaw, 0));

            float want = (distance + fightExtraDistance * fightBlend) * zoomScale[Mathf.Clamp(zoom, 0, zoomScale.Length - 1)];
            float vArm = verticalArm + fightExtraHeight * fightBlend;

            // Find the first arm that leaves room to frame him: this shoulder level, the other shoulder level, then
            // swinging up over him on this side, then the other. Room = at least MIN_FRAME, or the whole arm if shorter.
            float sideFirst = fightSide != 0 ? fightSide : sideWant;
            float need = Mathf.Min(want, MIN_FRAME);
            float bestFree = -1, bestSide = sideFirst, bestLift = 0;
            bool found = false;
            for (int li = 0; li < Lifts.Length && !found; li++)
            {
                float lift = Mathf.Min(Lifts[li], 80 - pitch);
                for (int si = 0; si < 2 && !found; si++)
                {
                    float side = si == 0 ? sideFirst : -sideFirst;
                    float free = Free(pivot, side, lift, vArm, want);
                    if (free >= need - 0.01f) { bestFree = free; bestSide = side; bestLift = lift; found = true; }
                    else if (free > bestFree) { bestFree = free; bestSide = side; bestLift = lift; }
                }
            }
            if (!haveState) { armNow = bestFree; sideNow = bestSide; liftNow = bestLift; haveState = true; }

            // Ease: in quickly (so a wall never shows through), out slowly; the shoulder slides; the lift eases.
            float target = Mathf.Max(MIN_HEAD, bestFree);
            armNow = target < armNow ? Mathf.Lerp(armNow, target, 1 - Mathf.Exp(-25 * dt)) : Mathf.Lerp(armNow, target, 1 - Mathf.Exp(-3 * dt));
            sideNow = Mathf.MoveTowards(sideNow, bestSide, dt / 0.35f);
            liftNow = Mathf.Lerp(liftNow, bestLift, 1 - Mathf.Exp(-(bestLift > liftNow ? 10 : 3) * dt));
            // The eased pose is what's drawn, so check that one: if the shoulder or lift is still sliding and the
            // camera would be in a wall or squeezed, take the clear pose now (a cut beats a wall).
            float freeNow = Free(pivot, sideNow, liftNow, vArm, armNow);
            if (freeNow < armNow - 0.01f && freeNow < Mathf.Min(need, armNow) * 0.9f)
            {
                sideNow = bestSide;
                liftNow = bestLift;
                freeNow = Free(pivot, sideNow, liftNow, vArm, armNow);
            }
            armNow = Mathf.Min(armNow, freeNow);

            var rot = Quaternion.Euler(Mathf.Clamp(pitch + liftNow, -89, 85), yaw, 0);
            var hand = Hand(pivot, sideNow, vArm);
            var cam = hand - rot * Vector3.forward * armNow;
            // Looking up from low down: never below knee height over the ground he stands on.
            if (cam.y < feet.y + 0.5f) cam.y = feet.y + 0.5f;
            CameraPosition = cam;
            // Pulled in at all, aim progressively at his middle instead of past his shoulder, so head and feet both stay
            // in the picture.
            float squeeze = want > MIN_HEAD + 0.1f ? Mathf.Clamp01((want - armNow) / (want - MIN_HEAD)) : 0;
            var chest = feet + Vector3.up * 0.95f;
            CameraRotation = squeeze > 0 && (chest - cam).sqrMagnitude > 0.01f ? Quaternion.Slerp(rot, Quaternion.LookRotation(chest - cam), squeeze) : rot;
        }

        Vector3 Hand(Vector3 pivot, float side, float vArm) =>
            pivot + Quaternion.Euler(0, yaw, 0) * new Vector3(shoulder.x * side, shoulder.y + vArm, shoulder.z);

        /// <summary>How far back the camera can go on this side and lift before a wall (head → hand → camera).</summary>
        float Free(Vector3 pivot, float side, float lift, float vArm, float want)
        {
            var hand = Hand(pivot, side, vArm);
            // The hand itself mustn't be through a wall: if the shoulder is blocked, that side has no room.
            var toHand = hand - pivot;
            if (Blocked(pivot, toHand.normalized, toHand.magnitude, out _)) return 0;
            var back = -(Quaternion.Euler(Mathf.Clamp(pitch + lift, -89, 85), yaw, 0) * Vector3.forward);
            float free = Blocked(hand, back, want, out float d) ? Mathf.Max(0, d - 0.05f) : want;
            // Round a corner the arm can be clear while a wall still stands between the camera and his head: come in
            // until he can be seen.
            for (int i = 0; i < 8 && free > MIN_HEAD; i++)
            {
                var camAt = hand + back * free;
                var toHead = pivot - camAt;
                if (!Blocked(camAt, toHead.normalized, toHead.magnitude, out _)) break;
                free *= 0.82f;
            }
            return free;
        }

        /// <summary>What it last had to keep off (for the tests).</summary>
        public Collider LastWall { get; private set; }

        bool Blocked(Vector3 from, Vector3 dir, float length, out float distanceToHit)
        {
            distanceToHit = length;
            if (length <= 0.001f) return false;
            int n = Physics.SphereCastNonAlloc(from, RADIUS, dir, hits, length, solid, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (!Counts(c) && !Overhead(c)) continue;
                float d = hits[i].distance;
                if (d <= 0 && hits[i].point == Vector3.zero) d = 0;   // started inside
                if (d < distanceToHit) { distanceToHit = d; any = true; LastWall = c; }
            }
            return any;
        }

        /// <summary>A ceiling (a wide slab over your head) counts too: without it the camera went up through the roof of a room.</summary>
        bool Overhead(Collider c)
        {
            if (c == null || c.gameObject.layer == PROPS_LAYER) return false;
            var b = c.bounds;
            return b.min.y > smoothed.y && b.size.x > 2 && b.size.z > 2;
        }

        /// <summary>Walls count; anything thin or low (a bin, a post, a parked car), or on Props, is seen through.</summary>
        public static bool Counts(Collider c)
        {
            if (c == null || c.gameObject.layer == PROPS_LAYER) return false;
            var b = c.bounds;
            if (b.size.y < CAMERA_HEIGHT_CLEAR) return false;
            // A shut road's barrier is a low fence with a tall unseen box round it to keep you in.
            if (c.name.StartsWith("Lock ", System.StringComparison.Ordinal)) return false;
            return Mathf.Max(b.size.x, b.size.z) > THIN;
        }
    }
}
