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
            if (foe != null && !steering && Time.unscaledTime - lastLook > assistDelay)
            {
                var to = GameData.ToUnity(foe.pos) - GameData.ToUnity(p.pos);
                to.y = 0;
                if (to.sqrMagnitude > 0.01f)
                {
                    float want = Quaternion.LookRotation(to).eulerAngles.y;
                    float off = Mathf.DeltaAngle(yaw, want);
                    float over = Mathf.Abs(off) - fightFrameAngle;
                    if (over > 0) yaw += Mathf.Sign(off) * over * (1 - Mathf.Exp(-3f * dt));
                }
            }

            Solve(follow.position, dt);
            if (vcam != null) vcam.transform.SetPositionAndRotation(CameraPosition, CameraRotation);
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
            // In a room the arm is shorter and he may fill more of the picture: there isn't the space to stand back, and the camera never leaves the building.
            bool room = Storeys.Inside; if (room) want = Mathf.Min(want, 2.9f); float need = Mathf.Min(want, room ? 1.5f : MIN_FRAME);
            float bestFree = -1, bestSide = sideWant, bestLift = 0;
            bool found = false;
            int most = Storeys.Here ? 3 : Lifts.Length;   /* never straight down on his head in a doorway: through his eyes instead, till there's room behind him */
            for (int li = 0; li < most && !found; li++)
            {
                float lift = Mathf.Min(Lifts[li], 80 - pitch);
                for (int si = 0; si < 2 && !found; si++)
                {
                    float side = si == 0 ? sideWant : -sideWant;
                    float free = Free(pivot, side, lift, vArm, want);
                    if (free >= need - 0.01f) { bestFree = free; bestSide = side; bestLift = lift; found = true; }
                    else if (free > bestFree) { bestFree = free; bestSide = side; bestLift = lift; }
                }
            }
            cramped = Storeys.Here && bestFree < (cramped ? 1.35f : 0.95f);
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
            // Last word indoors: if any of that put it through a wall, back along the line to his head until it's in the room.
            float spare = Spare(pivot); if (room) for (int i = 0; i < 12 && !Storeys.Holds(cam, spare); i++) cam = Vector3.Lerp(cam, pivot + Vector3.up * 0.1f, 0.2f);
            if (room)
            {
                // And nothing of the building between it and his head: a door frame he's standing in is closer than the arm's own check can feel.
                var away = cam - pivot; float far = away.magnitude;
                if (far > 0.05f) { int n = Physics.RaycastNonAlloc(pivot, away / far, hits, far + 0.08f, solid, QueryTriggerInteraction.Ignore); float stop = far; for (int i = 0; i < n; i++) if (RoomWall(hits[i].collider, pivot.y)) stop = Mathf.Min(stop, Mathf.Max(0.05f, hits[i].distance - 0.08f)); if (stop < far) cam = pivot + away / far * stop; }
            }
            if (vcam != null) { var lens = vcam.Lens; float near = room ? 0.05f : 0.1f; if (Mathf.Abs(lens.NearClipPlane - near) > 0.001f) { lens.NearClipPlane = near; vcam.Lens = lens; } }
            CameraPosition = cam;
            // Pulled in at all, aim progressively at his middle instead of past his shoulder, so head and feet both stay
            // in the picture.
            float squeeze = want > MIN_HEAD + 0.1f ? Mathf.Clamp01((want - armNow) / (want - MIN_HEAD)) : 0;
            var chest = feet + Vector3.up * 0.95f;
            CameraRotation = squeeze > 0 && (chest - cam).sqrMagnitude > 0.01f ? Quaternion.Slerp(rot, Quaternion.LookRotation(chest - cam), squeeze) : rot;
            ThroughHisEyes(feet, dt);
        }

        // ---- through his own eyes, where there's no room for a camera behind him (a shed, a lock-up)
        float eyes; readonly System.Collections.Generic.List<Renderer> unseen = new System.Collections.Generic.List<Renderer>(); float lookedAt;
        /// <summary>0 behind him, 1 through his eyes.</summary>
        public float Eyes => eyes;
        void ThroughHisEyes(Vector3 feet, float dt)
        {
            eyes = Mathf.MoveTowards(eyes, Storeys.Tiny || cramped ? 1 : 0, dt / 0.28f); float k = Mathf.SmoothStep(0, 1, eyes); if (k > 0) { var level = Quaternion.Euler(0, yaw, 0); CameraPosition = Vector3.Lerp(CameraPosition, feet + Vector3.up * (height + 0.07f) + level * Vector3.forward * 0.06f, k); CameraRotation = Quaternion.Slerp(CameraRotation, Quaternion.Euler(pitch, yaw, 0), k); }
            if (vcam != null) { var lens = vcam.Lens; roomy = Mathf.MoveTowards(roomy, Storeys.Inside ? 1 : 0, dt / 0.6f); float wide = Mathf.Lerp(Mathf.Lerp(fieldOfView, 66, Mathf.SmoothStep(0, 1, roomy)), 72, k); /* indoors it takes in more: the walls are close, and a long lens makes him fill the house */ if (Mathf.Abs(lens.FieldOfView - wide) > 0.01f && (k > 0 || wasEyes || roomy > 0 || wasRoomy)) { lens.FieldOfView = wide; vcam.Lens = lens; } }
            wasEyes = k > 0; wasRoomy = roomy > 0; bool hide = eyes > 0.55f; if (!hide && unseen.Count == 0) return;
            if (!hide) { foreach (var r in unseen) if (r != null) r.forceRenderingOff = false; unseen.Clear(); return; }
            // He can change his coat in there: look again now and then.
            if (unseen.Count > 0 && Time.unscaledTime - lookedAt < 0.5f || follow == null) return; lookedAt = Time.unscaledTime; foreach (var r in follow.GetComponentsInChildren<Renderer>()) if (!r.forceRenderingOff) { r.forceRenderingOff = true; unseen.Add(r); }
        }
        bool wasEyes, wasRoomy, cramped; float roomy;

        /// <summary>Clear of the walls; but in a doorway, or tight against one, he isn't himself, so only as far as the wall's own thickness.</summary>
        static float Spare(Vector3 pivot) => Storeys.Holds(pivot) ? 0.16f : -0.14f;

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
            // Windows and doorways have nothing solid in them: indoors, stop where the room does.
            if (Storeys.Inside) { float spare = Spare(pivot), to = 0; while (to < free && Storeys.Holds(hand + back * Mathf.Min(free, to + 0.1f), spare)) to += 0.1f; free = Mathf.Min(free, to); }
            // Round a corner the arm can be clear while a wall still stands between the camera and his head: come in
            // until he can be seen.
            for (int i = 0; i < 8 && free > (Storeys.Inside ? 0.3f : MIN_HEAD); i++)
            {
                var camAt = hand + back * free;
                var toHead = pivot - camAt;
                if (!Blocked(camAt, toHead.normalized, toHead.magnitude, out _)) break;
                free *= 0.82f;
            }
            return free;
        }

        bool Blocked(Vector3 from, Vector3 dir, float length, out float distanceToHit)
        {
            distanceToHit = length;
            if (length <= 0.001f) return false;
            int n = Physics.SphereCastNonAlloc(from, RADIUS, dir, hits, length, solid, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (!Counts(c) && !Overhead(c, HeadPoint.y) && !RoomWall(c, HeadPoint.y)) continue;
                float d = hits[i].distance;
                if (d <= 0 && hits[i].point == Vector3.zero) d = 0;   // started inside
                if (d < distanceToHit) { distanceToHit = d; any = true; }
            }
            return any;
        }

        /// <summary>A ceiling, a bridge or a floor above: flat, but nothing the camera may go through.</summary>
        static bool Overhead(Collider c, float head)
        {
            if (c == null || c.gameObject.layer == PROPS_LAYER) return false; var b = c.bounds;
            return b.min.y > head - 0.1f && b.size.x > 1.2f && b.size.z > 1.2f;
        }
        /// <summary>Indoors every piece of the shell counts, however narrow: the strip beside a door, the wall over a window.</summary>
        static bool RoomWall(Collider c, float head)
        {
            if (!Storeys.Inside || c == null || c.gameObject.layer == PROPS_LAYER) return false; var t = c.transform.parent; if (t == null || t.name != "Shell") return false;
            return (c.bounds.size.y > 0.3f || c.bounds.min.y > head - 0.1f) && !c.name.StartsWith("block ");   // not a floor, nor a balustrade
        }

        /// <summary>Walls count; anything thin or low (a bin, a post, a parked car), or on Props, is seen through.</summary>
        public static bool Counts(Collider c)
        {
            if (c == null || c.gameObject.layer == PROPS_LAYER) return false;
            var b = c.bounds;
            if (b.size.y < CAMERA_HEIGHT_CLEAR) return false;
            return Mathf.Max(b.size.x, b.size.z) > THIN;
        }
    }
}
