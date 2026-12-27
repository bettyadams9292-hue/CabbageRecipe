#if UNITY_EDITOR
using System.Collections;
using System.Linq;
using System.Reflection;
using HardGraft.Game.Look;
using HardGraft.Game.Shell;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game.Dogs
{
    /// <summary>Part "creator": New game from the menu, every page of the customiser photographed, a fighter made and stood in the street as made; then "Change your look", saved and loaded.</summary>
    public sealed partial class DogPlayTest
    {
        IEnumerator Settled() { yield return Secs(0.35f); yield return Until(() => CreatorScreen.Current == null || !CreatorScreen.Current.Busy, 8); yield return Secs(1.1f); }

        IEnumerator Creator()
        {
            var menu = GameSystems.All.First(s => s.GetType().Name == "MainMenu"); Hud.Current.CloseAll(); yield return Secs(0.3f);
            menu.GetType().GetMethod("NewGame", BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly).Invoke(menu, null); yield return Settled();
            var c = CreatorScreen.Current; Check("New game opens the customiser", c != null && Hud.Current.ScreenOpen); if (c == null) yield break;
            foreach (var page in new[] { "body", "face", "hair", "skin", "clothes", "fighter" }) { c.Go(page); yield return Settled(); yield return Picture("page-" + page); }
            c.Go("clothes"); c.Dress(a => { a.top = "hoodie"; a.topColour = "#7c2a2a"; a.bottoms = "jeans"; a.shoes = "trainers"; a.hair = "crop"; a.facialHair = "short_beard"; }); yield return Settled(); yield return Picture("dressed");
            c.Go("body"); c.Dress(a => { a.body = "female"; a.top = "hoodie"; a.hair = "ponytail"; a.facialHair = "none"; a.height = Appearance.Default("female").height; }); yield return Settled(); yield return Picture("woman"); c.Go("face"); yield return Settled(); yield return Picture("woman-face");
            c.Dress(a => { a.body = "male"; a.hair = "crop"; a.facialHair = "short_beard"; a.height = 1; }); yield return Settled();
            c.Go("face"); c.Dress(a => a.eyeColour = "#3d6a8a"); c.See("face", 0, "street"); yield return Settled(); yield return Picture("street-light"); c.See("full", 90, "daylight"); yield return Settled(); yield return Picture("side"); c.See("full", 180, "studio"); yield return Settled(); yield return Picture("back"); c.See("feet", 40, "studio"); yield return Settled(); yield return Picture("shoes"); c.See("full", 18, "studio");
            // Keys only: the pointer never touches it.
            c.Go("hair"); yield return Settled(); var was = c.Look.hair; for (int i = 0; i < 8; i++) { Press(i < 3 ? Key.DownArrow : Key.RightArrow); yield return Secs(0.08f); Release(i < 3 ? Key.DownArrow : Key.RightArrow); yield return Secs(0.08f); }
            yield return Picture("keys");
            c.Go("fighter"); c.Press(); Check("it won't start with points left", CreatorScreen.Current == c);
            c.Call("Derek"); c.Spend("strength", 5); Check("strength can't be bought with points", c.Put("strength") == 0); c.Spend("endurance", 5); c.Spend("speed", 5); yield return Secs(0.4f); yield return Picture("fighter-done"); var made = c.Look.Clone(); c.Press(); yield return Secs(2);
            Check("then it does", CreatorScreen.Current == null && !Hud.Current.ScreenOpen && GameSession.Character.name == "Derek", GameSession.Character.name + " in " + GameSession.Area);
            yield return Until(() => Mine != null && PeopleBridge.Body?.Invoke(Mine) != null, 10); var mine = PeopleBridge.Mine();
            Check("you're who you made", mine.hair == made.hair && mine.top == made.top && mine.topColour == made.topColour && Mathf.Abs((float)(mine.muscle - made.muscle)) < 0.01f, mine.top + " " + mine.topColour + " " + mine.hair);
            yield return Secs(1.5f); You("made-home", 0.6f, 0.05f, 3.0f); yield return Picture("made-home-screen");
            ctx.areas.Arrive("estate", "start", false); yield return Secs(2); You("made-street", 0.8f, 0.05f, 3.4f); You("made-face", 0.2f, 0.02f, 1.0f, 1.62f, 26);
            CreatorScreen.Edit(); yield return Settled(); c = CreatorScreen.Current; Check("Change your look opens it too", c != null); if (c == null) yield break;
            c.Go("hair"); c.Dress(a => a.hair = "bald"); yield return Settled(); yield return Picture("edit"); c.Press(); yield return Secs(1.5f);
            Check("and it's kept", PeopleBridge.Mine().hair == "bald"); You("edited", 0.8f, 0.05f, 3.4f);
            CreatorScreen.Edit(() => { }); yield return Settled(); CreatorScreen.Current.Dress(a => a.hair = "afro"); yield return Secs(0.3f); Press(Key.Escape); yield return Secs(0.1f); Release(Key.Escape); yield return Secs(0.6f);
            Check("Escape leaves it as it was", CreatorScreen.Current == null && PeopleBridge.Mine().hair == "bald", PeopleBridge.Mine().hair);
        }
    }
}
#endif
