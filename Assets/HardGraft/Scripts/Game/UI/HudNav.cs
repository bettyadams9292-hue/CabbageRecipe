using System;
using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace HardGraft.Game
{
    /// <summary>
    /// Getting about any screen without a mouse, the same everywhere: the four directions go to whatever is that way on
    /// the page (rows, tiles, tabs), holding one keeps going, LB / RB change tab, the right stick scrolls. Along the bottom,
    /// what the pad's buttons do, while a pad's in use.
    /// </summary>
    public sealed partial class Hud
    {
        const float HOLD = 0.38f, REPEAT = 0.085f;
        int heldWay = -1;
        float nextRepeat;
        VisualElement padHint;
        Label padHintText;

        static readonly Vector2[] Ways = { new Vector2(0, -1), new Vector2(-1, 0), new Vector2(0, 1), new Vector2(1, 0) };   // up, left, down, right (screen y goes down)

        static bool WayHeld(int w, Keyboard kb, Gamepad pad)
        {
            if (kb != null)
            {
                var a = w == 0 ? kb.upArrowKey : w == 1 ? kb.leftArrowKey : w == 2 ? kb.downArrowKey : kb.rightArrowKey;
                var b = w == 0 ? kb.wKey : w == 1 ? kb.aKey : w == 2 ? kb.sKey : kb.dKey;
                if (a.isPressed || b.isPressed) return true;
            }
            if (pad == null || !pad.added) return false;
            var d = w == 0 ? pad.dpad.up : w == 1 ? pad.dpad.left : w == 2 ? pad.dpad.down : pad.dpad.right;
            var s = pad.leftStick.ReadValue();
            return d.isPressed || (w == 0 ? s.y > 0.6f : w == 1 ? s.x < -0.6f : w == 2 ? s.y < -0.6f : s.x > 0.6f);
        }

        void Navigate(Screen s, Keyboard kb, Gamepad pad)
        {
            // One way at a time: a new press moves at once, held it repeats.
            int way = -1;
            for (int w = 0; w < 4; w++) if (WayHeld(w, kb, pad) && (way < 0 || w == heldWay)) way = w;
            float now = Time.unscaledTime;
            if (way >= 0 && (way != heldWay || now >= nextRepeat))
            {
                bool fresh = way != heldWay;
                nextRepeat = now + (fresh ? HOLD : REPEAT);
                int to = Towards(s, way, fresh);
                if (to >= 0 && to != s.focus) Focus(s, to);
                else if (to < 0 && s.scroll != null) s.scroll.scrollOffset += new Vector2(0, Ways[way].y * 90);   // nothing that way: read on down the page
            }
            heldWay = way;
            if (pad != null && pad.added)
            {
                if (pad.leftShoulder.wasPressedThisFrame) TabBy(s, -1);
                if (pad.rightShoulder.wasPressedThisFrame) TabBy(s, 1);
                float y = pad.rightStick.ReadValue().y;
                if (s.scroll != null && Mathf.Abs(y) > 0.2f) s.scroll.scrollOffset -= new Vector2(0, y * 1100 * Time.unscaledDeltaTime);
            }
        }

        static bool There(VisualElement e, out Rect r)
        {
            r = e.worldBound;
            return !float.IsNaN(r.width) && r.width > 1 && r.height > 1 && e.resolvedStyle.display != DisplayStyle.None && e.resolvedStyle.visibility == Visibility.Visible;
        }

        /// <summary>The item that way from the one you're on. -1: none.</summary>
        static int Towards(Screen s, int way, bool wrap)
        {
            int n = s.items.Count;
            if (n == 0) return -1;
            bool upDown = way == 0 || way == 2;
            int step = way == 0 || way == 1 ? -1 : 1;
            if (s.focus < 0 || s.focus >= n || !There(s.items[s.focus], out var c)) return upDown ? (s.focus + step + n) % n : -1;
            var d = Ways[way];
            int best = -1, far = -1;
            float bestScore = float.MaxValue, farScore = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                if (i == s.focus || !There(s.items[i], out var r)) continue;
                var off = r.center - c.center;
                float ahead = off.x * d.x + off.y * d.y;
                // How far out of line it is: nothing if the two overlap across the way you're going.
                float aside = upDown ? Mathf.Max(0, Mathf.Max(r.xMin - c.xMax, c.xMin - r.xMax)) : Mathf.Max(0, Mathf.Max(r.yMin - c.yMax, c.yMin - r.yMax));
                float across = Mathf.Abs(upDown ? off.x : off.y);
                float clear = upDown ? Mathf.Min(r.height, c.height) * 0.4f : Mathf.Min(r.width, c.width) * 0.4f;
                if (ahead > clear)
                {
                    if (!upDown && aside > 30) continue;   // left and right stay on the row
                    float score = ahead + aside * 2.5f + across * 0.15f;
                    if (score < bestScore) { bestScore = score; best = i; }
                }
                else if (upDown && ahead < -clear)
                {
                    float score = ahead + aside * 2.5f + across * 0.15f;   // the furthest the other way: round to it
                    if (score < farScore) { farScore = score; far = i; }
                }
            }
            return best >= 0 ? best : wrap && upDown ? far : -1;
        }

        /// <summary>LB / RB: the next tab along, on a page that has them.</summary>
        void TabBy(Screen s, int by)
        {
            VisualElement row = null;
            int first = -1, count = 0, on = -1;
            for (int i = 0; i < s.items.Count; i++)
            {
                var e = s.items[i];
                if (!e.ClassListContains("kit-tab") || !There(e, out _)) continue;
                if (row == null) { row = e.parent; first = i; }
                if (e.parent != row) continue;
                if (e.ClassListContains("on")) on = i;
                count++;
            }
            if (row == null || on < 0) return;
            int to = first + ((on - first + by) % count + count) % count;
            if (to == on || s.items[to].ClassListContains("disabled")) return;
            Sound.Sounds.Play("ui_confirm", 0.2f, 1.1f, 0, 0.02f);
            s.acts[to]?.Invoke();
        }

        /// <summary>"A choose, B back" along the bottom, with a pad in hand.</summary>
        void PadHint(Screen s)
        {
            bool show = s != null && PlayerInput.Current != null && PlayerInput.Current.LastDevice == InputSource.Gamepad;
            if (padHint == null)
            {
                if (!show) return;
                padHintText = new Label { pickingMode = PickingMode.Ignore };
                padHintText.AddToClassList("f-ui-600");
                padHintText.style.color = new Color(1, 1, 1, 0.86f); padHintText.style.fontSize = 13;
                padHint = new VisualElement { pickingMode = PickingMode.Ignore };
                var st = padHint.style;
                st.position = Position.Absolute; st.bottom = 10; st.right = 18;
                st.paddingLeft = st.paddingRight = 12; st.paddingTop = st.paddingBottom = 5;
                st.borderTopLeftRadius = st.borderTopRightRadius = st.borderBottomLeftRadius = st.borderBottomRightRadius = 12;
                st.backgroundColor = new Color(0.03f, 0.03f, 0.05f, 0.72f);
                padHint.Add(padHintText);
            }
            if (!show) { padHint.RemoveFromHierarchy(); return; }
            bool tabs = false;
            foreach (var e in s.items) if (e.ClassListContains("kit-tab") && e.parent != null) { foreach (var k in e.parent.Children()) tabs |= k.ClassListContains("on"); if (tabs) break; }
            string text = "A  Choose  \u00b7  B  Back" + (tabs ? "  \u00b7  LB / RB  Tab" : "") + (s.scroll != null && s.scroll.verticalScroller.highValue > 1 ? "  \u00b7  Right stick  Scroll" : "");
            if (padHintText.text != text) padHintText.text = text;
            if (padHint.parent != screensEl) screensEl.Add(padHint); else if (screensEl.IndexOf(padHint) != screensEl.childCount - 1) padHint.BringToFront();
        }
    }
}
#if UNITY_EDITOR
namespace HardGraft.Game
{
    public sealed partial class Hud
    {
        /// <summary>For the tests: the open screen's choices, and any the four directions and the tabs can't get to.</summary>
        public (int items, int focus, string lost) Reach()
        {
            if (stack.Count == 0) return (0, -1, "no screen");
            var s = stack[stack.Count - 1];
            int was = s.focus;
            var seen = new System.Collections.Generic.HashSet<int> { was };
            var todo = new System.Collections.Generic.Queue<int>(seen);
            while (todo.Count > 0)
            {
                s.focus = todo.Dequeue();
                for (int w = 0; w < 4; w++) { int to = Towards(s, w, true); if (to >= 0 && seen.Add(to)) todo.Enqueue(to); }
            }
            s.focus = was;
            string lost = "";
            for (int i = 0; i < s.items.Count; i++)
                if (!seen.Contains(i) && There(s.items[i], out _)) lost += (lost == "" ? "" : ", ") + (UnityEngine.UIElements.UQueryExtensions.Q<UnityEngine.UIElements.Label>(s.items[i])?.text ?? "item " + i);
            return (s.items.Count, was, lost);
        }
    }
}
#endif
