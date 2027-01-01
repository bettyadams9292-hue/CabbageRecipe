using System;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;

namespace HardGraft.Game.TownPlan
{
    /// <summary>
    /// New streets of homes on ground nobody was using, and the building site at the end of one (Leeko, 31 Dec 2026 and 1 Jan 2027). Made by Tools/Town/homes.py into Resources/World/homesteads.txt, a line for
    /// each thing; Tools/Town/plan.py reads the same file the same way, so Tools/Town/layout.py can check it: change one, change the other. Everything goes on the ends of the plan's lists.
    /// </summary>
    public static class Homesteads
    {
        public struct Stand { public string id; public Vector2 p; public float yaw, up, s; }
        /// <summary>What stands on the building site (Plant.cs draws it).</summary>
        public static readonly List<Stand> Stands = new List<Stand>();
        /// <summary>Streets still being built: 1 has its first coat of tarmac and nothing on it, 2 is crushed stone; and how many metres of it, from its start, have been finished.</summary>
        public static readonly Dictionary<int, (int kind, float done)> Raw = new Dictionary<int, (int, float)>();
        static readonly List<(Vector2 lo, Vector2 hi, Vector2[] q)> ours = new List<(Vector2, Vector2, Vector2[])>();
        /// <summary>On ground this has taken: nothing wild grows there (Greens).</summary>
        public static bool Covers(Vector2 p) { if (cells != null && cells.Contains(Mathf.FloorToInt(p.y - cz) * cw + Mathf.FloorToInt(p.x - cx))) return true; foreach (var o in ours) if (p.x > o.lo.x && p.y > o.lo.y && p.x < o.hi.x && p.y < o.hi.y && Inside(p, o.q)) return true; return false; }
        /// <summary>Off for a before-and-after picture; read when the plan is loaded.</summary>
        public static bool Off;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)] static void Forget() { Off = false; Stands.Clear(); Raw.Clear(); ours.Clear(); cells = null; }

        static readonly Vector2 Away = new Vector2(99999, 99999);
        static float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
        static Vector2 XY(string s) { var f = s.Split(','); return new Vector2(F(f[0]), F(f[1])); }
        static Vector2[] Pts(string s) => Array.ConvertAll(s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries), XY);
        static bool Inside(Vector2 p, Vector2[] q) { bool c = false; for (int i = 0, j = q.Length - 1; i < q.Length; j = i++) if ((q[i].y > p.y) != (q[j].y > p.y) && p.x < (q[j].x - q[i].x) * (p.y - q[i].y) / (q[j].y - q[i].y) + q[i].x) c = !c; return c; }
        static float[] Along(Vector2[] p) { var a = new float[p.Length]; for (int i = 1; i < p.Length; i++) a[i] = a[i - 1] + (p[i] - p[i - 1]).magnitude; return a; }

        /// <summary>Called as the plan is read, after Estates and before Corrections (TownData.Prepare).</summary>
        public static void Place(TownData d, byte[] wild)
        {
            Stands.Clear(); Raw.Clear(); ours.Clear(); cells = null; if (Off) return; Lay(d, wild, "World/homesteads", "World/grounds");
        }
        /// <summary>The car parks, and what's been made of the ground they didn't need (Tools/Town/carparks.py): called after Corrections, since it goes over the top of what was there.</summary>
        public static void Later(TownData d, byte[] wild) { if (!Off) Lay(d, wild, "World/carparks"); }

        static HashSet<int> cells; static float cx, cz; static int cw;
        static IEnumerable<int> Cells(string s, int wide) { foreach (var q in s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { int c = q.IndexOf(':'), m = q.IndexOf('-', c), j = int.Parse(q.Substring(0, c)), a = int.Parse(q.Substring(c + 1, m - c - 1)), b = int.Parse(q.Substring(m + 1)); for (int i = a; i <= b; i++) yield return j * wide + i; } }
        static void Lay(TownData d, byte[] wild, params string[] files)
        {
            var text = new System.Text.StringBuilder(); foreach (var file in files) { var t = Resources.Load<TextAsset>(file); if (t != null) text.Append(t.text).Append('\n'); } if (text.Length == 0) return;
            var surfs = new List<TownData.Surf>(d.surfs); var bounds = new List<TownData.Bound>(d.bounds); var items = new List<TownData.Item>(d.items); var cars = new List<TownData.Car>(d.cars); var lamps = new List<TownData.Lamp>(d.lamps); var drops = new List<TownData.Drop>(d.drops); var gates = new List<TownData.Gate>(d.gates);
            var flat = new List<TownData.Item>(d.flat); var signs = new List<TownData.Sign>(d.signs); var plots = new List<TownData.Plot>(d.plots); var streets = new List<TownData.Street>(d.streets); var nodes = new List<TownData.Junction>(d.nodes); var edges = new List<TownData.Edge>(d.edges); var names = new List<string>(d.names); var models = new List<string>(d.models); var profs = new List<string>(d.profs); var mine = new Dictionary<string, int>();
            int In(List<string> l, string s) { int i = l.IndexOf(s); if (i < 0) { i = l.Count; l.Add(s); } return i; }
            int Must(string[] l, string s) { int i = Array.IndexOf(l, s); if (i < 0) throw new Exception("the plan has no " + s); return i; }
            int Node(Vector2 p, bool last, string end)
            {
                for (int i = 0; i < nodes.Count; i++) if ((nodes[i].p - p).magnitude < 1.5f) { if (nodes[i].kind < TownData.Node.Bend) nodes[i].kind = TownData.Node.Bend; return i; }
                for (int k = 0, was = edges.Count; k < was; k++)
                {
                    var e = edges[k]; for (int j = 1; j < e.pts.Length; j++)
                    {
                        float r = TownData.SegDist(p, e.pts[j - 1], e.pts[j], out float u); if (r >= 1.5f || u <= 0 || u >= 1) continue;
                        int i = nodes.Count; nodes.Add(new TownData.Junction { id = i, p = p, kind = TownData.Node.Tee }); var rest = new List<Vector2> { p }; for (int q = j; q < e.pts.Length; q++) rest.Add(e.pts[q]); var head = new List<Vector2>(); for (int q = 0; q < j; q++) head.Add(e.pts[q]); head.Add(p);
                        edges.Add(new TownData.Edge { id = edges.Count, street = e.street, from = i, to = e.to, pts = rest.ToArray(), along = Along(rest.ToArray()) }); e.pts = head.ToArray(); e.along = Along(e.pts); e.to = i; return i;
                    }
                }
                nodes.Add(new TownData.Junction { id = nodes.Count, p = p, kind = last && end == "head" ? TownData.Node.TurningHead : TownData.Node.End }); return nodes.Count - 1;
            }
            int n = 0;
            foreach (var raw in text.ToString().Split('\n'))   // the homes, then what's round the pubs (Tools/Town/pubgrounds.py), in the same words
            {
                n++; var line = raw.Trim(); if (line.Length == 0 || line[0] == '#') continue; var f = line.Split('|'); for (int i = 0; i < f.Length; i++) f[i] = f[i].Trim();
                try
                {
                    switch (f[0])
                    {
                        case "clear":
                        {
                            var q = Pts(f[1]); Vector2 lo = q[0], hi = q[0]; foreach (var p in q) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); } ours.Add((lo, hi, q)); bool On(Vector2 p) => p.x > lo.x && p.x < hi.x && p.y > lo.y && p.y < hi.y && Inside(p, q);
                            for (int i = 0; i < items.Count; i++) if (On(items[i].p)) { var s = items[i]; s.p = Away; items[i] = s; } for (int i = 0; i < flat.Count; i++) if (On(flat[i].p)) { var s = flat[i]; s.p = Away; flat[i] = s; } for (int i = 0; i < cars.Count; i++) if (On(cars[i].p)) { var s = cars[i]; s.p = Away; cars[i] = s; }
                            for (int i = 0; i < lamps.Count; i++) if (On(lamps[i].p)) { var s = lamps[i]; s.p = s.over = Away; lamps[i] = s; } for (int i = 0; i < gates.Count; i++) if (On(gates[i].p)) { var s = gates[i]; s.p = Away; s.w = 0; gates[i] = s; }
                            for (int i = 0, was = bounds.Count; i < was; i++)
                            {
                                var b = bounds[i]; if (b.a.x > 99990 || Mathf.Max(b.a.x, b.b.x) < lo.x || Mathf.Min(b.a.x, b.b.x) > hi.x || Mathf.Max(b.a.y, b.b.y) < lo.y || Mathf.Min(b.a.y, b.b.y) > hi.y) continue;
                                int m = Mathf.Max(1, Mathf.CeilToInt((b.b - b.a).magnitude / 0.5f)); bool Keep(int k) => !On(Vector2.Lerp(b.a, b.b, (k + 0.5f) / m)); bool all = true; for (int k = 0; k < m && all; k++) all = Keep(k); if (all) continue; bool first = true; var c = b; c.a = c.b = Away; bounds[i] = c;
                                for (int k = 0; k < m; k++) { if (!Keep(k)) continue; int j = k; while (j + 1 < m && Keep(j + 1)) j++; c = b; c.a = Vector2.Lerp(b.a, b.b, k / (float)m); c.b = Vector2.Lerp(b.a, b.b, (j + 1) / (float)m); if (first) { bounds[i] = c; first = false; } else bounds.Add(c); k = j; }
                            }
                            break;
                        }
                        case "cells": { byte kind = (byte)Must(d.kinds, f[1]), w = byte.Parse(f[2]); foreach (int k in Cells(f[3], d.gw)) { d.land[k] = kind; wild[k] = w; } break; }
                        case "wipe":
                        {
                            cells ??= new HashSet<int>(); cx = d.gx; cz = d.gz; cw = d.gw; foreach (int k in Cells(f[1], d.gw)) cells.Add(k); bool On(Vector2 p) => p.x < 99990 && cells.Contains(Mathf.FloorToInt(p.y - cz) * cw + Mathf.FloorToInt(p.x - cx));
                            for (int i = 0; i < items.Count; i++) if (On(items[i].p)) { var s = items[i]; s.p = Away; items[i] = s; } for (int i = 0; i < flat.Count; i++) if (On(flat[i].p)) { var s = flat[i]; s.p = Away; flat[i] = s; } for (int i = 0; i < cars.Count; i++) if (On(cars[i].p)) { var s = cars[i]; s.p = Away; cars[i] = s; }
                            for (int i = 0; i < lamps.Count; i++) if (On(lamps[i].p)) { var s = lamps[i]; s.p = s.over = Away; lamps[i] = s; } for (int i = 0; i < gates.Count; i++) if (On(gates[i].p)) { var s = gates[i]; s.p = Away; s.w = 0; gates[i] = s; }
                            for (int i = 0; i < surfs.Count; i++) { var s = surfs[i]; if (s.top < 1 || !On((s.a + s.c) / 2)) continue; s.a = s.b = s.c = s.d = Away; surfs[i] = s; } for (int i = 0; i < bounds.Count; i++) { var b = bounds[i]; if (!On((b.a + b.b) / 2)) continue; b.a = b.b = Away; bounds[i] = b; }
                            break;
                        }
                        case "strip": { var q = Pts(f[1]); for (int i = 0; i < surfs.Count; i++) { var s = surfs[i]; if (s.top != 1 || !Inside((s.a + s.c) / 2, q)) continue; s.a = s.b = s.c = s.d = Away; surfs[i] = s; } break; }   // old lines and slabs come up
                        case "land":
                        {
                            var q = Pts(f[3]); byte kind = (byte)Must(d.kinds, f[1]), w = byte.Parse(f[2]); Vector2 lo = q[0], hi = q[0]; foreach (var p in q) { lo = Vector2.Min(lo, p); hi = Vector2.Max(hi, p); }
                            for (int j = Mathf.Max(0, Mathf.FloorToInt(lo.y - d.gz)); j <= Mathf.Min(d.gh - 1, Mathf.CeilToInt(hi.y - d.gz)); j++) for (int i = Mathf.Max(0, Mathf.FloorToInt(lo.x - d.gx)); i <= Mathf.Min(d.gw - 1, Mathf.CeilToInt(hi.x - d.gx)); i++) if (Inside(new Vector2(i + d.gx + 0.5f, j + d.gz + 0.5f), q)) { int k = j * d.gw + i; d.land[k] = kind; wild[k] = w; }
                            break;
                        }
                        case "street": { var q = Pts(f[7]); var s = new TownData.Street { id = streets.Count, name = f[1], cls = (TownData.Cls)Enum.Parse(typeof(TownData.Cls), f[2]), w = F(f[3]), fw = F(f[4]), mph = int.Parse(f[5]), game = "", pts = q, along = Along(q) }; streets.Add(s); mine[f[1]] = s.id; int a = Node(q[0], false, f[6]), b = Node(q[q.Length - 1], true, f[6]); edges.Add(new TownData.Edge { id = edges.Count, street = s.id, from = a, to = b, pts = (Vector2[])q.Clone(), along = Along(q) }); break; }
                        case "raw": Raw[mine[f[1]]] = (int.Parse(f[2]), F(f[3])); break;
                        case "stuff": { foreach (var (list, word) in new[] { (0, f[1]), (1, f[2]) }) foreach (var q in word.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries)) { if (list == 0) { if (Array.IndexOf(d.surfaces, q) < 0) { var a = new List<string>(d.surfaces) { q }; d.surfaces = a.ToArray(); } } else if (Array.IndexOf(d.kinds, q) < 0) { var a = new List<string>(d.kinds) { q }; d.kinds = a.ToArray(); } } break; }
                        case "plot": { var q = Pts(f[12]); plots.Add(new TownData.Plot { id = plots.Count, street = mine[f[1]], left = f[2] == "1", prof = (byte)In(profs, f[3]), model = (byte)In(models, f[4]), half = byte.Parse(f[5]), no = int.Parse(f[6]), count = 1, house = XY(f[7]), yaw = F(f[8]), set = F(f[9]), seed = int.Parse(f[10]), row = int.Parse(f[11]), f0 = q[0], f1 = q[1], b1 = q[2], b0 = q[3] }); break; }
                        case "surf": { var q = Pts(f[3]); surfs.Add(new TownData.Surf { m = (byte)Must(d.surfaces, f[1]), top = byte.Parse(f[2]), a = q[0], b = q[1], c = q[2], d = q[3] }); break; }
                        case "bound": bounds.Add(new TownData.Bound { kind = (byte)Must(d.boundKinds, f[1]), h = F(f[2]), a = XY(f[3]), b = XY(f[4]), plot = plots.Count - 1 }); break;
                        case "gate": gates.Add(new TownData.Gate { m = (ushort)In(names, f[1]), p = XY(f[2]), yaw = F(f[3]), w = F(f[4]), h = F(f[5]) }); break;
                        case "item": items.Add(new TownData.Item { m = (ushort)In(names, f[1]), p = XY(f[2]), yaw = F(f[3]), s = F(f[4]) }); break;
                        case "flat": flat.Add(new TownData.Item { m = (ushort)In(names, f[1]), p = XY(f[2]), yaw = F(f[3]), s = 1 }); break;
                        case "car": { int b = int.Parse(f[4]); cars.Add(new TownData.Car { p = XY(f[1]), yaw = F(f[2]), k = ushort.Parse(f[3]), drive = (b & 1) != 0, van = (b & 2) != 0 }); break; }
                        case "lamp": lamps.Add(new TownData.Lamp { p = XY(f[1]), over = XY(f[2]), main = f[3] == "1" }); break;
                        case "sign": signs.Add(new TownData.Sign { name = f[1], p = XY(f[2]), yaw = F(f[3]) }); break;
                        case "drop": drops.Add(new TownData.Drop { p = XY(f[1]), w = F(f[2]) }); break;
                        case "stand": Stands.Add(new Stand { id = f[1], p = XY(f[2]), yaw = F(f[3]), up = F(f[4]), s = F(f[5]) }); break;
                        default: throw new Exception("not a thing this knows how to do");
                    }
                }
                catch (Exception e) { Debug.LogError("[homesteads] line " + n + " (" + f[0] + "): " + e.Message); }   // one bad line spoils one place, not the town
            }
            if (models.Count > 255 || profs.Count > 255) Debug.LogError("[homesteads] too many kinds of house: " + models.Count);
            d.surfs = surfs.ToArray(); d.bounds = bounds.ToArray(); d.items = items.ToArray(); d.cars = cars.ToArray(); d.lamps = lamps.ToArray(); d.drops = drops.ToArray(); d.gates = gates.ToArray(); d.flat = flat.ToArray(); d.signs = signs.ToArray(); d.plots = plots.ToArray(); d.streets = streets.ToArray(); d.nodes = nodes.ToArray(); d.edges = edges.ToArray(); d.names = names.ToArray(); d.models = models.ToArray(); d.profs = profs.ToArray();
        }
    }
}
