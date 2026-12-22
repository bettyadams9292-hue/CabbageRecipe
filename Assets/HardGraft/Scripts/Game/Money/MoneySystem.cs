using System;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Areas;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Money
{
    /// <summary>
    /// Plugs the shops, banks and casino in (controllers/StationsController.ts, StudioShopsController.ts, World.ts's cash
    /// machine and branch stations, Game.bankNudge): which station opens which screen.
    /// </summary>
    public sealed class MoneySystem : GameSystem
    {
        public override string SaveKey => "money";
        public override JToken Save() => Wallet.Save();
        public override void Load(JToken saved) => Wallet.Load(saved);
        public override void NewGame() { Wallet.S = Wallet.Fresh(); bankWait = 0; }

        /// <summary>Set by the shell: the tutorial's essentials are done and nothing's being taught (bankNudge's conditions).</summary>
        public static Func<bool> NudgeOk = () => false;
        /// <summary>Set by whoever keeps your character: your name (the account number is made from it).</summary>
        public static Func<string> PlayerName = () => "You";
        /// <summary>Set by the sound stream: a cash machine's key, ok, err, count.</summary>
        public static Action<string> AtmSound;
        float bankWait;

        public override void Tick(float dt)
        {
            Wallet.S.playTime += dt;
            var s = Wallet.S;
            if (s.bankAsked || s.bank != null) return;
            if (!NudgeOk() || GameSession.Locked) { bankWait = 0; return; }
            if ((bankWait += dt) < 4) return;
            s.bankAsked = true;
            BankScreens.Prompt(() => GameSystems.Action("phone:store"), () => GameSession.Toast("Pick a bank any time: CaliStore on your phone.", "info"));
        }

        /// <summary>The `tab` of the level's station you're at (its case, its trainer, its bank).</summary>
        public static string TabOf(GameContext ctx, string id, string label)
        {
            var area = ctx?.areas != null ? ctx.areas.CurrentArea : GameSession.Area;
            var lv = LevelData.Get(area);
            if (!(lv?.raw["stations"] is JArray all)) return null;
            var me = ctx?.areas != null && ctx.areas.InInterior ? AreaFrame.Interior(area, lv, ctx.areas.interiorOrigin).Local(ctx.PlayerPos) : Vector2.zero;
            return (string)all.Where(s => (string)s["id"] == id)
                .OrderBy(s => (string)s["label"] == label ? 0 : 1)
                .ThenBy(s => (new Vector2((float)s["x"], (float)s["z"]) - me).sqrMagnitude).FirstOrDefault()?["tab"];
        }

        public override bool StationUsed(string id, string label)
        {
            switch (id)
            {
                case "clothes_counter": case "changing": ShopScreens.Clothes(); return true;
                case "barber_chair": ShopScreens.BarberChair(); return true;
                case "tattoo_chair": ShopScreens.TattooBed(); return true;
                case "bar": ShopScreens.Bar(); return true;
                case "pawn_counter": ShopScreens.Pawn(false); return true;
                case "cash_hatch":
                    ShopScreens.Pawn(true);
                    GameSession.Toast("Stash Converters: they pay less than Cash Degenerator in the City Centre.", "info");
                    return true;
                case "jeweller_case": ShopScreens.Jeweller(TabOf(Ctx, id, label) ?? "ring"); return true;
                case "jeweller_counter": ShopScreens.Jeweller(GameSession.Inventory.Any(x => Jewels.jewellersPiece(x.id) != null) ? "sell" : TabOf(Ctx, id, label) ?? "ring"); return true;
                case "storage": ShopScreens.Safe(); return true;
                case "tin": BankScreens.Tin(); return true;
                case "casino_slots": case "pub_fruit": CasinoScreens.Slots(id); return true;
                case "casino_roulette": CasinoScreens.Roulette(); return true;
                case "casino_blackjack": CasinoScreens.Blackjack(); return true;
                case "casino_cashier": CasinoScreens.Cashier(); return true;
                case "pub_darts": CasinoScreens.Darts(); return true;
                case "pub_pool": CasinoScreens.Pool(); return true;
            }
            return false;
        }

        // ---- cash machines and the banks' own doors (World.ts: made from the level's atm and bank_front props)
        sealed class Spot { public string area, bank, kind; public Vector3 at; }
        List<Spot> spots;
        public override void Boot() { spots = null; }
        void FindSpots()
        {
            spots = new List<Spot>();
            LevelData.Load();
            foreach (var kv in LevelData.Levels)
            {
                if (kv.Value.props == null) continue;
                foreach (var p in kv.Value.props)
                {
                    if (p.kind != "atm" && p.kind != "bank_front") continue;
                    float x = p.kind == "atm" ? p.x : p.x - LevelData.PropHalf(p).x + 0.9f;
                    float z = Mathf.Min(kv.Value.bounds.maxZ - 0.3f, p.z + 0.6f);
                    if (Ctx.town == null || !Ctx.town.StreetPoint(kv.Key, x, z, out var at, out _)) continue;
                    spots.Add(new Spot { area = kv.Key, bank = Banking.bankOf(p.label), kind = p.kind, at = at });
                }
            }
        }
        public override IEnumerable<WorldInteraction> Interactions(Vector3 near)
        {
            if (Ctx.areas != null && Ctx.areas.InInterior) yield break;
            if (spots == null) FindSpots();
            foreach (var s in spots)
            {
                if ((s.at - near).sqrMagnitude > 9) continue;
                var name = Banking.BankName(s.bank);
                if (s.kind == "atm")
                    yield return new WorldInteraction
                    {
                        at = s.at, what = Banking.atmOpen() ? $"{name} cash machine" : $"{name} cash machine (out of service)", verb = "Use",
                        use = () =>
                        {
                            if (!Banking.atmOpen()) { GameSession.Toast("OUT OF SERVICE. Sorry for any inconvenience.", "warn"); return; }
                            BankScreens.Atm(LevelData.Get(s.area).district, s.bank, AtmSound);
                        },
                    };
                else yield return new WorldInteraction { at = s.at, what = name, verb = "Go in", use = () => BankScreens.Branch(s.bank) };
            }
        }
    }
}
