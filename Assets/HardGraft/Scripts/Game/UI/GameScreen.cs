using System;
using System.Collections.Generic;
using UnityEngine.UIElements;

namespace HardGraft.Game.UI
{
    /// <summary>
    /// A screen a system opens with <see cref="Hud.Open"/> (the web game's UIManager Screen): fill <see cref="root"/>,
    /// register what can be pressed with <see cref="Add"/>, and call <see cref="Refresh"/> after rebuilding it.
    /// </summary>
    public sealed class GameScreen
    {
        public readonly VisualElement root = new VisualElement();
        internal readonly List<(VisualElement el, Action go)> Items = new List<(VisualElement, Action)>();
        internal Action changed, close;
        /// <summary>What Back does (closes the screen if it isn't set).</summary>
        public Action Back;
        /// <summary>The menu key that opened it: pressed again, it closes (P puts the phone away).</summary>
        public MenuAction? Key;
        /// <summary>The part that scrolls to keep the chosen item in view.</summary>
        public ScrollView Scroll;

        /// <summary>Something you can choose: mouse, Enter / Space, or A on a pad.</summary>
        public T Add<T>(T el, Action go) where T : VisualElement { Items.Add((el, go)); return el; }
        /// <summary>Forget the choices, before rebuilding.</summary>
        public void ClearItems() => Items.Clear();
        /// <summary>The choices changed: pick them up (keeps your place).</summary>
        public void Refresh() => changed?.Invoke();
        public void Close() => close?.Invoke();
    }
}
