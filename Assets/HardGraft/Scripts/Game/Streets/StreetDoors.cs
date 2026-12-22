using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Doors: each of the game's door exits gets the door of the building it is in (DoorTable says where every
    /// library building's own door is), by choosing, mirroring and sliding that building so its door stands on the
    /// exit, and filling the rest of the run round it. Only a building with no door of its own gets a door part, set
    /// into its wall. Every way in is lit, so it reads as one from across the road.
    /// </summary>
    sealed partial class SideBuilder
    {
        /// <summary>Where each door you can go through ended up (local x), for the checks.</summary>
        public readonly List<float> doorsPlaced = new List<float>();

        static float Natural(HGAssetLibrary.Entry e) => Mathf.Max(1f, e.size.x);

        /// <summary>Where a unit's door stands along the street, from the unit's centre (turned to the road, maybe mirrored).</summary>
        static float DoorOffset(HGAssetLibrary.Entry e, DoorTable.Door d, bool mirror, float kx = 1f) => (mirror ? 1f : -1f) * d.x * kx;

        struct DoorFit { public HGAssetLibrary.Entry e; public bool mirror; public float cx, w, score; public DoorTable.Door door; }

        /// <summary>
        /// The building of the stock (preferring <paramref name="prefer"/>) whose own door can stand on <paramref name="x"/>
        /// with the building between <paramref name="lo"/> and <paramref name="hi"/>, leaving the space before it
        /// (from lo) something a building or a ginnel can fill. Null if none can.
        /// </summary>
        DoorFit? BestDoorUnit(IReadOnlyList<HGAssetLibrary.Entry> stock, float x, float lo, float hi, HGAssetLibrary.Entry prefer, float minW)
        {
            DoorFit? best = null;
            foreach (var e in stock)
            {
                float w = Natural(e);
                foreach (var d in DoorTable.Of(e))
                {
                    if (!d.Walk) continue;
                    for (int m = 0; m < 2; m++)
                    {
                        bool mirror = m == 1;
                        float cx = x - DoorOffset(e, d, mirror);
                        float left = cx - w / 2, right = cx + w / 2;
                        if (left < lo - 0.05f || right > hi + 0.3f) continue;
                        float seg = left - lo;
                        float score = 0;
                        if (prefer != null && e != prefer) score += 2f;
                        // What's left before it: nothing, a ginnel, or room for a building.
                        if (seg > 0.05f && seg < 0.9f) score += 0.4f + seg;
                        else if (seg >= 0.9f && seg < minW * 0.88f) score += 0.8f + seg * 0.15f;
                        // A narrow tail after it that nothing could fill.
                        float tail = hi - right;
                        if (tail > 0.05f && tail < 0.9f) score += 0.3f;
                        // Keep the row's rhythm: alternate mirrors as a terrace does.
                        score += 0.02f * Mathf.Abs(seg);
                        if (best == null || score < best.Value.score) best = new DoorFit { e = e, mirror = mirror, cx = cx, w = w, score = score, door = d };
                    }
                }
            }
            return best;
        }

        /// <summary>
        /// <see cref="Fill"/>, with every door in <paramref name="doors"/> standing on its building's own door. Doors no
        /// stock building can take go in <paramref name="unmet"/> (the run there gets a door part).
        /// </summary>
        List<Unit> FillWithDoors(IReadOnlyList<HGAssetLibrary.Entry> stock, float a, float b, bool same, float spacing, StreetRng r, List<float> doors, List<float> unmet)
        {
            var want = new List<float>();
            foreach (float x in doors) if (x > a && x < b && KeepBuilding(x)) want.Add(x);
            want.Sort();
            if (want.Count == 0 || stock.Count == 0)
            {
                unmet?.AddRange(want);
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
                if (fit == null) { unmet?.Add(x); continue; }
                var f = fit.Value;
                float left = f.cx - f.w / 2;
                units.AddRange(Fill(stock, cursor, left - (left - cursor > 0.05f ? spacing : 0f), same, spacing, r, null, row));
                units.Add(new Unit { e = f.e, cx = f.cx, w = f.w, mirror = f.mirror });
                doorsPlaced.Add(x);
                cursor = f.cx + f.w / 2 + spacing;
            }
            units.AddRange(Fill(stock, cursor, b, same, spacing, r, null, row));
            return units;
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
        void DoorPart(float x, string name = "door")
        {
            if (!KeepBuilding(x)) return;
            HGAssetLibrary.Entry part = null;
            var pool = new List<HGAssetLibrary.Entry>();
            foreach (var role in new[] { "part.front_door", "part.door" })
                foreach (var e in StreetKit.Stock(lib, role))
                    if (!DoorTable.Holed(e) && e.size.z <= 0.45f) pool.Add(e);
            if (pool.Count > 0) part = pool[(int)(StreetRng.Hash(s.id + ":door:" + Mathf.RoundToInt(x * 10)) % (uint)pool.Count)];
            float wall = -back;
            // A dark reveal behind it, so whatever the wall has there (a window, a panel) doesn't show round its edges.
            Block(furniture, "door reveal", new Vector3(x, 0, wall + 0.02f), new Vector3(1.25f, 2.3f, 0.06f), StreetKit.Colour(Hex("#1a1612"), 0.2f));
            if (part != null)
            {
                var go = StreetKit.Spawn(part, furniture, new Vector3(x, 0, wall + part.size.z / 2 - 0.04f), ToRoad, 1f);
                if (go != null) go.name = name;
            }
            else Block(furniture, name, new Vector3(x, 0, wall - 0.04f), new Vector3(1.0f, 2.1f, 0.08f), StreetKit.Colour(Hex("#2a3a5a"), 0.4f));
            // The frame round it and the step in front.
            var frame = StreetKit.Colour(Hex("#e8e4d8"), 0.5f);
            Block(furniture, "door frame", new Vector3(x - 0.62f, 0, wall - 0.05f), new Vector3(0.1f, 2.25f, 0.1f), frame);
            Block(furniture, "door frame", new Vector3(x + 0.62f, 0, wall - 0.05f), new Vector3(0.1f, 2.25f, 0.1f), frame);
            Block(furniture, "door head", new Vector3(x, 2.2f, wall - 0.05f), new Vector3(1.34f, 0.1f, 0.1f), frame);
            Block(furniture, "door step", new Vector3(x, 0, wall - 0.22f), new Vector3(1.3f, 0.08f, 0.4f), StreetKit.Colour(Hex("#b8b4aa"), 0.2f));
        }

        /// <summary>
        /// The way in, lit: a lantern on the wall over the door and the glow of the hall behind it, so a door you can go
        /// through reads as one from across the road (the game's lit doorway, LevelView buildExit).
        /// </summary>
        void DoorCue(float x, float h = 2.2f)
        {
            if (!KeepBuilding(x)) return;
            float wall = -back;
            var cue = new GameObject("way in " + x.ToString("0.0"));
            cue.transform.SetParent(furniture, false);
            cue.transform.localPosition = new Vector3(x, 0, wall);
            var glow = StreetKit.Colour(new Color(1f, 0.86f, 0.6f), 0.6f, true);
            var dark = StreetKit.Colour(Hex("#1d1f22"), 0.4f);
            // A bracket lantern just off the door's side, at head height over it.
            float lx = 0.85f;
            Block(cue.transform, "lantern bracket", new Vector3(lx, h + 0.3f, -0.12f), new Vector3(0.05f, 0.05f, 0.24f), dark);
            Block(cue.transform, "lantern", new Vector3(lx, h + 0.12f, -0.24f), new Vector3(0.18f, 0.26f, 0.18f), glow);
            Block(cue.transform, "lantern cap", new Vector3(lx, h + 0.38f, -0.24f), new Vector3(0.22f, 0.05f, 0.22f), dark);
        }

        /// <summary>Doors that no building could take: a door part, set into the wall of what stands there.</summary>
        void PlaceUnmet(List<float> unmet)
        {
            foreach (float x in unmet) { DoorPart(x); doorsPlaced.Add(x); }
        }
    }
}
