#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using HardGraft.Game.Sound;
using HardGraft.Game.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "street": the traffic can be heard, louder close to and gone when the car is; and your feet sound like what they're on.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Street()
        {
            Hud.Current.CloseAll(); ctx.areas.Arrive("t1d1", "", false); yield return Secs(2); var cars = GameSystems.Get<CarSounds>(); var map = World.Town.Map;
            // Beside the busiest bit of road we can find near by, whatever is passing.
            int most = 0; float loudest = 0; for (float t = 0; t < 12; t += Time.deltaTime) { most = Mathf.Max(most, cars.Now); loudest = Mathf.Max(loudest, cars.Loudest); yield return null; }
            Say("  in 12 s standing there: up to " + most + " cars heard, loudest " + loudest.ToString("0.00"));
            // One made-up car going by, so it doesn't rest on luck.
            var me = GameData.ToUnity(P.pos); var side = new Vector3(P.fwd.Right.x, 0, P.fwd.Right.z); var way = new Vector3(P.fwd.x, 0, P.fwd.z); float close = 0, away = 9; bool taken = false; var out_ = new float[1024]; float heard = 0;
            var src = Object.FindObjectsByType<AudioSource>(FindObjectsSortMode.None).Where(x => x.name.StartsWith("Tyres")).ToArray(); Check("voices for six cars", src.Length == 6, src.Length.ToString());
            for (float t = 0; t < 8; t += Time.deltaTime)
            {
                float along = -40 + t * 11; var at = me + side * 4 + way * along;
                if (along < 44) Movers.Field.Report(new Mover { id = -987655, kind = MoverKind.Car, at = at, velocity = way * 11, radius = 0.9f, length = 4 }); else Movers.Field.Remove(-987655);
                var mine = src.FirstOrDefault(x => x.isPlaying && Vector3.Distance(x.transform.position, at + Vector3.up * 0.5f) < 1.5f); if (mine != null) taken = true;
                if (mine != null && Mathf.Abs(along) < 6) { close = Mathf.Max(close, mine.volume); AudioListener.GetOutputData(out_, 0); heard = Mathf.Max(heard, out_.Max(x => Mathf.Abs(x))); }
                yield return null;
            }
            Movers.Field.Remove(-987655); yield return Secs(1); away = src.Where(x => x.isPlaying && Vector3.Distance(x.transform.position, me + way * 44) < 5).Select(x => x.volume).DefaultIfEmpty(0).Max();
            Check("a passing car is heard", taken && close > 0.05f, "level " + close.ToString("0.00") + ", out of the speakers " + heard.ToString("0.000")); Check("and gone when it's gone", away < 0.02f, away.ToString("0.00"));

            // Underfoot.
            Say("  open land: " + string.Join(", ", map.Open.GroupBy(o => o.kind).Select(g => g.Key + " " + g.Count())));
            var green = Vector3.zero; bool found = false;
            foreach (var o in map.Open) { var mid = Vector3.zero; foreach (var v in o.outline) mid += v / o.outline.Length; if (Ground.OnGrass(mid)) { green = mid; found = true; break; } }
            Check("there's grass somewhere", found); int Of(string s) => Heard(s);
            int hard = Of("step"), grass = Of("step_grass"); Press(Key.W); yield return Secs(2.5f); Release(Key.W); Check("the street sounds hard", Of("step") > hard && Of("step_grass") == grass, (Of("step") - hard) + " hard, " + (Of("step_grass") - grass) + " grass");
            if (found) { P.pos.x = green.x; P.pos.z = green.z; yield return Secs(2); grass = Of("step_grass"); Press(Key.W); yield return Secs(1.6f); Release(Key.W); Check("a green sounds of grass", Of("step_grass") > grass, (Of("step_grass") - grass) + " grass steps"); yield return Picture("street-grass"); }
            ctx.areas.Arrive("home", "start", false); yield return Secs(1); int carpet = Of("step_carpet"); foreach (var k in new[] { Key.W, Key.S }) { Press(k); yield return Secs(1); Release(k); } Check("home has carpet", Of("step_carpet") > carpet, (Of("step_carpet") - carpet) + " steps");
        }
    }
}
#endif
