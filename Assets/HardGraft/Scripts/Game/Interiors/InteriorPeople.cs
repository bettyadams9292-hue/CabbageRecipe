using System.Collections.Generic;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Who's in: the people the levels name at their stations (Ray behind his bar, the Firm round their tables, Priya at
    /// her till). They stand or sit where the floor plan puts them, turn to you when you come up to them, and aren't
    /// fighters: if one comes over the counter at you, that's the fight's own fighter, and this one steps out of the way.
    /// </summary>
    public sealed class InteriorPeople : MonoBehaviour
    {
        sealed class One { public Fighter f; public HumanRigView v; public Vector3 at; public float yaw; public string name, pose; public GameObject body; public float slack; }
        readonly List<One> folk = new List<One>();
        FightWorld world;
        float look;

        public int Count => folk.Count;

        public static InteriorPeople Fill(LevelData.Level lv, GameObject root, Vector3 origin)
        {
            bool netro = lv?.theme == "metro"; if (!netro && lv?.raw?["house"]?["public"] == null || !(lv.raw[netro ? "waiting" : "stations"] is JArray all)) return null;
            var lib = FindAnyObjectByType<CharacterLibrary>(); if (lib == null) return null; FightWorld.LoadMocap();
            var me = root.AddComponent<InteriorPeople>(); me.world = FindAnyObjectByType<FightWorld>(); int n = 0; var used = new HashSet<CharacterLibrary.Entry>();
            foreach (JObject s in all)
            {
                if (!(s["npc"] is JObject p) || p["rot"] == null) continue;
                string name = (string)p["name"]; int seed = (int?)p["seed"] ?? 1; People.PersonLook who = null;
                // Nobody in the room twice: a stand-in moves on to the next one free.
                for (int k = 0; k < 40; k++) { who = People.PeopleLooks.Named(lib, name, lv.id, seed + k * 7, (string)p["body"]); if (who == null || used.Add(who.entry)) break; }
                if (who?.entry == null || !who.entry.Valid) continue;
                float x = (float)s["x"] + (float)p["dx"], z = (float)s["z"] + (float)p["dz"]; int rot = (int)p["rot"];
                var o = new One { name = name, at = origin + new Vector3(x, 0, -z), yaw = rot == 0 ? 180 : rot == 1 ? -90 : rot == 2 ? 0 : 90, pose = (string)p["pose"] };
                o.f = new Fighter(new FighterConfig { id = 90000 + n++, name = name, team = "neutral", attributes = Attributes.All(4), level = 1, style = GameData.Combat.Style("street") }) { background = true };
                o.f.state = "idle"; o.f.activity = o.pose == "sit" ? (n % 3 == 0 ? "sit_talk" : "sit") : o.pose == "talk" ? "talk" : lv.theme == "boxing_gym" || lv.theme == "wrestling_club" || lv.id == "fight_club" || name == "Terry Walsh" ? "arms" : "look"; o.f.fwd = V2.FromYaw(o.yaw * Mathf.Deg2Rad); o.f.pos = o.f.prevPos = o.f.drawPos = new V3(o.at.x, 0, o.at.z);
                o.v = HumanRigView.Create(o.f, who.entry.prefab, who.entry.info.text); o.v.transform.SetParent(root.transform, true);
                // You walk round people, not through them.
                o.body = new GameObject("body " + name); o.body.transform.SetParent(root.transform, false); o.body.transform.position = o.at + Vector3.up * 0.9f; var c = o.body.AddComponent<CapsuleCollider>(); c.radius = 0.24f; c.height = 1.8f;
                for (int k = 8; k > 0; k--) o.v.Render(0.05f, k * -0.05f + n * 0.7f, 0);
                me.folk.Add(o);
            }
            return me;
        }

        void Update()
        {
            if (world == null || world.Player == null) return;
            var me = GameData.ToUnity(world.Player.pos); bool check = (look -= Time.deltaTime) <= 0; if (check) look = 0.4f; var cam = Camera.main;
            foreach (var o in folk)
            {
                if (check)
                {
                    bool gone = false; foreach (var a in world.Actors) if (a.fighter != null && a.fighter.name == o.name) gone = true;
                    if (o.v.gameObject.activeSelf == gone) { o.v.gameObject.SetActive(!gone); o.body.SetActive(!gone); }
                }
                if (!o.v.gameObject.activeSelf) continue;
                var to = me - o.at; to.y = 0; bool sat = o.pose != null && o.pose.StartsWith("sit");
                float want = !sat && to.sqrMagnitude < 9 && to.sqrMagnitude > 0.05f ? Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg : o.yaw;
                o.f.fwd = V2.FromYaw(want * Mathf.Deg2Rad); o.slack += Time.deltaTime;
                // Behind you, nobody's posed.
                if (cam != null && to.sqrMagnitude > 9 && Vector3.Dot(o.at + Vector3.up - cam.transform.position, cam.transform.forward) < 0) { o.slack = Mathf.Min(o.slack, 0.1f); continue; }
                o.v.Render(o.slack, Time.time, 0); o.slack = 0;
            }
        }
    }
}
