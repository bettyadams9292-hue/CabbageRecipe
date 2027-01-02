namespace HardGraft.Sim
{
    /// <summary>What the player means by a button, whatever they're holding. The devices say which was pressed (Game/Controls/Bindings.cs).</summary>
    public enum Act { Light, Heavy, Power, Grapple, Dodge, Block, Modifier, LockOn, SwitchTarget, Sprint }

    /// <summary>
    /// One layout for every controller, and what each button comes to from where you are. The fight rules underneath still go by the
    /// original's four attacks (light and heavy punch, light and heavy kick), special and grab; nobody has to know them to play:
    ///
    ///                standing, or in a fight            in somebody's grip, or they're in yours
    ///   Light        the style's light attack           hit them
    ///   Heavy        its heavy attack                   hit them hard
    ///   + Modifier   the light or heavy kick
    ///   Power        its special; + Modifier the kick   choke or lock
    ///   Grapple      grab; out of a fight, use          throw, or move on to a better hold
    ///   Dodge        dodge; out of a fight, jump        let go, or get out
    ///   Sprint, lock on, switch target: the same everywhere. Out of a fight, switch target is the phone.
    ///
    /// Strings come from the order they're pressed in, by each style's own combo graph.
    /// </summary>
    public static class FightPad
    {
        /// <summary>What a press comes to. `button` is a CommandFrame button, or null.</summary>
        public struct Press { public string button; public bool special, use, phone, lockOn, next, run; }

        public static Press Of(Act act, bool modifier, bool inHold, bool fighting)
        {
            switch (act)
            {
                case Act.Light: return new Press { button = modifier && !inHold ? "lk" : "lp" };
                case Act.Heavy: return new Press { button = modifier && !inHold ? "hk" : "hp" };
                case Act.Power: return inHold ? new Press { button = "hk" } : new Press { button = modifier ? "hk" : "hp", special = true };
                // Out of a fight it's the use button too, and the world decides which counts: a door, or whoever you've walked up to.
                case Act.Grapple: return inHold ? new Press { button = "lk" } : new Press { button = "grab", use = true };
                case Act.Dodge: return new Press { button = inHold ? "grab" : modifier || !fighting ? "jump" : "dodge" };
                case Act.LockOn: return new Press { lockOn = true };
                case Act.SwitchTarget: return fighting ? new Press { next = true } : new Press { phone = true };
                case Act.Sprint: return new Press { run = true };
            }
            return default;
        }

        /// <summary>Which button brings a hold's move out, for the prompts: the other way round from <see cref="Of"/>.</summary>
        public static Act InHold(string button) => button == "lp" ? Act.Light : button == "hp" ? Act.Heavy : button == "lk" ? Act.Grapple : button == "hk" ? Act.Power : Act.Dodge;
    }
}
