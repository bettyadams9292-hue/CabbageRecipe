using HardGraft.Game.UI;

namespace HardGraft.Game.Shell
{
    /// <summary>
    /// Who made what we didn't. The dogs' line is a condition of their licence, so it has to stay; the rest are free to use and thanked
    /// anyway. Add to it whenever something from outside goes in (the LICENCES.md files say what must be credited).
    /// </summary>
    public static class CreditsScreen
    {
        static readonly (string part, string who, string terms)[] Lines =
        {
            ("Dogs", "“German Shepherd” by 3dskillup.art, modified: mouth, eyes, coats, puppy and movement are ours. Other breeds from mint.gg’s free dog models (CC0)", "Licensed under CC BY 4.0. creativecommons.org/licenses/by/4.0"),
            ("Fighters", "Universal Base Characters by Quaternius, reworked", "CC0. quaternius.com"),
            ("Punches, footsteps, doors and coins", "Impact Sounds and RPG Audio by Kenney", "CC0. kenney.nl"),
            ("Dog sounds", "Recordings shared on OpenGameArt: “Dog sounds”, “Dog barking mono” and “Dog Snarl Grunt Grumble”", "CC0. opengameart.org"),
            ("Lettering", "Big Shoulders, Big Shoulders Stencil and Overpass, by their project authors, and Inter, by Rasmus Andersson", "SIL Open Font Licence 1.1"),
            ("Songs", "Leeko", null),
        };

        public static void Show(Hud hud)
        {
            var g = new GameScreen();
            var p = ScreenKit.Page(g, "Credits", narrow: true);
            foreach (var (part, who, terms) in Lines) { p.Section(part); p.Copy(who); if (terms != null) p.Copy(terms, true); }
            hud.Open(g);
        }
    }
}
