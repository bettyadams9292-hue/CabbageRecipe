using System.Collections.Generic;
using HardGraft.Game.World;
using UnityEngine;

namespace HardGraft.Game.Buildings
{
    /// <summary>
    /// Every kind of building this department can put on a plot, tagged as the planners need to choose (Docs/directives
    /// agent-2 section 8): era, use, frontage width, depth, height, frontage type, and whether it joins its neighbours.
    /// Department 2 decides which kinds go where; <see cref="Pick"/> gives a compatible one for a plot.
    /// Dimensions are the directive's starting ranges and real examples (see Docs/departments/3-buildings.md).
    /// </summary>
    public static class BuildingCatalogue
    {
        public enum Form { Terrace, SemiPair, Detached, Flats, Shop, Pub, Industrial, Civic }

        public sealed class Kind
        {
            public string id, name;
            public Era era;
            public Form form;
            public PlotUse[] uses;
            /// <summary>Frontage of one dwelling or unit (min, max), depth of the main range, eaves and ridge heights (m).</summary>
            public Vector2 frontage;
            public float depth, eaves, ridge;
            public Frontage[] frontages;
            /// <summary>Shares party walls with its neighbours in a row.</summary>
            public bool joined;
            /// <summary>Built by this department's code yet (the rest fall back to the nearest that is).</summary>
            public bool built;
        }

        public static readonly List<Kind> All = new List<Kind>
        {
            new Kind { id = "victorian_terrace", name = "Victorian terraced house (1870-1900)", era = Era.Victorian, form = Form.Terrace, uses = new[] { PlotUse.Terrace },
                frontage = new Vector2(4.5f, 5.6f), depth = 8.0f, eaves = 5.8f, ridge = 8.8f, frontages = new[] { Frontage.OnPavement, Frontage.Forecourt, Frontage.WalledGarden }, joined = true, built = true },
            new Kind { id = "edwardian_terrace", name = "Edwardian bay-fronted terrace (1900-1914)", era = Era.Edwardian, form = Form.Terrace, uses = new[] { PlotUse.Terrace },
                frontage = new Vector2(5.2f, 6.8f), depth = 8.5f, eaves = 6.0f, ridge = 9.2f, frontages = new[] { Frontage.WalledGarden, Frontage.Forecourt }, joined = true, built = true },
            new Kind { id = "postwar_terrace", name = "Post-war council terrace (1945-1965)", era = Era.PostWar, form = Form.Terrace, uses = new[] { PlotUse.Terrace },
                frontage = new Vector2(5.0f, 6.0f), depth = 8.0f, eaves = 5.3f, ridge = 8.2f, frontages = new[] { Frontage.OpenGarden, Frontage.WalledGarden }, joined = true, built = true },
            new Kind { id = "interwar_semi", name = "1930s semi-detached house (pair)", era = Era.Interwar, form = Form.SemiPair, uses = new[] { PlotUse.Semi },
                frontage = new Vector2(6.5f, 8.0f), depth = 8.5f, eaves = 5.6f, ridge = 9.0f, frontages = new[] { Frontage.WalledGarden, Frontage.Driveway, Frontage.OpenGarden }, joined = true, built = false },
            new Kind { id = "postwar_semi", name = "Post-war council semi (pair)", era = Era.PostWar, form = Form.SemiPair, uses = new[] { PlotUse.Semi },
                frontage = new Vector2(6.5f, 7.5f), depth = 8.0f, eaves = 5.3f, ridge = 8.4f, frontages = new[] { Frontage.OpenGarden, Frontage.WalledGarden }, joined = true, built = false },
            new Kind { id = "shop_flat_over", name = "Shop with a flat over, in a parade", era = Era.Victorian, form = Form.Shop, uses = new[] { PlotUse.Shops },
                frontage = new Vector2(5.0f, 7.5f), depth = 11f, eaves = 7.5f, ridge = 10.5f, frontages = new[] { Frontage.Shopfront }, joined = true, built = false },
        };

        public static Kind ById(string id)
        {
            foreach (var k in All) if (k.id == id) return k;
            return null;
        }

        /// <summary>
        /// A kind compatible with the plot: its use, era (the nearest era that has one) and frontage width, preferring
        /// kinds already built. The planners' profile decides the era; this only refuses a misfit.
        /// </summary>
        public static Kind Pick(Plot p)
        {
            Kind best = null;
            float bestScore = float.MaxValue;
            foreach (var k in All)
            {
                if (System.Array.IndexOf(k.uses, p.use) < 0) continue;
                float score = Mathf.Abs((int)k.era - (int)p.era) * 10f;
                if (p.width < k.frontage.x * 0.95f) score += (k.frontage.x - p.width) * 8f;
                if (p.width > k.frontage.y * 1.1f && k.form != Form.SemiPair) score += (p.width - k.frontage.y) * 4f;
                if (System.Array.IndexOf(k.frontages, p.frontage) < 0) score += 3f;
                if (!k.built) score += 50f;
                if (score < bestScore) { bestScore = score; best = k; }
            }
            return best;
        }
    }
}
