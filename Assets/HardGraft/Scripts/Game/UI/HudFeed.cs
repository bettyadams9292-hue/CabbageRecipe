using System.Collections.Generic;
using System.Text.RegularExpressions;
using HardGraft.Game.UI;
using UnityEngine;
using UnityEngine.UIElements;

namespace HardGraft.Game
{
    /// <summary>
    /// The HUD's messages: notification cards (notifications.ts), the big call-outs (Hud.notify), the area banner
    /// (Hud.showBanner), the "pussy out" shout and the message log the phone reads (Hud.remember).
    /// </summary>
    public sealed partial class Hud
    {
        // ---- notification cards ----------------------------------------------------------------------------

        sealed class Note
        {
            public VisualElement el;
            public Label badge;
            public string key;
            public int count = 1;
            public float born, until, bumpAt = -99, outAt = -1, height;
        }
        readonly List<Note> live = new List<Note>();
        // Two while a boss is up: the fight wants the middle of the screen.
        static int MaxShown => HudModel.Boss != null ? 2 : 3;

        static readonly Dictionary<string, string> KindIcon = new Dictionary<string, string>
        {
            { "cash", "Icons/cash_twenties" }, { "item", "Icons/parcel" }, { "info", "Icons/info" }, { "warn", "Icons/warning" }, { "need", "Icons/bell" },
        };

        /// <summary>A message, kept for the phone's messages: no pop-up, the phone button shows a dot until read.</summary>
        public readonly List<(string text, string kind, float at, int count)> log = new List<(string, string, float, int)>();
        int unread;
        public int UnreadCount => unread;
        public void MarkRead() => unread = 0;

        public void Remember(string text, string kind = "info")
        {
            int old = log.FindIndex(m => m.text == text);
            int count = old >= 0 ? log[old].count + 1 : 1;
            if (old >= 0) log.RemoveAt(old);
            log.Add((text, kind, now, count));
            if (log.Count > 12) log.RemoveAt(0);
            unread++;
        }

        /// <summary>A notification card (Hud.toast): cash, item, info or warn; "Title: the rest" puts the title in bold.</summary>
        public void Toast(string text, string kind = "info", Color? accent = null)
        {
            Remember(text, kind);
            Show(text, kind, accent);
        }

        void Show(string text, string kind, Color? accent)
        {
            if (!built) return;
            var key = kind + "|" + text;
            var same = live.Find(n => n.key == key && n.outAt < 0);
            if (same != null)
            {
                same.count++;
                same.badge.text = "\u00d7" + same.count;
                same.badge.RemoveFromClassList("off");
                same.bumpAt = now;
                // It just happened again, so it's the newest: back to the top of the stack.
                live.Remove(same);
                live.Insert(0, same);
                same.el.SendToBack();
                Arm(same, text);
                return;
            }
            Split(text, out var title, out var body);
            var badge = L("", "ntf-count f-head-800 off");
            var accentEl = E("ntf-accent");
            if (accent != null) accentEl.style.backgroundColor = accent.Value;
            var textCol = E("ntf-text");
            if (title.Length > 0) textCol.Add(L(title, "ntf-title f-head-800"));
            if (body.Length > 0) textCol.Add(L(body, "ntf-body f-ui-400"));
            var el = E("ntf " + kind, accentEl, E("ntf-icon", Img(KindIcon.TryGetValue(kind, out var ic) ? ic : "Icons/info", "ntf-icon-img")), textCol, badge);
            el.style.opacity = 0;
            ntfStack.Insert(0, el);
            var n = new Note { el = el, badge = badge, key = key, born = now };
            live.Insert(0, n);
            Arm(n, text);
            int shown = 0;
            foreach (var x in live) if (x.outAt < 0) shown++;
            for (int i = live.Count - 1; i >= 0 && shown > MaxShown; i--)
                if (live[i].outAt < 0) { live[i].el.RemoveFromHierarchy(); live.RemoveAt(i); shown--; }
        }

        /// <summary>Long enough to read: about 2.6 s plus a little per letter, at most 7 s.</summary>
        void Arm(Note n, string text) => n.until = now + Mathf.Min(7000, 2600 + text.Length * 38) / 1000f;

        static readonly Regex TitleRx = new Regex("^([^:.!?\u201c\"]{2,28}):\\s+(.+)$", RegexOptions.Singleline);

        static void Split(string text, out string title, out string body)
        {
            var m = TitleRx.Match(text);
            if (!m.Success) { title = ""; body = text; return; }
            title = m.Groups[1].Value;
            var rest = m.Groups[2].Value;
            body = char.ToUpperInvariant(rest[0]) + rest.Substring(1);
        }

        void UpdateNotes(float dt)
        {
            for (int i = live.Count - 1; i >= 0; i--)
            {
                var n = live[i];
                if (n.outAt < 0 && now >= n.until)
                {
                    n.outAt = now;
                    n.height = n.el.layout.height;
                }
                if (n.outAt >= 0)
                {
                    // Fold away: fade and slide up, then close the gap.
                    float k = Mathf.Clamp01((now - n.outAt) / 0.24f);
                    n.el.style.opacity = 1 - k;
                    n.el.style.translate = new Translate(0, -10 * k);
                    n.el.style.scale = new Scale(Vector3.one * Mathf.Lerp(1, 0.98f, k));
                    if (!float.IsNaN(n.height)) n.el.style.height = n.height * (1 - k);
                    n.el.style.marginBottom = 6 * (1 - k);
                    if (k >= 1) { n.el.RemoveFromHierarchy(); live.RemoveAt(i); }
                    continue;
                }
                // Drop in: cubic-bezier(0.2, 0.9, 0.3, 1.2) over 0.28 s, a touch of overshoot.
                float t = Mathf.Clamp01((now - n.born) / 0.28f);
                float e = BackOut(t);
                n.el.style.opacity = Mathf.Clamp01(t * 1.6f);
                n.el.style.translate = new Translate(0, -14 * (1 - e));
                float s = Mathf.Lerp(0.97f, 1, e);
                float b = (now - n.bumpAt) / 0.3f;
                if (b >= 0 && b < 1) s *= 1 + 0.025f * Mathf.Sin(b * Mathf.PI);
                n.el.style.scale = new Scale(new Vector3(s, s, 1));
            }
        }

        static float BackOut(float t)
        {
            const float c1 = 1.2f, c3 = c1 + 1;
            float x = t - 1;
            return 1 + c3 * x * x * x + c1 * x * x;
        }

        public void ClearNotes()
        {
            foreach (var n in live) n.el.RemoveFromHierarchy();
            live.Clear();
        }

        // ---- big call-outs ------------------------------------------------------------------------------------

        sealed class Notice { public VisualElement el; public float born, life; }
        readonly List<Notice> shown = new List<Notice>();

        /// <summary>
        /// A big centre-screen call-out (Hud.notify): big, warn or info. Anything longer than a call-out is a
        /// notification instead. `art` names painted titles (FIGHT!, a boss's name and title) to show in its place.
        /// </summary>
        public void Notify(string text, string kind = "info", params string[] art)
        {
            if (!built) return;
            var painted = new List<string>();
            if (art != null) foreach (var a in art) if (Art("Titles/" + a) != null) painted.Add(a);
            // FIGHT! and a boss's name have a painted title of their own: use it, whoever is calling.
            if (kind == "big" && painted.Count == 0 && TitleFor(text) is string own) painted.Add(own);
            if (text.Length > 22 && painted.Count == 0)
            {
                Toast(text, kind == "warn" ? "warn" : "info");
                return;
            }
            VisualElement el;
            if (painted.Count > 0)
            {
                el = E("notice notice-art " + kind);
                for (int i = 0; i < painted.Count; i++)
                {
                    var img = TitleImage(painted[i], i == 0 ? 150 : 58);
                    if (i > 0) img.style.marginTop = -10;
                    el.Add(img);
                }
            }
            else el = L(text.ToUpperInvariant(), "notice f-stencil-900 " + kind);
            notices.Add(el);
            shown.Add(new Notice { el = el, born = now, life = kind == "big" ? 1.6f : 1.1f });
            while (shown.Count > 3) { shown[0].el.RemoveFromHierarchy(); shown.RemoveAt(0); }
            UpdateNotices();
        }

        /// <summary>A painted title graphic at a given height, its width from the picture.</summary>
        static VisualElement TitleImage(string slug, float height)
        {
            var t = Art("Titles/" + slug);
            var e = E("title-art");
            e.style.height = height;
            if (t != null)
            {
                e.style.backgroundImage = new StyleBackground(t);
                e.style.width = height * t.width / Mathf.Max(1, t.height);
            }
            return e;
        }

        void UpdateNotices()
        {
            for (int i = shown.Count - 1; i >= 0; i--)
            {
                var n = shown[i];
                float age = now - n.born;
                if (age >= n.life) { n.el.RemoveFromHierarchy(); shown.RemoveAt(i); continue; }
                // notice-in: from 1.4x and clear to full size in 0.18 s.
                float k = Mathf.Clamp01(age / 0.18f);
                float e = 1 - (1 - k) * (1 - k);
                n.el.style.scale = new Scale(Vector3.one * Mathf.Lerp(1.4f, 1, e));
                n.el.style.opacity = e;
            }
            // Under the cards, never over them.
            if (shown.Count == 0) return;
            var cards = ntfStack.worldBound;
            float top = notices.parent.layout.height * 0.24f;
            float under = live.Count > 0 && !float.IsNaN(cards.yMax) ? notices.parent.WorldToLocal(new Vector2(0, cards.yMax)).y + 8 : 0;
            notices.style.top = Mathf.Max(top, under);
        }

        // ---- the area banner ----------------------------------------------------------------------------------

        float bannerAt = -99;

        /// <summary>The web game's titles.ts slug: lower case, "&" as "and", apostrophes dropped, the rest dashes.</summary>
        public static string Slugify(string text)
        {
            var s = (text ?? "").ToLowerInvariant().Replace("&", " and ").Replace("'", "").Replace("\u2019", "").Replace("\u2018", "");
            s = Regex.Replace(s, "[^a-z0-9]+", "-");
            return s.Trim('-');
        }

        /// <summary>A painted title for a place or name: its slug, or without a leading "the".</summary>
        public static string TitleFor(string text)
        {
            var s = Slugify(text);
            if (s.Length == 0) return null;
            if (Art("Titles/" + s) != null) return s;
            var bare = s.StartsWith("the-") ? s.Substring(4) : s;
            return Art("Titles/" + bare) != null ? bare : null;
        }

        /// <summary>
        /// The district name card on arriving somewhere (Hud.showBanner): one painted title (the place's, else the
        /// district's with the place in words, else plain words) and the other name small underneath.
        /// </summary>
        public void ShowBanner(string district, string place)
        {
            if (!built) Build();
            if (!built) return;
            district = district ?? "";
            place = place ?? "";
            var placeArt = TitleFor(place);
            var districtArt = placeArt != null ? null : TitleFor(district);
            VisualElement big;
            if (placeArt != null) big = TitleImage(placeArt, 132);
            else if (districtArt != null) big = TitleImage(districtArt, 132);
            else big = L((place.Length > 0 ? place : district).ToUpperInvariant(), "place-title f-stencil-600");
            var small = placeArt != null ? (district != place ? district : "") : districtArt != null ? place : place.Length > 0 && district != place ? district : "";
            banner.Clear();
            banner.Add(big);
            if (small.Length > 0) banner.Add(L(small, "place-sub f-stencil-600"));
            bannerAt = now;
            UpdateBanner();
        }

        void UpdateBanner()
        {
            // banner 3.2 s: in over the first 12 % (rising 12px), held to 75 %, then fading out.
            float k = (now - bannerAt) / 3.2f;
            float op, y = 0;
            if (k < 0 || k >= 1) op = 0;
            else if (k < 0.12f) { float e = k / 0.12f; op = e; y = 12 * (1 - EaseOut(e)); }
            else if (k < 0.75f) op = 1;
            else op = 1 - (k - 0.75f) / 0.25f;
            banner.style.opacity = op;
            banner.style.translate = new Translate(0, y);
        }

        // ---- pussying out --------------------------------------------------------------------------------------

        /// <summary>The big shout when you pussy out: a line slammed across the middle, with what it cost under it.</summary>
        public void Shame(string title, string sub)
        {
            if (!built) return;
            hudEl.Q(className: "shame")?.RemoveFromHierarchy();
            var el = E("shame", L(title.ToUpperInvariant(), "shame-title f-stencil-900"), L(sub, "shame-sub f-head-800"));
            hudEl.Add(el);
            float born = now;
            el.schedule.Execute(() =>
            {
                float a = now - born;
                el.style.opacity = a < 0.12f ? a / 0.12f : a > 2.3f ? 1 - (a - 2.3f) / 0.5f : 1;
                el.style.scale = new Scale(Vector3.one * (a < 0.12f ? Mathf.Lerp(1.5f, 1, a / 0.12f) : 1));
                if (a > 2.8f) el.RemoveFromHierarchy();
            }).Every(16).Until(() => el.parent == null);
        }
    }
}
