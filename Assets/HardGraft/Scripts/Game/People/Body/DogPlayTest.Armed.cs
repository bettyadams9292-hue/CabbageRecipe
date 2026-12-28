#if UNITY_EDITOR
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using HardGraft.Game.Look;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Parts "armed" and "armed2": each weapon in the player's hand, walking about, squared up and swinging. "throws": thrown at someone, at a wall and at nothing, till it's lying there and picked up again.</summary>
    public sealed partial class DogPlayTest
    {
        static readonly string[] ARMED = { "brick", "bottle", "bat", "crowbar", "chain", "shovel" }, ARMED2 = { "chair", "tv", "cone", "plank", "pole", "dustbin_lid", "skateboard", "knife" };

        /// <summary>The lowest any corner of it is over the floor.</summary>
        static float LowEnd(HeldThing h) { var s = h.What.Size; float low = 99; for (int i = 0; i < 8; i++) low = Mathf.Min(low, h.Thing.transform.TransformPoint(s.center + Vector3.Scale(s.extents, new Vector3((i & 1) * 2 - 1, (i >> 1 & 1) * 2 - 1, (i >> 2 & 1) * 2 - 1))).y); return low; }

        IEnumerator Armed(string[] ids)
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            foreach (var id in ids)
            {
                P.EquipWeapon(id); yield return Secs(0.7f); yield return new WaitForEndOfFrame(); var h = HeldThing.Of(P); bool on = h != null && h.Thing != null && h.Thing.activeInHierarchy;
                if (!Check(id + " is in the hand", on)) continue;
                Them(Mine, id + "-carry", 1.7f, 0.05f, 1.7f, 0.95f, 36);
                Press(Key.W); yield return Secs(0.45f); float low = 99, off = 0; var hand = Mine.hands[h.Hand]; for (int i = 0; i < 24; i++) { yield return new WaitForEndOfFrame(); if (h.What.Links) { low = 1; continue; } low = Mathf.Min(low, LowEnd(h) - Mine.transform.position.y); h.What.Place(hand, h.What.carry, out var at, out _); off = Mathf.Max(off, Vector3.Distance(at, h.Thing.transform.position)); }
                Them(Mine, id + "-walk", 2.0f, 0.05f, 0.9f, 0.95f, 36); Release(Key.W); yield return Secs(0.2f);
                Check(id + " stays off the floor walking", low > -0.01f, $"{low * 100:0} cm"); if (off > 0.12f) Check(id + " stays in the hand", false, $"{off * 100:0} cm out");
            }
            var foe = Lad(2.4f); yield return Secs(0.5f);
            foreach (var id in ids)
            {
                P.EquipWeapon(id); foe.vitals.health = foe.vitals.MaxHealth; P.vitals.health = P.vitals.MaxHealth; float end = Time.realtimeSinceStartup + 1.1f; while (Time.realtimeSinceStartup < end) { foe.vitals.health = foe.vitals.MaxHealth; P.vitals.health = P.vitals.MaxHealth; if (foe.IsAttacking) foe.SetState("idle"); yield return null; }
                yield return new WaitForEndOfFrame(); var h = HeldThing.Of(P); if (h?.Thing == null) { Check(id + " squared up", false, "nothing in the hand"); continue; }
                Them(Mine, id + "-ready", 2.1f, 0.15f, 1.7f, 1.12f, 42); if (h.What.two > -5) Check(id + ": the other hand's on it too", h.SecondOff >= 0 && h.SecondOff < 0.06f, h.SecondOff < 0 ? "not on it" : $"{h.SecondOff * 100:0.0} cm off");
                Press(Key.J); yield return null; yield return null; Release(Key.J); yield return Until(() => P.IsAttacking, 0.4f); yield return Until(() => !P.IsAttacking || P.move != null && P.move.frame >= P.move.startup, 0.6f); yield return new WaitForEndOfFrame(); Them(Mine, id + "-swing", 2.4f, 0.15f, 0.9f, 1.12f, 48); yield return Secs(0.08f); yield return new WaitForEndOfFrame(); Them(Mine, id + "-after", 2.4f, 0.15f, 0.9f, 1.12f, 48); yield return Secs(0.35f);
            }
            P.weapon = null; ctx.areas.TakeOut(foe);
        }

        /// <summary>Each swing from the side, light and heavy, picture by picture.</summary>
        IEnumerator Swings(string[] ids)
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            foreach (var id in ids) foreach (var key in new[] { Key.J, Key.K })
            {
                P.weapon = null; P.EquipWeapon(id); var foe = Lad(1.5f); foe.vitals.health = foe.vitals.MaxHealth; P.vitals.health = P.vitals.MaxHealth; P.vitals.stamina = 100; P.target = foe; yield return Secs(0.9f); foe.vitals.health = foe.vitals.MaxHealth; if (P.weapon == null) { P.EquipWeapon(id); yield return Secs(0.35f); }
                float was = foe.vitals.health; string n = id + (key == Key.J ? "-light" : "-heavy"); Press(key); yield return null; yield return null; Release(key); yield return Until(() => P.IsAttacking, 0.5f); var m = P.move; if (!Check(n + " starts", m != null)) { ctx.areas.TakeOut(foe); continue; }
                float[] at = { 0.15f, 0.45f, 0.7f, 0.9f, 1.1f, 1.5f, 2.0f }; int k = 0; float end = Time.realtimeSinceStartup + 2.5f;
                while (k < at.Length && P.move == m && Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); if (P.move != m || m.frame < at[k] * m.startup) continue; if (!Clothed(Mine)) break; var t = Mine.transform; CloseUp(n + "-" + k, t.position + t.forward * 0.55f + Vector3.up * 1.15f, t.right * 2.9f + Vector3.up * 0.15f + t.forward * 0.3f, 42, 480, 480); k++; }
                yield return Secs(0.5f); Check(n + " lands", foe.vitals.health < was, $"{was:0} to {foe.vitals.health:0}"); ctx.areas.TakeOut(foe); yield return Secs(0.2f);
            }
            P.weapon = null;
        }

        IEnumerator Throws()
        {
            Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("estate", "start", false); yield return Secs(1); yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 25); yield return Secs(1);
            var seen = new List<string>(); void Hear(SimEvent e) { if (e.Type.StartsWith("weapon:")) seen.Add(e.Type.Substring(7) + (e.Other != null ? "*" : "")); } ctx.world.OnEvent += Hear;
            var home = P.pos; var faced = P.fwd; foreach (var id in new[] { "chair", "tv", "bottle", "skateboard", "brick" })
            {
                P.pos = home; P.fwd = faced; yield return Secs(0.3f);
                var foe = Lad(4.2f); foe.vitals.health = foe.vitals.MaxHealth; float was = foe.vitals.health; seen.Clear(); P.EquipWeapon(id); GameSession.Held = GameSession.NewStack("w_" + id); int hits = P.weapon.hits; yield return Secs(0.6f);
                P.target = foe; Press(Key.U); yield return null; yield return null; Release(Key.U); yield return Until(() => P.IsAttacking, 0.5f); var m = P.move; if (!Check(id + " starts", m != null && m.data.kind == "throw")) { ctx.areas.TakeOut(foe); continue; }
                float[] shot = { 0.2f, 0.55f, 0.85f, 1.05f, 1.5f, 2.1f }; int k = 0; float end = Time.realtimeSinceStartup + 2.5f; var mt = Mine.transform; Vector3 mid = mt.position + mt.forward * 1.5f + Vector3.up * 1.15f, side = mt.right * 4.6f + Vector3.up * 0.25f;
                while (k < shot.Length && P.move == m && Time.realtimeSinceStartup < end) { yield return new WaitForEndOfFrame(); if (P.move != m || m.frame < shot[k] * m.startup) continue; CloseUp(id + "-" + k, mid, side, 42, 640, 480); k++; }
                yield return Until(() => seen.Contains("landed") || seen.Contains("smashed"), 5); yield return Secs(0.08f); yield return new WaitForEndOfFrame(); CloseUp(id + "-after", mid, side, 42, 640, 480);
                Check(id + " leaves the hand and flies", seen.Contains("thrown") && P.weapon == null, string.Join(" ", seen)); Check(id + " hits them", seen.Contains("struck*") && foe.vitals.health < was, $"{was:0} to {foe.vitals.health:0}");
                if (id == "bottle" || id == "chair" || id == "tv") { Check(id + " breaks on them", seen.Contains("smashed")); ctx.areas.TakeOut(foe); yield return Secs(0.2f); continue; }
                ctx.areas.TakeOut(foe); yield return Secs(0.4f); var lying = FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None).FirstOrDefault(r => r.name == "Weapon " + id && r.transform.parent != null && r.transform.parent.name == "Item w_" + id);
                if (!Check(id + " lies there as itself", lying != null)) continue; var lb = lying.bounds; Check(id + " lies on the floor", Mathf.Abs(lb.min.y - lying.transform.parent.position.y) < 0.06f, $"{(lb.min.y - lying.transform.parent.position.y) * 100:0.0} cm"); CloseUp(id + "-lying", lb.center, new Vector3(0.9f, 0.9f, -0.9f), 45, 640, 480);
                { var near = GameData.ToUnity(P.pos); near = Vector3.MoveTowards(new Vector3(lb.center.x, near.y, lb.center.z), near, 0.25f); P.pos = new V3(near.x, P.pos.y, near.z); } yield return Secs(0.4f); string offered = GameSession.Prompt; Press(Key.E); yield return null; yield return null; Release(Key.E); yield return Secs(0.5f); Check(id + " can be picked up again", P.weapon != null && P.weapon.data.id == id, P.weapon != null ? $"{P.weapon.hits} hits left of {hits}" : "empty-handed; offered " + offered); P.weapon = null; yield return Secs(0.2f);
            }
            ctx.world.OnEvent -= Hear;
        }
    }
}
#endif
