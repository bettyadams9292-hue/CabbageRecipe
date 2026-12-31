using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using HardGraft.Game;
using HardGraft.Game.TownPlan;
using HardGraft.Game.World;
using UnityEditor;
using UnityEngine;

namespace HardGraft.EditorTools.Validation
{
    /// <summary>
    /// Whatever would be drawn magenta, and why: every renderer loaded now, every made or library model the town plan uses, every material asset, and every material our
    /// own code keeps or can hand out. Works in the editor and in play; it changes nothing. The list goes to Logs/look/pink.txt.
    /// </summary>
    public static class PinkCheck
    {
        const string Report = "Logs/look/pink.txt";
        const BindingFlags Statics = BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly;

        // ------------------------------------------------------------------------------------ between plays
        /// <summary>
        /// Two things outlive a change between editing and playing when what they're drawn with doesn't. A town built round the scene view isn't part of the scene, so it
        /// would stand on into the game on top of the real one: it's cleared first. And people's dyed hair, glasses and shoes are remembered by LookMaterials, which only
        /// forgets as the next play begins: it forgets as this one ends too, or the station's passengers wear destroyed materials in the editor's pictures.
        /// </summary>
        [InitializeOnLoadMethod]
        static void Watch() => EditorApplication.playModeStateChanged += s =>
        {
            if (s == PlayModeStateChange.ExitingEditMode) WorldStreaming.ClearPreview();
            if (s != PlayModeStateChange.EnteredEditMode) return;
            var forget = typeof(global::HardGraft.Game.Look.LookMaterials).GetMethod("ResetStatics", Statics);
            if (forget != null) forget.Invoke(null, null); else Debug.LogWarning("[pink] LookMaterials.ResetStatics has gone: people may be magenta in pictures taken after a play");
        };

        // ------------------------------------------------------------------------------------ the check
        sealed class Found { public int n; public string first; }
        static Dictionary<string, Found> wrong, next, stale;
        static int looked;
        static readonly HashSet<Material> seen = new HashSet<Material>();

        static void Note(Dictionary<string, Found> to, string what, string where) { if (!to.TryGetValue(what, out var f)) to[what] = f = new Found { first = where }; f.n++; }

        /// <summary>Why this material would be drawn magenta, or null if it's all right.</summary>
        static string Fault(Material m)
        {
            if (m is null) return "no material"; if (m == null) return "a destroyed material";
            var s = m.shader; if (s == null) return $"\"{m.name}\": no shader"; string n = s.name;
            if (n == "Hidden/InternalErrorShader") return $"\"{m.name}\": its shader is missing"; if (ShaderUtil.ShaderHasError(s)) return $"\"{m.name}\": {n} doesn't compile"; if (!s.isSupported) return $"\"{m.name}\": {n} isn't supported here";
            // Unity's older shaders load without complaint, but URP won't draw them.
            return n == "Standard" || n == "Standard (Specular setup)" || n.StartsWith("Legacy Shaders/") || n.StartsWith("Mobile/") || n.StartsWith("Autodesk Interactive") ? $"\"{m.name}\": {n} isn't a URP shader" : null;
        }
        static void Look(Material m, string where) { looked++; if (m != null) seen.Add(m); var why = Fault(m); if (why != null) Note(wrong, why, where); }

        static void Look(ModelStock.Model model, string where)
        {
            if (model == null) return;
            foreach (var p in model.parts) foreach (var m in p.mats)
            {
                Look(m, where);
                // Models are kept from one play into the editor and back, so what they're drawn with has to be kept too (HGModelRef.cs, Made.Kept).
                if (m != null && !EditorUtility.IsPersistent(m) && (m.hideFlags & HideFlags.DontSaveInEditor) == 0) Note(next, $"\"{m.name}\" is made without Made.Kept", where);
            }
        }

        static string PathOf(Transform t) { var s = t.name; for (int i = 0; i < 6 && t.parent != null; i++) { t = t.parent; s = t.name + "/" + s; } return s; }

        static void Renderers()
        {
            foreach (var r in Resources.FindObjectsOfTypeAll<Renderer>())
            {
                if (EditorUtility.IsPersistent(r) || !r.enabled || !(r is MeshRenderer || r is SkinnedMeshRenderer)) continue;
                var mesh = r is SkinnedMeshRenderer k ? k.sharedMesh : r.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null; bool text = r.TryGetComponent<TextMesh>(out _); if (mesh == null && !text) continue;
                foreach (var m in r.sharedMaterials) Look(m, PathOf(r.transform));
            }
        }

        static void Models()
        {
            var ids = new HashSet<string>(TownKit.All); ids.UnionWith(TownYard.All); for (int i = 0; i < 4; i++) ids.Add("made.sign.uk." + i); for (int i = 0; i < 16; i++) ids.Add("made.aboard." + i);
            var d = TownData.Load(); if (d != null) { ids.UnionWith(d.models); ids.UnionWith(d.names); foreach (var t in TownExtras.Load(d)) ids.Add(t.id); }
            int n = 0;
            foreach (var id in ids)
            {
                if (string.IsNullOrEmpty(id)) continue; EditorUtility.DisplayProgressBar("What would be magenta", id, n++ / (float)ids.Count);
                try { Look(ModelStock.Get(id), "model " + id); } catch (Exception e) { Note(wrong, "can't be made: " + e.Message, "model " + id); }
            }
        }

        /// <summary>Materials saved in the project. Those inside an FBX are met through the models: opening every one would bring in gigabytes of pictures.</summary>
        static void Assets()
        {
            foreach (var g in AssetDatabase.FindAssets("t:Material", new[] { "Assets/HardGraft" }).Distinct()) { var p = AssetDatabase.GUIDToAssetPath(g); if (p.EndsWith(".mat")) Look(AssetDatabase.LoadAssetAtPath<Material>(p), p); }
        }

        /// <summary>What the game's code hands out by name (TownMaterials.Water, TownYard's Rust), and what it's holding on to in its lists.</summary>
        static void Code()
        {
            foreach (var t in typeof(ModelStock).Assembly.GetTypes())
            {
                if (t.ContainsGenericParameters) continue;
                foreach (var p in t.GetProperties(Statics)) if (p.PropertyType == typeof(Material) && p.CanRead && p.GetIndexParameters().Length == 0)
                    try { Look((Material)p.GetValue(null), t.Name + "." + p.Name); } catch (Exception e) { Note(wrong, "can't be made: " + (e.InnerException ?? e).Message, t.Name + "." + p.Name); }
                foreach (var f in t.GetFields(Statics))
                {
                    var kind = f.FieldType.ToString(); if (f.IsLiteral || !kind.Contains("UnityEngine.Material") && !kind.Contains("ModelStock+Model")) continue;
                    object v; try { v = f.GetValue(null); } catch (Exception) { continue; } Held(v, t.Name + "." + f.Name, 0);
                }
            }
        }
        static void Held(object v, string where, int deep)
        {
            if (v is null || v is string || deep > 5) return;
            // A list may hold dead ones so long as it looks before it hands them out, so these are only mentioned.
            if (v is Material m) { if (m == null) Note(stale, "destroyed, still in " + where, where); else Look(m, where); return; }
            if (v is ModelStock.Model model) { Look(model, where + " " + model.id); return; }
            if (v is IDictionary all) { foreach (DictionaryEntry e in all) { Held(e.Key, where, deep + 1); Held(e.Value, where, deep + 1); } return; }
            if (v is ITuple q) { for (int i = 0; i < q.Length; i++) Held(q[i], where, deep + 1); return; }
            if (v is IEnumerable l && !(v is UnityEngine.Object)) foreach (var x in l) Held(x, where, deep + 1);
        }

        /// <summary>Looks at everything and writes the report; how many sorts of thing are wrong.</summary>
        public static int Run()
        {
            wrong = new Dictionary<string, Found>(); next = new Dictionary<string, Found>(); stale = new Dictionary<string, Found>(); looked = 0; seen.Clear();
            var said = new StringBuilder();
            try
            {
                // What's in the world and in the lists first, as they are, before anything new is made.
                Renderers(); Code(); Models(); Assets();
                said.AppendLine($"{DateTime.Now:s}, {(Application.isPlaying ? "playing" : "editing")}: looked {looked} times at {seen.Count} materials");
                void Part(string head, Dictionary<string, Found> l) { said.AppendLine($"\n== {head}: {l.Count}"); foreach (var kv in l.OrderByDescending(x => x.Value.n)) said.AppendLine($"{kv.Value.n,6}  {kv.Key}  (first: {kv.Value.first})"); }
                Part("Drawn magenta now", wrong); Part("Would be magenta after the next play", next); Part("Dead ones left in lists (only wrong if handed out)", stale); said.AppendLine("END");
                Directory.CreateDirectory(Path.GetDirectoryName(Report)); File.WriteAllText(Report, said.ToString()); return wrong.Count + next.Count;
            }
            finally { EditorUtility.ClearProgressBar(); seen.Clear(); }
        }

        [MenuItem("Hard Graft/Validation/Find anything magenta")]
        static void Menu() { int n = Run(); if (n > 0) Debug.LogWarning($"[pink] {n} sorts of thing are or would be magenta: {Report}"); else Debug.Log("[pink] nothing is magenta: " + Report); }
    }
}
