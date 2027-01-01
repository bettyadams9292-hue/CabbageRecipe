#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.TownPlan;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Validation
{
    /// <summary>"doors": one of each sort of property, in the running game with the game's own keys: walk up, open it, walk in, shut it behind you, find it solid, open it again, walk out, and see it all put back.</summary>
    public sealed partial class RecoveryCheck
    {
        struct Visit { public string name, id; public int who; }

        List<Visit> Visits(TownData d)
        {
            var l = new List<Visit>(); var seen = new HashSet<string>(); void Add(string name, int who, string id) { if (seen.Add(name)) l.Add(new Visit { name = name, who = who, id = id }); }
            string Real(int i) => Estates.DoneUp(d.models[d.plots[i].model], TownBuildings.Hash(d.plots[i].seed, 823));
            foreach (int i in Properties.Opened(d).OrderBy(x => x)) { string prof = d.profs[d.plots[i].prof]; if (prof is "shops" or "highstreet") continue; Add(prof is "terrace" or "pitrow" ? "terrace" : prof is "interwar" or "postwar" ? "semi" : "home-" + prof, Doorways.House(i), Real(i)); }
            for (int i = 0; i < d.items.Length; i++) { string id = d.names[d.items[i].m]; if (id is "ylw717hs") Add("shed", Doorways.Thing(i), id); else if (id is "dkktgfjd" or "eiq97w2s") Add("lockup", Doorways.Thing(i), id); else if (id.StartsWith("cons_") && Renewed.Owner(i) >= 0 && Properties.Open(d, Renewed.Owner(i))) Add("conservatory-" + id[5], Doorways.Thing(i), Renewed.Base(id)); }
            for (int i = 0; i < d.plots.Length; i++) { string id = d.models[d.plots[i].model]; if (Stores.Is(id)) { Add("store-" + id, Doorways.House(i), id); continue; } if (Halls.Kind(id) >= 0) { Add("hall-" + id, Doorways.House(i), id); continue; } if (Doorways.Shop(d, i)) Add("shop", Doorways.House(i), id); { int kind_ = Doorways.Trade(d, i); string sells = kind_ == Shops.Corner ? "shop-corner" : kind_ is Shops.Chippy or Shops.Kebab ? "shop-takeaway" : kind_ == 5 ? "shop-cafe" : null; if (sells != null && Doorways.Shop(d, i)) Add(sells, Doorways.House(i), id); } if (d.profs[d.plots[i].prof] is "works" or "workshops" && Rebuilt.Of(id).doors.Length > 0) Add("works", Doorways.House(i), id); }
            // Only some of them, when that's all that has changed: Logs/recovery/only.txt, a bit of the name.
            const string only = "Logs/recovery/only.txt"; if (System.IO.File.Exists(only)) { string bit = System.IO.File.ReadAllText(only).Trim(); if (bit.Length > 0) l.RemoveAll(v => !v.name.Contains(bit)); } return l;
        }

        IEnumerator Doors()
        {
            yield return Outside(); var d = TownData.Load(); GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60; Core.WeatherSystem.Force = Core.WeatherSystem.Broken; Say($"{Properties.Opened(d).Count()} homes open; " + string.Join("; ", Properties.Opened(d).GroupBy(i => Properties.Of(d, i).district).Select(g => g.Key + " " + g.Count())));
            foreach (var v in Visits(d))
            {
                Vector3 mid; if (v.who >= 1000000) { var q = d.items[v.who - 1000000]; mid = new Vector3(q.p.x, 0, q.p.y); } else { var q = d.plots[v.who]; mid = new Vector3(q.house.x, 0, q.house.y); if (d.plots[v.who].no > 0) Say("  " + Properties.Of(d, v.who)); }
                GameSession.Clock = Math.Floor(GameSession.Clock / 1440) * 1440 + 13 * 60; /* the shops shut at six, and this takes longer than that */ yield return Stay(new Vector2(mid.x, mid.z) + Vector2.one * 9, Vector2.up, 0.6f); var doors = Doorways.DoorsOf(v.who, v.id); if (doors == null || doors.Length == 0) { Check(v.name + ": it's standing", false, v.id); continue; }
                int k = Array.FindIndex(doors, x => x.kind is 'h' or 'f' or 's' or 'g' or 'w'); if (k < 0) k = 0; if (v.name.StartsWith("store-")) { float yaw_ = d.plots[v.who].yaw * Mathf.Deg2Rad; var out_ = new Vector3(Mathf.Sin(yaw_), 0, Mathf.Cos(yaw_)); int Meets(int a) { for (int b = 0; b < doors.Length; b++) if (b != a && doors[b].kind == 'w' && (doors[b].at - doors[a].at).magnitude < 1.05f) return b; return -1; } k = Enumerable.Range(0, doors.Length).Where(a => doors[a].kind == 'w' && Vector3.Dot(doors[a].outward, out_) > 0.9f).OrderByDescending(Meets).First(); int two = Meets(k); if (two >= 0) doors[k].at = (doors[k].at + doors[two].at) / 2; } var (at, o, kind) = doors[k]; o.y = 0; o.Normalize(); var f = new Vector2(at.x, at.z); var away = new Vector2(o.x, o.z);
                yield return Stay(f + away * 1.5f, -away, 0.5f); Shoot($"door-{v.name}-1-shut", at + o * 4.2f + Vector3.up * 1.6f + Vector3.Cross(Vector3.up, o) * 0.9f, at + Vector3.up * 1.1f, 60); string prompt = HudModel.Prompt; if (v.name.StartsWith("store-")) { yield return Secs(2.5f); Shoot($"door-{v.name}-0-front", at + o * 9 + Vector3.up * 2.2f + Vector3.Cross(Vector3.up, o) * 2, at + Vector3.up * 1.6f, 65); } if (v.name.StartsWith("home") || v.name is "terrace" or "semi") { yield return Secs(0.4f); var wnd = at + Vector3.Cross(Vector3.up, o) * (v.name == "terrace" ? 1.9f : 2.4f); Shoot($"door-{v.name}-0-window", wnd + o * 3.0f + Vector3.up * 1.6f, wnd + Vector3.up * 1.4f, 60); wnd = at - Vector3.Cross(Vector3.up, o) * 2.4f; Shoot($"door-{v.name}-0-window-b", wnd + o * 3.0f + Vector3.up * 1.6f, wnd + Vector3.up * 1.4f, 60); }
                float step = 0; foreach (var w_ in TownFootings.Ways(v.id)) if (w_.door == k) step = Mathf.Max(step, w_.reach); if (step > 0.3f) step += 0.9f;   /* from the bottom of its steps, not from under them */ Stand(f + away * (1.0f + step), -away); yield return Frames(6); for (float till = Time.realtimeSinceStartup + 1.5f + step; Time.realtimeSinceStartup < till && Vector2.Dot(new Vector2(P.pos.x, P.pos.z) - f, away) > 0.95f;) { Press(Key.W); rig.yaw = Mathf.Atan2(-away.x, -away.y) * Mathf.Rad2Deg; yield return null; } Release(Key.W); yield return Frames(20); yield return Tap(Key.E); float worst = 0; for (float till = Time.realtimeSinceStartup + 1.5f; Time.realtimeSinceStartup < till;) { worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; } Say($"  {v.name}: the door took {Doorways.Took:0.0} ms; longest frame after it {worst * 1000:0} ms"); Shoot($"door-{v.name}-2-open", at + o * 3.4f + Vector3.up * 1.6f + Vector3.Cross(Vector3.up, o) * 0.5f, at + Vector3.up * 1.1f - o, 60);
                Press(Key.W); float end = Time.realtimeSinceStartup + 4; while (Doorways.RoomAt(v.who, Here()) < 0 && Time.realtimeSinceStartup < end) { rig.yaw = Mathf.Atan2(-away.x, -away.y) * Mathf.Rad2Deg; yield return null; } yield return Secs(0.25f); Release(Key.W); yield return Frames(8); bool got = Doorways.RoomAt(v.who, Here()) >= 0; var cam = Camera.main.transform;
                Check(v.name + ": walked in", got, $"{v.id}, prompt \"{prompt}\", floor {Storeys.At(P.pos.x, P.pos.z):0.00}, outside {World.Land.At(f.x + away.x * 2, f.y + away.y * 2):0.00}, {1 / Time.smoothDeltaTime:0} fps"); if (!got) { Shoot($"door-{v.name}-stuck", cam.position, cam.position + cam.forward * 5, 60); yield return Gone(mid, v.who); continue; }
                Shoot($"door-{v.name}-3-inside", cam.position, cam.position + cam.forward * 5, 65); float turn = Mathf.Atan2(away.x, away.y) * Mathf.Rad2Deg; var l = Here(); bool shed = v.name == "shed"; Stand(f - away * (shed ? 0.55f : 1.0f), away); yield return Frames(10); Shoot($"door-{v.name}-4-looking-out", at - o * (shed ? 1.2f : 2.6f) + Vector3.up * 1.55f, at + o * 3 + Vector3.up * 1.2f, 70);
                // Go through something.
                if (Rummage.Near(Here(), out var by, out var face, out string done, out string what)) { float low_ = NetroFloors.At(P.pos.x, P.pos.z); Stand(by, face); NetroFloors.Set(new Vector3(by.x, low_, by.y)); yield return Frames(14); string says = HudModel.Prompt; yield return Tap(Key.E); yield return Secs(1.1f); Check(v.name + ": searched the " + what.ToLowerInvariant(), GameSession.Has(done), $"prompt \"{says}\""); Shoot($"door-{v.name}-7-searched", cam.position, cam.position + cam.forward * 5, 65); var home_ = f - away * (shed ? 0.55f : 1.0f); Stand(home_, away); NetroFloors.Set(new Vector3(home_.x, low_, home_.y)); yield return Frames(10); }
                // From one of its rooms to the next, and back.
                int nth = 0; foreach (var g in Doorways.Gates(v.who, v.id))
                {
                    nth++; foreach (bool back in new[] { false, true }) { var from = back ? g.to : g.from; var to = back ? g.from : g.to; var go_ = new Vector2(to.x - from.x, to.z - from.z).normalized; Stand(new Vector2(from.x, from.z), go_); NetroFloors.Set(from); yield return Frames(14); if (!back) Shoot($"door-{v.name}-5-through-{nth}", cam.position, cam.position + cam.forward * 5, 65); Press(Key.W); end = Time.realtimeSinceStartup + 4; while (Vector2.Dot(new Vector2(P.pos.x - to.x, P.pos.z - to.z), go_) < 0 && Time.realtimeSinceStartup < end) { rig.yaw = Mathf.Atan2(go_.x, go_.y) * Mathf.Rad2Deg; yield return null; } Release(Key.W); yield return Frames(12); int now = Doorways.RoomAt(v.who, Here()); Check(v.name + $": through to the next room{(back ? " and back" : "")} ({nth})", now == (back ? g.a : g.b), $"in room {now}, floor {Storeys.At(P.pos.x, P.pos.z):0.00}"); if (!back) Shoot($"door-{v.name}-6-beyond-{nth}", cam.position, cam.position + cam.forward * 5, 65); }
                }
                if (nth > 0) { Stand(f - away * 1.0f, away); NetroFloors.Set(new Vector3((f - away).x, at.y, (f - away).y)); yield return Frames(10); }
                // Up the stairs and down again, where there are any.
                if (Doorways.StairsAt(v.who, Here(), out var foot, out var head))
                {
                    yield return Secs(0.6f); var up = new Vector2(head.x - foot.x, head.z - foot.z).normalized; Stand(new Vector2(foot.x, foot.z), up); yield return Frames(10); float low = NetroFloors.At(P.pos.x, P.pos.z); Press(Key.W); end = Time.realtimeSinceStartup + 6; while (Vector2.Dot(new Vector2(P.pos.x - head.x, P.pos.z - head.z), up) < 0 && Time.realtimeSinceStartup < end) { rig.yaw = Mathf.Atan2(up.x, up.y) * Mathf.Rad2Deg; yield return null; } Release(Key.W); yield return Frames(20);
                    float high = NetroFloors.At(P.pos.x, P.pos.z); Check(v.name + ": up the stairs", high > head.y - 0.15f && Doorways.RoomAt(v.who, Here()) >= 0, $"{v.id}: from {low:0.00} to {high:0.00}, the landing's {head.y:0.00}, {1 / Time.smoothDeltaTime:0} fps"); Shoot($"door-{v.name}-6-upstairs", cam.position, cam.position + cam.forward * 5, 65);
                    Press(Key.W); end = Time.realtimeSinceStartup + 7; while (Vector2.Dot(new Vector2(P.pos.x - foot.x, P.pos.z - foot.z), up) > 0 && Time.realtimeSinceStartup < end) { rig.yaw = Mathf.Atan2(-up.x, -up.y) * Mathf.Rad2Deg; yield return null; } Release(Key.W); yield return Frames(20); high = NetroFloors.At(P.pos.x, P.pos.z); Check(v.name + ": down the stairs", high < foot.y + 0.4f, $"at {high:0.00}"); Stand(f - away * 1.0f, away); yield return Frames(10);
                }
                yield return Tap(Key.E); yield return Secs(1.6f); Press(Key.W); end = Time.realtimeSinceStartup + 1.2f; while (Time.realtimeSinceStartup < end) { rig.yaw = turn; yield return null; } Release(Key.W); yield return Frames(4); Check(v.name + ": shut behind you, it holds", Doorways.RoomAt(v.who, Here()) >= 0 || Vector2.Dot(new Vector2(P.pos.x, P.pos.z) - f, away) < 0.1f, $"{1 / Time.smoothDeltaTime:0} fps, {Vector2.Dot(new Vector2(P.pos.x, P.pos.z) - f, away):0.00} m from the door");
                Stand(f - away * (shed ? 0.55f : 1.0f), away); yield return Frames(6); yield return Tap(Key.E); yield return Secs(1.4f); Press(Key.W); end = Time.realtimeSinceStartup + 4; while (Vector2.Dot(new Vector2(P.pos.x, P.pos.z) - f, away) < 1.0f && Time.realtimeSinceStartup < end) { rig.yaw = turn; yield return null; } Release(Key.W); yield return Frames(6); Check(v.name + ": walked out again", Vector2.Dot(new Vector2(P.pos.x, P.pos.z) - f, away) >= 1.0f);
                Stand(f + away * 1.0f, -away); yield return Frames(6); yield return Tap(Key.E); yield return Secs(1.5f); yield return Gone(mid, v.who);
            }
            yield return Loft();
        }
        /// <summary>Your own house: up the ladder to the loft, about a bit, and down again; then the basement.</summary>
        IEnumerator Loft()
        {
            hud.CloseAll(); ctx.areas.Arrive("home", "loft", false); yield return Secs(2.5f); Check("loft: on the landing", GameSession.Area == "home", GameSession.Area); var cam = Camera.main.transform; Shoot("loft-1-landing", cam.position, cam.position + cam.forward * 5, 65); string prompt = HudModel.Prompt;
            yield return Tap(Key.E); yield return Secs(3); Check("loft: up the ladder", GameSession.Area == "attic", $"{GameSession.Area}, prompt \"{prompt}\", {1 / Time.smoothDeltaTime:0} fps"); if (GameSession.Area != "attic") yield break; Shoot("loft-2-up", cam.position, cam.position + cam.forward * 5, 65);
            var was = Here(); rig.yaw += 0; Press(Key.W); yield return Secs(1.1f); Release(Key.W); yield return Frames(10); Check("loft: room to walk", (Here() - was).magnitude > 1, $"{(Here() - was).magnitude:0.0} m"); rig.yaw += 150; yield return Secs(0.6f); Shoot("loft-3-back", cam.position, cam.position + cam.forward * 5, 65);
            ctx.areas.Arrive("attic", "ladder", false); yield return Secs(1.5f); yield return Tap(Key.E); yield return Secs(3); Check("loft: down again", GameSession.Area == "home", GameSession.Area); ctx.areas.Arrive("basement", "stairs", false); yield return Secs(2.5f); Shoot("loft-4-basement", cam.position, cam.position + cam.forward * 5, 65); Check("basement: there", GameSession.Area == "basement");
        }
        Vector3 Here() => new Vector3(P.pos.x, 0, P.pos.z);
        IEnumerator Gone(Vector3 mid, int who) { Stand(new Vector2(mid.x, mid.z) + Vector2.one * 90, Vector2.up); yield return Frames(12); Check("put back when you've gone", !Doorways.Standing(who), Doorways.Live + " places nearby"); }
    }
}
#endif
