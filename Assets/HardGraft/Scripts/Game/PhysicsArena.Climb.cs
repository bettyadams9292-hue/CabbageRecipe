using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// What in the town you can get over or up on: anything solid, going by the shape of it and nothing else, so a wall put up
    /// tomorrow can be climbed tomorrow. Lower than a knee is a step; up to two and a half metres can be jumped for.
    /// </summary>
    public sealed partial class PhysicsArena : IHeights
    {
        const float BODY = 0.25f;

        bool Down(Vector3 from, float far, out RaycastHit hit) => Physics.Raycast(from, Vector3.down, out hit, far, mask, QueryTriggerInteraction.Ignore);
        bool Clear(Vector3 feet, float low, float tall) => !Physics.CheckCapsule(feet + Vector3.up * (low + BODY), feet + Vector3.up * (tall - BODY), BODY, mask, QueryTriggerInteraction.Ignore);

        public float Floor(V3 feet)
        {
            // A foot either side of the middle holds you up as well: the edge isn't a knife.
            float best = 0; const float HALF = 0.1f;
            for (int i = 0; i < 5; i++)
            {
                var p = new Vector3(feet.x + (i == 1 ? HALF : i == 2 ? -HALF : 0), feet.y + 0.32f, feet.z + (i == 3 ? HALF : i == 4 ? -HALF : 0));
                if (Down(p, p.y + 0.05f, out var hit) && hit.normal.y > 0.55f && hit.point.y > best) best = hit.point.y;
            }
            return best < 0.25f ? 0 : best;   // kerbs and steps: the ground, as it is for everything else
        }

        /// <summary>How far off its face is, seen from standing height to over their head, and which way it faces.</summary>
        bool Face(Vector3 at, Vector3 way, float reach, out float near, out Vector3 normal)
        {
            near = float.PositiveInfinity; normal = -way; const float R = 0.07f, BACK = 0.15f;
            for (float h = 0.42f; h < Climb.MOST; h += 0.2f)
                if (Physics.SphereCast(at + Vector3.up * h - way * BACK, R, way, out var hit, reach + BACK, mask, QueryTriggerInteraction.Ignore) && hit.distance > 0)
                { var n = hit.normal; n.y = 0; if (n.sqrMagnitude < 0.2f || Vector3.Dot(n.normalized, way) > -0.5f) continue; float d = hit.distance + R - BACK; if (d < near) { near = d; normal = n.normalized; } }
            return near < reach;
        }

        /// <summary>How high it is there, looked at from above; false if it's too high, or there's nothing.</summary>
        bool Top(Vector3 at, float foot, out float y)
        {
            y = 0; var from = new Vector3(at.x, foot + Climb.MOST + 0.3f, at.z); if (Physics.CheckSphere(from, 0.05f, mask, QueryTriggerInteraction.Ignore)) return false;
            if (!Down(from, Climb.MOST + 0.3f - Climb.STEP, out var hit) || hit.normal.y < 0.6f) return false; y = hit.point.y; return true;
        }

        public Climb Find(V3 feet, V2 to, bool running)
        {
            // At the very end of a wall, or with something stood in the way of one shoulder: a step to the side.
            for (int i = 0; i < 3; i++) { float s = i == 0 ? 0 : i == 1 ? 0.22f : -0.22f; var c = From(new V3(feet.x + to.z * s, feet.y, feet.z - to.x * s), to, running); if (c != null) return c; }
            return null;
        }

        Climb From(V3 feet, V2 to, bool running)
        {
            var at = new Vector3(feet.x, feet.y, feet.z); var way = new Vector3(to.x, 0, to.z); float reach = running ? 2.6f : 1.2f;
            if (!Face(at, way, reach, out float near, out var n)) return null;
            // Square on to it, however it was come at.
            if (Vector3.Dot(-n, way) < 0.995f) { way = -n; if (!Face(at, way, reach, out near, out n)) return null; }
            var across = new Vector3(way.z, 0, -way.x);

            // The top of it, and where that starts: a hedge or a coping stands out further than what's under it.
            float top = 0, edge = 0; for (float d = 0.03f; d < 0.4f; d += 0.05f) if (Top(at + way * (near + d), feet.y, out float y) && y > top + 0.1f) { top = y; edge = near + d - 0.03f; }
            float high = top - feet.y; if (top == 0 || high < Climb.STEP) return null;
            // Not a post: there's room on it for a hand either side.
            foreach (float s in new[] { -0.17f, 0.17f })
            {
                bool there = false; for (float d = -0.05f; d < 0.45f && !there; d += 0.06f) there = Top(at + across * s + way * (edge + d), feet.y, out float y) && Mathf.Abs(y - top) < 0.25f;
                if (!there) return null;
            }

            var lip = at + way * edge; lip.y = top; float thick = 1.6f;
            for (float d = 0.06f; d < 1.6f; d += 0.06f) if (!Down(lip + way * d + Vector3.up * 0.5f, 0.85f, out _)) { thick = d; break; }
            var c = new Climb { edge = new V3(lip.x, top, lip.z), way = new V2(way.x, way.z), top = top, thick = thick };

            // Over it, if it's thin enough and there's somewhere to come down.
            if (thick < 0.62f)
            {
                var down = lip + way * (thick + 0.42f); var feetAt = new V3(down.x, top, down.z); c.far = Floor(feetAt); var land = new Vector3(down.x, c.far, down.z);
                if (Clear(lip + way * (thick * 0.5f), 0.14f, 1.15f) && Clear(new Vector3(down.x, top, down.z), 0.1f, 1.15f) && Clear(land, 0.3f, 1.7f) && Inside(down))
                {
                    c.over = true;
                    if (running && high <= Climb.LEAP && near > 0.5f && Mathf.Abs(c.far - feet.y) < 0.35f)
                    { var on = lip + way * (thick * 0.5f + 1.25f); if (Clear(new Vector3(on.x, c.far, on.z), 0.3f, 1.7f) && Clear(lip + way * (thick * 0.5f), 0.14f, 1.7f) && Inside(on)) { c.leap = true; c.to = thick * 0.5f + 1.25f; } }
                    return c;
                }
            }
            // Or up on top of it.
            if (thick >= 0.42f) { float stand = Mathf.Min(0.94f, Mathf.Max(0.3f, Mathf.Min(thick * 0.5f, 0.94f))); if (thick > 1.3f) stand = 0.94f; var up = lip + way * stand; if (Clear(up, 0.3f, 1.7f) && Inside(up)) { c.to = stand; c.far = top; return c; } }
            return null;
        }

        /// <summary>Still in the ring, if a fight's locked one round them.</summary>
        bool Inside(Vector3 p) => lockRadius <= 0 || new Vector2(p.x - lockCentre.x, p.z - lockCentre.z).magnitude < lockRadius - K.BODY_RADIUS;
    }
}
