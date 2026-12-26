#if UNITY_EDITOR
using System.Collections;
using System.IO;
using System.Linq;
using HardGraft.Game.Sound;
using HardGraft.Sim;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>How a fight feels: the sounds, the camera, the slow last blow. Part "feel". Hard Graft > Tests > Combat feel.</summary>
    public sealed partial class DogPlayTest
    {
        [MenuItem("Hard Graft/Tests/Combat feel")]
        static void FeelMenu() => Debug.Log("[feel] test " + Run(Path.GetFullPath("Logs/feel"), "feel,open,wall,indoors"));

        static readonly float[] wave = new float[1024];
        static float Loud() { AudioListener.GetOutputData(wave, 0); float s = 0; foreach (var x in wave) s += x * x; return Mathf.Sqrt(s / wave.Length); }
        static int Heard(string set) => Sounds.Counts.TryGetValue(set, out int n) ? n : 0;

        IEnumerator Feel()
        {
            if (!Hud.Current.ScreenOpen) { GameSystems.Action("quit"); yield return Secs(0.5f); }
            Check("the title song on the main menu", Hud.Current.ScreenOpen && Sounds.Playing == "menu", Sounds.Playing); Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("alleys", "", false); yield return Secs(2.5f);
            Check("the street's song is on", Sounds.Playing == "street", Sounds.Playing);
            float loud = 0; for (int i = 0; i < 40; i++) { loud = Mathf.Max(loud, Loud()); yield return null; }
            Check("something can be heard", loud > 0.001f, loud.ToString("0.0000"));
            int steps = Heard("step"); var from = P.pos;
            Press(Key.W); yield return Secs(1.6f); Release(Key.W); yield return Secs(0.06f); Press(Key.W); yield return Secs(1.4f); Release(Key.W);
            Check("your footsteps", Heard("step") - steps >= 4, (Heard("step") - steps) + " steps in " + (GameData.ToUnity(P.pos) - GameData.ToUnity(from)).magnitude.ToString("0.0") + " m");
            Hud.Current.OpenPause(); yield return Secs(0.3f); int mv = Heard("ui_move"); Press(Key.DownArrow); yield return Secs(0.1f); Release(Key.DownArrow); yield return Secs(0.1f);
            Check("the menu clicks as you move", Heard("ui_move") > mv); Hud.Current.CloseAll(); yield return Secs(0.2f);
        }

        IEnumerator Bouts(string where)
        {
            Hud.Current.CloseAll(); D.NewGame(); yield return Secs(0.3f);
            yield return Bout(where, where == "open" ? "alleys" : where == "wall" ? "hq" : "home");
        }

        IEnumerator Bout(string name, string street)
        {
            if (street != null) { ctx.areas.Arrive(street, street == "home" ? "start" : "", street == "home"); yield return Secs(1.5f); }
            var foe = Lad(2); P.vitals.Reset(); P.target = foe;
            var cam = Camera.main; float fov0 = cam.fieldOfView, narrow = fov0, slowest = 1, peak = 0; int hits = 0, frames = 0, over = 0, apart = 0; bool shot = false;
            int punches = Heard("punch_medium") + Heard("punch_heavy"), swings = Heard("swing"); string bang = null;
            void Count(SimEvent e) { if (e.Type == "hit:landed" && e.Hit.Attacker == P) { hits++; bang = "feel-" + name + "-hit"; } }
            ctx.world.OnEvent += Count;
            float end = Time.realtimeSinceStartup + 12, began = Time.realtimeSinceStartup;
            while (Time.realtimeSinceStartup < end)
            {
                P.vitals.health = P.vitals.MaxHealth; P.vitals.stamina = P.vitals.MaxStamina; foe.vitals.health = foe.vitals.MaxHealth;
                int k = Time.frameCount % 90; if (k < 3 || k > 24 && k < 27) Press(Key.J); else Release(Key.J); if (k > 50 && k < 53) Press(Key.K); else Release(Key.K);
                narrow = Mathf.Min(narrow, cam.fieldOfView); peak = Mathf.Max(peak, Loud());
                if (Time.realtimeSinceStartup - began > 2.5f)
                {
                    frames++; if (cam.transform.eulerAngles.x > 45 && cam.transform.eulerAngles.x < 180) { over++; var w = ctx.world.cameraRig.LastWall; if (over % 30 == 1 && w != null) Say("  overhead because of " + w.name + " in " + w.transform.parent?.name + ", " + w.bounds.size); }
                    var a = cam.WorldToViewportPoint(GameData.ToUnity(P.pos) + Vector3.up * 1.2f); var b = cam.WorldToViewportPoint(GameData.ToUnity(foe.pos) + Vector3.up * 1.2f);
                    if (b.z > 0 && b.x > 0 && b.x < 1 && b.y > 0 && b.y < 1 && new Vector2((a.x - b.x) * 1.78f, a.y - b.y).magnitude > 0.1f) apart++;
                    if (frames % 90 == 1) Say("  " + ctx.world.cameraRig.FightView + ", he's " + (GameData.ToUnity(foe.pos) - GameData.ToUnity(P.pos)).magnitude.ToString("0.0") + " m off, " + new Vector2((a.x - b.x) * 1.78f, a.y - b.y).ToString("0.00"));
                    if (bang != null && !shot) { shot = true; yield return Picture(bang); }
                }
                yield return null;
            }
            Release(Key.J); Release(Key.K); yield return Picture("feel-" + name);
            Check(name + ": hits land and are heard", hits > 3 && Heard("punch_medium") + Heard("punch_heavy") > punches && Heard("swing") > swings, hits + " hits, peak " + peak.ToString("0.00"));
            Check(name + ": the camera pushes in on big hits", narrow < fov0 - 0.4f, fov0.ToString("0.0") + " to " + narrow.ToString("0.0"));
            Check(name + ": you can see him past yourself", apart > frames * 0.75f, (100 * apart / Mathf.Max(1, frames)) + "% of the time"); Check(name + ": it doesn't climb overhead", over < frames * 0.15f, (100 * over / Mathf.Max(1, frames)) + "% of the time");
            foe.vitals.health = 1; end = Time.realtimeSinceStartup + 8; bool ko = false;
            while (Time.realtimeSinceStartup < end)
            {
                if (!foe.IsKO) { int k = Time.frameCount % 40; if (k < 3) Press(Key.J); else Release(Key.J); foe.vitals.health = Mathf.Min(foe.vitals.health, 1); }
                else if (!ko) { ko = true; Release(Key.J); end = Time.realtimeSinceStartup + 2.6f; }
                slowest = Mathf.Min(slowest, Time.timeScale); if (ko && shot && slowest < 0.3f) { shot = false; yield return Secs(0.3f); yield return Picture("feel-" + name + "-ko"); }
                yield return null;
            }
            Check(name + ": the last blow is slowed down, then back to normal", ko && slowest < 0.3f && Time.timeScale > 0.99f, slowest.ToString("0.00") + " then " + Time.timeScale.ToString("0.00"));
            Check(name + ": and the camera lets go", Mathf.Abs(cam.fieldOfView - fov0) < 0.5f, cam.fieldOfView.ToString("0.0"));
            ctx.world.OnEvent -= Count; ctx.areas.TakeOut(foe); yield return Secs(0.3f);
        }
    }
}
#endif
