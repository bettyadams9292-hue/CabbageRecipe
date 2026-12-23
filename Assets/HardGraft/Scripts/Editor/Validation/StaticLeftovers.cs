using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools.Validation
{
    /// <summary>
    /// Play Mode starts without reloading scripts here, so a static field keeps its value from the last play unless
    /// something resets it. This looks at every static field of the game's assemblies as each play begins, after the
    /// SubsystemRegistration resets: the first play since scripts loaded is how it should be, and whatever
    /// is different at a later play's start was left over. The list goes to Logs/static-leftovers.txt.
    /// </summary>
    public static class StaticLeftovers
    {
        const string Report = "Logs/static-leftovers.txt";
        static readonly string[] Ours = { "HardGraft.Game", "HardGraft.Sim", "HardGraft.Anim" };
        static Dictionary<string, string> fresh;
        static int plays;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterAssembliesLoaded)]
        static void PlayBegins()
        {
            var now = Look();
            plays++;
            if (fresh == null) { fresh = now; return; }
            var left = new List<string>();
            foreach (var kv in now)
            {
                fresh.TryGetValue(kv.Key, out var was);
                if (was != kv.Value) left.Add($"{kv.Key}\t{was} -> {kv.Value}");
            }
            left.Sort(StringComparer.Ordinal);
            Directory.CreateDirectory("Logs");
            File.WriteAllText(Report, $"play {plays} since scripts loaded, {DateTime.Now:s}: {left.Count} of {now.Count} static fields left over from an earlier play\n" + string.Join("\n", left) + "\n");
        }

        static Dictionary<string, string> Look()
        {
            var o = new Dictionary<string, string>();
            foreach (var a in AppDomain.CurrentDomain.GetAssemblies())
            {
                if (Array.IndexOf(Ours, a.GetName().Name) < 0) continue;
                foreach (var t in a.GetTypes())
                {
                    // An open generic type has no fields of its own to read.
                    if (t.ContainsGenericParameters) continue;
                    foreach (var f in t.GetFields(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
                    {
                        if (f.IsLiteral) continue;
                        string v;
                        try { v = Say(f.GetValue(null)); } catch (Exception e) { v = "unreadable: " + e.GetType().Name; }
                        o[a.GetName().Name + "\t" + t.FullName + "." + f.Name] = v;
                    }
                }
            }
            return o;
        }

        /// <summary>Enough of a value to tell whether it changed: plain values as they are, collections by size, the rest by whether there's one.</summary>
        static string Say(object v)
        {
            switch (v)
            {
                case null: return "null";
                case string s: return "\"" + (s.Length > 60 ? s.Substring(0, 60) + "… (" + s.Length + ")" : s) + "\"";
                case UnityEngine.Object u: return u == null ? "destroyed " + v.GetType().Name : v.GetType().Name;
                case Delegate d: return "event with " + d.GetInvocationList().Length;
                case ICollection c: return v.GetType().Name + " of " + c.Count;
            }
            var t = v.GetType();
            if (t.IsValueType) return v.ToString();
            var count = t.GetProperty("Count");
            return count != null && count.PropertyType == typeof(int) && count.GetIndexParameters().Length == 0 ? t.Name + " of " + count.GetValue(v) : t.Name;
        }

        [MenuItem("Hard Graft/Validation/Show values left over between plays")]
        static void Show() => Debug.Log(File.Exists(Report) ? File.ReadAllText(Report) : "Play twice without a script reload in between first.");
    }
}
