using System.Collections.Generic;

namespace HardGraft.Game.Areas
{
    /// <summary>What the people about (Scripts/Game/People) ask of the running areas, besides what other systems already do.</summary>
    public sealed partial class AreaRuntime
    {
        public IEnumerable<AreaFrame> StreetFrames => streets.Values;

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
