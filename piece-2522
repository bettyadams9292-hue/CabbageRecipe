using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game.Dogs
{
    /// <summary>What you see of a training session: its name, how far through you are, what to do next, and a bar to time it by.</summary>
    public sealed class DrillStrip
    {
        static readonly Color GREEN = new Color(0.25f, 0.72f, 0.42f), AMBER = new Color(0.91f, 0.55f, 0.16f);
        readonly VisualElement box, track, zone, mark, fill; readonly Label name, count, line, said;
        float saidUntil;
        /// <summary>What it says just now. (The tests read these.)</summary>
        public string Line => line.text;
        public string Said => said.text;

        public DrillStrip(string title)
        {
            box = new VisualElement { pickingMode = PickingMode.Ignore, name = "dogDrill" }; var s = box.style;
            s.position = Position.Absolute; s.left = Length.Percent(50); s.top = 26; s.width = 460; s.translate = new Translate(Length.Percent(-50), 0);
            s.paddingLeft = s.paddingRight = 16; s.paddingTop = 10; s.paddingBottom = 12; s.backgroundColor = new Color(14 / 255f, 15 / 255f, 18 / 255f, 0.86f);
            s.borderTopLeftRadius = s.borderTopRightRadius = s.borderBottomLeftRadius = s.borderBottomRightRadius = 10;
            var head = new VisualElement { pickingMode = PickingMode.Ignore }; head.style.flexDirection = FlexDirection.Row; head.style.justifyContent = Justify.SpaceBetween; box.Add(head);
            Label L(string text, string cls, float size, Color c, VisualElement into) { var l = ScreenKit.L(text, cls); l.style.fontSize = size; l.style.color = c; into.Add(l); return l; }
            name = L(title.ToUpperInvariant(), "f-head-800", 17, new Color(1, 0.35f, 0.38f), head); count = L("", "f-head-800", 17, Color.white, head);
            line = L("", "f-ui-600", 16, new Color(0.96f, 0.96f, 0.97f), box); line.style.whiteSpace = WhiteSpace.Normal; line.style.marginTop = 3;
            track = new VisualElement { pickingMode = PickingMode.Ignore }; track.style.height = 16; track.style.marginTop = 9; track.style.backgroundColor = new Color(1, 1, 1, 0.13f); box.Add(track);
            VisualElement Part(Color c) { var e = new VisualElement { pickingMode = PickingMode.Ignore }; e.style.position = Position.Absolute; e.style.top = 0; e.style.bottom = 0; e.style.backgroundColor = c; track.Add(e); return e; }
            fill = Part(new Color(1, 1, 1, 0.22f)); fill.style.left = 0; zone = Part(GREEN); mark = Part(Color.white); mark.style.width = 5; mark.style.top = -4; mark.style.bottom = -4; mark.style.marginLeft = -2;
            said = L("", "f-ui-600", 15, AMBER, box); said.style.marginTop = 6; said.style.display = DisplayStyle.None;
            var hud = Hud.Current != null ? Hud.Current.GetComponent<UIDocument>()?.rootVisualElement?.Q("hud") : null; hud?.Add(box); Bar(-1, 0, 0);
        }

        public void Set(string text, string counted) { if (line.text != text) line.text = text; if (count.text != counted) count.text = counted; if (said.text != "" && Time.time > saidUntil) { said.text = ""; said.style.display = DisplayStyle.None; } }
        /// <summary>How that one went, for a second or two.</summary>
        public void Say(string text, bool good) { said.text = text; said.style.color = good ? GREEN : AMBER; said.style.display = DisplayStyle.Flex; saidUntil = Time.time + 1.8f; }
        /// <summary>0..1 along: the marker, and the green from `lo` to `hi`. A marker less than 0 hides the bar. `full` fills it behind, for how far you've got.</summary>
        public void Bar(float at, float lo, float hi, float full = 0)
        {
            track.style.display = at < 0 ? DisplayStyle.None : DisplayStyle.Flex; if (at < 0) return;
            mark.style.left = Length.Percent(Mathf.Clamp01(at) * 100); lo = Mathf.Clamp01(lo); hi = Mathf.Clamp01(hi);
            zone.style.display = hi > lo ? DisplayStyle.Flex : DisplayStyle.None; zone.style.left = Length.Percent(lo * 100); zone.style.width = Length.Percent((hi - lo) * 100); fill.style.width = Length.Percent(Mathf.Clamp01(full) * 100);
        }
        public void Close() => box.RemoveFromHierarchy();
    }
}
