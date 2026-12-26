using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game.Bosses
{
    /// <summary>
    /// Bosses as themselves. FightWorld draws every enemy as one of the exported passers-by; each boss has a body of his own
    /// (Bosses/Resources/Bosses, built from the look in bosses.json), put on him as he turns up. "id_2" is what he looks
    /// like from his second phase on (his coat off). They're read from disk as you come onto his street, not as he appears.
    /// </summary>
    public sealed class BossLooks : GameSystem
    {
        sealed class Body { public ResourceRequest prefab, info; }
        readonly Dictionary<string, Body> bodies = new Dictionary<string, Body>();
        sealed class Worn { public BossDef def; public int phase; public string look; }
        readonly Dictionary<Fighter, Worn> worn = new Dictionary<Fighter, Worn>();
        readonly HashSet<Fighter> seen = new HashSet<Fighter>();
        readonly List<Fighter> gone = new List<Fighter>();

        /// <summary>The body a boss is drawn with now (null: one of the passers-by).</summary>
        public string Wearing(Fighter f) => worn.TryGetValue(f, out var w) ? w.look : null;

        public override void AreaEntered(string id, string entry, bool interior)
        {
            var lv = LevelData.Get(id);
            if (lv?.encounters == null) return;
            foreach (var e in lv.encounters)
                if (e.boss != null && GameData.Combat.Bosses.TryGetValue(e.boss, out var def)) Fetch(def);
        }

        void Fetch(BossDef def)
        {
            Get(def.id);
            for (int n = 1; n <= (def.phases?.Length ?? 0); n++) Get(def.id + "_" + n);
        }

        Body Get(string name)
        {
            if (!bodies.TryGetValue(name, out var b))
                bodies[name] = b = new Body { prefab = Resources.LoadAsync<GameObject>("Bosses/" + name), info = Resources.LoadAsync<TextAsset>("Bosses/" + name) };
            return b;
        }

        public override void Tick(float dt)
        {
            var actors = Ctx.world.Actors;
            for (int i = 0; i < actors.Count; i++)
            {
                var a = actors[i];
                if (!seen.Add(a.fighter)) continue;
                var def = BossOf(a.archetype);
                if (def == null) continue;
                worn[a.fighter] = new Worn { def = def };
                Wear(a, def.id);
            }
            if (worn.Count > 0) Phases(actors);
            if (seen.Count > actors.Count + 24) seen.RemoveWhere(f => !Ctx.world.Sim.fighters.Contains(f));
        }

        static BossDef BossOf(Archetype card)
        {
            // AreaRuntime files a boss's card as "boss:<id>".
            if (card == null || card.id != "boss") return null;
            foreach (var kv in GameData.Combat.Bosses)
                if (GameData.Combat.Archetypes.TryGetValue("boss:" + kv.Key, out var c) && c == card) return kv.Value;
            return null;
        }

        void Phases(List<FightWorld.Actor> actors)
        {
            gone.Clear();
            foreach (var kv in worn)
            {
                var f = kv.Key; var w = kv.Value;
                var a = actors.Find(x => x.fighter == f);
                if (a == null) { gone.Add(f); continue; }
                if (f.IsKO || w.def.phases == null) continue;
                float left = f.vitals.health / f.vitals.MaxHealth;
                while (w.phase < w.def.phases.Length && left < w.def.phases[w.phase].below) Wear(a, w.def.id + "_" + ++w.phase);
            }
            foreach (var f in gone) worn.Remove(f);
        }

        /// <summary>Change how he's drawn; the fight never knows. Nothing by that name: he stays as he is.</summary>
        void Wear(FightWorld.Actor a, string name)
        {
            var b = Get(name);
            var prefab = b.prefab.asset as GameObject; var info = b.info.asset as TextAsset;   // waits for it if it's still coming
            if (prefab == null || info == null) return;
            var old = a.ViewTransform.gameObject;
            var now = HumanRigView.Create(a.fighter, prefab, info.text);
            now.transform.SetPositionAndRotation(old.transform.position, old.transform.rotation);
            now.transform.SetParent(old.transform.parent, true);
            a.human = now;
            a.view = null;
            worn[a.fighter].look = name;
            old.SetActive(false);
            Object.Destroy(old);
        }
    }
}
