using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// The swell, and whatever rides on it. One set of waves for the whole town, worked out here just as Look/Water.shader works it out (HGWave), so what
    /// floats sits on the water you see. <see cref="WaterAt(Vector3, out float)"/> is for anyone: is there water here, and how high is it this moment?
    /// Boats, buoys and rubbish are handed to <see cref="Add"/> once and moved from here, those near the camera only; when their square goes, they're forgotten.
    /// </summary>
    public sealed class Floating : GameSystem
    {
        const float Loop = 600, Near = 140;   // every wave comes round again in exactly this many seconds, so the clock can start over unseen
        static readonly int SwellId = Shader.PropertyToID("_HGSwell"), WindId = Shader.PropertyToID("_HGWind");
        /// <summary>As the shader has it: the time, which way the wind blows (east, north), how high the waves run.</summary>
        static Vector4 swell = new Vector4(0, 0.829f, 0.559f, 0);

        struct Thing { public Transform t; public Vector3 at; public Quaternion turn; public float sway, sits, rolls, beat; }
        static readonly List<Thing> things = new List<Thing>();
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { things.Clear(); swell = new Vector4(0, 0.829f, 0.559f, 0); Shader.SetGlobalVector(SwellId, swell); }

        public override int Order => 40;
        Camera cam;

        /// <summary>The wave at a place: its height between about -1 and 1, times how high the waves run now; and how it slopes, east and north. Same numbers as HGWave in Look/Water.shader.</summary>
        public static float Wave(float x, float z, out Vector2 slope)
        {
            float wx = swell.y, wz = swell.z, t = swell.x, ax = wx * 0.8f - wz * 0.6f, az = wz * 0.8f + wx * 0.6f, bx = wx * 0.6f + wz * 0.8f, bz = wz * 0.6f - wx * 0.8f;
            float a = (x * wx + z * wz) * 0.571f - t * 2.36667f, b = (x * ax + z * az) * 0.861f - t * 2.90074f, c = (x * bx + z * bz) * 1.208f - t * 3.44528f, ca = 0.2855f * Mathf.Cos(a), cb = 0.2583f * Mathf.Cos(b), cc = 0.2416f * Mathf.Cos(c);
            slope = new Vector2(wx * ca + ax * cb + bx * cc, wz * ca + az * cb + bz * cc) * swell.w; return (0.5f * Mathf.Sin(a) + 0.3f * Mathf.Sin(b) + 0.2f * Mathf.Sin(c)) * swell.w;
        }

        /// <summary>Is there water at this x and z (its y isn't looked at), and how high does it stand this moment, in world metres? River, docks, canal, locks, burn and ponds.</summary>
        public static bool WaterAt(Vector3 at, out float height) => WaterAt(at, out height, out _);
        /// <summary>The same, and what sort of water it is: its bed, its current, how murky.</summary>
        public static bool WaterAt(Vector3 at, out float height, out TownWater.Stretch water)
        {
            height = 0; if (!TownWater.Look(new Vector2(at.x, at.z), out water)) return false; height = water.level + Wave(at.x, at.z, out _) * water.sway; return true;
        }

        /// <summary>Let something ride the water where it stands now, turned as it's turned now. sits: how much of it is under. rolls: how easily it's thrown about (1 a boat, more for a bottle).</summary>
        public static void Add(Transform t, float sits, float rolls)
        {
            if (t == null) return; var at = t.position; float sway = 0; if (TownWater.Look(new Vector2(at.x, at.z), out var w)) { at.y = w.level; sway = w.sway; }
            var one = new Thing { t = t, at = at, turn = t.rotation, sway = sway, sits = sits, rolls = rolls, beat = Mathf.Repeat(at.x * 1.7f + at.z * 2.3f, 6.2832f) }; Ride(one); things.Add(one);
        }

        static void Ride(in Thing i)
        {
            // On the wave, tipped with it, and working at its own pace besides: nothing afloat is ever quite still. Each rock comes round with the waves' own clock.
            float up = Wave(i.at.x, i.at.z, out var slope) * i.sway, t = swell.x * (Mathf.PI * 2 / Loop), much = i.rolls * (0.35f + swell.w) * (i.sway > 0.02f ? 1 : 0.4f), roll = Mathf.Sin(t * 173 + i.beat) * 1.1f * much, pitch = Mathf.Sin(t * 131 + i.beat * 1.9f) * 0.6f * much; float steep = i.sway * Mathf.Rad2Deg * Mathf.Min(1.5f, i.rolls);
            var lie = Quaternion.Euler(-slope.y * steep, 0, slope.x * steep); i.t.SetPositionAndRotation(new Vector3(i.at.x, i.at.y + up - i.sits + Mathf.Sin(t * 97 + i.beat) * 0.006f, i.at.z), lie * (i.turn * Quaternion.Euler(pitch, Mathf.Sin(t * 29 + i.beat) * 1.5f * i.rolls, roll)));
        }

        public override void Tick(float dt)
        {
            if (!Application.isPlaying) return; Vector4 wind = Shader.GetGlobalVector(WindId); var way = new Vector2(wind.x, wind.y); if (way.sqrMagnitude > 1e-4f) { way.Normalize(); swell.y = way.x; swell.z = way.y; }
            swell.x += dt; if (swell.x >= Loop) swell.x -= Loop; swell.w = Mathf.MoveTowards(swell.w, Mathf.Clamp(0.25f + 0.75f * wind.z, 0.25f, 1.25f), dt * 0.2f); Shader.SetGlobalVector(SwellId, swell);
            if (things.Count == 0) return; if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; var eye = cam != null ? cam.transform.position : Ctx != null ? Ctx.PlayerPos : Vector3.zero;
            for (int k = things.Count - 1; k >= 0; k--)
            {
                var i = things[k]; if (i.t == null) { things[k] = things[things.Count - 1]; things.RemoveAt(things.Count - 1); continue; }
                float x = i.at.x - eye.x, z = i.at.z - eye.z; if (x * x + z * z < Near * Near) Ride(i);
            }
        }
    }
}
