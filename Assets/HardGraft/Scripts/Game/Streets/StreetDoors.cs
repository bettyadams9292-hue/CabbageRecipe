using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Doors: each of the game's door exits gets the door of the building it is in (DoorTable says where every
    /// library building's own door is), by choosing, mirroring, sliding (and at most 12% narrowing) that building so
    /// its door stands on the exit, and filling the rest of the run round it. Only a building with no door of its own
    /// gets a door part, set into its wall. Every way in gets a lit lantern beside it, so it reads from across the road.
    /// </summary>
    sealed partial class SideBuilder
    {
        static float Natural(HGAssetLibrary.Entry e) => Mathf.Max(1f, e.size.x);

        /// <summary>
        /// Models kept off the streets: BrickTenementBuilding (ykis2hnx), whose front doors are open holes the player
        /// walks into, not doors.
        /// </summary>
        static readonly string[] NotOnStreets = { "ykis2hnx" };

        static IReadOnlyList<HGAssetLibrary.Entry> StreetStock(IReadOnlyList<HGAssetLibrary.Entry> stock)
        {
            var ok = new List<HGAssetLibrary.Entry>();
            foreach (var e in stock) if (System.Array.IndexOf(NotOnStreets, e.id) < 0) ok.Add(e);
            return ok;
        }

        /// <summary>Where a unit's door stands along the street from the unit's centre (turned to the road, maybe mirrored, at scale kx).</summary>
        static float DoorOffset(DoorTable.Door d, bool mirror, float kx) => (mirror ? 1f : -1f) * d.x * kx;

        /// <summary>
        /// May this model be mirrored along the street? Not one with lettering or a shopfront on it (shops, pubs,
        /// offices, entrances): mirrored, its sign reads backwards.
        /// </summary>
        static bool Mirrorable(HGAssetLibrary.Entry e)
        {
            if (e == null) return false;
            string r = e.role ?? "";
            if (r.StartsWith("facade.shop") || r.StartsWith("facade.pub") || r.StartsWith("facade.office") || r.StartsWith("facade.precinct") || r.StartsWith("building.shop") || r.StartsWith("building.corner") || r.StartsWith("building.grocery")) return false;
            foreach (var d in DoorTable.Of(e)) if (d.kind == 's' || d.kind == 'e') return false;
            return true;
        }

        struct DoorFit { public HGAssetLibrary.Entry e; public bool mirror; public float cx, w, score, kx; public DoorTable.Door door; }

        /// <summary>A way in as built: where its door is, which side its lantern goes, the door's size and sill.</summary>
        struct Cue { public float x, side, w, top; }

        /// <summary>
        /// The building of the stock (preferring <paramref name="prefer"/>) whose own door can stand on <paramref name="x"/>
        /// with the building between <paramref name="lo"/> and <paramref name="hi"/>, leaving the space before it
        /// something a building or a ginnel can fill. Null if none can.
        /// </summary>
        DoorFit? BestDoorUnit(IReadOnlyList<HGAssetLibrary.Entry> stock, float x, float lo, float hi, HGAssetLibrary.Entry prefer, float minW)
        {
            DoorFit? best = null;
            foreach (var e in stock)
            {
                foreach (var d in DoorTable.Of(e))
                {
                    if (!d.Walk) continue;
                    foreach (float kx in new[] { 1f, 0.94f, 0.88f, 0.85f })
                    {
                        float w = Natural(e) * kx;
                        for (int m = 0; m < (Mirrorable(e) ? 2 : 1); m++)
                        {
                            bool mirror = m == 1;
                            float cx = x - DoorOffset(d, mirror, kx);
                            float left = cx - w / 2, right = cx + w / 2;
                            if (left < lo - 0.05f || right > hi + 0.2f) continue;
                            float seg = left - lo;
                            float score = (1f - kx) * 3f;
                            if (prefer != null && e != prefer) score += 2f;
                            // What's left before it: nothing, a ginnel, or room for a building.
                            if (seg > 0.05f && seg < 0.9f) score += 0.4f + seg;
                            else if (seg >= 0.9f && seg < minW * 0.88f) score += 0.8f + seg * 0.15f;
                            float tail = hi - right;
                            if (tail > 0.05f && tail < 0.9f) score += 0.3f;
                            score += 0.02f * Mathf.Abs(seg);
                            if (best == null || score < best.Value.score) best = new DoorFit { e = e, mirror = mirror, cx = cx, w = w, kx = kx, score = score, door = d };
                        }
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// <see cref="Fill"/>, with every door in <paramref name="doors"/> standing on its building's own door. Doors no
        /// stock building can take go in <paramref name="unmet"/>; the ways in built go in <paramref name="cues"/>.
        /// </summary>
        List<Unit> FillWithDoors(IReadOnlyList<HGAssetLibrary.Entry> stock, float a, float b, bool same, float spacing, StreetRng r, List<float> doors, List<float> unmet, List<Cue> cues)
        {
            var want = new List<float>();
            foreach (float x in doors) if (x > a && x < b && KeepBuilding(x)) want.Add(x);
            want.Sort();
            if (want.Count == 0 || stock.Count == 0)
            {
                unmet.AddRange(want);
                return Fill(stock, a, b, same, spacing, r, null);
            }
            // The row's house (a terrace is one house repeated): Fill's own pick for the whole run.
            HGAssetLibrary.Entry row = null;
            if (same)
            {
                var trial = Fill(stock, a, b, true, spacing, r, null);
                if (trial.Count > 0) row = trial[0].e;
            }
            float minW = float.MaxValue;
            foreach (var e in stock) minW = Mathf.Min(minW, Natural(e));
            var units = new List<Unit>();
            float cursor = a;
            for (int i = 0; i < want.Count; i++)
            {
                float x = want[i];
                float hi = i + 1 < want.Count ? (x + want[i + 1]) / 2 : b;
                var fit = BestDoorUnit(stock, x, cursor, hi, row != null && DoorTable.HasWalkDoor(row) ? row : null, minW);
                if (fit == null) { unmet.Add(x); continue; }
                var f = fit.Value;
                float left = f.cx - f.w / 2;
                units.AddRange(Fill(stock, cursor, left - (left - cursor > 0.05f ? spacing : 0f), same, spacing, r, null, row));
                units.Add(new Unit { e = f.e, cx = f.cx, w = f.w, mirror = f.mirror });
                // The lantern goes on the side of the door away from the middle of its house (where the windows are).
                // The building's own door is the way in, as in the game: nothing added on it.
                cursor = f.cx + f.w / 2 + spacing;
            }
            units.AddRange(Fill(stock, cursor, b, same, spacing, r, null, row));
            return units;
        }

        /// <summary>
        /// Fill a run of frontage of this kind, trying the kind's stock role by role (a semi plot too narrow for a pair
        /// takes a house; a shop too narrow for a parade takes a shop) until every door stands on a building's own door.
        /// </summary>
        List<Unit> FillRun(string kind, float a, float b, bool same, float spacing, StreetRng r, List<float> doors, List<float> unmet, List<Cue> cues)
        {
            List<Unit> best = null;
            List<float> bestUnmet = null;
            List<Cue> bestCues = null;
            foreach (var role in SolidRoles(kind))
            {
                var stock = StreetStock(StreetKit.Buildings(lib, role));
                if (stock.Count == 0) continue;
                var um = new List<float>();
                var cs = new List<Cue>();
                var u = FillWithDoors(stock, a, b, same, spacing, r, doors, um, cs);
                if (u.Count == 0) continue;
                if (best == null || um.Count < bestUnmet.Count) { best = u; bestUnmet = um; bestCues = cs; }
                if (um.Count == 0) break;
            }
            if (best == null)
            {
                foreach (float x in doors) if (x > a && x < b && KeepBuilding(x)) unmet.Add(x);
                return new List<Unit>();
            }
            unmet.AddRange(bestUnmet);
            cues.AddRange(bestCues);
            return best;
        }

        /// <summary>The gaps between a run's buildings (and at its ends) wide enough to be a passage.</summary>
        static List<Vector2> GapsOf(List<Unit> units, float a, float b)
        {
            var spans = new List<Vector2>();
            foreach (var u in units) spans.Add(new Vector2(u.cx - u.w / 2, u.cx + u.w / 2));
            spans.Sort((p, q) => p.x.CompareTo(q.x));
            var gaps = new List<Vector2>();
            float at = a;
            foreach (var sp in spans)
            {
                if (sp.x - at > 0.6f) gaps.Add(new Vector2(at, sp.x));
                at = Mathf.Max(at, sp.y);
            }
            if (b - at > 0.6f) gaps.Add(new Vector2(at, b));
            return gaps;
        }

        /// <summary>A door part for a building with no door of its own, set into its wall: never a holed one.</summary>
        void DoorPart(float x, string name = "door", bool steel = false)
        {
            if (!KeepBuilding(x)) return;
            HGAssetLibrary.Entry part = null;
            var pool = new List<HGAssetLibrary.Entry>();
            // Frameless doors only (part.door): the front-door parts carry their own frame, and inside ours they read
            // as a door within a door.
            foreach (var e in StreetKit.Stock(lib, "part.door"))
                if (!DoorTable.Holed(e) && e.size.z <= 0.45f && (!steel || e.name.StartsWith("SteelDoor"))) pool.Add(e);
            if (pool.Count == 0 && steel) foreach (var e in StreetKit.Stock(lib, "part.door")) if (!DoorTable.Holed(e) && e.size.z <= 0.45f) pool.Add(e);
            if (pool.Count > 0) part = pool[(int)(StreetRng.Hash(s.id + ":door:" + Mathf.RoundToInt(x * 10)) % (uint)pool.Count)];
            float wall = -back;
            // A dark reveal behind it, so whatever the wall has there doesn't show round its edges.
            Block(furniture, "door reveal", new Vector3(x, 0, wall + 0.02f), new Vector3(1.25f, 2.3f, 0.06f), StreetKit.Colour(Hex("#1a1612"), 0.2f));
            if (part != null)
            {
                var go = StreetKit.Spawn(part, furniture, new Vector3(x, 0, wall + part.size.z / 2 - 0.04f), ToRoad, 1f);
                if (go != null) go.name = name;
            }
            else Block(furniture, name, new Vector3(x, 0, wall - 0.04f), new Vector3(1.0f, 2.1f, 0.08f), StreetKit.Colour(Hex("#2a3a5a"), 0.4f));
            var frame = StreetKit.Colour(Hex("#e8e4d8"), 0.5f);
            Block(furniture, "door frame", new Vector3(x - 0.62f, 0, wall - 0.05f), new Vector3(0.1f, 2.25f, 0.1f), frame);
            Block(furniture, "door frame", new Vector3(x + 0.62f, 0, wall - 0.05f), new Vector3(0.1f, 2.25f, 0.1f), frame);
            Block(furniture, "door head", new Vector3(x, 2.2f, wall - 0.05f), new Vector3(1.34f, 0.1f, 0.1f), frame);
            Block(furniture, "door step", new Vector3(x, 0, wall - 0.22f), new Vector3(1.3f, 0.08f, 0.4f), StreetKit.Colour(Hex("#b8b4aa"), 0.2f));
        }

        /// <summary>
        /// The way in, lit: a lantern on the wall beside the door at the height of its head (the game's lit doorway,
        /// LevelView buildExit), so a door you can go through reads as one from across the road.
        /// </summary>
        void DoorCue(Cue c)
        {
            if (!KeepBuilding(c.x)) return;
            float wall = -back;
            var cue = new GameObject("way in " + c.x.ToString("0.0"));
            cue.transform.SetParent(furniture, false);
            cue.transform.localPosition = new Vector3(c.x + c.side * (c.w / 2 + 0.28f), 0, wall);
            var glow = StreetKit.Colour(new Color(0.95f, 0.62f, 0.28f), 0.6f, true);
            var dark = StreetKit.Colour(Hex("#1d1f22"), 0.4f);
            float y = Mathf.Max(1.9f, c.top - 0.35f);
            Block(cue.transform, "lantern bracket", new Vector3(0, y + 0.26f, -0.08f), new Vector3(0.03f, 0.03f, 0.16f), dark);
            Block(cue.transform, "lantern frame", new Vector3(0, y, -0.17f), new Vector3(0.13f, 0.2f, 0.13f), dark);
            Block(cue.transform, "lantern", new Vector3(0, y + 0.03f, -0.17f), new Vector3(0.1f, 0.14f, 0.14f), glow);
            Block(cue.transform, "lantern cap", new Vector3(0, y + 0.2f, -0.17f), new Vector3(0.16f, 0.04f, 0.16f), dark);
        }

        /// <summary>
        /// Doors that no building could take: a door part set into the wall, only where what stands there has no door of
        /// its own (a shed, a stand, a door-less tower, a plain block). Never a second door on a house.
        /// </summary>
        void PlaceUnmet(List<float> unmet, List<Unit> units)
        {
            foreach (float x in unmet)
            {
                bool own = false;
                foreach (var u in units)
                    if (x >= u.cx - u.w / 2 && x <= u.cx + u.w / 2 && DoorTable.HasWalkDoor(u.e)) own = true;
                if (own) { Debug.LogWarning($"[streets] {s.id}{(s.far ? " far" : "")}: door at x {x:0.0} falls on a building with its own door elsewhere; no part added"); continue; }
                DoorPart(x);
                DoorCue(new Cue { x = x, side = 1f, w = 1.25f, top = 2.25f });
            }
        }
    }
}
