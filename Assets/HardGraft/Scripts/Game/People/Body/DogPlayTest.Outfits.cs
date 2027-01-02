#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Game.Look;
using HardGraft.Game.People;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>Parts "outfits:winter", "outfits:summer" and so on: people who live here, stood in rows on the high street in what they'd have on that Saturday, pictured from the front and the back. FashionCheck does the counting; this is for looking at.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Outfits(string season)
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("high_street", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            int bare = 0; PeopleBridge.Said = x => { if (x.StartsWith("UNDRESSED")) bare++; }; int week = System.Array.IndexOf(new[] { "autumn", "winter", "spring", "summer" }, season); double clock = ((week * 4 + 1) * 7 + 5) * GameClock.MINUTES_A_DAY + 13 * 60;
            Check("it's the season asked for", Climate.Season(clock) == season, $"day {GameClock.dayOf(clock)}, a {GameClock.dayName(clock)}, {Climate.Season(clock)}, {Climate.Temperature(clock, 0):0.0} degrees and feels {Climate.Feels(clock, 0):0.0}");
            var town = Townsfolk.Now.All.Where(p => !p.street).ToList(); Say($"  {town.Count} people with no uniform, {town.Count(p => p.Woman)} of them women, from {string.Join(", ", town.GroupBy(p => p.homeDistrict ?? "nowhere").OrderByDescending(g => g.Count()).Select(g => g.Key + " " + g.Count()))}");
            // Everyone's turn comes by their number, each season's rows a different lot, and no face twice in a row.
            var pick = town.OrderBy(p => PeopleData.hash01("row:" + season + p.id)).ToList(); const int ROW = 7; var cam = Camera.main.transform; var used = new HashSet<PersonLook>(); var signs = new HashSet<string>(); Say("| row | who | age | does | lives | from | taste | outfit | on top | legs | feet | extras |"); Say("|---|---|---|---|---|---|---|---|---|---|---|---|");
            var sex = new Dictionary<Townie, bool>(); var tall = new[] { new List<float>(), new List<float>() };
            for (int r = 0; r < 3; r++)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, fwd), feet = GameData.ToUnity(P.pos); feet.y = Mine.transform.position.y; var row = new List<Townie>(); used.Clear();
                while (row.Count < ROW && pick.Count > 0)
                {
                    var p = pick.FirstOrDefault(x => !used.Contains(x.look)); if (p == null) break; pick.Remove(p); used.Add(p.look); var s = StandIn(p.look, feet + fwd * 3.2f + right * (row.Count - (ROW - 1) / 2f) * 0.95f, -fwd); s.view.Stand(p.Tall); s.view.Dress(p.Dressed(s.view.Own, null, clock, 0, signs.Contains)); signs.Add(p.wearing.Sign); row.Add(s); sex[s] = p.Woman;
                    string I(Fashion.Item i) => i.colour + " " + i.worn.id + (i.wants.made ? "" : " (for " + i.wants.id + ")"); Say($"| {r} | {p.Full}, {(p.Woman ? "woman" : "man")} | {p.age} | {p.job} | {p.homeDistrict} | {p.Closet.origin} | {p.Closet.family} | {p.wearing.outfit} | {I(p.wearing.top)} | {I(p.wearing.legs)} | {I(p.wearing.shoes)} | {string.Join(" ", p.wearing.extras)} |");
                }
                yield return Until(() => row.All(s => PeopleBridge.Body(s.view) != null), 25); yield return Secs(0.6f); yield return new WaitForEndOfFrame(); foreach (var s in row) { var b = PeopleBridge.Body(s.view); tall[sex[s] ? 1 : 0].Add((b["Head"].position.y - s.view.transform.position.y) / HumanRigView.CROWN); } var mid = feet + fwd * 3.2f;
                Row(row, season + r + "-front", mid - fwd * 6.4f + Vector3.up * 1.25f, mid + Vector3.up * 0.9f); Row(row, season + r + "-back", mid + fwd * 6.4f + Vector3.up * 1.25f, mid + Vector3.up * 0.9f);
                foreach (var s in row) Destroy(s.gameObject); yield return Secs(0.1f);
            }
            if (tall.All(x => x.Count > 2)) { float m = tall[0].Average(), w = tall[1].Average(); Check("the women are as tall beside the men as they are in life", w / m is > 0.89f and < 0.96f && m is > 1.68f and < 1.83f && w is > 1.55f and < 1.69f, $"{m:0.00} m for men ({tall[0].Min():0.00} to {tall[0].Max():0.00}), {w:0.00} for women ({tall[1].Min():0.00} to {tall[1].Max():0.00}), {w / m:0.000}"); }
            Check("nobody's put together without their clothes", bare == 0, bare.ToString());
        }
        void Row(List<Townie> row, string name, Vector3 from, Vector3 at)
        {
            if (row.Any(s => !Clothed(s.view))) { Check(name + ": everyone's dressed", false, "not pictured"); return; }
            var hid = Mine.GetComponentsInChildren<Renderer>().Concat(PeopleBridge.Body(Mine)["Hips"].root.GetComponentsInChildren<Renderer>()).Where(r => r.enabled).Distinct().ToList(); foreach (var r in hid) r.enabled = false;
            var go = new GameObject("people camera"); var cam = go.AddComponent<Camera>(); cam.CopyFrom(Camera.main); cam.fieldOfView = 24; cam.nearClipPlane = 0.05f; go.transform.position = from; Graded(go); go.transform.LookAt(at); const int W = 2400, H = 800;
            var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(W, H, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, W, H), 0, 0);
            File.WriteAllBytes(Path.Combine(folder, name + ".jpg"), t.EncodeToJPG(90)); RenderTexture.active = null; cam.targetTexture = null; DestroyImmediate(rt); DestroyImmediate(t); DestroyImmediate(go); foreach (var r in hid) if (r != null) r.enabled = true;
        }
    }
}
#endif
