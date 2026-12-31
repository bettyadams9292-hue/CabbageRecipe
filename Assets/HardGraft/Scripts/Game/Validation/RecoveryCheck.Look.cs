#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.TownPlan;
using UnityEngine;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// The photographic audit, in the running game with its people and traffic. "audit" goes down every street and makes one
    /// sheet for each 160 m of it; a sheet that is already there is left, so a run that was stopped carries on. "night" does
    /// one street of each sort after dark. "look" takes the pictures listed in Logs/look/list.txt.
    /// A sheet, left to right: (top) up the street, back down it, a junction, the fronts; (bottom) a front garden and its
    /// gate, a lamp or whatever stands on the pavement, from above, the backs. The first two are the player's own camera.
    /// </summary>
    public sealed partial class RecoveryCheck
    {
        const int Tw = 640, Th = 360; Texture2D sheet; RenderTexture sheetRt; Camera sheetCam;

        void SheetStart(int cols, int rows) { if (sheet != null) Destroy(sheet); sheet = new Texture2D(Tw * cols, Th * rows, TextureFormat.RGB24, false); sheet.SetPixels32(new Color32[Tw * cols * Th * rows]); }
        void Tile(int col, int row, Vector3 from, Vector3 to, float fov)
        {
            if (sheetCam == null) { sheetCam = new GameObject("audit camera").AddComponent<Camera>(); sheetCam.enabled = false; sheetRt = new RenderTexture(Tw, Th, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 2 }; }
            var main = Camera.main; if (main != null) sheetCam.CopyFrom(main); sheetCam.enabled = false; sheetCam.fieldOfView = fov; sheetCam.transform.position = from; sheetCam.transform.LookAt(to);
            TownCars.Draw(sheetCam, true); Cover.GroundCover.Draw(sheetCam, true); Green.GreensView.Picture(sheetCam); /* the grass and the trees are only queued for the player's own camera */ sheetCam.targetTexture = sheetRt; sheetCam.Render(); sheetCam.targetTexture = null; var was = RenderTexture.active; RenderTexture.active = sheetRt; sheet.ReadPixels(new Rect(0, 0, Tw, Th), col * Tw, sheet.height - (row + 1) * Th); RenderTexture.active = was;
        }
        /// <summary>What the player sees now, without the HUD.</summary>
        void PlayerTile(int col, int row) { var m = Camera.main; if (m != null) Tile(col, row, m.transform.position, m.transform.position + m.transform.forward * 10, m.fieldOfView); }
        void SheetSave(string file) { sheet.Apply(); Directory.CreateDirectory(Path.GetDirectoryName(file)); File.WriteAllBytes(file, sheet.EncodeToJPG(82)); }
        static Vector3 Up(Vector2 p, float y) => new Vector3(p.x, y, p.y);
        static string Plain(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray()).Trim('-');

        struct Bit { public TownData.Street s; public float a, b; public string prof, file; }
        static List<Bit> Bits(TownData d, string root)
        {
            var l = new List<Bit>();
            foreach (var s in d.streets)
            {
                string prof = TownDistrict.Street(d, s.id); if (s.cls == TownData.Cls.BackLane) prof = "back-lanes"; else if (s.cls == TownData.Cls.Footpath) prof = "footpaths"; else if (prof == "") prof = s.cls == TownData.Cls.Game ? "game-streets" : "open-roads";
                int n = Mathf.Max(1, Mathf.CeilToInt(s.Length / 160)); for (int k = 0; k < n; k++) l.Add(new Bit { s = s, a = s.Length * k / n, b = s.Length * (k + 1) / n, prof = prof, file = Path.Combine(root, prof, $"{s.id:000}-{Plain(s.name)}{(n > 1 ? "-" + (k + 1) : "")}.jpg") });
            }
            // Neighbours together, so there is little to build between one and the next.
            var from = Vector2.zero; var rest = l.ToList(); l.Clear(); while (rest.Count > 0) { int best = 0; float bd = float.MaxValue; for (int i = 0; i < rest.Count; i++) { var p = TownData.At(rest[i].s.pts, rest[i].s.along, rest[i].a, out _); float r = (p - from).sqrMagnitude; if (r < bd) { bd = r; best = i; } } l.Add(rest[best]); from = TownData.At(rest[best].s.pts, rest[best].s.along, rest[best].b, out _); rest.RemoveAt(best); }
            return l;
        }

        /// <summary>Outdoors (the town only builds itself then), and building as fast as it can: nobody is watching.</summary>
        IEnumerator Outside()
        {
            hud.CloseAll(); ctx.areas.Arrive("estate", "start", false); yield return Settled(); var w = World.WorldStreaming.Instance; if (w != null) { w.nearby = 200; w.hurryMs = 45; w.budgetMs = 20; }
            Check("outdoors", !ctx.areas.InInterior, GameSession.Area);
        }
        /// <summary>The photographer keeps full health, and gets straight up from a knockout.</summary>
        void Safe()
        {
            P.vitals.Reset(); if (P.IsKO || P.state is "knockdown" or "ko" or "getup") { Say("  got back up from a knockout"); P.state = "idle"; P.stateFrame = 0; }
        }
        /// <summary>Stand there until everything within 130 m has been built, then let people and cars settle for a moment.</summary>
        IEnumerator Stay(Vector2 p, Vector2 to, float secs)
        {
            Safe(); Stand(p, to); yield return Frames(2); var w = World.WorldStreaming.Instance; float end = Time.realtimeSinceStartup + 12; while (w != null && !w.Streamer.Ready(Up(p, 0), 130) && Time.realtimeSinceStartup < end) yield return null;
            if (Time.realtimeSinceStartup >= end) Say($"  not all built round {p} after 12 s: {w.Streamer.Waiting} waiting"); yield return Secs(secs); Stand(p, to); yield return Frames(4);
        }

        IEnumerator Sheet(TownData d, Bit b, bool night)
        {
            var s = b.s; float len = b.b - b.a, off = s.cls is TownData.Cls.BackLane or TownData.Cls.Footpath ? 0 : s.w / 2 + Mathf.Min(1.2f, s.fw * 0.6f);
            Vector2 On(float t, float side, out Vector2 u) { var p = TownData.At(s.pts, s.along, Mathf.Clamp(t, 0, s.Length), out u); return p + new Vector2(-u.y, u.x) * (side * off); }
            SheetStart(4, 2); Vector2 u;
            var p0 = On(b.a + Mathf.Min(8, len * 0.15f), 1, out u); yield return Stay(p0, u, 1.6f); PlayerTile(0, 0);
            // The junction it starts from (or its end), from the pavement.
            var j = TownData.At(s.pts, s.along, b.a, out _); var from = On(b.a + Mathf.Min(17, len * 0.4f), -1, out u); Tile(2, 0, Up(from, 1.7f), Up(j, 1.2f), 62);
            var mid = On((b.a + b.b) / 2, -1, out u); yield return Stay(mid, new Vector2(-u.y, u.x), 1.1f); var v = new Vector2(-u.y, u.x); var c = TownData.At(s.pts, s.along, (b.a + b.b) / 2, out _);
            Tile(3, 0, Up(mid - u * 7, 1.7f), Up(c + v * (s.Half + 4) + u * 4, 2.6f), 66); Tile(2, 1, Up(c - u * 30 - v * 16, 27), Up(c + u * 8, 0), 60);
            // A garden on this stretch and what's behind it.
            var plot = d.plots.Where(q => q.street == s.id && q.half != 2).OrderBy(q => ((q.f0 + q.f1) / 2 - mid).sqrMagnitude).FirstOrDefault();
            if (plot != null)
            {
                var f = (plot.f0 + plot.f1) / 2; var o = (f - plot.house).normalized; var side = new Vector2(o.y, -o.x); int gate = -1; float near = 81;
                for (int i = 0; i < d.gates.Length; i++) if (d.gates[i].h <= 0) { float r = (d.gates[i].p - f).sqrMagnitude; if (r < near) { near = r; gate = i; } }
                var g = gate >= 0 ? d.gates[gate].p : f; Tile(0, 1, Up(g + o * 3.4f + side * 2.2f, 1.65f), Up(g - o * 1.5f, 0.75f), 62);
                var rear = (plot.b0 + plot.b1) / 2; Tile(3, 1, Up(rear - o * 9 + side * 7, 7), Up((rear + plot.house) / 2, 0.5f), 66);
            }
            // The nearest lamp and what's by it.
            int lamp = -1; float ld = 60 * 60; for (int i = 0; i < d.lamps.Length; i++) { float r = (d.lamps[i].p - mid).sqrMagnitude; if (r < ld) { ld = r; lamp = i; } }
            if (lamp >= 0) { var q = d.lamps[lamp]; var a = new Vector2(q.over.y, -q.over.x); Tile(1, 1, Up(q.p + a * 7.5f - q.over * 0.6f, 1.6f), Up(q.p + q.over * 0.8f, night ? 4.6f : 3.4f), 68); }
            var p1 = On(b.b - Mathf.Min(8, len * 0.15f), -1, out u); yield return Stay(p1, -u, 1.1f); PlayerTile(1, 0);
            SheetSave(b.file);
        }

        IEnumerator Audit()
        {
            yield return Outside(); var d = ctx.town.Plan; string root = Path.GetFullPath("Logs/look/" + (File.Exists("Logs/look/round.txt") ? File.ReadAllText("Logs/look/round.txt").Trim() : "before")); var all = Bits(d, root); double noon = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60; Core.WeatherSystem.Force = Core.WeatherSystem.Broken;
            Directory.CreateDirectory(root); File.WriteAllLines(Path.Combine(root, "index.csv"), all.Select(b => { var p = TownData.At(b.s.pts, b.s.along, (b.a + b.b) / 2, out _); return $"{Path.GetRelativePath(root, b.file)},{b.s.name},{b.s.cls},{b.prof},{b.s.w:0.0},{b.s.fw:0.0},{b.a:0},{b.b:0},{p.x:0.0},{p.y:0.0}"; }));
            int made = 0, left = 0; float t0 = Time.realtimeSinceStartup;
            foreach (var b in all)
            {
                if (File.Exists(b.file)) { left++; continue; }
                GameSession.Clock = noon; yield return Sheet(d, b, false); if (++made % 10 == 0) Say($"  {made} sheets made, {left} already there, of {all.Count}; {Time.realtimeSinceStartup - t0:0} s");
                if (made % 40 == 0) { yield return Resources.UnloadUnusedAssets(); }
            }
            Check("every street photographed", all.All(b => File.Exists(b.file)), $"{all.Count} sheets, {made} made now");
        }

        IEnumerator Night()
        {
            yield return Outside(); var d = ctx.town.Plan; string root = Path.GetFullPath("Logs/look/" + (File.Exists("Logs/look/round.txt") ? File.ReadAllText("Logs/look/round.txt").Trim() : "before") + "-night"); GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 22 * 60; Core.WeatherSystem.Force = Core.WeatherSystem.Broken; yield return Secs(1);
            foreach (var g in Bits(d, root).GroupBy(b => b.prof)) { var b = g.OrderByDescending(x => Mathf.Min(120, x.b - x.a)).ThenBy(x => x.s.id).First(); yield return Sheet(d, b, true); Say($"  night: {b.prof}, {b.s.name}; lights on {FindObjectsByType<Light>().Count(l => l.type != LightType.Directional && l.isActiveAndEnabled)}, {1 / Time.smoothDeltaTime:0} fps"); }
        }

        /// <summary>Each line: name | x | z | towards x | towards z | hour, then for a camera of its own | eye height | look height | field of view.</summary>
        IEnumerator Look()
        {
            yield return Outside(); const string list = "Logs/look/list.txt"; if (!File.Exists(list)) { Say("  no " + list); yield break; } Core.WeatherSystem.Force = Core.WeatherSystem.Broken; double day = Math.Floor(GameSession.Clock / 1440) * 1440;
            foreach (var line in File.ReadAllLines(list))
            {
                var w = line.Split('|').Select(x => x.Trim()).ToArray(); if (w.Length < 6 || line.StartsWith("#")) continue; float N(int i) => float.Parse(w[i], System.Globalization.CultureInfo.InvariantCulture);
                GameSession.Clock = day + N(5) * 60; var p = new Vector2(N(1), N(2)); var to = new Vector2(N(3), N(4)); yield return Stay(p, (to - p).normalized, 1.2f);
                if (w.Length >= 9) { float hide = 3; Stand(p - (to - p).normalized * hide, (to - p).normalized); yield return Frames(4); Shoot(w[0], Up(p, N(6)), Up(to, N(7)), N(8)); } else { var m = Camera.main; Shoot(w[0], m.transform.position, m.transform.position + m.transform.forward * 10, m.fieldOfView); }
            }
        }
    }
}
#endif
