using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.People
{
    /// <summary>One exported person: their model, and what the rules read of their appearance.</summary>
    public sealed class PersonLook
    {
        public CharacterLibrary.Entry entry;
        public string body = "male";
        public string[] accessories = Array.Empty<string>();
        public string chainColour = "gold";
        /// <summary>How light their skin is, 0 to 1.</summary>
        public float fair = 0.6f;
        public bool Female => body == "female";
        /// <summary>him / her, as the web's labels say it from the body.</summary>
        public string Him => Female ? "her" : "him";
    }

    /// <summary>
    /// Who's drawn as whom. The crowd are the exported passers-by (CharacterLibrary.others); the named people (the
    /// contacts, shopkeepers and fighters for hire) are looked up by name in Resources/HGPeople.asset, and anyone not
    /// exported yet is a passer-by of the same build, always the same one for them.
    /// </summary>
    public static class PeopleLooks
    {
        static readonly Dictionary<CharacterLibrary.Entry, PersonLook> read = new Dictionary<CharacterLibrary.Entry, PersonLook>();
        static readonly List<string> missing = new List<string>();
        /// <summary>Named people drawn as a stand-in this session (not exported yet).</summary>
        public static IReadOnlyList<string> Missing => missing;

        public static PersonLook Read(CharacterLibrary.Entry e)
        {
            if (e == null || !e.Valid) return null;
            if (read.TryGetValue(e, out var l)) return l;
            l = new PersonLook { entry = e };
            var a = JObject.Parse(e.info.text)["appearance"];
            if (a != null)
            {
                l.body = (string)a["body"] ?? "male";
                l.accessories = (a["accessories"] as JArray)?.Select(x => (string)x).ToArray() ?? l.accessories;
                l.chainColour = (string)a["chainColour"] ?? "gold"; if (ColorUtility.TryParseHtmlString((string)a["skinTone"] ?? "", out var skin)) l.fair = skin.grayscale;
            }
            return read[e] = l;
        }

        /// <summary>The district regular a seed picks (Pedestrians.ts: npc(area, seed % pool)).</summary>
        public static PersonLook Passer(CharacterLibrary lib, int seed, Func<PersonLook, bool> ok = null)
        {
            if (lib == null || lib.others.Length == 0) return null;
            for (int i = 0; i < lib.others.Length; i++)
            {
                var l = Read(lib.others[(int)(((long)seed + i) % lib.others.Length)]);
                if (l != null && (ok == null || ok(l))) return l;
            }
            return null;
        }

        static string Slug(string name)
        {
            var s = new string((name ?? "").ToLowerInvariant().Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());
            while (s.Contains("__")) s = s.Replace("__", "_");
            return s.Trim('_');
        }

        public static PersonLook Named(CharacterLibrary lib, string name, string area, int seed, string body)
        {
            var e = PeopleLibrary.Find(Slug(name), area);
            if (e != null) return Read(e);
            if (!missing.Contains(name)) missing.Add(name);
            return Passer(lib, Mathf.Abs(seed), l => l.body == (body ?? "male")) ?? Passer(lib, Mathf.Abs(seed));
        }
    }
}
