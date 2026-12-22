using HardGraft.Game.UI;

namespace HardGraft.Game.People
{
    /// <summary>ui/folkUI.ts: someone on the street after money or gear.</summary>
    public static class FolkUI
    {
        public static void OpenAddict(GameContext ctx, Pedestrians w, Ped ped)
        {
            w.addictTalking = ped;
            string him = ped.look.Him;
            var g = new GameScreen();
            var page = ScreenKit.Page(g, "On the scrounge", wallet: ScreenKit.Wallet(), area: GameSession.Area);
            void Close(bool refused) { if (refused) w.addictRefuse(); g.Close(); }
            page.Quote("Twitchy, grey in the face, eyes everywhere. “Go on. Anything. A couple of quid, or if you’re sorting…”");
            bool first = true;
            foreach (int n in StreetFolk.ADDICT_GIFTS)
            {
                int gift = n;
                bool can = GameSession.Cash >= n;
                page.Button("Give " + him + " £" + n, can ? () => { w.addictGive(gift); Close(false); } : (System.Action)null,
                    first ? ScreenKit.Tone.Primary : ScreenKit.Tone.Quiet, can ? "The street notices" : "Not enough cash on you");
                first = false;
            }
            var offer = PeopleGlue.SellDeal != null ? PeopleGlue.AddictOffer?.Invoke() : null;
            if (offer != null)
            {
                string he = him == "her" ? "she" : "he";
                page.Copy((he == "she" ? "She" : "He") + "’ll take " + offer.Value.name.ToLowerInvariant() + " for £" + offer.Value.price + ": all " + he + "’s got. Still a sale, as far as the police are concerned.");
                page.Button("Sell " + him + " one", () => { w.addictSell(); Close(false); }, ScreenKit.Tone.Primary, "£" + offer.Value.price);
            }
            page.Button("Tell them to jog on", () => Close(true), ScreenKit.Tone.Quiet);
            g.Back = () => Close(true);
            page.Done();
            ctx.hud.Open(g);
        }
    }
}
