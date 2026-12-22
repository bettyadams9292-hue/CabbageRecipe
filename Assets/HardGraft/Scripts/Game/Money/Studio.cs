using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;

namespace HardGraft.Game.Money
{
    public struct QuoteLine { public string label; public int price; }

    /// <summary>barber/barber.ts: Peaky Barbers. You pay for what changes.</summary>
    public static class Barber
    {
        public sealed class Cut { public string hair, facialHair, hairColour; public double greying; public Cut Copy() => (Cut)MemberwiseClone(); }
        static JToken D(string p) => MoneyData.At("barber/" + p);
        static JObject A => Wallet.S.appearance;
        public static bool Same(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
        public static Cut cutOf() => new Cut { hair = (string)A["hair"], facialHair = (string)A["facialHair"], hairColour = (string)A["hairColour"], greying = (double?)A["greying"] ?? 0 };
        public static JToken greyOf(double amount)
        {
            var g = D("greys");
            var best = g[0];
            foreach (var x in g) if (Math.Abs((double)x["amount"] - amount) < Math.Abs((double)best["amount"] - amount)) best = x;
            return best;
        }
        static bool sameGrey(double a, double b) => (string)greyOf(a)["id"] == (string)greyOf(b)["id"];
        public static string[] Hair => MoneyData.Strings(D("hairStyles"));
        public static string[] Beards => (string)A["body"] == "male" ? MoneyData.Strings(D("facialHair")) : new string[0];
        public static string[] Colours => MoneyData.Strings(D("hairColours"));

        public static List<QuoteLine> quote(Cut now, Cut want)
        {
            var o = new List<QuoteLine>();
            if (want.hair != now.hair) o.Add(new QuoteLine { label = MoneyData.Label(want.hair), price = (int)D("haircuts/" + want.hair + "/price") });
            if (want.facialHair != now.facialHair) o.Add(new QuoteLine { label = want.facialHair == "none" ? "Clean shave" : MoneyData.Label(want.facialHair), price = (int)D("beards/" + want.facialHair + "/price") });
            if (!Same(want.hairColour, now.hairColour)) o.Add(new QuoteLine { label = "New colour", price = (int)D("colourPrice") });
            if (!sameGrey(want.greying, now.greying))
            {
                var g = greyOf(want.greying);
                o.Add(new QuoteLine { label = (string)g["id"] == "none" ? "Cover the grey" : (string)g["name"], price = (int)g["price"] });
            }
            return o;
        }

        public static Result getCut(Cut want)
        {
            if (!Hair.Contains(want.hair)) return Result.No("Vinny doesn’t do that one.");
            if (want.facialHair != "none" && !Beards.Contains(want.facialHair)) return Result.No("Nothing there to shape.");
            if (!Colours.Any(c => Same(c, want.hairColour))) return Result.No("That’s not on the colour chart.");
            var now = cutOf();
            var q = quote(now, want);
            if (q.Count == 0) return Result.No("That’s what you’ve already got.");
            int total = q.Sum(l => l.price);
            if (!Wallet.Pay(total)) return Result.No($"That’s £{total}. Cash on you first, then your card.");
            var m = D("minutes");
            int minutes = (want.hair != now.hair ? (int)m["hair"] : 0) + (want.facialHair != now.facialHair ? (int)m["beard"] : 0) + (!Same(want.hairColour, now.hairColour) ? (int)m["colour"] : 0) + (!sameGrey(want.greying, now.greying) ? (int)m["greys"] : 0);
            Wallet.PassMinutes(minutes);
            A["hair"] = want.hair; A["facialHair"] = want.facialHair; A["hairColour"] = want.hairColour;
            if (!sameGrey(want.greying, now.greying)) A["greying"] = (double)greyOf(want.greying)["amount"];
            Wallet.RaiseLook();
            return new Result { ok = true, amount = total, minutes = minutes };
        }
    }

    /// <summary>tattoo/tattoo.ts: Ink &amp; Iron.</summary>
    public static class Tattoo
    {
        public sealed class Ink
        {
            public Dictionary<string, string> tattoos = new Dictionary<string, string>();
            public string inkColour;
            public Ink Copy() => new Ink { tattoos = new Dictionary<string, string>(tattoos), inkColour = inkColour };
        }
        static JToken D(string p) => MoneyData.At("tattoo/" + p);
        static JObject A => Wallet.S.appearance;
        public static string[] Slots => MoneyData.Strings(D("slots"));
        public static string[] SlotOrder => MoneyData.Strings(D("slotOrder"));
        public static string SlotName(string s) => (string)D("slotNames/" + s);
        public static string[] InkColours => MoneyData.Strings(D("inkColours"));
        public static Ink inkOf() => new Ink { tattoos = Slots.ToDictionary(s => s, s => (string)A["tattoos"]?[s] ?? "none"), inkColour = (string)A["inkColour"] };
        public static string[] designsFor(string slot) => MoneyData.Strings(D("designOrder")).Where(d => d != "none" && (d != "sleeve" || slot.Contains("Arm"))).ToArray();
        public static int designPrice(string design, string slot) => MoneyData.Round((double)D("designs/" + design + "/price") * (double)D("slotMult/" + slot) / 5) * 5;
        public static string inkName(string c)
        {
            int i = Array.FindIndex(InkColours, x => Barber.Same(x, c));
            return i < 0 ? "Custom" : (string)D("inkNames")[i];
        }
        public static List<QuoteLine> quote(Ink now, Ink want)
        {
            var o = new List<QuoteLine>();
            foreach (var s in SlotOrder)
            {
                string was = now.tattoos[s], to = want.tattoos[s];
                if (was == to) continue;
                if (was != "none") o.Add(new QuoteLine { label = $"{SlotName(s)}: laser off the {MoneyData.Label(was).ToLowerInvariant()}", price = (int)D("laser") });
                if (to != "none") o.Add(new QuoteLine { label = $"{SlotName(s)}: {MoneyData.Label(to)}", price = designPrice(to, s) });
            }
            if (!Barber.Same(want.inkColour, now.inkColour))
            {
                int n = Slots.Count(s => want.tattoos[s] != "none");
                if (n > 0) o.Add(new QuoteLine { label = $"Re-ink {n} piece{(n == 1 ? "" : "s")}: {inkName(want.inkColour)}", price = (int)D("reink") * n });
            }
            return o;
        }
        public static Result getInk(Ink want)
        {
            var all = MoneyData.Strings(D("designOrder"));
            foreach (var s in Slots)
            {
                var d = want.tattoos[s];
                if (!all.Contains(d)) return Result.No("Shaz doesn’t do that one.");
                if (d != "none" && !designsFor(s).Contains(d)) return Result.No("A sleeve goes on an arm.");
            }
            if (!InkColours.Any(c => Barber.Same(c, want.inkColour))) return Result.No("She hasn’t got that ink.");
            var now = inkOf();
            var q = quote(now, want);
            if (q.Count == 0 && Slots.All(s => now.tattoos[s] == want.tattoos[s])) return Result.No("That’s what you’ve already got.");
            int total = q.Sum(l => l.price);
            if (!Wallet.Pay(total)) return Result.No($"That’s £{total}. Cash on you first, then your card.");
            var m = D("minutes");
            int minutes = 0;
            foreach (var s in Slots)
            {
                string was = now.tattoos[s], to = want.tattoos[s];
                if (was == to) { if (to != "none" && !Barber.Same(want.inkColour, now.inkColour)) minutes += (int)m["reink"]; continue; }
                if (was != "none") minutes += (int)m["laser"];
                if (to != "none") minutes += (int)m[to == "sleeve" ? "sleeve" : "piece"];
            }
            Wallet.PassMinutes(minutes);
            A["tattoos"] = JObject.FromObject(want.tattoos);
            A["inkColour"] = want.inkColour;
            Wallet.RaiseLook();
            return new Result { ok = true, amount = total, minutes = minutes };
        }
    }
}
