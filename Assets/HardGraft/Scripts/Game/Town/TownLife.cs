using System.Collections;
using HardGraft.Game.Core;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.Rendering;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// Signs that people live here: estate agents' boards, scaffolding on a house being mended, and wheelie bins out on the
    /// pavement on the street's own bin day, and the odd one nobody has fetched in; old bills on the walls down the rougher
    /// streets. Never at a boarded-up house. Nothing here is solid.
    /// </summary>
    public sealed class TownLife : IWorldLayer
    {
        public string Name => "town life"; public int Order => 27; public float Radius => 110;
        public void Unload(RectInt cell) { }
        readonly MeshPen pen = new MeshPen();
        static float R(int a, uint b) => ((TownBuildings.Hash(a, b) >> 5) & 65535) / 65536f;

        /// <summary>Somebody's home: not a shop or works, not the second half of a pair, and not empty.</summary>
        static bool Home(TownData d, TownData.Plot p) => p.half != 2 && !(d.profs[p.prof] is "works" or "workshops" or "offices" or "shops" or "highstreet" or Estates.Civic) && !TownBuildings.Derelict(d.models[p.model]);
        /// <summary>About one home in ninety is having its front or roof seen to, where the garden has room for the scaffold.</summary>
        public static bool Work(TownData d, TownData.Plot p) => p.set > 1.7f && R(p.seed, 501) < 0.011f && Home(d, p);

        static readonly (string who, Color bg, Color fg)[] Agents = { ("HADWAY & CO", new Color(0.08f, 0.16f, 0.36f), Color.white), ("STAITHES HOMES", new Color(0.55f, 0.08f, 0.12f), Color.white), ("KEYSIDE", new Color(0.05f, 0.36f, 0.30f), Color.white), ("BRACK LETS", new Color(0.94f, 0.74f, 0.12f), new Color(0.08f, 0.08f, 0.08f)) };

        public IEnumerator Build(RectInt cell, Bounds area, Transform parent)
        {
            var d = TownData.Load(); if (d == null) yield break; pen.Begin(new Vector3(cell.xMin, 0, cell.yMin)); bool any = false; int n = 0;
            double day = System.Math.Floor(GameSession.Clock / 1440), hour = (GameSession.Clock - day * 1440) / 60; int weekday = (int)(((GameClock.dayOf(GameSession.Clock) - 1) % 7 + 7) % 7);
            foreach (int i in d.plotsIn.In(cell))
            {
                var p = d.plots[i]; if (!Home(d, p)) continue; var u = p.f1 - p.f0; float w = u.magnitude; if (w < 3) continue; u /= w; var inn = new Vector2(-u.y, u.x); if (Vector2.Dot(inn, p.house - p.f0) < 0) inn = -inn;
                if (Work(d, p)) { Scaffold(d, p); any = true; }
                else if (p.set > 1f && R(p.seed, 503) < 0.024f) { Sale(p, p.f0 + u * (w * (R(p.seed, 505) < 0.5f ? 0.13f : 0.87f)) + inn * 0.5f, u, parent); any = true; yield return null; }
                // Out by six, emptied and back in by mid afternoon; green one week, blue the next.
                // In the rougher streets some never get fetched in till the next morning.
                bool out_ = TownBuildings.Hash(p.street, 507) % 5 == weekday && hour >= 6 && hour < 15 && R(p.seed, 509) < 0.8f, left = TownBuildings.Hash(p.street, 507) % 5 == weekday && hour >= 15 && R(p.seed, 519) < TownDistrict.Of(d.profs[p.prof]).wear * 0.30f;
                if (out_ || left)
                {
                    var at = p.f0 + u * (w * (R(p.seed, 511) < 0.5f ? 0.16f : 0.84f)) - inn * 0.42f; if (!Clear(d, at)) continue;
                    ModelStock.Put(ModelStock.Get((long)day / 7 % 2 == 0 ? "bin.green" : "bin.blue"), parent, new Vector3(at.x, StreetGround.roadY + StreetGround.kerbUpstand, at.y), Mathf.Atan2(-inn.x, -inn.y) * Mathf.Rad2Deg + (R(p.seed, 513) - 0.5f) * 24, Vector3.one, (long)day / 7 % 2 == 0 ? new Color(0.45f, 0.75f, 0.50f) : new Color(0.45f, 0.60f, 1f), ShadowCastingMode.On);
                }
                if ((++n & 7) == 0) yield return null;
            }
            yield return null; foreach (int i in d.boundsIn.In(cell)) any |= Bills(d, i);
            if (any) pen.Finish("life", parent, ShadowCastingMode.On);
        }

        /// <summary>Fly posters: pasted up two or three in a row on a high brick wall people walk past, in streets where nobody takes them down; sun-bleached, crooked, a corner hanging off.</summary>
        bool Bills(TownData d, int i)
        {
            var b = d.bounds[i]; if (d.boundKinds[b.kind] != "wall" || b.h < 1.75f) return false; var v = b.b - b.a; float len = v.magnitude; if (len < 3.2f) return false; v /= len; var mid = b.a + v * (len * (0.3f + 0.4f * R(i, 521))); var keep = TownDistrict.At(mid); if (keep.tags < 0.32f || R(i, 523) > keep.tags * 0.13f) return false;
            // The side a street is on, and a proper street: nobody pastes a bill down a back lane for the cats.
            var side = new Vector2(-v.y, v.x); float r0 = d.Carriageway(mid + side), r1 = d.Carriageway(mid - side); if (r1 < r0) { side = -side; r0 = r1; } if (r0 < 0.2f || r0 > 4.5f || TownExtras.InPlot(d, mid + side * 0.8f) >= 0) return false;
            if (bills == null) bills = ModelStock.Tint(Posters.Paper, new Color(0.72f, 0.70f, 0.65f)); var u = new Vector3(-side.y, 0, side.x); int n = 1 + (int)(R(i, 525) * 3); var uv = Posters.Uv(Posters.Pasted[(int)(R(i, 527) * 0.999f * Posters.Pasted.Length)]); const float w = 0.52f, h = 0.735f; bool any = false;
            for (int k = 0; k < n; k++)
            {
                float x = (k - (n - 1) / 2f) * (w + 0.03f), tip = (R(i * 5 + k, 529) - 0.5f) * 5; if (Mathf.Abs(x) > len / 2 - 0.9f) continue; var o = new Vector3(mid.x + side.x * 0.1165f, 0.78f + 0.05f * R(i * 5 + k, 531), mid.y + side.y * 0.1165f) + u * x; var turn = Quaternion.AngleAxis(tip, new Vector3(side.x, 0, side.y)); Vector3 e = turn * u * (w / 2), up = turn * Vector3.up * h, off = new Vector3(side.x, 0, side.y);
                float gone = R(i * 5 + k, 533); Vector3 a = o - e, c = o + e, p2 = o + e + up, p3 = o - e + up; if (gone < 0.35f) p2 += off * 0.10f - up * 0.16f - e * 0.10f; else if (gone < 0.55f) a += off * 0.07f + up * 0.10f;
                pen.Face(bills, a, c, p2, p3, new Vector2(uv.xMin, uv.yMin), new Vector2(uv.xMax, uv.yMin), new Vector2(uv.xMax, uv.yMax), new Vector2(uv.xMin, uv.yMax)); any = true;
            }
            return any;
        }
        static Material bills;

        /// <summary>Not across a gate or a drive, and not in the road.</summary>
        static bool Clear(TownData d, Vector2 p)
        {
            var c = Cells.At(new Vector3(p.x, 0, p.y)); if (d.Carriageway(p, true) < 0.9f || TownExtras.InPlot(d, p) >= 0) return false;
            foreach (int i in d.gatesIn.In(c)) if ((d.gates[i].p - p).sqrMagnitude < (0.55f + d.gates[i].w / 2) * (0.55f + d.gates[i].w / 2)) return false;
            foreach (int i in d.dropsNear.In(c)) { float r = d.drops[i].w / 2 + 2.4f; if ((d.drops[i].p - p).sqrMagnitude < r * r) return false; }
            return true;
        }

        /// <summary>A white post just inside the wall, its board square to the street so it reads both ways.</summary>
        void Sale(TownData.Plot p, Vector2 at, Vector2 u, Transform parent)
        {
            var a = Agents[(int)(R(p.seed, 515) * Agents.Length)]; float roll = R(p.seed, 517); string what = a.who == "BRACK LETS" ? roll < 0.7f ? "TO LET" : "LET" : roll < 0.6f ? "FOR SALE" : "SOLD"; float yaw = Mathf.Atan2(u.x, u.y) * Mathf.Rad2Deg; var foot = new Vector3(at.x, 0.01f, at.y);
            pen.Box(TownMaterials.Get("White"), foot, new Vector3(u.x, 0, u.y), 0.07f, 2.55f, 0.07f);
            foreach (int s in new[] { 0, 180 })
            {
                var root = new GameObject("agent's board").transform; root.SetParent(parent, false); root.SetPositionAndRotation(foot, Quaternion.Euler(0, yaw + s, 0));
                ShopSigns.Board(root, what, a.bg, a.fg, new Vector3(0, 2.18f, -0.055f), 0.84f, 0.40f, 0.02f); ShopSigns.Board(root, a.who, Color.white, new Color(0.10f, 0.10f, 0.12f), new Vector3(0, 1.86f, -0.055f), 0.84f, 0.22f, 0.02f);
            }
        }

        /// <summary>Two rows of tubes, boarded lifts at two and four metres with a rail and a toe board, open underneath to the door.</summary>
        void Scaffold(TownData d, TownData.Plot p)
        {
            var m = ModelStock.Get(d.models[p.model]); if (m == null) return; var turn = Quaternion.Euler(0, p.yaw, 0); var right = turn * Vector3.right; var o = new Vector3(p.house.x, 0, p.house.y); Vector3 P(float x, float y, float z) => o + turn * new Vector3(x, y, z);
            var tube = TownMaterials.Get("Steel"); var board = TownMaterials.Get("Boards"); float half = m.size.x / 2 - 0.1f, near = m.size.z / 2 + 0.25f, far = near + 0.95f, top = Mathf.Min(m.size.y * 0.66f, 5.4f); int bays = Mathf.Max(2, Mathf.RoundToInt(half * 2 / 1.9f)); TownNumbers.Places().TryGetValue(d.models[p.model], out var doors);
            for (int k = 0; k <= bays; k++)
            {
                float x = Mathf.Lerp(-half, half, k / (float)bays); if (doors != null) foreach (var q in doors) if (Mathf.Abs(x - q.doorX) < 0.6f) x = q.doorX + (x < q.doorX ? -0.65f : 0.65f); x = Mathf.Clamp(x, -half, half);
                foreach (float z in new[] { near, far }) { pen.Lathe(tube, P(x, 0, z), 7, 0.0245f, 0, 0.0245f, top + (z == far ? 1.1f : 0.1f)); pen.Box(board, P(x, 0, z), right, 0.24f, 0.04f, 0.24f); }
                foreach (float y in new[] { 1.95f, 3.95f }) if (y < top + 0.1f) pen.Box(tube, P(x, y - 0.05f, (near + far) / 2), right, 0.05f, 0.05f, 1.1f);
            }
            foreach (float y in new[] { 1.95f, 3.95f })
            {
                if (y > top + 0.1f) continue; pen.Box(board, P(0, y, (near + far) / 2), right, half * 2 + 0.3f, 0.04f, 0.86f); pen.Box(board, P(0, y + 0.04f, far - 0.03f), right, half * 2 + 0.3f, 0.20f, 0.035f);
                foreach (float r in new[] { 0.5f, 1.0f }) pen.Box(tube, P(0, y + r, far + 0.04f), right, half * 2 + 0.2f, 0.048f, 0.048f); pen.Box(tube, P(0, y - 0.09f, near), right, half * 2 + 0.2f, 0.048f, 0.048f); pen.Box(tube, P(0, y - 0.09f, far), right, half * 2 + 0.2f, 0.048f, 0.048f);
            }
        }
    }
}
