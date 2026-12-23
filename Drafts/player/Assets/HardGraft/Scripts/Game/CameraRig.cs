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
    /// - Only real walls count: walls, floors, ceilings and roofs on the camera's layers (Default, not Props). Thin
    ///   things (posts, bins, bollards, signs) and low small ones (parked cars, benches, low walls) are seen through
    ///   instead of pushing the camera into the player's head.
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
            if (vcam != null)
            {
                vcam.transform.SetPositionAndRotation(CameraPosition, CameraRotation);
                if (Mathf.Abs(vcam.Lens.FieldOfView - fovNow) > 0.01f) { var lens = vcam.Lens; lens.FieldOfView = fovNow; vcam.Lens = lens; }
            }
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

            // Indoors the room decides: see SolveIndoor.
            bool inRoom = Player.InteriorRooms.Find(feet, out var room, out var interior);
            if (!inRoom && hasRoom && Near(lastRoom, feet, 0.7f)) { inRoom = true; room = lastRoom; interior = lastInterior; }   // in a doorway: still the room he's leaving
            if (inRoom)
            {
                SolveIndoor(feet, pivot, room, interior, dt);
                return;
            }
            if (hasRoom) { hasRoom = false; ShowFurniture(null); haveState = false; }   // out of the door: start afresh
            fovNow = fieldOfView;

            float want = (distance + fightExtraDistance * fightBlend) * zoomScale[Mathf.Clamp(zoom, 0, zoomScale.Length - 1)];
            float vArm = verticalArm + fightExtraHeight * fightBlend;

            // Find the first arm that leaves room to frame him: this shoulder level, the other shoulder level, then
            // swinging up over him on this side, then the other. Room = at least MIN_FRAME, or the whole arm if shorter.
            float need = Mathf.Min(want, MIN_FRAME);
            float bestFree = -1, bestSide = sideWant, bestLift = 0;
            bool found = false;
            for (int li = 0; li < Lifts.Length && !found; li++)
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
            // Backed into a corner of a room (a wall behind, a ceiling above): no arm behind him is clear, so swing
            // the camera round him to the nearest clear side, at most 90° a second. It's the rig's own yaw that turns,
            // so the controls stay true to the picture.
            if (!found && bestFree < need * 0.75f)
            {
                float swing = 0, swingFree = bestFree;
                for (int k = 1; k <= 4 && swing == 0; k++)
                    for (int sgn = -1; sgn <= 1 && swing == 0; sgn += 2)
                    {
                        float off = sgn * 35 * k;
                        float free = Mathf.Max(Free(pivot, sideWant, 0, vArm, want, yaw + off), Free(pivot, sideWant, 24, vArm, want, yaw + off));
                        if (free >= need - 0.01f || free > swingFree + 1f) { swing = off; swingFree = free; }
                    }
                if (swing != 0) yaw += Mathf.Clamp(swing, -90 * dt, 90 * dt);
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

        // ---- indoors ---------------------------------------------------------------------------------------------

        [Header("Indoors")]
        /// <summary>The arm in a room: shorter, lower and closer to the shoulder than outdoors, a wider lens.</summary>
        public float indoorDistance = 2.3f, indoorShoulder = 0.3f, indoorFieldOfView = 62;
        /// <summary>Nearest the camera may come indoors when there's room: at 62° he's then at most about 85% of the picture.</summary>
        public const float MIN_FRAME_INDOOR = 1.85f;
        /// <summary>The camera keeps this far inside the room's walls, floor and ceiling.</summary>
        const float ROOM_MARGIN = 0.22f;
        static readonly float[] IndoorLifts = { 0, 8, 16, 24, 34 };

        bool hasRoom;
        Bounds lastRoom;
        Player.InteriorRooms lastInterior;
        float fovNow = 55;
        readonly System.Collections.Generic.List<Renderer> hidden = new System.Collections.Generic.List<Renderer>();
        readonly System.Collections.Generic.List<Renderer> toHide = new System.Collections.Generic.List<Renderer>();

        /// <summary>The lens the rig wants this frame (wider indoors).</summary>
        public float CurrentFieldOfView => fovNow;
        /// <summary>The room the camera is keeping to, if any.</summary>
        public bool Indoors => hasRoom;
        public Bounds CurrentRoom => lastRoom;

        static bool Near(Bounds b, Vector3 p, float m) =>
            p.x >= b.min.x - m && p.x <= b.max.x + m && p.z >= b.min.z - m && p.z <= b.max.z + m && p.y >= b.min.y - 0.5f && p.y <= b.max.y;

        /// <summary>
        /// The camera inside the room he's in: within its walls, under its ceiling (never the sky, never the outside of
        /// the building, never the next room through a doorway). Furniture and fittings never push it; whatever stands
        /// between it and him, or right at the lens, isn't drawn. Squeezed (a corner, a small room) it tries the other
        /// shoulder, then looks down from higher (as far as the ceiling allows), and only then turns slowly round him.
        /// Entering another room it cuts to the new room (it follows him through the doorway, close behind).
        /// </summary>
        void SolveIndoor(Vector3 feet, Vector3 pivot, Bounds room, Player.InteriorRooms interior, float dt)
        {
            bool newRoom = !hasRoom || lastRoom.center != room.center || lastRoom.size != room.size;
            hasRoom = true;
            lastRoom = room;
            lastInterior = interior;
            var box = room;
            box.SetMinMax(room.min + new Vector3(ROOM_MARGIN, 0.45f, ROOM_MARGIN), room.max - new Vector3(ROOM_MARGIN, ROOM_MARGIN, ROOM_MARGIN));
            // His head is under the ceiling, but keep the pivot inside the box too, so the arm starts in the room.
            var p = Clamp(pivot, box);

            float want = indoorDistance * Mathf.Clamp(zoomScale[Mathf.Clamp(zoom, 0, zoomScale.Length - 1)], 0.8f, 1.3f) + 0.4f * fightBlend;
            float need = Mathf.Min(want, MIN_FRAME_INDOOR);
            float bestFree = -1, bestSide = sideWant, bestLift = 0;
            bool found = false;
            for (int li = 0; li < IndoorLifts.Length && !found; li++)
                for (int si = 0; si < 2 && !found; si++)
                {
                    float side = si == 0 ? sideWant : -sideWant;
                    float free = RoomFree(p, box, side, IndoorLifts[li], want, yaw);
                    if (free >= need - 0.01f) { bestFree = free; bestSide = side; bestLift = IndoorLifts[li]; found = true; }
                    else if (free > bestFree + 0.05f) { bestFree = free; bestSide = side; bestLift = IndoorLifts[li]; }
                }
            // Last resort, slowly (he steers by this camera): turn round him towards the open side of the room.
            if (!found && bestFree < need * 0.8f)
            {
                float swing = 0, swingFree = bestFree;
                for (int k = 1; k <= 5 && swing == 0; k++)
                    for (int sgn = -1; sgn <= 1 && swing == 0; sgn += 2)
                    {
                        float off = sgn * 30 * k;
                        float free = RoomFree(p, box, sideWant, 16, want, yaw + off);
                        if (free >= need - 0.01f) { swing = off; swingFree = free; }
                    }
                if (swing != 0) yaw += Mathf.Clamp(swing, -30 * dt, 30 * dt);
            }

            if (newRoom || !haveState)
            {
                // Through a door: a clean cut to the new room, never a slide through the wall.
                armNow = bestFree; sideNow = bestSide; liftNow = bestLift; haveState = true;
            }
            else
            {
                armNow = bestFree < armNow ? Mathf.Lerp(armNow, bestFree, 1 - Mathf.Exp(-25 * dt)) : Mathf.Lerp(armNow, bestFree, 1 - Mathf.Exp(-3 * dt));
                sideNow = Mathf.MoveTowards(sideNow, bestSide, dt / 0.35f);
                liftNow = Mathf.Lerp(liftNow, bestLift, 1 - Mathf.Exp(-(bestLift > liftNow ? 8 : 3) * dt));
            }
            fovNow = Mathf.Lerp(fovNow <= 0 ? indoorFieldOfView : fovNow, indoorFieldOfView, newRoom ? 1 : 1 - Mathf.Exp(-6 * dt));

            var rot = Quaternion.Euler(Mathf.Clamp(pitch + liftNow, -15, 55), yaw, 0);
            var hand = Clamp(p + Quaternion.Euler(0, yaw, 0) * new Vector3(indoorShoulder * sideNow, 0.2f, 0), box);
            float reach = Mathf.Min(armNow, Exit(hand, -(rot * Vector3.forward), box));
            var cam = Clamp(hand - rot * Vector3.forward * reach, box);
            CameraPosition = cam;
            // Aim between his shoulder line and his middle, more so the closer it is, so head and chest stay in.
            float squeeze = Mathf.Clamp01((want - reach) / Mathf.Max(0.1f, want - 1.0f));
            var aim = feet + Vector3.up * Mathf.Lerp(1.25f, 1.0f, squeeze);
            var look = aim - cam;
            CameraRotation = look.sqrMagnitude > 0.01f ? Quaternion.Slerp(rot, Quaternion.LookRotation(look), 0.35f + 0.65f * squeeze) : rot;

            // Don't draw furniture or fittings at the lens or between the lens and him.
            toHide.Clear();
            if (interior != null)
                foreach (var r in interior.furniture)
                {
                    if (r == null) continue;
                    var b = r.bounds;
                    b.Expand(0.1f);
                    if (b.SqrDistance(cam) < 0.35f * 0.35f || Crosses(b, cam, feet + Vector3.up * 1.7f) || Crosses(b, cam, feet + Vector3.up * 1.0f))
                        toHide.Add(r);
                }
            ShowFurniture(toHide);
        }

        static bool Crosses(Bounds b, Vector3 from, Vector3 to)
        {
            var d = to - from;
            float len = d.magnitude;
            if (len < 0.01f) return false;
            if (b.Contains(to)) return false;   // what he's stood in or at (a bed he's on) stays
            return b.IntersectRay(new Ray(from, d / len), out float t) && t < len;
        }

        /// <summary>Hide exactly `these` (null: show everything hidden before).</summary>
        void ShowFurniture(System.Collections.Generic.List<Renderer> these)
        {
            for (int i = hidden.Count - 1; i >= 0; i--)
            {
                var r = hidden[i];
                if (r == null) { hidden.RemoveAt(i); continue; }
                if (these == null || !these.Contains(r)) { r.forceRenderingOff = false; hidden.RemoveAt(i); }
            }
            if (these == null) return;
            foreach (var r in these)
                if (!hidden.Contains(r)) { r.forceRenderingOff = true; hidden.Add(r); }
        }

        /// <summary>Is this renderer hidden by the camera right now (tests skip it when checking what's drawn).</summary>
        public bool IsHidden(Renderer r) => hidden.Contains(r);

        float RoomFree(Vector3 p, Bounds box, float side, float lift, float want, float atYaw)
        {
            var hand = Clamp(p + Quaternion.Euler(0, atYaw, 0) * new Vector3(indoorShoulder * side, 0.2f, 0), box);
            var back = -(Quaternion.Euler(Mathf.Clamp(pitch + lift, -15, 55), atYaw, 0) * Vector3.forward);
            return Mathf.Min(want, Exit(hand, back, box));
        }

        static Vector3 Clamp(Vector3 v, Bounds b) =>
            new Vector3(Mathf.Clamp(v.x, b.min.x, b.max.x), Mathf.Clamp(v.y, b.min.y, b.max.y), Mathf.Clamp(v.z, b.min.z, b.max.z));

        /// <summary>How far from `from` (inside the box) along `dir` before leaving the box.</summary>
        static float Exit(Vector3 from, Vector3 dir, Bounds b)
        {
            float t = float.PositiveInfinity;
            for (int a = 0; a < 3; a++)
            {
                float d = dir[a];
                if (Mathf.Abs(d) < 1e-6f) continue;
                float edge = d > 0 ? b.max[a] : b.min[a];
                t = Mathf.Min(t, (edge - from[a]) / d);
            }
            return Mathf.Max(0, t);
        }

        Vector3 Hand(Vector3 pivot, float side, float vArm) => Hand(pivot, side, vArm, yaw);

        Vector3 Hand(Vector3 pivot, float side, float vArm, float atYaw) =>
            pivot + Quaternion.Euler(0, atYaw, 0) * new Vector3(shoulder.x * side, shoulder.y + vArm, shoulder.z);

        /// <summary>How far back the camera can go on this side and lift before a wall (head → hand → camera).</summary>
        float Free(Vector3 pivot, float side, float lift, float vArm, float want) => Free(pivot, side, lift, vArm, want, yaw);

        float Free(Vector3 pivot, float side, float lift, float vArm, float want, float atYaw)
        {
            var hand = Hand(pivot, side, vArm, atYaw);
            // The hand itself mustn't be through a wall: if the shoulder is blocked, that side has no room.
            var toHand = hand - pivot;
            if (Blocked(pivot, toHand.normalized, toHand.magnitude, out _)) return 0;
            var back = -(Quaternion.Euler(Mathf.Clamp(pitch + lift, -89, 85), atYaw, 0) * Vector3.forward);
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

        bool Blocked(Vector3 from, Vector3 dir, float length, out float distanceToHit)
        {
            distanceToHit = length;
            if (length <= 0.001f) return false;
            int n = Physics.SphereCastNonAlloc(from, RADIUS, dir, hits, length, solid, QueryTriggerInteraction.Ignore);
            bool any = false;
            for (int i = 0; i < n; i++)
            {
                var c = hits[i].collider;
                if (!Counts(c)) continue;
                float d = hits[i].distance;
                if (d <= 0 && hits[i].point == Vector3.zero) d = 0;   // started inside
                if (d < distanceToHit) { distanceToHit = d; any = true; }
            }
            return any;
        }

        /// <summary>
        /// Walls, floors, ceilings and roofs count; posts, bins and bollards (thin), and parked cars, benches and low
        /// walls (low and not big), or anything on Props, are seen through.
        /// </summary>
        public static bool Counts(Collider c)
        {
            if (c == null || c.gameObject.layer == PROPS_LAYER) return false;
            var b = c.bounds;
            float wide = Mathf.Max(b.size.x, b.size.z);
            if (wide <= THIN) return false;
            if (b.size.y < CAMERA_HEIGHT_CLEAR && wide < 6f) return false;
            return true;
        }
    }
}
