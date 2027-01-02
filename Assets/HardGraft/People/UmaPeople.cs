using System.Collections.Generic;
using HardGraft.Game;
using HardGraft.Game.Look;
using HardGraft.Game.Money;
using HardGraft.Game.People.Body;
using HardGraft.Sim;
using UMA;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>
    /// Dresses the player's rig in a UMA body wearing their saved look, and does it again when the look changes. Everyone else
    /// near enough to make out gets one too: whoever you're fighting first, then the nearest passers-by. Past that they're
    /// drawn as they always were, which costs next to nothing. A body someone's done with is kept for the next who looks like them.
    /// </summary>
    public sealed class UmaPeople : MonoBehaviour
    {
        /// <summary>Off: everyone goes back to the old bodies.</summary>
        public static bool Wanted = true;
        public static UmaPeople Current { get; private set; }
        public UmaBody Player { get; private set; }
        FightWorld world;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (!Wanted || !PeopleBridge.Ready) return;
            PeopleBridge.NewStage = UmaStage.Create;
            PeopleBridge.Body = rig => Current != null ? Current.On(rig) : null;
            PeopleBridge.Clothed = rig => { if (Current == null || rig == null) return false; var b = Current.Player != null && Current.Player.rig == rig ? Current.Player : Current.crowd.TryGetValue(rig, out var s) ? s.body : null; return b != null && b.Ready && UmaLook.Dressed(b.avatar.umaData, b.look); };
            var go = new GameObject("People"); DontDestroyOnLoad(go); Current = go.AddComponent<UmaPeople>();
            Wallet.LookChanged += Current.Changed; MuscleSystem.Changed += Current.Changed; GameSession.Changed += Current.Swapped;
        }
        void OnDestroy() { Wallet.LookChanged -= Changed; MuscleSystem.Changed -= Changed; GameSession.Changed -= Swapped; if (Current == this) Current = null; }
        void Changed() { if (Player == null) return; var a = PeopleBridge.Worn(); on = a.ToJson(); Player.grown = Grown(a); Player.Wear(a); }
        /// <summary>Something they have has changed: dressed again only if it shows.</summary>
        void Swapped() { if (Player != null && PeopleBridge.Worn().ToJson() != on) Changed(); }
        string on;
        static Dictionary<string, float> Grown(Appearance a) => MuscleSystem.Current != null ? UmaMuscles.Grown(MuscleSystem.Current.Mine, a.muscle) : null;

        // ------------------------------------------------------------ everyone else
        /// <summary>How many at once, how far off, and how many spare are kept.</summary>
        public static int Most = 9, Spare = 10; public static float Near = 17;
        sealed class Someone { public UmaBody body; public string look; public float since; }
        readonly Dictionary<HumanRigView, Someone> crowd = new Dictionary<HumanRigView, Someone>(); readonly List<Someone> spare = new List<Someone>(); readonly Dictionary<string, Appearance> read = new Dictionary<string, Appearance>();
        readonly List<(float d, HumanRigView v)> about = new List<(float, HumanRigView)>(); readonly HashSet<Fighter> fighting = new HashSet<Fighter>(); readonly List<HumanRigView> off = new List<HumanRigView>(); float next;
        /// <summary>How many are drawn with the new body now, besides you.</summary>
        public int Drawn { get { int n = 0; foreach (var s in crowd.Values) if (s.body.Ready) n++; return n; } }
        IDictionary<string, Transform> On(HumanRigView rig) => rig == null ? null : Player != null && Player.rig == rig ? (Player.Ready ? Player.Bones : null) : crowd.TryGetValue(rig, out var s) && s.body.Ready ? s.body.Bones : null;

        void Crowd()
        {
            if (Time.unscaledTime < next || Player == null || !Player.Ready) return; next = Time.unscaledTime + 0.2f; var cam = Camera.main; if (cam == null) return; var eye = cam.transform.position; var ahead = cam.transform.forward;
            fighting.Clear(); foreach (var a in world.Actors) fighting.Add(a.fighter); about.Clear();
            foreach (var v in HumanRigView.All)
            {
                if (v == null || !v.gameObject.activeInHierarchy || v.Look == null || v == Player.rig) continue; var to = v.transform.position - eye; float d = to.magnitude; if (d > Near + (crowd.ContainsKey(v) ? 4 : 0)) continue;
                // Those you're fighting first, those behind you last.
                if (fighting.Contains(v.fighter)) d *= 0.3f; else if (Vector3.Dot(to, ahead) < 0) d += 6; if (crowd.ContainsKey(v)) d -= 2; about.Add((d, v));
            }
            about.Sort((a, b) => a.d.CompareTo(b.d)); if (about.Count > Most) about.RemoveRange(Most, about.Count - Most);
            off.Clear(); foreach (var kv in crowd) if (kv.Key == null || !about.Exists(x => x.v == kv.Key)) off.Add(kv.Key);
            foreach (var v in off)
            {
                var s = crowd[v]; crowd.Remove(v); s.since = Time.unscaledTime; bool made = s.body.Ready; s.body.Park(); if (made) spare.Add(s); else Destroy(s.body.gameObject);
                if (spare.Count > Spare) { int old = 0; for (int i = 1; i < spare.Count; i++) if (spare[i].since < spare[old].since) old = i; Destroy(spare[old].body.gameObject); spare.RemoveAt(old); }
            }
            foreach (var s in crowd.Values) if (!s.body.Ready) return;   // one at a time
            foreach (var (_, v) in about)
            {
                if (crowd.ContainsKey(v)) continue; int had = spare.FindIndex(x => x.look == v.Look);
                if (had >= 0) { var s = spare[had]; spare.RemoveAt(had); s.body.Onto(v); crowd[v] = s; continue; }
                if (!read.TryGetValue(v.Look, out var look)) read[v.Look] = look = Appearance.Sanitise(Newtonsoft.Json.Linq.JObject.Parse(v.Look));
                UmaInk.Small = true; try { crowd[v] = new Someone { look = v.Look, body = UmaBody.Create(v, look, null, 0.25f) }; } finally { UmaInk.Small = false; } return;
            }
        }

        float rest; bool Settled { get { if (Player != null && !Player.Ready) return false; foreach (var s in crowd.Values) if (!s.body.Ready) return false; return true; } }
        void Update()
        {
            Dress(); if (world != null) Crowd();
            if (Time.unscaledTime > rest) { rest = Time.unscaledTime + 2; if (Settled) UmaInk.Rest(); }
        }

        void Dress()
        {
            if (world == null) { world = FindAnyObjectByType<FightWorld>(); if (world == null) return; }
            if (world.Player == null || (Player != null && Player.rig != null && Player.rig.fighter == world.Player)) return;
            foreach (var a in world.Actors)
                if (a.fighter == world.Player && a.human != null)
                {
                    if (Player != null) Destroy(Player.gameObject);
                    var look = PeopleBridge.Worn(); on = look.ToJson(); Player = UmaBody.Create(a.human, look, Grown(look));
                }
        }
    }
}
