using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// The slice's HUD: your health (with recoverable chip) and stamina, the target's bar, the call-outs the web game
    /// makes (parry, counter, flailing, guard broken, KO) and what enemies shout. Red, white and blue as the web game's
    /// "Council Estate Grime" theme. A stand-in until the web game's HUD is rebuilt in UI Toolkit.
    /// </summary>
    public sealed class Hud : MonoBehaviour
    {
        public FightWorld world;
        public Camera cam;

        static readonly Color Red = new Color(0.86f, 0.12f, 0.15f);
        static readonly Color Blue = new Color(0.1f, 0.25f, 0.6f);
        static readonly Color Ink = new Color(0.06f, 0.06f, 0.08f, 0.85f);
        static readonly Color Chip = new Color(1f, 0.85f, 0.85f);

        sealed class Pop { public string text; public Vector3 at; public float until; public Color colour; }
        readonly List<Pop> pops = new List<Pop>();
        string banner;
        float bannerUntil;
        GUIStyle big, small, bubble;
        Texture2D white;

        void Start()
        {
            world.OnEvent += OnEvent;
        }

        void OnEvent(SimEvent e)
        {
            var p = world.Player;
            switch (e.Type)
            {
                case "hit:landed":
                {
                    var h = e.Hit;
                    var at = GameData.ToUnity(h.At);
                    Flash(h.At, h.Damage > 15 ? 0.55f : 0.35f, h.Clean ? Color.yellow : Color.white);
                    if (h.Counter) Add("COUNTER", at, Red);
                    else if (h.Clean) Add("CLEAN", at, Color.yellow);
                    if (h.ComboHits >= 3 && h.Attacker == p) Add(h.ComboHits + " HITS", at + Vector3.up * 0.3f, Color.white);
                    break;
                }
                case "hit:blocked":
                    Flash(e.Hit.At, 0.25f, new Color(0.6f, 0.75f, 1f));
                    break;
                case "hit:parried": Add("PARRY!", GameData.ToUnity(e.Other.pos) + Vector3.up * 2f, Blue); break;
                case "fighter:flail": if (e.Fighter == p) Add("FLAILING", GameData.ToUnity(e.Fighter.pos) + Vector3.up * 2.1f, Red); break;
                case "guard:broken": Add("GUARD BROKEN", GameData.ToUnity(e.Fighter.pos) + Vector3.up * 2f, Red); break;
                case "fighter:finished": Banner("FINISHED"); break;
                case "fighter:ko":
                    if (e.Fighter == p) Banner("YOU'RE DOWN");
                    else Add("KO", GameData.ToUnity(e.Fighter.pos) + Vector3.up * 1.6f, Red);
                    break;
                case "grapple:throw": if (e.Flag) Add("WALL THROW", GameData.ToUnity(e.Other.pos) + Vector3.up * 1.4f, Red); break;
                case "submission:start": Add("SUBMISSION", GameData.ToUnity(e.Other.pos) + Vector3.up * 1.2f, Red); break;
                case "action:refused": if (e.Fighter == p) Add("NO STAMINA", GameData.ToUnity(p.pos) + Vector3.up * 2.1f, Color.white); break;
            }
        }

        public void Banner(string text)
        {
            banner = text;
            bannerUntil = Time.time + 2.5f;
        }

        void Add(string text, Vector3 at, Color c) => pops.Add(new Pop { text = text, at = at, until = Time.time + 0.9f, colour = c });

        static void Flash(V3 at, float size, Color c)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            Destroy(go.GetComponent<Collider>());
            go.transform.position = GameData.ToUnity(at);
            var m = new Material(Shader.Find("Universal Render Pipeline/Unlit")) { color = c };
            go.GetComponent<Renderer>().sharedMaterial = m;
            go.AddComponent<HitFlash>().size = size;
        }

        void Styles()
        {
            if (big != null) return;
            white = Texture2D.whiteTexture;
            big = new GUIStyle(GUI.skin.label) { fontSize = 46, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter };
            small = new GUIStyle(GUI.skin.label) { fontSize = 15, fontStyle = FontStyle.Bold };
            bubble = new GUIStyle(GUI.skin.box) { fontSize = 14, fontStyle = FontStyle.Bold, alignment = TextAnchor.MiddleCenter, wordWrap = false };
            bubble.normal.textColor = Color.black;
            bubble.normal.background = white;
        }

        void Bar(Rect r, float v, float chip, Color fill)
        {
            GUI.color = Ink; GUI.DrawTexture(new Rect(r.x - 2, r.y - 2, r.width + 4, r.height + 4), white);
            GUI.color = Chip; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v + chip), r.height), white);
            GUI.color = fill; GUI.DrawTexture(new Rect(r.x, r.y, r.width * Mathf.Clamp01(v), r.height), white);
            GUI.color = Color.white;
        }

        void OnGUI()
        {
            if (world == null || world.Player == null) return;
            Styles();
            var p = world.Player;
            float maxH = p.vitals.MaxHealth;

            GUI.Label(new Rect(24, 14, 400, 22), "YOU  ·  " + p.style.name.ToUpper(), small);
            Bar(new Rect(24, 38, 320, 16), p.vitals.health / maxH, p.vitals.recoverable / maxH, Red);
            Bar(new Rect(24, 60, 240, 9), p.vitals.stamina / p.vitals.MaxStamina, 0, p.vitals.gassed ? Color.gray : Blue);
            if (p.weapon != null) GUI.Label(new Rect(24, 74, 400, 22), p.weapon.data.name.ToUpper() + "  " + p.weapon.hits + "/" + p.weapon.data.durability, small);

            var t = p.target;
            if (t != null && !t.IsKO && p.SquaredUp)
            {
                float w = 380;
                var r = new Rect((Screen.width - w) / 2, 30, w, 14);
                GUI.Label(new Rect(r.x, 8, w, 22), t.name.ToUpper(), small);
                Bar(r, t.vitals.health / t.vitals.MaxHealth, t.vitals.recoverable / t.vitals.MaxHealth, Red);
            }

            foreach (var a in world.Actors)
            {
                if (a.say == null || Time.time > a.sayUntil || a.fighter.IsKO) continue;
                var sp = cam.WorldToScreenPoint(a.view.transform.position + Vector3.up * 2.15f);
                if (sp.z <= 0) continue;
                var size = bubble.CalcSize(new GUIContent(a.say)) + new Vector2(16, 8);
                GUI.Box(new Rect(sp.x - size.x / 2, Screen.height - sp.y - size.y, size.x, size.y), a.say, bubble);
            }

            pops.RemoveAll(x => Time.time > x.until);
            foreach (var pop in pops)
            {
                float k = 1 - (pop.until - Time.time) / 0.9f;
                var sp = cam.WorldToScreenPoint(pop.at + Vector3.up * k * 0.4f);
                if (sp.z <= 0) continue;
                var st = new GUIStyle(small) { fontSize = 22, alignment = TextAnchor.MiddleCenter };
                st.normal.textColor = new Color(pop.colour.r, pop.colour.g, pop.colour.b, 1 - k * k);
                GUI.Label(new Rect(sp.x - 120, Screen.height - sp.y - 15, 240, 30), pop.text, st);
            }

            if (banner != null && Time.time < bannerUntil)
            {
                big.normal.textColor = Color.white;
                GUI.color = Ink; GUI.DrawTexture(new Rect(0, Screen.height * 0.38f, Screen.width, 80), white); GUI.color = Color.white;
                GUI.Label(new Rect(0, Screen.height * 0.38f, Screen.width, 80), banner, big);
            }

            GUI.Label(new Rect(24, Screen.height - 30, 1400, 22),
                "WASD move (double-tap to run) · Mouse look · J/I punch · K/L kick · Space block · Shift dodge · C jump · U grab · O special · Tab swap · R reset · Esc free mouse", small);
        }
    }

    /// <summary>A quick burst where a hit lands.</summary>
    public sealed class HitFlash : MonoBehaviour
    {
        public float size = 0.35f;
        float t;
        void Update()
        {
            t += Time.deltaTime;
            float k = t / 0.12f;
            transform.localScale = Vector3.one * size * (0.4f + k);
            if (k >= 1) Destroy(gameObject);
        }
    }
}
