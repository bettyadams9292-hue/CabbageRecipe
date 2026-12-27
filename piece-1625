using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The open world as the sim sees it: solid things are the scene's colliders on the World layers, and a fight can
    /// lock a ring round where it started (the 3D form of the old locked fight area).
    /// </summary>
    public sealed class PhysicsArena : IArena
    {
        readonly int mask;
        readonly Collider[] hits = new Collider[16];
        static CapsuleCollider probe;

        /// <summary>Half the capsule's straight part: it runs from 1.0 − Half to 1.0 + Half above the feet.</summary>
        const float Half = 0.35f;

        public Vector3 lockCentre;
        public float lockRadius;

        public PhysicsArena(LayerMask solid)
        {
            // The probe sits on Ignore Raycast, so it never finds itself.
            mask = solid & ~(1 << 2);
            if (probe == null)
            {
                var go = new GameObject("ArenaProbe") { hideFlags = HideFlags.HideAndDontSave, layer = 2 };
                go.transform.position = new Vector3(0, -1000, 0);
                probe = go.AddComponent<CapsuleCollider>();
                probe.isTrigger = true;
            }
        }

        public void Clamp(ref V3 pos, float radius, bool ignoreLock)
        {
            // Push out of anything solid, a body's height of capsule starting just above the ground, so kerbs, steps
            // and road markings (all part of the streets' meshes) don't stop you: the sim's world is flat.
            var centre = new Vector3(pos.x, pos.y + 1.0f + Storeys.At(pos.x, pos.z), pos.z);
            probe.radius = radius;
            probe.height = 2 * Half + 2 * radius;
            int n = Physics.OverlapCapsuleNonAlloc(centre + Vector3.down * Half, centre + Vector3.up * Half, radius, hits, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = hits[i];
                if (Physics.ComputePenetration(probe, centre, Quaternion.identity, c, c.transform.position, c.transform.rotation, out var dir, out float dist))
                {
                    dir.y = 0;
                    centre += dir.normalized * dist;
                }
            }
            pos.x = centre.x;
            pos.z = centre.z;
            if (!ignoreLock && lockRadius > 0)
            {
                var d = new Vector2(pos.x - lockCentre.x, pos.z - lockCentre.z);
                float max = lockRadius - radius;
                if (d.magnitude > max)
                {
                    d = d.normalized * max;
                    pos.x = lockCentre.x + d.x;
                    pos.z = lockCentre.z + d.y;
                }
            }
        }

        public bool Blocked(float x, float z, float radius)
        {
            var c = new Vector3(x, 1.0f + Storeys.At(x, z), z);
            return Physics.CheckCapsule(c + Vector3.down * Half, c + Vector3.up * Half, radius, mask, QueryTriggerInteraction.Ignore);
        }

        public bool NearWall(float x, float z, float distance) => Blocked(x, z, distance);
    }
}
