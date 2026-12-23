using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Areas
{
    /// <summary>What the people about (Scripts/Game/People) ask of the running areas, besides what other systems already do.</summary>
    public sealed partial class AreaRuntime
    {
        public IEnumerable<AreaFrame> StreetFrames => streets.Values;

        /// <summary>Cash on the floor (World.cash.push).</summary>
        public void LeaveCash(int amount, Vector3 at)
        {
            if (here == null || amount <= 0) return;
            here.cash.Add(new CashDrop { amount = amount, at = at, view = PickupViews.Cash(here.root != null ? here.root.transform : transform, at) });
        }

        /// <summary>What's lying about here: things, and cash in pounds.</summary>
        public (int items, int cash) OnTheFloor
        {
            get
            {
                if (here == null) return (0, 0);
                int sum = 0;
                foreach (var c in here.cash) sum += c.amount;
                return (here.items.Count, sum);
            }
        }

        /// <summary>World.pay: cash and XP, with the level-up call-out.</summary>
        public void PayPlayer(int cash, int xp) => Pay(cash, xp);

        bool peeking;
        /// <summary>
        /// Is there anything else to use here? World.findInteractable looks for someone to talk to or mug only when
        /// there's nothing else in reach.
        /// </summary>
        public bool SomethingToUse()
        {
            if (peeking) return true;
            peeking = true;
            try { return FindInteractable() != null; }
            finally { peeking = false; }
        }
        /// <summary>True while <see cref="SomethingToUse"/> is looking: the last-resort interactions keep quiet.</summary>
        public bool Peeking => peeking;
    }
}
