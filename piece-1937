using System;
using System.Collections.Generic;
using HardGraft.Game.Areas;
using HardGraft.Game.Core;
using HardGraft.Game.UI;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Dogs
{
    /// <summary>Your dog's screens: getting one, looking after it, and training it.</summary>
    public sealed partial class DogSystem
    {
        static readonly string[] NAMES = { "Rex", "Tyson", "Bella", "Duke", "Roxy", "Zeus", "Nala", "Bruno", "Storm", "Sasha" };
        static readonly Color GOOD = new Color(0.25f, 0.72f, 0.42f), LOW = new Color(0.91f, 0.55f, 0.16f), BAD = new Color(0.90f, 0.22f, 0.17f);
        static Color Of(float v) => v > 0.5f ? GOOD : v > 0.25f ? LOW : BAD;
        static string Coat(string c) { var s = c.Replace('_', ' '); return char.ToUpperInvariant(s[0]) + s.Substring(1).Replace("black tan", "black and tan").Replace("lack tan", "lack and tan").Replace("grey white", "grey and white").Replace("rey white", "rey and white").Replace("lack white", "lack and white"); }

        void Open(GameScreen g) => (Ctx?.hud != null ? Ctx.hud : Hud.Current)?.Open(g);

        void OpenDog()
        {
            if (GameSession.Locked) { GameSession.Toast("Not in the middle of a fight.", "warn"); return; }
            if (Life == null) ForSale(); else Care();
        }

        // ------------------------------------------------------------ getting one

        void ForSale()
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, "Puppies", kicker: "For sale near you", wallet: ScreenKit.Wallet(), theme: "street");
            var have = new List<DogBreed>();
            foreach (var b in Data.breeds.Values) if (DogView.Has(b)) have.Add(b);
            int breed = 0, coat = 0, name = UnityEngine.Random.Range(0, NAMES.Length);
            string note = null; bool bad = false;
            void Show()
            {
                p.Rebuild();
                p.Copy("Eight weeks old. It’ll need feeding, watering, walking and cleaning up after, and it grows up with you. Treat it right and train it, and one day it’ll stand up for you.");
                var b = have[breed];
                if (have.Count > 1) p.Tabs(have.ConvertAll(x => x.name), breed, i => { breed = i; coat = 0; Show(); });
                p.Section(b.name);
                p.Copy(b.text + " Around " + b.adultKg + " kg fully grown.", true);
                p.Section("Coat");
                p.Chips(new List<string>(b.coats).ConvertAll(Coat), coat, i => { coat = i; Show(); });
                p.Section("Name");
                p.Chips(NAMES, name, i => { name = i; Show(); });
                bool can = GameSession.CanAfford(b.price);
                p.Row(NAMES[name], Coat(b.coats[coat]) + " " + b.name, "£" + b.price.ToString("N0"), can ? "Take it home" : "Can’t afford it", can ? () =>
                {
                    if (!GameSession.Pay(b.price)) { note = "You can’t afford that."; bad = true; Show(); return; }
                    Adopt(b.id, b.coats[coat], NAMES[name]);
                    GameSession.Save();
                    g.Close();
                    GameSession.Callout(NAMES[name] + " is yours", "big");
                } : (Action)null);
                p.Note(note, bad);
                p.Done();
            }
            Show();
            Open(g);
        }

        // ------------------------------------------------------------ looking after it

        void Care()
        {
            var g = new GameScreen();
            var b = Data.breeds[Life.breed];
            var p = ScreenKit.Page(g, Life.name, kicker: Coat(Life.coat) + " " + b.name, wallet: ScreenKit.Wallet(), theme: "home");
            string note = null; bool bad = false;
            int tab = 0;
            void Do(string wrong, string right) { note = wrong ?? right; bad = wrong != null; Show(); }
            void Show()
            {
                var L = Life;
                var pet = Pet?.dog.pet;
                p.Rebuild();
                int m = (int)L.months;
                p.Stats(("Age", m < 24 ? m + " months" : m / 12 + " years", false), (L.Stage.name, Mathf.RoundToInt(b.adultKg * Mathf.Pow(L.data.Growth(L.months).size, 2.4f)) + " kg", false), ("In a fight", L.WillFight ? "Steps in" : "Stays back", L.WillFight));
                p.Tabs(new[] { "How it is", "Look after it", "Training" }, tab, i => { tab = i; note = null; Show(); });
                if (tab == 0) {
                p.Bar("Food", L.food, null, Of(L.food));
                p.Bar("Water", L.water, null, Of(L.water));
                p.Bar("Rest", L.rest, null, Of(L.rest));
                float hold = 1 - Mathf.Max(L.pee, L.poo);
                p.Bar("Toilet", hold, L.NeedsToGo() != null ? "Needs to go" : "Fine", Of(hold));
                p.Bar("Health", L.health, null, Of(L.health));
                p.Bar("Clean", L.clean, null, Of(L.clean));
                p.Section("What it thinks of you");
                p.Bar("Love", L.love);
                p.Bar("Trust", L.trust);
                p.Bar("Fight training", L.training);
                p.Bar("House trained", L.houseTrained);
                var why = L.WontFight();
                p.Copy(why == null ? L.name + " will step in if someone goes for you." : "It won’t fight for you yet: " + why + ". You’d drop the lead and it’d stand behind you barking.", true);

                }
                if (tab == 1) {
                p.Row("Make a fuss of it", "Little and often.", null, "Fuss", () => { var w = Fuss(); if (w != null) Do(w, null); else g.Close(); });
                p.Row("Dog food", Tins + (Tins == 1 ? " tin left" : " tins left"), null, Tins > 0 ? "Feed" : "None left", Tins > 0 ? () => { var w = Feed(Data.life.dogFood); if (w != null) { Do(w, null); return; } Tins--; g.Close(); } : (Action)null);
                foreach (var st in new List<ItemStack>(GameSession.Inventory))
                    if (st.id != "water" && Data.life.foods.TryGetValue(st.id, out var f))
                    {
                        var stack = st;
                        p.Row(ItemData.Get(st.id)?.name ?? st.id, "From your bag", null, "Feed", () => { var w = Feed(f); if (w != null) { Do(w, null); return; } if (--stack.qty <= 0) GameSession.Inventory.Remove(stack); GameSession.Notify(); g.Close(); }, ScreenKit.Tone.Cost);
                    }
                p.Row("Bowl of water", null, null, "Fill it", () => { var w = Feed(null); if (w != null) Do(w, null); else g.Close(); });
                p.Row("Play fetch", "It loves you for it, and it tires it out.", null, "Play", () => { var w = Play(); if (w != null) Do(w, null); else g.Close(); });
                p.Row("Wash it", "At home.", null, "Wash", () => { var w = Wash(); if (w != null) Do(w, null); else g.Close(); });
                int cost = Data.life.dogFood.price * 6;
                p.Row("Dog food, six tins", null, "£" + cost, "Buy", GameSession.CanAfford(cost) ? () => { if (GameSession.Pay(cost)) { Tins += 6; Do(null, "Six tins of dog food."); } } : (Action)null, ScreenKit.Tone.Cost);

                p.Section("Out and about");
                p.Row(OffLead ? "Off the lead" : "On the lead", GameSession.InHouse ? "It’s always off at home." : null, null, OffLead ? "Clip it on" : "Let it off", () => { OffLead = !OffLead; Show(); }, ScreenKit.Tone.Quiet);
                p.Row(WearsHarness ? "Harness" : "Collar", "What the lead clips to.", null, WearsHarness ? "Use the collar" : "Put the harness on", () => { WearsHarness = !WearsHarness; Show(); }, ScreenKit.Tone.Quiet);
                if (pet != null) p.Row(pet.stay ? "Waiting here" : "Walking with you", null, null, pet.stay ? "Come" : "Stay", () => { if (!pet.stay) OffLead = true; pet.stay = !pet.stay; Show(); }, ScreenKit.Tone.Quiet);

                }
                if (tab == 2) {
                p.Copy("Do it in the open: a park, a green, anywhere flat and clear. The kit’s set out in front of you.", true);
                if (Session != null) p.Row(Session.what.name, "Going on now.", null, "Pack up", () => { g.Close(); EndSession("Packed up."); }, ScreenKit.Tone.Quiet);
                foreach (var (kind, title, how, best) in new[] { ("strength", "Strength", L.strength, L.bestPull > 0 ? "Best pull " + L.bestPull.ToString("0.#") + " kg" : null), ("agility", "Agility", L.agility, L.bestRound > 0 ? "Best clear round " + L.bestRound.ToString("0.0") + " s" : null), ("handling", "Handling", L.handling, null) })
                {
                    p.Section(title); p.Bar(title, how, best);
                    foreach (var x in L.data.activities)
                    {
                        if (x.kind != kind) continue; var a = x; var no = L.WontDo(a);
                        p.Row(a.name, no ?? a.text, a.minutes + " min", no != null ? "Not yet" : "Train", no != null || Session != null ? (Action)null : () => { var w = Begin(a.id); if (w != null) Do(w, null); else g.Close(); });
                    }
                }
                p.Section("Fight training");
                p.Bar("Fight training", L.training);
                p.Bar("Trust", L.trust);
                foreach (var d in Data.life.drills)
                {
                    var drill = d; var no = L.WontTrain(d);
                    bool done = L.training >= d.to - 0.001f;
                    p.Row(d.name, no ?? (done ? "It knows this one." : d.text), d.minutes + " min", no != null ? "Not yet" : done ? "Learnt" : "Train", no != null || done ? (Action)null : () => { g.Close(); Train(drill); });
                }
                }
                p.Note(note, bad);
                p.Done();
            }
            Show();
            Open(g);
        }

        // ------------------------------------------------------------ training: your timing, its learning

        const int GOES = 5;
        static readonly Dictionary<string, string[]> CALLS = new Dictionary<string, string[]>
        {
            { "stand", new[] { "Stand", "Steady", "Hold it there", "Look at him", "Good. And stand" } },
            { "bark", new[] { "Speak", "Again", "Louder", "Quiet", "Speak" } },
            { "sleeve", new[] { "Get him", "Hold", "Hold on", "Get him", "Hold" } },
            { "leave", new[] { "Leave", "Leave it", "Out", "Leave", "Out. Good" } },
            { "protect", new[] { "Watch him", "Get between us", "Get him", "Leave", "Heel" } },
        };

        /// <summary>
        /// Five commands, each given as the marker crosses the green: too soon and it isn't listening, too late and it's
        /// lost interest. A dog that trusts you gives you longer. How well you do is how much of it sinks in.
        /// </summary>
        void Train(DogDrill drill)
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, drill.name, kicker: "Training " + Life.name, theme: "gym", narrow: true);
            p.Copy(drill.text + " Give each command as the marker crosses the green.");
            var call = p.Section("");
            var track = new VisualElement { pickingMode = PickingMode.Ignore };
            track.style.height = 34; track.style.marginTop = 10; track.style.marginBottom = 10;
            track.style.backgroundColor = new Color(1, 1, 1, 0.10f);
            var zone = new VisualElement { pickingMode = PickingMode.Ignore }; zone.style.position = Position.Absolute; zone.style.top = 0; zone.style.bottom = 0; zone.style.backgroundColor = GOOD;
            var mark = new VisualElement { pickingMode = PickingMode.Ignore }; mark.style.position = Position.Absolute; mark.style.top = -4; mark.style.bottom = -4; mark.style.width = 5; mark.style.backgroundColor = Color.white;
            track.Add(zone); track.Add(mark); p.Body.Add(track);

            int at = Array.IndexOf(Data.life.drills, drill), go = 0;
            float width = Mathf.Lerp(0.15f, 0.26f, Life.trust) - at * 0.008f, pace = 0.62f + at * 0.07f, centre = 0, started = 0, quiet = 0, sum = 0;
            bool over = false;
            float Now() => Mathf.PingPong((Time.realtimeSinceStartup - started) * pace, 1);
            void Next()
            {
                centre = UnityEngine.Random.Range(0.35f, 0.85f);
                started = Time.realtimeSinceStartup; quiet = started + 0.18f;
                call.text = (go + 1) + " of " + GOES + ":  “" + CALLS[drill.id][go] + "”";
                zone.style.left = Length.Percent((centre - width / 2) * 100); zone.style.width = Length.Percent(width * 100);
            }
            void Say()
            {
                if (over) { g.Close(); return; }
                if (Time.realtimeSinceStartup < quiet) return;
                float off = Mathf.Abs(Now() - centre) / (width / 2);
                float s = off <= 1 ? 1 - 0.35f * off * off : Mathf.Max(0, 0.45f - (off - 1) * 0.35f);
                sum += s;
                p.Note(s > 0.85f ? "Spot on." : s > 0.6f ? "Good. It’s listening." : s > 0.2f ? "Bit off. It half does it." : "It just looks at you.", s < 0.45f);
                if (++go < GOES) { Next(); return; }
                over = true;
                track.style.display = DisplayStyle.None;
                Finish(sum / GOES);
            }
            void Finish(float quality)
            {
                float was = Life.trust;
                float learned = Life.Train(drill, quality, (int)(GameSession.Clock / 1440));
                GameClock.passMinutes(drill.minutes);
                call.text = quality > 0.8f ? "CRACKING SESSION" : quality > 0.55f ? "GOOD SESSION" : quality > 0.4f ? "SCRAPPY" : "WASTE OF TIME";
                p.Bar("Fight training", Life.training, "+" + (learned * 100).ToString("0.0") + "%");
                p.Bar("Trust", Life.trust, (Life.trust >= was ? "+" : "−") + (Mathf.Abs(Life.trust - was) * 100).ToString("0.0") + "%");
                p.Note(quality < 0.45f ? "All that shouting did more harm than good." : Life.WillFight ? Life.name + " is ready to stand up for you." : Life.name + " needs " + (Life.sessions > 2 ? "a rest: it’s had enough for today." : "more of this."), quality < 0.45f);
                if (job == null) { job = quality > 0.55f ? "happy" : "sit"; busy = 0; }
                p.Done();
            }
            var button = p.ActionButton("Now!", Say);
            track.schedule.Execute(() => { if (!over) mark.style.left = Length.Percent(Now() * 100); }).Every(10);
            Next();
            p.Done();
            Open(g);
        }
    }
}
