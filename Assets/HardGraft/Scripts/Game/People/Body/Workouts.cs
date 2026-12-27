using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Game.Dogs;
using HardGraft.Game.Look;
using HardGraft.Game.UI;
using HardGraft.Game.World;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People.Body
{
    /// <summary>
    /// Working out, wherever you're stood: You > Training. It's the only thing that puts on strength and muscle. Each rep's done by
    /// holding BLOCK and letting go in the green, and your body does the rep as you do. Running counts too, by the metre.
    /// </summary>
    public sealed class WorkoutSystem : GameSystem
    {
        public static WorkoutSystem Current { get; private set; }
        public Training Mine { get; private set; } = new Training();
        public Training.Exercise Now { get; private set; }
        public Training.Lift Game { get; private set; }
        public Training.Done Last { get; private set; }
        FightWorld.Actor yours; HumanRigView body; DrillStrip strip; PlayerInput heard; readonly List<GameObject> kit = new List<GameObject>();
        bool held, ourLead; int told; double metres, clock = -1; readonly List<string> stretches = new List<string>(); float ending;
        /// <summary>For tests: a hand on the button.</summary>
        public System.Func<Training.Lift, bool> Hand;

        public override string SaveKey => "training";
        public override void Boot() { Current = this; GameSession.FatigueNow = () => Current != null ? Current.Mine.fatigue : 0; }
        public override void NewGame() { Stop(null); Mine = new Training(); metres = 0; stretches.Clear(); }
        public override JToken Save() => JObject.FromObject(new { Mine.xp, Mine.fatigue, Mine.sessions });
        public override void Load(JToken saved)
        {
            Stop(null); var m = new Training(); if (saved is JObject j)
            {
                double N(JToken t, double max) => t != null && (t.Type == JTokenType.Float || t.Type == JTokenType.Integer) && !double.IsNaN((double)t) ? System.Math.Max(0, System.Math.Min(max, (double)t)) : 0;
                if (j["xp"] is JObject x) foreach (var p in x.Properties()) if (Muscles.Tracks.ContainsKey(p.Name)) m.xp[p.Name] = N(p.Value, 1e6);
                m.fatigue = N(j["fatigue"], 100); m.sessions = (int)N(j["sessions"], 1e6);
            }
            Mine = m;
        }
        public static int Rank(string track) => GameSession.Data.upgrades.TryGetValue(track, out var r) ? r : 0;

        /// <summary>Why not, or null.</summary>
        public string Wont(Training.Exercise e)
        {
            var p = Ctx.Player; if (Now != null) return "One thing at a time.";
            if (p == null || p.IsKO || GameSession.Locked || !p.IsFree || DogSystem.Current?.Session != null) return "Not now.";
            if (Mine.fatigue >= Training.TOO_TIRED) return "Too tired (" + Mathf.RoundToInt((float)Mine.fatigue) + "%). Rest and come back.";
            foreach (var a in Ctx.world.Actors) if (a.fighter != p && !a.fighter.background && a.fighter.team != p.team && !a.fighter.IsKO && a.fighter.dog == null && new V2(a.fighter.pos.x - p.pos.x, a.fighter.pos.z - p.pos.z).Length < 14) return "Not with that lot about.";
            return null;
        }

        public string Begin(string id)
        {
            var e = Training.All.FirstOrDefault(x => x.id == id); if (e == null) return "No such thing."; var no = Wont(e); if (no != null) return no;
            foreach (var a in Ctx.world.Actors) if (a.fighter == Ctx.Player) { yours = a; body = a.human; } if (body == null) return "Not now.";
            // The dog's let off to mooch about: you can't do a press-up holding a lead.
            var d = DogSystem.Current; ourLead = d != null && d.Pet != null && !d.OffLead; if (ourLead) { d.OffLead = true; d.Pet.dog.pet.stay = true; }
            Now = e; Game = new Training.Lift(e.reps, Rank(e.track), () => Random.value); told = 0; ending = 0; strip = new DrillStrip(e.name);
            yours.drive = Drive; heard = PlayerInput.Current; if (heard != null) heard.OnMenu += Called;
            body.animator.activityAt = 0; if (id == "dumbbells") Weights(); return null;
        }
        void Called(MenuAction m, InputSource from, bool fightKey) { if (m == MenuAction.Bail && Now != null) Stop("You leave it there."); }

        CommandFrame Drive(int frame)
        {
            var c = PlayerInput.Current != null ? PlayerInput.Current.Consume(Ctx.world.cameraRig != null ? Ctx.world.cameraRig.yaw : 0) : new CommandFrame(); held = c.Block; return new CommandFrame();
        }

        public override void OnSim(SimEvent e)
        {
            if (Now != null && (e.Type == "hit:landed" || e.Type == "hit:blocked") && (e.Hit?.Target ?? e.Other) == Ctx.Player) Stop("Training’s over: trouble.");
        }

        public override void Tick(float dt)
        {
            // A night's sleep, or anything else that takes hours, and you're fresh.
            double now = GameSession.Data.clock; if (clock >= 0 && now - clock > 240) Mine.fatigue = 0; clock = now; if (Now == null) Mine.Rest(dt);
            var p = Ctx.Player; if (p == null) return;
            if (Now == null) { Road(p, dt); return; }
            if (p.IsKO || GameSession.Locked || !p.IsFree && p.state != "block") { Stop("Training’s over."); return; }
            double was = Game.height; Game.Tick(dt, Hand != null ? Hand(Game) : held); int rep = Mathf.Min(Game.grades.Count - (Game.lowering ? 1 : 0), Now.reps - 1); if (rep < 0) rep = 0;
            p.activity = Now.acts[rep / Mathf.Max(1, Mathf.CeilToInt(Now.reps / (float)Now.acts.Length))]; Pose(p.activity, rep, dt);
            if (Game.told != told) { told = Game.told; string g = Game.grades[Game.grades.Count - 1]; strip.Say(Game.said, g != "miss"); if (g == "perfect") Sound.Sounds.Play("breath", 0.25f); }
            strip.Set(Game.lowering ? "And back." : "Hold BLOCK, let go in the green.", Mathf.Min(Game.grades.Count + 1, Now.reps) + " / " + Now.reps);
            strip.Bar((float)Game.height, (float)(Game.target - Game.width / 2), (float)(Game.target + Game.width / 2));
            if (Game.Over && !Game.lowering && (ending += dt) > 0.35f) Finish();
        }

        // Where in its clip each rep starts and where it's at its hardest, seconds, one arm and then the other where they take turns: the body goes as far as the bar does.
        static readonly Dictionary<string, (float rest, float hard)[]> Reps = new Dictionary<string, (float, float)[]>
        {
            ["curl"] = new[] { (1.9f, 0.82f), (2.5f, 3.67f) }, ["raises"] = new[] { (0.1f, 1.2f), (3.3f, 4.2f) }, ["squat"] = new[] { (0.05f, 1.26f) }, ["pushup"] = new[] { (0.06f, 0.78f) }, ["burpee"] = new[] { (0f, 1.55f) },
        };
        const float BURPEE = 3.1f;
        float punches, let;
        void Pose(string act, int rep, float dt)
        {
            // Punches don't stop half way: hands keep going while you do.
            if (!Reps.TryGetValue(act, out var goes)) { if (Game.holding || Game.lowering) punches += dt; body.animator.activityAt = punches; return; }
            var (rest, hard) = goes[rep % goes.Length]; float h = (float)Game.height; if (!Game.lowering) let = h;
            // Down off a burpee's a different thing from up into it.
            if (act == "burpee" && Game.lowering && let > 0.5f) { body.animator.activityAt = Mathf.Lerp(BURPEE, hard, h / let); return; }
            body.animator.activityAt = Mathf.Lerp(rest, hard, h / 0.8f);
        }

        void Finish()
        {
            var e = Now; var grades = Game.grades.ToList(); Stop(null); Give(e, grades, false);
            GameClock.passMinutes(e.minutes); GameSession.Callout(Last.well > 0.7 ? "Proper graft" : Last.well > 0.4 ? "Good session" : Last.well > 0.1 ? "Scrappy" : "Not today", Last.well > 0.4 ? "big" : "info");
        }

        void Give(Training.Exercise e, List<string> grades, bool quiet)
        {
            int rank = Rank(e.track); var d = Last = Mine.Finish(e, grades, rank);
            if (d.ranks > 0) { MuscleSystem.Known(e.track, d.rank); GameSession.Data.upgrades[e.track] = d.rank; if (Ctx.Player != null) GameSession.ApplyModifiers(Ctx.Player); }
            foreach (var w in e.works) MuscleSystem.Train(w, d.well / System.Math.Sqrt(e.works.Length));
            string name = ItemData.Upgrades.TryGetValue(e.track, out var u) ? u.name : e.track;
            if (d.ranks > 0) GameSession.Toast(name + " up: rank " + d.rank, "good"); else if (!quiet) GameSession.Toast(rank >= Training.TOP ? name + " is as high as it goes" : name + " +" + d.xp + " (" + Mathf.RoundToInt((float)Mine.xp[e.track]) + " of " + Training.Need(rank) + ")", d.xp > 0 ? "good" : "info");
            GameSession.Notify();
        }

        void Road(Fighter p, float dt)
        {
            double pace = System.Math.Sqrt(p.vel.x * p.vel.x + p.vel.z * p.vel.z); if (!p.running || pace < 3 || Mine.fatigue >= Training.TOO_TIRED) return;
            if ((metres += System.Math.Min(pace, 9) * dt) < Training.STRETCH) return; metres -= Training.STRETCH; stretches.Add("good");
            if (stretches.Count >= Training.Run.reps) { Give(Training.Run, stretches.ToList(), true); stretches.Clear(); }
        }

        public void Stop(string say)
        {
            if (Now == null) return; Now = null; Game = null; strip?.Close(); strip = null; held = false;
            if (yours != null) { yours.drive = null; if (yours.fighter != null) yours.fighter.activity = null; } yours = null; if (body != null && body.animator != null) body.animator.activityAt = null; body = null;
            if (heard != null) heard.OnMenu -= Called; heard = null; foreach (var k in kit) if (k != null) Object.Destroy(k); kit.Clear();
            var d = DogSystem.Current; if (ourLead && d != null) { if (d.Pet != null) d.Pet.dog.pet.stay = false; d.OffLead = false; } ourLead = false;
            if (say != null) GameSession.Toast(say, "info");
        }

        // ------------------------------------------------------------------ a dumbbell in each hand
        void Weights()
        {
            var b = PeopleBridge.Body?.Invoke(body); if (b == null) return;
            foreach (var s in new[] { "Left", "Right" })
            {
                if (!b.TryGetValue(s + "Hand", out var hand) || !b.TryGetValue(s + "HandFinger04_01", out var first) || !b.TryGetValue(s + "HandFinger01_01", out var last) || !b.TryGetValue(s + "HandFinger03_01", out var mid) || !b.TryGetValue(s + "HandFinger03_02", out var bend)) continue;
                var w = new GameObject("Dumbbell"); var iron = InteriorKit.Mat("#24262a", 0.45f, 0.6f); var grip = InteriorKit.Mat("#8d9096", 0.35f, 0.9f);
                void Part(float at, float r, float half, Material m) { var g = GameObject.CreatePrimitive(PrimitiveType.Cylinder); Object.Destroy(g.GetComponent<Collider>()); g.transform.SetParent(w.transform, false); g.transform.localPosition = Vector3.up * at; g.transform.localScale = new Vector3(r * 2, half, r * 2); g.GetComponent<Renderer>().sharedMaterial = m; }
                Part(0, 0.014f, 0.075f, grip); foreach (float x in new[] { -1f, 1f }) { Part(x * 0.085f, 0.046f, 0.022f, iron); Part(x * 0.112f, 0.036f, 0.008f, iron); }
                // Across the palm, in the crook of the fingers.
                var across = (first.position - last.position).normalized; var palm = Vector3.Cross(across, (mid.position - hand.position).normalized); if (Vector3.Dot(palm, bend.position - mid.position) < 0) palm = -palm;
                w.transform.SetPositionAndRotation(Vector3.Lerp(hand.position, mid.position, 0.9f) + palm * 0.028f, Quaternion.FromToRotation(Vector3.up, across)); w.transform.SetParent(hand, true); kit.Add(w);
            }
        }

        // ------------------------------------------------------------------ the page
        public void Open()
        {
            var g = new GameScreen(); var p = ScreenKit.Page(g, "Training", kicker: "Nobody gives you strength", theme: "gym");
            p.Copy("Strength and muscle only come from work. Hold BLOCK through each rep and let go in the green. The tireder you are, the less you get out of it.");
            p.Bar("Tiredness", (float)Mine.fatigue / 100, Mathf.RoundToInt((float)Mine.fatigue) + "%");
            foreach (var e in Training.All.Append(Training.Run))
            {
                var x = e; int rank = Rank(x.track); string track = ItemData.Upgrades.TryGetValue(x.track, out var u) ? u.name : x.track; double had = Mine.xp.TryGetValue(x.track, out var v) ? v : 0;
                string sub = x.text + "  " + track + " " + (rank >= Training.TOP ? "is as high as it goes." : "rank " + rank + ", " + Mathf.RoundToInt((float)had) + " of " + Training.Need(rank) + " to the next.");
                if (x == Training.Run) { p.Row(x.name, sub, "Just run", null, null); continue; }
                var no = Wont(x); p.Row(x.name, no ?? sub, x.minutes + " min", no != null ? "Not now" : "Train", no != null ? (System.Action)null : () => { Hud.Current.CloseAll(); var w = Begin(x.id); if (w != null) GameSession.Toast(w, "info"); });
            }
            p.Section("Your build"); if (MuscleSystem.Current != null) foreach (var m in Muscles.Groups) p.Bar(char.ToUpperInvariant(m[0]) + m.Substring(1), (float)MuscleSystem.Current.Mine[m], Mathf.RoundToInt((float)MuscleSystem.Current.Mine[m] * 100) + "%");
            (Ctx?.hud != null ? Ctx.hud : Hud.Current)?.Open(g);
        }
    }
}
