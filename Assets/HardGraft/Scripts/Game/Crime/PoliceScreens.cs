using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Core;
using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Crime
{
    /// <summary>
    /// The police's own screens (ui/policeUI.ts, worded by controllers/PoliceController.ts): the stop, the custody record
    /// after you're nicked, and the front counter at Kirkgate Constabulary.
    /// </summary>
    public static class PoliceScreens
    {
        const string FORCE = "Kirkgate Constabulary";
        static CrimeProgress P(CrimeSystem s) => s.P;

        static PoliceScreens()
        {
            // theme.css .pz-sheet: the custody record is a paper form.
            var police = ScreenKit.Themes["police"];
            ScreenKit.Themes["custody"] = new ScreenKit.Theme { bg = Mesh2D.Hex("#f3f0e6"), panel = Mesh2D.Hex("#ffffff"), ink = Mesh2D.Hex("#1b1d22"), accent = Mesh2D.Hex("#1a43c8"), band = police.band, light = true };
        }

        static void Bullets(KitPage page, IEnumerable<string> lines) { foreach (var l in lines) page.Copy("•  " + l, true); }

        /// <summary>The police have turned up: offer the lead officer a bung, come quietly, or have it out.</summary>
        public static GameScreen OldBill(CrimeSystem s, int count, string lead, string known, bool manhunt)
        {
            int price = s.Cops.bungPrice();
            var g = new GameScreen();
            var page = ScreenKit.Page(g, "Police. Stop.", FORCE, theme: "police", closeLabel: null, narrow: true);
            page.Section(lead + (count > 1 ? " and " + (count - 1 == 1 ? "another officer" : count - 1 + " more") : ""));
            page.Quote("“Right, you. Stay where you are.”");
            page.Copy(manhunt ? "Every officer in Brack is looking for you. Nobody’s taking money now."
                : known == "bent" ? "You know " + lead + ": he took your money last time."
                : known == "straight" ? "You know " + lead + ": he knocked back a bung before. He’ll do it again."
                : "Some of them can be bought. You can’t tell which till you try.");
            Bullets(page, new[]
            {
                manhunt ? "Put this lot down and more will come, wherever you go, till they’ve got you."
                    : "A bung to look the other way: £" + price + ". If he’s straight, that’s bribery on your record and they come at you harder.",
                "Come quietly and you’re booked in without a beating. Have it out, and if they put you down you’re nicked anyway.",
            });
            if (!manhunt) page.Button("Offer a bung", () =>
            {
                var r = s.Cops.bung();
                g.Close();
                if (r == "manhunt") GameSession.Toast("Nobody’s taking money now. They want you.", "warn");
                else if (r == "broke") GameSession.Toast("You haven’t got £" + price + ". \"Nice try.\"", "warn");
                else if (r == "taken") GameSession.Toast(lead + " pockets the £" + price + ". \"Never saw you.\" Off they go.", "cash");
                else
                {
                    GameSession.Callout("BRIBERY", "warn");
                    GameSession.Toast(lead + ": \"Trying to bribe an officer? That’s going on your sheet.\" They’re not happy.", "warn");
                }
                if (r == "taken" || r == "refused") s.Ctx.areas.SaveNow();
            }, ScreenKit.Tone.Cost, "£" + price + " cash in hand");
            page.Button("Come quietly", () => { g.Close(); s.GetNicked(); }, ScreenKit.Tone.Quiet, "Booked in at the station, no beating");
            page.Button("Have it out", g.Close, ScreenKit.Tone.Danger, "Fight your way out");
            g.Back = g.Close;
            return g;
        }

        /// <summary>The charge sheet: what they've got you for, what they took, bail, and the ways out.</summary>
        public static GameScreen ChargeSheet(CrimeSystem s, Booking b)
        {
            var p = P(s);
            var g = new GameScreen();
            var page = ScreenKit.Page(g, "Custody record", FORCE,
                "KC/" + GameSession.Trips.ToString("0000") + "/" + (p.save.record.Count + 1).ToString("00"), theme: "custody", closeLabel: null, narrow: true);
            var stamp = new Label("DETAINED") { pickingMode = PickingMode.Ignore };
            stamp.AddToClassList("f-stencil-800");
            var red = Mesh2D.Hex("#c4202b");
            var st = stamp.style;
            st.position = Position.Absolute; st.right = 24; st.top = 20; st.rotate = new Rotate(-9); st.color = red; st.fontSize = 26; st.opacity = 0.8f;
            st.paddingLeft = 10; st.paddingRight = 10; st.paddingTop = 2; st.paddingBottom = 2;
            st.borderTopWidth = 3; st.borderBottomWidth = 3; st.borderLeftWidth = 3; st.borderRightWidth = 3;
            st.borderTopColor = red; st.borderBottomColor = red; st.borderLeftColor = red; st.borderRightColor = red;
            page.Card.Add(stamp);
            page.Section("Offence");
            foreach (var c in b.charges) page.Row(RecordBook.CRIME_NAME[c.crime], c.district, null, null, null);
            if (b.charges.Count == 0) page.Row("Wanted for questioning", "None they can make stick", null, null, null);
            page.Section("Property");
            page.Copy((b.seized > 0 ? b.seized + " stolen item" + (b.seized == 1 ? "" : "s") + " (£" + Js.Str(b.seizedValue) + ")" : "Nothing stolen") + "; your phone, till you walk out");
            bool can = Custody.canPayBail(b);
            int secs = Custody.sentenceSeconds(b);
            page.Stats(("Bail", "£" + Js.Num(b.bail), true), can ? ("Release", "When it’s paid", false) : ("Can’t pay: time in the cell", Js.Clock(secs), true));
            var ring = Custody.crewToRing(p);
            var mate = ring.Count == 0 ? null : CrimeHost.Following().FirstOrDefault(ring.Contains) ?? ring[0];
            var nick = mate != null ? Cops.crewName(mate) : null;
            if (mate != null) page.Copy(nick + " would pay it: you’d owe £" + Cops.owedFor(b.bail) + ".");
            if (b.bent) page.Copy(b.sarge + "’s on the desk: \"£" + b.paperwork + " and this paperwork goes missing.\"");

            Action last = null;
            void Choice(string label, string sub, ScreenKit.Tone tone, Action go) { page.Button(label, go, tone, sub); last = go; }
            if (b.bent && CrimeHost.CanAfford(b.paperwork))
                Choice("Lose the paperwork", "£" + b.paperwork + " to " + b.sarge + ": charges gone, and he’s your contact after", ScreenKit.Tone.Danger, () =>
                {
                    Custody.losePaperwork(p, b);
                    s.ToStation("door", b.sarge + " feeds the charge sheet to the shredder. \"You owe me one. I’ll be in touch.\" He’s on your phone now (Heat app).");
                });
            if (can)
                Choice("Pay bail", "£" + b.bail + " cash, then your card", ScreenKit.Tone.Primary, () =>
                {
                    Custody.payBail(p, b);
                    s.ToStation("door", "Bail paid: £" + b.bail + ". \"Don’t let us see you back here.\"");
                });
            if (mate != null)
                Choice("Ring for bail", nick + " pays; you owe £" + Cops.owedFor(b.bail), ScreenKit.Tone.Cost, () =>
                {
                    Custody.ringCrew(p, b, mate);
                    s.ToStation("door", nick + " turns up with the £" + b.bail + ". \"You owe me. Don’t forget it.\" They won’t come out with you till you’ve paid them back.");
                });
            // No way round the bill: pay it (or have it paid), or, if you can't, do your time in the cell.
            if (!can)
                Choice("Do your time", "You can’t pay. " + Js.Clock(secs) + " in the cell, locked in", ScreenKit.Tone.Cost, () =>
                {
                    Custody.serveTime(p, b);
                    s.ToStation("cell", "The door slams. " + Js.Clock(secs) + " to do. Nobody’s coming.");
                });
            g.Back = last;
            return g;
        }

        /// <summary>Sgt Hollis's front counter: your file, and settling a district's fines early.</summary>
        public static GameScreen FrontDesk(CrimeSystem s)
        {
            var p = P(s);
            var g = new GameScreen();
            var page = ScreenKit.Page(g, "Front counter", FORCE, "Sgt Hollis, front counter", ScreenKit.Wallet(), "police", closeLabel: "Leave", narrow: true);
            void Build()
            {
                page.Rebuild();
                var rec = p.save.record;
                if (rec.Count == 0) page.Copy("Types your name in. Nothing comes up.");
                else
                {
                    Bullets(page, rec.AsEnumerable().Reverse().Take(6).Select(e => RecordBook.CRIME_NAME[e.crime] + ", " + e.district));
                    if (rec.Count > 6) page.Copy("…and " + (rec.Count - 6) + " more.", true);
                }
                var districts = rec.Select(e => e.district).Concat(p.save.districtHeat.Where(k => k.Value.police > 0).Select(k => k.Key)).Distinct().Take(4);
                foreach (var d in districts.ToList())
                {
                    int price = RecordBook.settlePrice(rec, d, p.heatIn(d).police);
                    page.Button("Settle up: " + d + " (£" + price + ")", () =>
                    {
                        if (!CrimeHost.Pay(price)) { GameSession.Toast("You need £" + price + ": cash, or your card.", "warn"); page.Note("You need £" + price + ": cash, or your card.", true); return; }
                        p.save.record.RemoveAll(e => e.district == d);
                        p.setHeat("police", 0, d);
                        if (d == p.here) p.save.heat = 0;
                        s.Ctx.areas.SaveNow();
                        GameSession.Toast("Fines paid in " + d + ": £" + price + ". Clean slate there.", "cash");
                        Build();
                    }, ScreenKit.Tone.Cost, "Pays the fines: police heat and the record there wiped");
                }
                page.Done();
            }
            g.Back = g.Close;
            Build();
            return g;
        }
    }
}
