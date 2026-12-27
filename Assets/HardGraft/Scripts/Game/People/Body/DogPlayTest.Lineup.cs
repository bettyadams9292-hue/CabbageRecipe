#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using HardGraft.Game.People;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Parts "lineup" and "lineup2" (half the town each): everyone the town can send past you, stood still in the street a few at a time in the new bodies,
    /// measured and pictured from the front, the back and close up. The one to look through after anything that changes a body, a garment or hair.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        /// <summary>Someone stood on a spot, posed by the game's own animator.</summary>
        sealed class Townie : MonoBehaviour
        {
            public Fighter f; public HumanRigView view; public float ground;
            void Update() { if (view != null) view.Render(Time.deltaTime, Time.time, ground); }
        }
        static int standIn = 91000;
        static Townie StandIn(PersonLook look, Vector3 at, Vector3 facing, string pose = null)
        {
            var f = new Fighter(new FighterConfig { id = standIn++, name = look.entry.prefab.name, team = "neutral", attributes = Attributes.All(4), level = 1, style = GameData.Combat.Style("street") }) { background = true, ambientPose = pose };
            f.pos = f.prevPos = f.drawPos = new V3(at.x, 0, at.z); f.fwd = new V2(facing.x, facing.z); f.state = "idle"; var v = HumanRigView.Create(f, look.entry.prefab, look.entry.info.text);
            var s = v.gameObject.AddComponent<Townie>(); s.f = f; s.view = v; s.ground = at.y; v.Render(0.016f, Time.time, at.y); return s;
        }

        IEnumerator Lineup(int half)
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25);
            int bare = 0; PeopleBridge.Said = x => { if (x.StartsWith("UNDRESSED")) bare++; }; var lib = FindAnyObjectByType<CharacterLibrary>(); var looks = lib.others.Where(e => e != null && e.Valid).GroupBy(e => e.info.text).Select(g => PeopleLooks.Read(g.First())).Where(l => l != null).ToList(); Say(looks.Count + " looks"); int from = looks.Count * half / 2, to = looks.Count * (half + 1) / 2;
            const int ROW = 7; var all = new List<Sizes>(); var cam = Camera.main.transform; int n = from; float slow = 0;
            for (int i = from; i < to; i += ROW)
            {
                Vector3 fwd = Vector3.ProjectOnPlane(cam.forward, Vector3.up).normalized, right = Vector3.Cross(Vector3.up, fwd), feet = GameData.ToUnity(P.pos); feet.y = Mine.transform.position.y; var row = new List<Townie>();
                for (int k = i; k < Mathf.Min(to, i + ROW); k++) row.Add(StandIn(looks[k], feet + fwd * 2.4f + right * ((k - i) - (ROW - 1) / 2f) * 1.1f, -fwd));
                float t0 = Time.realtimeSinceStartup; yield return Until(() => row.All(s => PeopleBridge.Body(s.view) != null), 20); slow = Mathf.Max(slow, Time.realtimeSinceStartup - t0); yield return Secs(0.5f); yield return new WaitForEndOfFrame();
                foreach (var s in row)
                {
                    string id = (n++).ToString("00"); if (PeopleBridge.Body(s.view) == null) { Check(s.f.name + " has a body", false); continue; } var z = Measured(s.view); if (z != null) { z.who = id + " " + z.who; all.Add(z); }
                    Them(s.view, "l" + id + "a", 0.9f, 0.05f, 3.3f, 0.93f, 34); Them(s.view, "l" + id + "b", -0.9f, 0.05f, -3.3f, 0.93f, 34); Them(s.view, "l" + id + "c", 0.42f, 0.02f, 0.95f, (z != null ? z.eye : 1.6f) - 0.06f, 32);
                }
                foreach (var s in row) Destroy(s.gameObject); yield return Secs(0.1f);
            }
            Say("| who | | height, to the skull | to the top of the hair | head, chin to crown | heads tall | head width | shoulder joints apart | across the shoulders and arms | eyes | hips | knees | soles, mm |"); foreach (var z in all) Say(SizeRow(z)); Say($"slowest row of {ROW}: {slow:0.0} s"); Judge(all); Check("nobody's put together without their clothes", bare == 0, bare.ToString());
        }

        static string SizeRow(Sizes z) => $"| {z.who} | {(z.woman ? "woman" : "man")} | {z.Tall:0.000} | {z.crown - z.sole:0.000} | {z.Head:0.000} | {z.Tall / z.Head:0.0} | {z.headWide:0.000} | {z.shoulders:0.000} | {z.wide:0.000} | {z.eye:0.000} | {z.hip:0.000} | {z.knee:0.000} | {z.sole * 1000:0} |";

        /// <summary>What an adult's sizes may be, and the doors they've to go through.</summary>
        void Judge(List<Sizes> all)
        {
            bool In(float x, float a, float b) => x >= a && x <= b; string Range(System.Func<Sizes, float> f) => all.Min(f).ToString("0.000") + " to " + all.Max(f).ToString("0.000"); void Each(string what, System.Func<Sizes, float> f, float a, float b) { var bad = all.Where(z => !In(f(z), a, b)).Select(z => z.who + " " + f(z).ToString("0.000")).ToList(); Check(what, bad.Count == 0, Range(f) + (bad.Count > 0 ? "; out: " + string.Join(", ", bad.Take(8)) : "")); }
            Each("everyone's an adult's height", z => z.Tall, 1.5f, 1.98f); Each("heads are the right size for their bodies (heads tall)", z => z.Tall / z.Head, 6.8f, 8.3f); Each("head width", z => z.headWide, 0.13f, 0.18f);
            Each("shoulders are right for their height", z => z.shoulders / z.Tall, 0.16f, 0.24f); Each("hips are about half way up", z => z.hip / z.Tall, 0.46f, 0.56f); Each("nobody's sunk in or floating", z => z.sole, -0.02f, 0.015f);
            float tall = all.Max(z => z.crown - z.sole); Check("the tallest goes through every door", tall < INSIDE_DOOR - 0.05f, $"{tall:0.000} under {INSIDE_DOOR:0.00} indoors and {STREET_DOOR:0.00} on the street"); Check("and the widest", all.Max(z => z.wide) < DOOR_WIDE - 0.1f, all.Max(z => z.wide).ToString("0.000"));
        }
    }
}
#endif
