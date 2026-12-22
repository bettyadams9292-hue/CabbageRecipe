using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HardGraft.Game.Look;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

/// <summary>The Unity side of the look check: the same people through Assets/HardGraft/Scripts/Game/Look, compared number by number.</summary>
static class Check
{
    static int Main(string[] a)
    {
        string look = a[0], dir = a[1];
        var d = LookData.Read(File.ReadAllText(look + "/look.json"));
        byte[] B(string n) => File.ReadAllBytes($"{look}/Human/{n}.bytes");
        var body = BodyData.Read(File.ReadAllText(look + "/Human/body_meta.json"), B("body"), B("body_lod"), out var lite);
        var px = new Dictionary<string, ProxyData>();
        ProxyData P(string id)
        {
            if (!px.TryGetValue(id, out var p)) px[id] = p = d.catalogue.TryGetValue(id, out var m) ? ProxyData.Read(id, m, B(id), body) : null;
            return p;
        }
        var bin = new float[new FileInfo(dir + "/looks.bin").Length / 4];
        Buffer.BlockCopy(File.ReadAllBytes(dir + "/looks.bin"), 0, bin, 0, bin.Length * 4);
        int looks = 0, badLook = 0, badSpec = 0, built = 0, badMesh = 0, shown = 0;
        double worst = 0, ms = 0;
        void Say(string s) { if (shown++ < 25) Console.WriteLine("  " + s); }
        foreach (var line in File.ReadLines(dir + "/looks.jsonl"))
        {
            var row = JObject.Parse(line);
            var how = (JArray)row["how"];
            string kind = (string)how[0], name = string.Join(" ", how.Select(x => x.ToString())).Split('{')[0];
            looks++;
            Appearance ap;
            switch (kind)
            {
                case "passer": ap = Looks.Passer((string)how[1], (int)how[2]); break;
                case "archetype": ap = Looks.Archetype((string)how[1], (uint)how[2]); break;
                case "boss": ap = Looks.Boss((string)how[1]); break;
                case "companion": ap = Looks.Companion((string)how[1]); break;
                case "random": ap = Appearance.Random((uint)how[1]); break;
                default:
                    var worn = JObject.Parse((string)how[1]);
                    ap = Looks.Dressed(Appearance.Default(), s => worn[s] is JObject st ? ((string)st["id"], (string)st["colour"]) : (null, null));
                    break;
            }
            var diff = Diff(row["a"], JObject.Parse(ap.ToJson()), "");
            if (diff != null) { badLook++; Say($"{name}: look {diff}"); }
            // From here on the web game's own look goes in, so a wrong look can't hide a wrong build.
            var spec = FromAppearance.Spec(JsonConvert.DeserializeObject<Appearance>(row["a"].ToString()), (bool)row["spec"]["lite"]);
            var sj = JObject.Parse(JsonConvert.SerializeObject(spec, new JsonSerializerSettings { NullValueHandling = NullValueHandling.Ignore }));
            diff = Diff(row["spec"], sj, "");
            if (diff != null) { badSpec++; Say($"{name}: spec {diff}"); }
            if (!(row["parts"] is JArray parts)) continue;
            built++;
            var t = System.Diagnostics.Stopwatch.StartNew();
            var h = HumanCompute.Compute(spec, body, lite, P, k => d.garments[k]);
            ms += t.Elapsed.TotalMilliseconds;
            string bad = null;
            if (h.parts.Count != parts.Count) bad = $"parts {string.Join(",", h.parts.Select(p => p.name))} for {string.Join(",", parts.Select(p => (string)p["name"]))}";
            for (int i = 0; bad == null && i < parts.Count; i++)
            {
                var w = parts[i];
                var g = h.parts[i];
                if (g.name != (string)w["name"]) bad = $"part {i} is {g.name}, not {w["name"]}";
                bad ??= Arr(w["position"], g.position, 2e-5) ?? Arr(w["uv"], g.uv, 1e-6) ?? Arr(w["color"], g.color, 2e-4)
                    ?? Arr(w["skinIndex"], g.skinIndex.Select(x => (float)x).ToArray(), 0) ?? Arr(w["skinWeight"], g.skinWeight, 0.0045) ?? Arr(w["index"], g.index.Select(x => (float)x).ToArray(), 0);
                if (bad == null && w["normal"] != null) bad = Arr(w["normal"], g.normal, 3e-2);
                if (bad != null) bad = $"{g.name}: {bad}";
            }
            if (bad == null)
            {
                int k = 0;
                foreach (var b in row["placed"]) { for (int c = 0; c < 3; c++) if (Math.Abs((double)b[c] - h.placed[k].head[c]) > 1e-5) bad = "bone " + h.placed[k].name; k++; }
                if (Math.Abs(h.height - (double)row["height"]) > 1e-5) bad = "height";
            }
            if (bad != null) { badMesh++; Say($"{name}: mesh {bad}"); }
        }
        Console.WriteLine($"{looks} looks: {badLook} wrong; {badSpec} specs wrong; {built} built: {badMesh} wrong, worst position off by {worst * 1000:0.0000} mm; {ms / Math.Max(1, built):0.0} ms each");
        return badLook + badSpec + badMesh;

        string Arr(JToken where, float[] got, double eps)
        {
            if (where == null) return null;
            int at = (int)where[0], n = (int)where[1];
            string f = ((JProperty)where.Parent).Name;
            if (got == null || got.Length != n) return $"{f} has {got?.Length ?? 0}, not {n}";
            int off = 0, first = -1;
            double most = 0;
            for (int i = 0; i < n; i++)
            {
                double e = Math.Abs((double)bin[at + i] - got[i]);
                if (f == "position") worst = Math.Max(worst, e);
                most = Math.Max(most, e);
                if (e > eps) { off++; if (first < 0) first = i; }
            }
            return off == 0 ? null : $"{f}: {off} of {n} off, first at {first} ({bin[at + first]} got {got[first]}), most {most}";
        }
    }

    /// <summary>The first thing in `want` that `got` hasn't got the same (extra nulls and empties in `got` are fine).</summary>
    static string Diff(JToken want, JToken got, string path)
    {
        if (want == null || want.Type == JTokenType.Null) return null;
        if (got == null) return want is JContainer c0 && !c0.Any() ? null : $"{path} missing (want {want.ToString(Formatting.None)})";
        if (want is JObject o)
        {
            foreach (var kv in o) { var d = Diff(kv.Value, got[kv.Key], path + "." + kv.Key); if (d != null) return d; }
            return null;
        }
        if (want is JArray l)
        {
            if (l.Count != ((JArray)got).Count) return $"{path} {want.ToString(Formatting.None)} got {got.ToString(Formatting.None)}";
            for (int i = 0; i < l.Count; i++) { var d = Diff(l[i], got[i], $"{path}[{i}]"); if (d != null) return d; }
            return null;
        }
        if (want.Type == JTokenType.Float || want.Type == JTokenType.Integer) return Math.Abs((double)want - (double)got) < 1e-9 ? null : $"{path} {want} got {got}";
        return want.ToString() == got.ToString() ? null : $"{path} {want} got {got}";
    }
}
