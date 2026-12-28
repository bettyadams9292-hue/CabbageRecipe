using System;
using System.Collections.Generic;
using Newtonsoft.Json;

namespace HardGraft.Sim
{
    /// <summary>What a grappling move does with a hold (Resources/Data/holds.json).</summary>
    public sealed class HoldInfo
    {
        /// <summary>Who does what with their body: a name in grapple_keys.txt. turns: every other one's this instead.</summary>
        public string pair, turns;
        /// <summary>The same move out of another hold, where it's not done the same way: that hold's name, and what it is from there.</summary>
        public System.Collections.Generic.Dictionary<string, string> own;
        public string act;              // strike | throw | takedown | submission | shift | escape
        public string[] from, buttons;
        /// <summary>Styles that teach it, and from which rank.</summary>
        public Dictionary<string, int> styles;
        /// <summary>The hold it leaves them in; none: what they were in, or for a throw or a clean break none at all.</summary>
        public string to;
        /// <summary>swap: the one underneath ends up in charge. over: they've gone right over, and the hold's measured from the other end now.</summary>
        public bool swap, over;
        /// <summary>The one who's held does it.</summary>
        public bool held;
        public float power = 1, odds = 1;
        public bool choke, leg;
    }

    public sealed class HoldPlace { public string phase; public int frames; public float escape = 1; public string down = ""; }

    public sealed class HoldsData
    {
        public Dictionary<string, HoldPlace> holds; public Dictionary<string, MoveData> moves; public Dictionary<string, string> shots;
        public Dictionary<string, Dictionary<string, MoveData>> grabs; public Dictionary<string, Over> @base;
        /// <summary>Where each sequence leaves someone's hips, metres in the frame it's written in: x to the left, z, the way they'd get up facing (degrees), 1 if they're face down.</summary>
        public Dictionary<string, float[]> ends;
        public sealed class Over { public int startup, active, recovery; public HoldInfo hold; }
    }

    /// <summary>What two people in one another's grip have between them. Both their links point at the same one.</summary>
    public sealed class HoldTie
    {
        public string hold = "clinch";
        /// <summary>The hold's measured from the held one's end.</summary>
        public bool flip;
        /// <summary>What's being done just now, by whom, and how many times something has been.</summary>
        public MoveData doing; public Fighter actor; public string pair; public int seq;
        /// <summary>The choke or lock that's on, and how far it's got (0..100).</summary>
        public MoveData sub; public float squeeze;
        /// <summary>Frames since they settled into it.</summary>
        public int since;
        /// <summary>Frames since one of them first got hold of the other, whatever's changed since, and since the one underneath was last on top.</summary>
        public int age, under;
        public int turn;
        /// <summary>Frames left of a try at getting out that didn't come off.</summary>
        public int heave;
        /// <summary>How far apart they were when it started: drawn in over a few frames.</summary>
        public float apart;
    }

    /// <summary>
    /// Put down somewhere other than where they stood, or got up from there: what the body was doing, seen from where they are now. The
    /// view takes it up from there (Anim/FighterAnimator.cs) so nobody jumps.
    /// </summary>
    public sealed class Laid
    {
        public string seq;
        /// <summary>Where they are now, in the frame the sequence is played in, and in the one they had a moment ago.</summary>
        public double x, z, yaw, wasX, wasZ, wasYaw;
        /// <summary>On the floor, not knelt over someone; and face down.</summary>
        public bool flat, front;
        /// <summary>Where the sequence had got to, and the frames it has left.</summary>
        public double from = 2; public int left;
    }

    public static partial class Grapple
    {
        public const float GAP = 0.48f;
        const float RAD = (float)(Math.PI / 180);

        static HoldsData Data => CombatData.Current?.Holds;

        /// <summary>How they come together, for the new holds. Null: the original's two (the clinch and the floor) and nothing else.</summary>
        static HoldTie Tie(Fighter a, Fighter b) => Data == null ? null : new HoldTie { apart = a.DistTo(b) };

        /// <summary>Nothing in the way: for when whoever's breaking it up has no floor plan to hand (the next step keeps them out of the walls).</summary>
        static readonly IArena Open = new Nowhere();
        sealed class Nowhere : IArena { public void Clamp(ref V3 p, float r, bool neutral) { } public bool Blocked(float x, float z, float r) => false; public bool NearWall(float x, float z, float d) => false; }

        /// <summary>Gone in for the legs and got them: straight into the takedown.</summary>
        internal static bool Shot(Fighter f, Fighter other, MoveData grab, int frame, EventBus bus)
        {
            if (Data == null || !Data.shots.TryGetValue(grab.id, out var id) || !Data.moves.TryGetValue(id, out var m)) return false;
            Start(f, other, "clinch", frame, bus); if (f.grapple == null) return true; Do(f, m, frame, bus); return true;
        }

        static HoldPlace Place(HoldTie t) => Data.holds[t.hold];
        /// <summary>Whether it can be done from there: where they were as they made their mind up may not be where they are now.</summary>
        static bool From(MoveData m, string hold) => m.hold.from == null || m.hold.from.Length == 0 || Array.IndexOf(m.hold.from, hold) >= 0;

        /// <summary>What a button does from where they are ("lp" hit, "hp" hit hard, "lk" throw or move on, "hk" choke or lock, "esc" get out). One thing each, whichever way they're leaning.</summary>
        public static MoveData Find(Fighter f, string button)
        {
            var link = f.grapple; var tie = link?.tie; if (tie == null) return null; bool held = link.role == "held"; var st = f.style;
            MoveData Look(string b)
            {
                foreach (var m in Data.moves.Values)
                    if ((m.hold.held || m.hold.act == "escape") == held && Array.IndexOf(m.hold.from, tie.hold) >= 0 && Array.IndexOf(m.hold.buttons, b) >= 0 && Knows(f, m)) return m;
                return null;
            }
            if (!held && Own(st, tie.hold, button, f.TechLevel(st.id) >= 3) is MoveData own) return own;
            // Not learned how to get round behind someone: it's the throw, as the original had it.
            return Look(button) ?? (!held && tie.hold == "clinch" && button == "hk" ? Own(st, "clinch", "lk", false) : null);
        }

        static bool Knows(Fighter f, MoveData m)
        {
            if (m.hold.styles == null) return true;
            return m.hold.styles.TryGetValue(f.style.id, out int need) && f.KnowsMoves(f.style.id) >= need;
        }

        /// <summary>What the original's style has on the plain button here.</summary>
        static MoveData Own(StyleData st, string hold, string button, bool advanced)
        {
            string id = null;
            if (hold == "clinch") id = button == "lp" ? st.clinch.strike : button == "lk" ? st.clinch.throwMove : button == "hp" ? (advanced ? st.clinch.power : st.clinch.strike) : null;
            else if (button == "lp") id = st.ground?.strike;
            else if (button == "hk" && advanced) id = st.ground?.submission;
            var m = id != null ? st.Move(id) : null; return m?.hold != null && Array.IndexOf(m.hold.from, hold) >= 0 ? m : null;
        }

        /// <summary>What a style has from a hold, button and all, and the rank it's taught at: for the move list.</summary>
        public static List<(string button, MoveData move, int rank)> Taught(StyleData st, string hold)
        {
            var o = new List<(string, MoveData, int)>(); if (Data == null) return o;
            foreach (var b in new[] { "lp", "hp", "lk", "hk" }) if (Own(st, hold, b, true) is MoveData own) o.Add((b, own, b == "hk" || b == "hp" ? 3 : 1));
            foreach (var m in Data.moves.Values) if (Array.IndexOf(m.hold.from, hold) >= 0 && (m.hold.styles == null ? 1 : m.hold.styles.TryGetValue(st.id, out int need) ? need : 0) is int r && r > 0) foreach (var b in m.hold.buttons) if (!o.Exists(x => x.Item1 == b && (x.Item2.hold.held || x.Item2.hold.act == "escape") == (m.hold.held || m.hold.act == "escape") && x.Item3 <= r)) { o.Add((b, m, r)); break; }
            return o;
        }

        /// <summary>Everything they could do from here, for somebody deciding (Sim/FighterAI.cs) and the move list.</summary>
        public static List<MoveData> Options(Fighter f)
        {
            var o = new List<MoveData>(); if (f.grapple?.tie == null) return o; bool held = f.grapple.role == "held";
            foreach (var b in held ? new[] { "esc", "lp" } : new[] { "lp", "hp", "lk", "hk" }) { var m = Find(f, b); if (m != null && !o.Contains(m)) o.Add(m); }
            // On their back with their legs round them, they've a guard to work from too.
            if (held && f.grapple.tie.hold == "guard_top") foreach (var m in Data.moves.Values) if (!m.hold.held && Array.IndexOf(m.hold.from, "guard") >= 0 && m.hold.act != "strike" && Knows(f, m)) o.Add(m);
            return o;
        }

        /// <summary>What somebody like them would go for from here: a boxer hits, a wrestler puts you on your back, a jiu-jitsu fighter's after your neck.</summary>
        public static string Pick(Fighter f, Rng rng)
        {
            var link = f.grapple; var foe = link.partner; bool held = link.role == "held", ground = link.phase == "ground"; float craft = f.style.grappleSkill; bool tired = foe.vitals.stamina / foe.vitals.MaxStamina < 0.5f;
            var all = Options(f); if (all.Count == 0) return null; float sum = 0; var w = new float[all.Count];
            for (int i = 0; i < all.Count; i++)
            {
                var m = all[i]; if (m.staminaCost > 0 && f.vitals.stamina < m.staminaCost * 1.2f) continue;
                w[i] = m.hold.act == "strike" ? (held ? 0.5f : ground ? 1.6f : 1.2f) : m.hold.act == "submission" ? 0.1f + craft + (tired ? 0.8f : 0) : m.hold.act == "escape" ? 2 : m.hold.act == "shift" ? 0.15f + 0.7f * craft : 0.5f + craft;
                // Buttons that share a move with several ways in don't count for more than the rest of their kind.
                int kin = 0; foreach (var o in all) if (o.hold.act == m.hold.act) kin++; w[i] /= (float)Math.Sqrt(kin); sum += w[i];
            }
            if (sum <= 0) return null; float r = (float)rng.Next() * sum; for (int i = 0; i < w.Length; i++) if (w[i] > 0 && (r -= w[i]) <= 0) return all[i].id; return null;
        }

        static string Asked(CommandFrame c) => c.Lp ? "lp" : c.Hp ? "hp" : c.Lk ? "lk" : c.Hk ? "hk" : null;

        public static void Do(Fighter actor, MoveData m, int frame, EventBus bus)
        {
            var tie = actor.grapple.tie; actor.StartMove(m, frame, bus); if (actor.state != "attack" || actor.move == null || actor.move.data != m) { actor.SetState(StateOf(actor)); return; }
            tie.doing = m; tie.actor = actor; tie.seq++; tie.pair = m.hold.own != null && tie.hold != null && m.hold.own.TryGetValue(tie.hold, out var mine) ? mine : m.hold.turns != null && tie.turn++ % 2 == 1 ? m.hold.turns : m.hold.pair;
        }

        static string StateOf(Fighter f) => f.grapple.role == "holder" ? (f.grapple.phase == "ground" ? "ground_top" : "clinch_hold") : f.grapple.phase == "ground" ? "ground_bottom" : "clinched";

        static void Into(Fighter holder, Fighter held, HoldTie tie, string hold)
        {
            tie.hold = hold; tie.since = 0; tie.sub = null; tie.squeeze = 0; string phase = Place(tie).phase;
            foreach (var f in new[] { holder, held }) { var l = f.grapple; l.phase = phase; l.frames = 0; l.submitting = false; l.subProgress = 0; if (f.state != "attack") f.SetState(StateOf(f)); }
        }

        static void Swap(Fighter holder, Fighter held, int frame)
        {
            holder.grapple.role = "held"; held.grapple.role = "holder"; holder.grapple.escapeReadyAt = frame + 20;
        }

        /// <summary>One step of two people in a hold. False: it's over.</summary>
        static void Hold(Fighter holder, HoldTie tie, Dictionary<int, CommandFrame> commands, int frame, EventBus bus, Rng rng, IArena arena)
        {
            var link = holder.grapple; var held = link.partner; tie.since++; tie.age++; tie.under++; if (tie.heave > 0) tie.heave--;
            float gap = tie.apart += (GAP - tie.apart) * 0.3f;
            held.pos.x = holder.pos.x + holder.fwd.x * gap; held.pos.z = holder.pos.z + holder.fwd.z * gap; arena.Clamp(ref held.pos, K.BODY_RADIUS, false);
            holder.pos.x = held.pos.x - holder.fwd.x * gap; holder.pos.z = held.pos.z - holder.fwd.z * gap;

            // Half way through something: let it finish.
            if (tie.doing != null)
            {
                var a = tie.actor; if (a.state == "attack" && a.move != null && a.move.data == tie.doing) return;
                if (!Settle(holder, held, tie, frame, bus, arena)) return;
                if (link.role != "holder") { (holder, held) = (held, holder); link = holder.grapple; }
            }
            link.frames++; held.grapple.frames = link.frames;

            float drain = DRAIN_PER_SECOND / K.SIM_HZ * (link.phase == "ground" ? 0.5f : 1); holder.vitals.SpendStamina(drain, frame); held.vitals.SpendStamina(drain, frame);
            commands.TryGetValue(holder.id, out var hc); commands.TryGetValue(held.id, out var vc);
            if (tie.sub != null && Squeeze(holder, held, tie, hc, vc, frame, bus, arena)) return;
            if (vc != null && Fight(holder, held, tie, vc, frame, bus, rng, arena)) return;
            if (tie.sub != null) return;

            if (link.frames >= Place(tie).frames || tie.under > 660 || tie.age > 1500) { End(holder, bus, "timeout", arena); return; }
            if (hc == null) return;
            if (hc.Grab) { End(holder, bus, "release", arena); return; }
            var data = hc.Hold != null ? Data.moves.TryGetValue(hc.Hold, out var said) ? (From(said, tie.hold) ? said : null) : holder.style.Move(hc.Hold) : Asked(hc) is string b ? Find(holder, b) : null;
            if (data != null) Do(holder, data, frame, bus);
            // Nowhere better to go from the top: up off them.
            else if (hc.Lk && link.phase == "ground") End(holder, bus, "release", arena);
        }

        /// <summary>The move's over: where are they now?</summary>
        static bool Settle(Fighter holder, Fighter held, HoldTie tie, int frame, EventBus bus, IArena arena)
        {
            var m = tie.doing; var h = m.hold; var actor = tie.actor; tie.doing = null; tie.actor = null;
            if (actor.move != null && actor.state == "attack") return true;
            if (h.act == "escape" && h.to == null)
            {
                bus.Emit(new SimEvent("grapple:escape") { Fighter = holder, Other = held }); Undo(holder, held); Lay(holder, held, tie, h.pair, true, "idle", 0, 2, 0, arena); Lay(held, holder, tie, h.pair, false, "idle", 0, 2, 0, arena, holder);
                bus.Emit(new SimEvent("grapple:end") { Fighter = holder, Other = held, Reason = "escape" }); return false;
            }
            if (h.over) tie.flip = !tie.flip;
            if (h.swap) { Swap(holder, held, frame); tie.under = 0; (holder, held) = (held, holder); held.grapple.tie = holder.grapple.tie = tie; bus.Emit(new SimEvent("grapple:reversed") { Fighter = holder, Other = held, Move = m }); }
            if (h.to != null) Into(holder, held, tie, h.to); else { tie.since = 0; }
            foreach (var f in new[] { holder, held }) f.SetState(StateOf(f));
            var down = holder.vitals.IsKnockedOut ? holder : held.vitals.IsKnockedOut ? held : null;
            if (down != null) { Finish(holder, held, tie, down, bus, arena); return false; }
            return true;
        }

        static void Undo(Fighter a, Fighter b) { a.grapple = null; b.grapple = null; }

        /// <summary>Getting off somebody who's tapped or gone limp takes both of them: where there's one written for that lock it's played out, frames.</summary>
        const int OFF = 54;
        static bool Off(Fighter holder, Fighter held, HoldTie tie, string heldState, int heldFrames, IArena arena)
        {
            string seq = tie.sub?.hold.pair + "_off"; if (tie.sub == null || !Data.ends.ContainsKey(seq + "/a")) return false;
            Lay(holder, held, tie, seq, true, "getup", OFF, 0, OFF, arena); Lay(held, holder, tie, seq, false, heldState, heldFrames, 0, OFF, arena); return true;
        }

        /// <summary>One of them's out cold: the other gets up off them.</summary>
        static void Finish(Fighter holder, Fighter held, HoldTie tie, Fighter down, EventBus bus, IArena arena)
        {
            var by = down == holder ? held : holder; string seq = tie.sub != null ? tie.sub.hold.pair : tie.hold; bool ground = holder.grapple.phase == "ground"; Undo(holder, held); down.KnockOut();
            if (ground && down == held && Off(holder, held, tie, "ko", 0, arena)) { }
            else if (ground) foreach (var f in new[] { holder, held }) Lay(f, f == holder ? held : holder, tie, seq, f == holder, f == down ? "ko" : "getup", f == down ? 0 : 30, 2, 0, arena);
            else by.SetState("idle");
            bus.Emit(new SimEvent("fighter:ko") { Fighter = down, Other = by }); bus.Emit(new SimEvent("grapple:end") { Fighter = holder, Other = held, Reason = "release" });
        }

        /// <summary>The choke or the lock's on. True: it's settled the matter.</summary>
        static bool Squeeze(Fighter holder, Fighter held, HoldTie tie, CommandFrame hc, CommandFrame vc, int frame, EventBus bus, IArena arena)
        {
            var info = tie.sub.hold; var link = holder.grapple;
            float raw = 1.1f + 0.03f * holder.stats.Attr("technique") + 0.35f * holder.style.grappleSkill + 0.4f * (holder.vitals.stamina / holder.vitals.MaxStamina);
            float pressure = raw * info.power * (held.grabProtectFrames > 0 ? 0.65f : 1); bool resisting = vc != null && vc.Block;
            float resist = resisting ? 0.6f + 0.4f * (held.vitals.stamina / held.vitals.MaxStamina) + 0.2f * held.style.grappleSkill + 0.03f * held.stats.Attr("strength") : 0.2f;
            if (resisting) held.vitals.SpendStamina(10f / K.SIM_HZ, frame);
            // Half the original's pace: long enough to see it go on and to fight it.
            tie.squeeze = Math.Max(0, Math.Min(100, tie.squeeze + (pressure - resist) * 0.5f)); link.subProgress = held.grapple.subProgress = tie.squeeze;
            if (tie.squeeze >= 100)
            {
                float dmg = held.vitals.MaxHealth * (held.grabProtectFrames > 0 ? 0.22f : 0.35f) * held.stats.DamageTakenMultiplier; held.vitals.TakeDamage(dmg, frame); if (info.leg) held.ApplySlow(480, frame);
                bus.Emit(new SimEvent("submission") { Fighter = holder, Other = held, Damage = dmg, Move = tie.sub });
                if (held.vitals.IsKnockedOut) { Finish(holder, held, tie, held, bus, arena); return true; }
                End(holder, bus, "submission", arena); return true;
            }
            // Let go of it yourself, or lose it to someone stronger.
            if ((hc != null && hc.Grab && link.frames > 20) || (tie.squeeze <= 0 && link.frames > 40)) { Into(holder, held, tie, tie.hold); bus.Emit(new SimEvent("grapple:slipped") { Fighter = holder, Other = held }); return true; }
            return false;
        }

        /// <summary>The one who's held does something about it. True: things have changed.</summary>
        static bool Fight(Fighter holder, Fighter held, HoldTie tie, CommandFrame c, int frame, EventBus bus, Rng rng, IArena arena)
        {
            var link = held.grapple; string b = c.Grab || c.Dodge ? "esc" : Asked(c); if (b == null && c.Hold == null || frame < link.escapeReadyAt) return false;
            var want = c.Hold != null && Data.moves.TryGetValue(c.Hold, out var said) && (From(said, tie.hold) || tie.hold == "guard_top" && From(said, "guard")) ? said : null; if (want == null && b == null) return false; bool esc = b == "esc" || want?.hold.act == "escape";
            if (esc)
            {
                link.escapeReadyAt = frame + ESCAPE_COOLDOWN; held.vitals.SpendStamina(ESCAPE_COST, frame); var m = want ?? Find(held, "esc");
                float odds = EscapeChance(holder, held, link.phase) * Place(tie).escape * (m?.hold.odds ?? 1) * (1 + tie.under / 360f);
                if (tie.sub != null)
                {
                    // Out of the choke first; the hold's still on.
                    if (!rng.Chance(odds * (tie.squeeze > 60 ? 0.35f : 0.7f))) { tie.heave = 18; bus.Emit(new SimEvent("grapple:escape_failed") { Fighter = holder, Other = held }); return false; }
                    Into(holder, held, tie, tie.hold); bus.Emit(new SimEvent("grapple:slipped") { Fighter = holder, Other = held }); return true;
                }
                if (!rng.Chance(odds)) { tie.heave = 18; bus.Emit(new SimEvent("grapple:escape_failed") { Fighter = holder, Other = held }); return false; }
                if (m == null) { bus.Emit(new SimEvent("grapple:escape") { Fighter = holder, Other = held }); End(holder, bus, "escape", arena); return true; }
                Do(held, m, frame, bus); return tie.doing != null;
            }
            if (tie.sub != null) return false;
            // On their back with the legs round them: it's a guard, and they can go to work from it.
            if (tie.hold == "guard_top" && (want != null && !want.hold.held || want == null && (b == "lk" || b == "hk")))
            {
                link.escapeReadyAt = frame + ESCAPE_COOLDOWN + 10; held.vitals.SpendStamina(ESCAPE_COST, frame);
                Swap(holder, held, frame); tie.hold = "guard"; var m = want ?? Find(held, b);
                if (m == null || !rng.Chance(0.1f + EscapeChance(holder, held, "ground"))) { Swap(held, holder, frame); link.escapeReadyAt = frame + ESCAPE_COOLDOWN + 10; tie.hold = "guard_top"; if (m != null) tie.heave = 18; if (m != null) bus.Emit(new SimEvent("grapple:escape_failed") { Fighter = holder, Other = held }); return false; }
                tie.under = 0; Into(held, holder, tie, "guard"); foreach (var f in new[] { holder, held }) f.SetState(StateOf(f)); Do(held, m, frame, bus); return true;
            }
            var hit = want ?? (b == "lp" || b == "hp" ? Find(held, b) : null); if (hit == null) return false;
            link.escapeReadyAt = frame + ESCAPE_COOLDOWN; Do(held, hit, frame, bus); return tie.doing != null;
        }

        /// <summary>It lands: the blow, the floor, or the choke going on.</summary>
        static bool Land(Fighter actor, MoveData data, int frame, EventBus bus, IArena arena)
        {
            var link = actor.grapple; var tie = link.tie; var other = link.partner; var h = data.hold; bool isHolder = link.role == "holder"; var holder = isHolder ? actor : other; var held = isHolder ? other : actor;
            float dmg = data.damage > 0 ? Damage.Compute(data.damage, actor.stats, other.stats, 1, 1, actor.MasteryMultiplier(actor.style.id)) : 0; actor.vitals.MarkCombat(frame); other.vitals.MarkCombat(frame);
            switch (h.act)
            {
                case "submission":
                    tie.sub = data; tie.squeeze = 0; foreach (var f in new[] { holder, held }) { f.grapple.submitting = true; f.grapple.frames = 0; f.grapple.subProgress = 0; }
                    bus.Emit(new SimEvent("submission:start") { Fighter = holder, Other = held, Move = data }); return true;
                case "shift": case "escape":
                    if (dmg > 0) other.vitals.TakeDamage(dmg, frame); bus.Emit(new SimEvent("grapple:shift") { Fighter = actor, Other = other, Move = data }); return true;
                case "takedown":
                    other.lastHitTakenFrame = frame; other.vitals.TakeDamage(dmg, frame); bus.Emit(new SimEvent("grapple:takedown") { Fighter = actor, Other = other, Damage = dmg, Move = data }); actor.hitstop = other.hitstop = data.hitstop; return true;
                case "throw":
                {
                    other.lastHitTakenFrame = frame; bool nearWall = arena.NearWall(other.pos.x, other.pos.z, 1.5f); if (nearWall) dmg *= 1.5f; other.vitals.TakeDamage(dmg, frame); Undo(holder, held); bool out_ = other.vitals.IsKnockedOut; if (out_) other.KnockOut();
                    // They're on the floor now, wherever it's put them; the one who threw them has the rest of the move to get up from.
                    Lay(other, actor, tie, tie.pair, false, out_ ? "ko" : "knockdown", out_ ? 0 : 70, 1, data.active + data.recovery, arena); actor.hitstop = other.hitstop = data.hitstop;
                    bus.Emit(new SimEvent(out_ ? "fighter:ko" : "fighter:knockdown") { Fighter = other, Other = actor });
                    bus.Emit(new SimEvent("grapple:end") { Fighter = holder, Other = held, Reason = "throw" }); bus.Emit(new SimEvent("grapple:throw") { Fighter = actor, Other = other, Damage = dmg, Flag = nearWall, Move = data }); return true;
                }
            }
            other.lastHitTakenFrame = frame; other.vitals.TakeDamage(dmg, frame); other.poise -= data.poiseDamage * actor.stats.PoiseDamageMultiplier; actor.hitstop = other.hitstop = data.hitstop;
            bus.Emit(new SimEvent("hit:landed") { Hit = new HitInfo { Attacker = actor, Target = other, Move = data, Damage = dmg, ComboHits = ++actor.comboHits, At = HeadOf(holder, held, tie, other, data) }, Fighter = actor, Other = other, Move = data });
            if (other.vitals.IsKnockedOut) { actor.move = null; tie.doing = null; Finish(holder, held, tie, other, bus, arena); if (actor.state == "attack") actor.SetState("idle"); }
            else if (link.phase == "clinch" && other.poise <= 0) { End(holder, bus, "release", arena); other.hitSeq++; other.lastHit = new LastHit { height = data.height, power = 0.8f, dir = 1, how = Blows.How(data, true) }; other.EnterHitReaction("stagger", 20); }
            return true;
        }

        /// <summary>About where a blow to them lands: their head, or their middle.</summary>
        static V3 HeadOf(Fighter holder, Fighter held, HoldTie tie, Fighter f, MoveData data)
        {
            bool ground = holder.grapple?.phase == "ground" || Place(tie).phase == "ground"; if (!ground) return new V3(f.pos.x, f.pos.y + (data.height == "mid" ? 1.0f : 1.4f), f.pos.z);
            Frame(f, f == holder ? held : holder, tie, f == holder, out var o, out var fwd); var e = Data.ends[tie.hold + (f == holder ? "/a" : "/b")]; bool down = Place(tie).down.IndexOf(f == holder ? 'a' : 'b') >= 0;
            var facing = Turned(fwd, e[2]); float back = down ? (data.height == "mid" ? 0.25f : 0.62f) : 0; var left = -fwd.Right;
            return new V3(o.x + left.x * e[0] + fwd.x * e[1] - facing.x * back, f.pos.y + (down ? 0.25f : 0.8f), o.z + left.z * e[0] + fwd.z * e[1] - facing.z * back);
        }

        static V2 Turned(V2 fwd, float degrees) { float a = degrees * RAD, c = (float)Math.Cos(a), s = (float)Math.Sin(a); var left = -fwd.Right; return new V2(fwd.x * c + left.x * s, fwd.z * c + left.z * s); }

        /// <summary>The frame a hold's written in, on the ground: whose end it starts from, and which way it runs.</summary>
        static void Frame(Fighter f, Fighter other, HoldTie tie, bool isHolder, out V3 origin, out V2 fwd)
        {
            bool mine = isHolder != tie.flip; fwd = mine ? f.fwd : -f.fwd; origin = f.pos; if (!mine) { origin.x += f.fwd.x * GAP; origin.z += f.fwd.z * GAP; }
        }

        /// <summary>They're where their body is from now on, not where they stood when it started.</summary>
        static void Lay(Fighter f, Fighter other, HoldTie tie, string seq, bool isHolder, string state, int frames, double from, int left, IArena arena, Fighter face = null)
        {
            string name = seq + (isHolder ? "/a" : "/b"); if (!Data.ends.TryGetValue(name, out var e)) { f.SetState(state, frames); return; }
            Frame(f, other, tie, isHolder, out var o, out var fwd); var side = -fwd.Right; bool mine = isHolder != tie.flip; var l = new Laid { seq = name, front = e[3] > 0, from = from, left = left };
            l.flat = Data.holds.TryGetValue(seq, out var place) ? place.down.IndexOf(isHolder ? 'a' : 'b') >= 0 : e.Length > 4 ? e[4] > 0 : tie.sub != null && Data.holds.TryGetValue(tie.hold, out var under) ? under.down.IndexOf(isHolder ? 'a' : 'b') >= 0 : !isHolder;
            // In the frame their own half's played in, and in the one they've been drawn in up to now.
            if (isHolder) { l.x = e[0]; l.z = e[1]; l.yaw = e[2]; } else { l.x = -e[0]; l.z = GAP - e[1]; l.yaw = e[2] - 180; }
            if (mine) { l.wasX = e[0]; l.wasZ = e[1]; l.wasYaw = e[2]; } else { l.wasX = -e[0]; l.wasZ = GAP - e[1]; l.wasYaw = e[2] - 180; }
            var to = new V3(o.x + side.x * e[0] + fwd.x * e[1], f.pos.y, o.z + side.z * e[0] + fwd.z * e[1]); arena.Clamp(ref to, K.BODY_RADIUS, false);
            // It's further up off your back than off your knees.
            if (state == "getup" && l.flat && left == 0) frames += 16;
            f.pos = f.prevPos = to; f.fwd = Turned(fwd, e[2]).Normalized(f.fwd); f.knock = default; f.SetState(state, frames); f.poise = f.stats.MaxPoise; f.laid = l;
        }

        /// <summary>Hit off their feet: down the way that blow would put them, and from then on they're where their body is.</summary>
        internal static void Drop(Fighter f, IArena arena)
        {
            if (f.dog != null || f.grapple != null || f.lastHit?.how == null || Data == null || f.state != "knockdown" && f.state != "ko") return; string seq = "fall_" + Blows.Fall(f.lastHit.how); if (!Data.ends.TryGetValue(seq, out var e)) return;
            // As far as there's room for: up against a wall they slide down it.
            var fwd = f.fwd.Normalized(new V2(0, 1)); var side = -fwd.Right; float go = 0; for (int i = 1; i <= 6; i++) { float k = i / 6f; if (arena.Blocked(f.pos.x + (side.x * e[0] + fwd.x * e[1]) * k, f.pos.z + (side.z * e[0] + fwd.z * e[1]) * k, K.BODY_RADIUS * 0.7f)) break; go = k; }
            f.laid = new Laid { seq = seq, front = e[3] > 0, flat = true, from = 0.11f, left = FALL, x = e[0], z = e[1], yaw = e[2], wasX = e[0] * go, wasZ = e[1] * go, wasYaw = e[2] };
            // Knocked back a stride or two on the way down, not the length of the street.
            float hard = (float)Math.Sqrt(f.knock.x * f.knock.x + f.knock.z * f.knock.z); if (hard > 2.6f) f.knock = f.knock * (2.6f / hard);
            f.pos = f.prevPos = new V3(f.pos.x + (side.x * e[0] + fwd.x * e[1]) * go, f.pos.y, f.pos.z + (side.z * e[0] + fwd.z * e[1]) * go); f.fwd = Turned(fwd, e[2]).Normalized(fwd);
        }
        /// <summary>From being hit to lying still, frames: the floor comes a bit over half way.</summary>
        const int FALL = 54;

        /// <summary>After a throw: the thrower's turned round by it, and that's where they stand.</summary>
        internal static void Stand(Fighter f, MoveData m, IArena arena) { f.fwd = f.thrownFacing; if (Data != null && m.hold?.act == "throw") Lay(f, null, new HoldTie(), m.hold.pair, true, "idle", 0, 2, 0, arena); }

        /// <summary>Let go, broken up, timed out: everyone gets up from where they are.</summary>
        static void End(Fighter holder, EventBus bus, string reason, IArena arena)
        {
            var tie = holder.grapple.tie; var held = holder.grapple.partner; if (tie == null || holder.grapple.phase != "ground") { if (tie?.sub != null && reason == "submission") { var s = tie.sub; Undo(holder, held); holder.SetState("idle"); held.EnterHitReaction("knockdown", 0); bus.Emit(new SimEvent("grapple:end") { Fighter = holder, Other = held, Reason = reason }); return; } End(holder, bus, reason); return; }
            string seq = reason == "submission" ? tie.sub.hold.pair : tie.hold; Undo(holder, held);
            if (reason != "submission" || !Off(holder, held, tie, "knockdown", 96, arena)) { Lay(holder, held, tie, seq, true, "getup", 30, 2, 0, arena); Lay(held, holder, tie, seq, false, "knockdown", reason == "submission" ? 80 : 45, 2, 0, arena); }
            bus.Emit(new SimEvent("grapple:end") { Fighter = holder, Other = held, Reason = reason });
        }
    }
}
