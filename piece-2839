using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;
using System.Text.RegularExpressions;
using HardGraft.Game;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;
using Object = UnityEngine.Object;

namespace HardGraft.EditorTools
{
    /// <summary>
    /// Brings the user's asset library (Desktop/HardGraft/HARD_GRAFT_ASSETS: 888 Sloyd FBX in 107 zips) into
    /// Assets/HardGraft/Library and describes every model in Resources/HGAssetLibrary:
    /// <list type="bullet">
    /// <item><b>Import</b>: each zip's FBX goes to Library/&lt;group&gt;/&lt;category&gt;/&lt;zip&gt;/&lt;id&gt;_&lt;name&gt;/, its
    /// embedded textures written beside it in Textures/ (read straight out of the FBX) so they import as real textures
    /// (normal maps as normal maps, metal/roughness linear, capped in size).</item>
    /// <item><b>Materials</b>: built by <see cref="LibraryPostprocessor"/> as URP Lit from the FBX's material
    /// description: base colour and normal map, metallic 0, modest smoothness, no emission.</item>
    /// <item><b>Rebuild Library</b>: role from Tools/Assets/roles.txt (name patterns per category), per-model fixes
    /// from Tools/Assets/overrides.txt (yaw, role, scale), bounds measured from the meshes, scale/yaw/offset/size
    /// written so <see cref="HGAssetLibrary.Spawn"/> stands each model at real size, front to +Z, base on y = 0.</item>
    /// </list>
    /// </summary>
    public static class AssetLibraryImporter
    {
        public const string SourceRoot = "C:/Users/Derek/Desktop/HardGraft/HARD_GRAFT_ASSETS";
        public const string LibraryRoot = "Assets/HardGraft/Library";
        public const string AssetPath = "Assets/HardGraft/Resources/HGAssetLibrary.asset";
        const string RolesPath = "Tools/Assets/roles.txt";
        const string OverridesPath = "Tools/Assets/overrides.txt";

        /// <summary>Category order: the world's first.</summary>
        public static readonly string[] Order =
        {
            "03_ENVIRONMENTS/Buildings", "03_ENVIRONMENTS/Building_Parts", "03_ENVIRONMENTS/Street_Furniture",
            "03_ENVIRONMENTS/Fences_Gates", "03_ENVIRONMENTS/Parks_Gardens_Playgrounds", "08_NATURE/Trees_Plants",
            "02_VEHICLES/Cars_Vans_Buses", "02_VEHICLES/Bikes_Scooters", "06_PROPS/Litter_Debris", "06_PROPS/Security_Utilities",
        };

        // ------------------------------------------------------------------ catalogue

        public sealed class CatRow { public string id, name, group, category, zips; }

        public static List<CatRow> ReadCatalogue()
        {
            var rows = new List<CatRow>();
            var lines = File.ReadAllLines(Path.Combine(SourceRoot, "MASTER_CATALOGUE.csv"), Encoding.UTF8);
            for (int i = 1; i < lines.Length; i++)
            {
                var f = SplitCsv(lines[i]);
                if (f.Count < 5) continue;
                rows.Add(new CatRow { id = f[0], name = f[1], group = f[2], category = f[3], zips = f[4] });
            }
            return rows;
        }

        static List<string> SplitCsv(string line)
        {
            var list = new List<string>();
            var sb = new StringBuilder();
            bool q = false;
            for (int i = 0; i < line.Length; i++)
            {
                char c = line[i];
                if (q)
                {
                    if (c == '"') { if (i + 1 < line.Length && line[i + 1] == '"') { sb.Append('"'); i++; } else q = false; }
                    else sb.Append(c);
                }
                else if (c == '"') q = true;
                else if (c == ',') { list.Add(sb.ToString()); sb.Length = 0; }
                else sb.Append(c);
            }
            list.Add(sb.ToString());
            return list;
        }

        /// <summary>How Sloyd's exporter names a model's FBX (anything odd to '_', 60 characters at most).</summary>
        static string ExportName(string name)
        {
            var s = Regex.Replace(name, @"[^A-Za-z0-9 .\-]", "_");
            return s.Length > 60 ? s.Substring(0, 60) : s;
        }

        static string FolderName(CatRow r)
        {
            var s = Regex.Replace(r.name, @"[^A-Za-z0-9]+", "_").Trim('_');
            if (s.Length > 40) s = s.Substring(0, 40).Trim('_');
            return s;
        }

        // ------------------------------------------------------------------ import

        // Synchronous on purpose: a queue spread over editor ticks is lost when another script's change reloads the domain.
        // Models already imported are skipped, so a rerun only brings in what's missing.

        [MenuItem("Hard Graft/Assets/Import World Categories")]
        public static void ImportWorld() { Import(Order); Rebuild(); }

        [MenuItem("Hard Graft/Assets/Import Everything")]
        public static void ImportAll()
        {
            var cats = new List<string>(Order);
            foreach (var g in Directory.GetDirectories(SourceRoot))
            {
                var gn = Path.GetFileName(g);
                if (gn.StartsWith("_") || !char.IsDigit(gn[0])) continue;
                foreach (var c in Directory.GetDirectories(g))
                {
                    var key = gn + "/" + Path.GetFileName(c);
                    if (!cats.Contains(key)) cats.Add(key);
                }
            }
            Import(cats);
            Rebuild();
        }

        /// <summary>Import categories ("03_ENVIRONMENTS/Buildings") one after another.</summary>
        public static void Import(IEnumerable<string> cats)
        {
            foreach (var cat in cats)
            {
                try { ImportCategory(cat); }
                catch (Exception ex) { Debug.LogError("[library] " + cat + ": " + ex); }
            }
        }

        public static void ImportCategory(string cat)
        {
            var t0 = DateTime.Now;
            var rows = ReadCatalogue();
            var dir = Path.Combine(SourceRoot, cat);
            if (!Directory.Exists(dir)) { Debug.LogWarning("[library] no " + dir); return; }
            var fbxWrites = new List<KeyValuePair<string, byte[]>>();
            int models = 0, textures = 0;
            var seen = new List<string>();
            foreach (var zipPath in Directory.GetFiles(dir, "*.zip"))
            {
                var zipName = Path.GetFileNameWithoutExtension(zipPath);
                var inZip = rows.FindAll(r => r.zips.Contains(zipName + ".zip"));
                using (var zip = new ZipArchive(File.OpenRead(zipPath), ZipArchiveMode.Read))
                {
                    foreach (var en in zip.Entries)
                    {
                        if (!en.Name.EndsWith(".fbx", StringComparison.OrdinalIgnoreCase)) continue;
                        var stem = Path.GetFileNameWithoutExtension(en.Name);
                        var row = inZip.Find(r => ExportName(r.name) == stem)
                                  ?? inZip.Find(r => ExportName(r.name).TrimEnd() == stem.TrimEnd())
                                  ?? inZip.Find(r => ExportName(r.name).StartsWith(stem.TrimEnd(), StringComparison.Ordinal));
                        if (row == null) { Debug.LogWarning("[library] no catalogue row for " + zipName + "/" + en.Name); continue; }
                        if (seen.Contains(row.id) || ModelPath(row) != null) continue; // a variant already imported (HumanHead is in two zips)
                        seen.Add(row.id);
                        var folder = $"{LibraryRoot}/{cat}/{zipName}/{row.id}_{FolderName(row)}";
                        byte[] bytes;
                        using (var s = en.Open()) using (var ms = new MemoryStream()) { s.CopyTo(ms); bytes = ms.ToArray(); }
                        Directory.CreateDirectory(folder + "/Textures");
                        foreach (var tex in FbxMedia.Extract(bytes))
                        {
                            var tp = folder + "/Textures/" + tex.Key;
                            if (!File.Exists(tp)) { File.WriteAllBytes(tp, tex.Value); textures++; }
                        }
                        fbxWrites.Add(new KeyValuePair<string, byte[]>(folder + "/" + FolderName(row) + ".fbx", bytes));
                        models++;
                    }
                }
            }
            // Textures first, so the models find them (and their import settings) when they import.
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            foreach (var w in fbxWrites) File.WriteAllBytes(w.Key, w.Value);
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log($"[library] {cat}: {models} models, {textures} textures in {(DateTime.Now - t0).TotalSeconds:0}s");
        }

        static Dictionary<string, string> modelPaths;

        /// <summary>The imported FBX of a catalogue row, or null.</summary>
        static string ModelPath(CatRow r)
        {
            if (modelPaths == null) IndexModels();
            return modelPaths.TryGetValue(r.id, out var p) ? p : null;
        }

        static void IndexModels()
        {
            modelPaths = new Dictionary<string, string>();
            if (!Directory.Exists(LibraryRoot)) return;
            foreach (var f in Directory.GetFiles(LibraryRoot, "*.fbx", SearchOption.AllDirectories))
            {
                var p = f.Replace('\\', '/');
                var folder = Path.GetFileName(Path.GetDirectoryName(p));
                int us = folder.IndexOf('_');
                if (us > 0) modelPaths[folder.Substring(0, us)] = p;
            }
        }

        // ------------------------------------------------------------------ roles

        sealed class Rule { public string cat, role, dim, also, note; public Regex re; public float m; public bool off; }
        sealed class Fix { public string id, role, dim, note, usable; public float? yaw; public float m; }

        static List<Rule> ReadRules()
        {
            var list = new List<Rule>();
            foreach (var raw in File.ReadAllLines(RolesPath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var f = line.Split('|');
                if (f.Length < 5) continue;
                var r = new Rule
                {
                    cat = f[0], re = new Regex(f[1], RegexOptions.IgnoreCase), role = f[2], dim = f[3],
                    m = float.Parse(f[4], CultureInfo.InvariantCulture), also = f.Length > 5 ? f[5] : "",
                };
                if (f.Length > 6 && f[6].StartsWith("off")) { r.off = true; r.note = f[6].Substring(f[6].IndexOf(':') + 1); }
                list.Add(r);
            }
            return list;
        }

        static Dictionary<string, Fix> ReadFixes()
        {
            var d = new Dictionary<string, Fix>();
            if (!File.Exists(OverridesPath)) return d;
            foreach (var raw in File.ReadAllLines(OverridesPath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var f = line.Split('|');
                for (int i = 0; i < f.Length; i++) f[i] = f[i].Trim();
                var x = new Fix { id = f[0] };
                if (f.Length > 1 && f[1] != "") x.yaw = float.Parse(f[1], CultureInfo.InvariantCulture);
                if (f.Length > 2 && f[2] != "") x.role = f[2];
                if (f.Length > 3 && f[3] != "") x.dim = f[3];
                if (f.Length > 4 && f[4] != "") x.m = float.Parse(f[4], CultureInfo.InvariantCulture);
                if (f.Length > 5 && f[5] != "") x.usable = f[5];
                if (f.Length > 6 && f[6] != "") x.note = f[6];
                d[x.id] = x;
            }
            return d;
        }

        // ------------------------------------------------------------------ rebuild

        [MenuItem("Hard Graft/Assets/Rebuild Library")]
        public static void Rebuild()
        {
            var t0 = DateTime.Now;
            modelPaths = null;
            var rows = ReadCatalogue();
            var rules = ReadRules();
            var fixes = ReadFixes();
            var lib = AssetDatabase.LoadAssetAtPath<HGAssetLibrary>(AssetPath);
            if (lib == null)
            {
                lib = ScriptableObject.CreateInstance<HGAssetLibrary>();
                AssetDatabase.CreateAsset(lib, AssetPath);
            }
            var entries = new List<HGAssetLibrary.Entry>();
            var unplaced = new List<string>();
            var done = new List<string>();
            foreach (var r in rows)
            {
                if (done.Contains(r.id)) continue;
                done.Add(r.id);
                var path = ModelPath(r);
                var e = new HGAssetLibrary.Entry { id = r.id, name = r.name, group = r.group, category = r.category };
                Rule rule = rules.Find(x => x.cat == r.category && x.re.IsMatch(r.name));
                string dim = "max"; float m = 0.5f; string also = "";
                if (rule != null)
                {
                    e.role = rule.role; dim = rule.dim; m = rule.m; also = rule.also;
                    if (rule.off) { e.usable = false; e.note = rule.note; }
                }
                else
                {
                    e.role = r.category.ToLowerInvariant() + "." + Regex.Replace(r.name.Split(' ')[0], "[^A-Za-z0-9]", "").ToLowerInvariant();
                    e.note = "no role rule; scale is a guess (largest side 0.5 m)";
                    unplaced.Add(r.category + "/" + r.name);
                }
                float yaw = 0;
                if (fixes.TryGetValue(r.id, out var fx))
                {
                    if (fx.yaw.HasValue) yaw = fx.yaw.Value;
                    if (fx.role != null) e.role = fx.role;
                    if (fx.dim != null) dim = fx.dim;
                    if (fx.m > 0) m = fx.m;
                    if (fx.usable == "no") e.usable = false;
                    if (fx.usable == "yes") e.usable = true;
                    if (fx.note != null) e.note = fx.note;
                }
                e.yaw = yaw;
                if (path == null)
                {
                    e.usable = false;
                    e.note = "not imported yet";
                    entries.Add(e);
                    continue;
                }
                e.prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                if (e.prefab == null || !Measure(e.prefab, yaw, out var min, out var max))
                {
                    e.usable = false;
                    e.note = "no mesh";
                    entries.Add(e);
                    continue;
                }
                var raw = max - min;
                float rd;
                switch (dim)
                {
                    case "height": rd = raw.y; break;
                    case "width": rd = raw.x; break;
                    case "depth": rd = raw.z; break;
                    case "long": rd = Mathf.Max(raw.x, raw.z); break;
                    default: rd = Mathf.Max(raw.x, Mathf.Max(raw.y, raw.z)); break;
                }
                e.scale = rd > 1e-6f ? m / rd : 1f;
                var c = (min + max) * 0.5f * e.scale;
                e.offset = new Vector3(-c.x, -min.y * e.scale, -c.z);
                e.size = raw * e.scale;
                entries.Add(e);
                if (!string.IsNullOrEmpty(also))
                    foreach (var a in also.Split(','))
                    {
                        var a2 = a.Trim();
                        if (a2.Length == 0 || a2 == e.role) continue;   // an override may have made the extra role the main one
                        entries.Add(new HGAssetLibrary.Entry
                        {
                            id = e.id, name = e.name, group = e.group, category = e.category, role = a2, prefab = e.prefab,
                            scale = e.scale, yaw = e.yaw, offset = e.offset, size = e.size, usable = e.usable,
                            note = "also " + e.role + (string.IsNullOrEmpty(e.note) ? "" : "; " + e.note),
                        });
                    }
            }
            lib.entries = entries;
            EditorUtility.SetDirty(lib);
            AssetDatabase.SaveAssetIfDirty(lib);
            LibraryIntake.Describe();   // the newer models (Tools/Assets/intake.txt) are not in the old catalogue
            int usable = entries.FindAll(x => x.usable).Count;
            Debug.Log($"[library] rebuilt: {entries.Count} entries ({usable} usable) from {done.Count} models in {(DateTime.Now - t0).TotalSeconds:0}s; no rule for {unplaced.Count}: {string.Join(", ", unplaced)}");
        }

        /// <summary>Bounds of a model's meshes, turned by yaw, as <see cref="HGAssetLibrary.Spawn"/> would hold it (before scale).</summary>
        public static bool Measure(GameObject prefab, float yaw, out Vector3 min, out Vector3 max)
        {
            min = Vector3.positiveInfinity; max = Vector3.negativeInfinity;
            var go = Object.Instantiate(prefab);
            go.hideFlags = HideFlags.HideAndDontSave;
            var rot = Quaternion.Euler(0, yaw, 0);
            bool any = false;
            try
            {
                var verts = new List<Vector3>();
                foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                    any |= Accumulate(mf.sharedMesh, mf.transform.localToWorldMatrix, rot, verts, ref min, ref max);
                foreach (var sk in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                    any |= Accumulate(sk.sharedMesh, sk.transform.localToWorldMatrix, rot, verts, ref min, ref max);
            }
            finally { Object.DestroyImmediate(go); }
            return any;
        }

        static bool Accumulate(Mesh mesh, Matrix4x4 m, Quaternion rot, List<Vector3> verts, ref Vector3 min, ref Vector3 max)
        {
            if (mesh == null) return false;
            if (!mesh.isReadable)
            {
                var b = mesh.bounds;
                for (int i = 0; i < 8; i++)
                {
                    var p = rot * m.MultiplyPoint3x4(new Vector3((i & 1) == 0 ? b.min.x : b.max.x, (i & 2) == 0 ? b.min.y : b.max.y, (i & 4) == 0 ? b.min.z : b.max.z));
                    min = Vector3.Min(min, p); max = Vector3.Max(max, p);
                }
                return true;
            }
            mesh.GetVertices(verts);
            if (verts.Count == 0) return false;
            foreach (var v in verts)
            {
                var p = rot * m.MultiplyPoint3x4(v);
                min = Vector3.Min(min, p); max = Vector3.Max(max, p);
            }
            return true;
        }
    }

    /// <summary>Reads embedded media (Video nodes' Content) out of a binary FBX.</summary>
    static class FbxMedia
    {
        public static List<KeyValuePair<string, byte[]>> Extract(byte[] b)
        {
            var list = new List<KeyValuePair<string, byte[]>>();
            if (b.Length < 27 || Encoding.ASCII.GetString(b, 0, 18) != "Kaydara FBX Binary") return list;
            int version = BitConverter.ToInt32(b, 23);
            bool wide = version >= 7500;
            long pos = 27;
            try
            {
                while (pos < b.Length)
                {
                    var n = ReadNode(b, ref pos, wide, list, null);
                    if (!n) break;
                }
            }
            catch (Exception ex) { Debug.LogWarning("[library] FBX media read stopped: " + ex.Message); }
            return list;
        }

        sealed class Video { public string file; public byte[] content; }

        // Returns false at a null record (end of a child list).
        static bool ReadNode(byte[] b, ref long pos, bool wide, List<KeyValuePair<string, byte[]>> outList, Video parentVideo)
        {
            long end, num, plen;
            if (wide) { end = (long)BitConverter.ToUInt64(b, (int)pos); num = (long)BitConverter.ToUInt64(b, (int)pos + 8); plen = (long)BitConverter.ToUInt64(b, (int)pos + 16); pos += 24; }
            else { end = BitConverter.ToUInt32(b, (int)pos); num = BitConverter.ToUInt32(b, (int)pos + 4); plen = BitConverter.ToUInt32(b, (int)pos + 8); pos += 12; }
            int nameLen = b[pos]; pos += 1;
            if (end == 0) return false;
            string name = Encoding.ASCII.GetString(b, (int)pos, nameLen); pos += nameLen;
            long propStart = pos;
            string firstString = null; byte[] firstRaw = null;
            for (long i = 0; i < num; i++)
            {
                char t = (char)b[pos]; pos += 1;
                switch (t)
                {
                    case 'Y': pos += 2; break;
                    case 'C': pos += 1; break;
                    case 'I': case 'F': pos += 4; break;
                    case 'D': case 'L': pos += 8; break;
                    case 'f': case 'd': case 'l': case 'i': case 'b':
                        {
                            uint comp = BitConverter.ToUInt32(b, (int)pos + 8);
                            pos += 12 + comp; break;
                        }
                    case 'S': case 'R':
                        {
                            int len = BitConverter.ToInt32(b, (int)pos); pos += 4;
                            if (t == 'S' && firstString == null) firstString = Encoding.UTF8.GetString(b, (int)pos, len);
                            if (t == 'R' && firstRaw == null) { firstRaw = new byte[len]; Buffer.BlockCopy(b, (int)pos, firstRaw, 0, len); }
                            pos += len; break;
                        }
                    default: throw new Exception("bad property type " + (int)t);
                }
            }
            pos = propStart + plen;
            Video video = name == "Video" ? new Video() : null;
            if (parentVideo != null)
            {
                if ((name == "RelativeFilename" || name == "Filename") && !string.IsNullOrEmpty(firstString))
                {
                    var fn = firstString.Replace('\\', '/');
                    fn = fn.Substring(fn.LastIndexOf('/') + 1);
                    if (fn.Length > 0 && (parentVideo.file == null || name == "RelativeFilename")) parentVideo.file = fn;
                }
                if (name == "Content" && firstRaw != null && firstRaw.Length > 0) parentVideo.content = firstRaw;
            }
            while (pos < end)
            {
                if (!ReadNode(b, ref pos, wide, outList, video ?? null)) break;
            }
            pos = end;
            if (video != null && video.file != null && video.content != null && !outList.Exists(x => x.Key == video.file))
                outList.Add(new KeyValuePair<string, byte[]>(video.file, video.content));
            return true;
        }
    }

    /// <summary>
    /// Import settings and levels of detail for the library's models. Raise the version when what happens to a model's
    /// meshes changes: Unity then imports every model again by itself, on everyone's copy.
    /// </summary>
    sealed class LibraryModels : AssetPostprocessor
    {
        static bool Ours(string p) => p.StartsWith(AssetLibraryImporter.LibraryRoot + "/", StringComparison.Ordinal);

        public override uint GetVersion() => 1;
        public override int GetPostprocessOrder() => 100;

        void OnPreprocessModel()
        {
            if (!Ours(assetPath)) return;
            var mi = (ModelImporter)assetImporter;
            mi.isReadable = true;
            mi.addCollider = false;
            mi.importCameras = false;
            mi.importLights = false;
            mi.importVisibility = false;
            mi.importBlendShapes = false;
            mi.importAnimation = assetPath.Contains("/01_CHARACTERS/");
            mi.meshCompression = ModelImporterMeshCompression.Off;
            mi.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            mi.materialLocation = ModelImporterMaterialLocation.InPrefab;
            // Panes and walls that came smoothed into one another catch the sun like the back of a spoon.
            if (LibraryIntake.Flag(assetPath, "flat")) { mi.importNormals = ModelImporterNormals.Calculate; mi.normalCalculationMode = ModelImporterNormalCalculationMode.AreaAndAngleWeighted; mi.normalSmoothingAngle = 40; }
        }

        const string StripPath = "Tools/Assets/strip.txt";

        /// <summary>The models listed in Tools/Assets/strip.txt (by sloyd id) lose the stray scraps floating round them.</summary>
        static bool Listed(string assetPath)
        {
            if (!File.Exists(StripPath)) return false;
            var folder = Path.GetFileName(Path.GetDirectoryName(assetPath) ?? "");
            foreach (var raw in File.ReadAllLines(StripPath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#")) continue;
                var id = line.Split(' ', '|', '\t')[0];
                if (folder.StartsWith(id + "_", StringComparison.Ordinal)) return true;
            }
            return false;
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!Ours(assetPath)) return;
            if (Listed(assetPath))
            {
                int dropped = 0;
                foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
                    if (mf.sharedMesh != null) dropped += MeshScraps.Strip(mf.sharedMesh);
                if (dropped > 0) Debug.Log($"[library] {Path.GetFileName(assetPath)}: removed {dropped} floating scraps");
            }
            if (LibraryIntake.Flag(assetPath, "turn")) { int turned = FaceTurner.Turn(root); if (turned > 0) Debug.Log($"[library] {Path.GetFileName(assetPath)}: {turned} inside-out triangles turned"); }
            // Levels of detail (Docs/ARCHITECTURE.md performance budget: every model over 2,000 triangles).
            int cap = MeshDetail.CapFor(assetPath);
            var meshes = new List<Mesh>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null && !meshes.Contains(mf.sharedMesh)) meshes.Add(mf.sharedMesh);
            foreach (var sk in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (sk.sharedMesh != null) meshes.Remove(sk.sharedMesh);
            int total = 0;
            foreach (var m in meshes) total += MeshDetail.Triangles(m);
            // A house built of a few thousand true faces is light enough whole; thinned out, it loses roof slopes and window frames.
            if (assetPath.Contains("/HG_New_") && total <= 12000) { foreach (var m in meshes) m.RecalculateBounds(); return; }
            foreach (var m in meshes)
            {
                // A multi-mesh model shares its cap among its meshes by their size.
                int share = cap <= 0 || total <= 0 ? cap : Mathf.Max(300, (int)((long)cap * MeshDetail.Triangles(m) / total));
                MeshDetail.Apply(m, share);
            }
        }
    }

    /// <summary>Import settings for the textures and materials under Assets/HardGraft/Library.</summary>
    sealed class LibraryPostprocessor : AssetPostprocessor
    {
        static bool Ours(string p) => p.StartsWith(AssetLibraryImporter.LibraryRoot + "/", StringComparison.Ordinal);

        public override int GetPostprocessOrder() => 100; // after URP's own material description preprocessor

        void OnPreprocessTexture()
        {
            if (!Ours(assetPath)) return;
            var ti = (TextureImporter)assetImporter;
            var n = Path.GetFileNameWithoutExtension(assetPath).ToLowerInvariant();
            if (n.Contains("normal") || n.Contains("non-color")) { ti.textureType = TextureImporterType.NormalMap; ti.sRGBTexture = false; }
            else if (n.Contains("metallic") || n.Contains("roughness") || n.StartsWith("orm")) { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false; }
            else { ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; }
            ti.maxTextureSize = assetPath.Contains("/03_ENVIRONMENTS/Buildings/") ? 2048 : 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.mipmapEnabled = true;
            // A strip of plain colours a few dots high: squeezing it or blending it down would run the colours together.
            if (!assetPath.Contains("/HG_New_")) return;
            // Leaves keep their share of the picture as it shrinks, or a tree thins to twigs a street away.
            if (n.EndsWith("_leaves") || LibraryIntake.Flag(Path.GetDirectoryName(assetPath), "cut")) { ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f; }
            ti.GetSourceTextureWidthAndHeight(out int w, out int h);
            if (Mathf.Min(w, h) <= 64) { ti.npotScale = TextureImporterNPOTScale.None; ti.mipmapEnabled = false; ti.textureCompression = TextureImporterCompression.Uncompressed; ti.wrapMode = TextureWrapMode.Clamp; }
        }

        static float Smoothness(string p)
        {
            if (p.Contains("/02_VEHICLES/")) return 0.45f;
            if (p.Contains("/03_ENVIRONMENTS/Buildings/") || p.Contains("/Building_Parts/") || p.Contains("/Fences_Gates/") || p.Contains("/Parks_Gardens") || p.Contains("/08_NATURE/")) return 0.15f;
            if (p.Contains("/Street_Furniture/")) return 0.25f;
            return 0.3f;
        }

        void OnPreprocessMaterialDescription(MaterialDescription d, Material m, AnimationClip[] clips)
        {
            if (!Ours(assetPath)) return;
            var dir = Path.GetDirectoryName(assetPath).Replace('\\', '/') + "/Textures/";
            var lit = Shader.Find("Universal Render Pipeline/Lit");
            if (lit == null) return;
            m.shader = lit;
            Color col = Color.white;
            Texture baseTex = null, normalTex = null;
            if (d.TryGetProperty("DiffuseColor", out TexturePropertyDescription td)) baseTex = Resolve(td, dir);
            if (baseTex == null && d.TryGetProperty("DiffuseColor", out Vector4 dc)) col = new Color(dc.x, dc.y, dc.z, 1);
            if (d.TryGetProperty("NormalMap", out TexturePropertyDescription tn)) normalTex = Resolve(tn, dir);
            if (normalTex == null && d.TryGetProperty("Bump", out TexturePropertyDescription tb)) normalTex = Resolve(tb, dir);
            m.SetFloat("_WorkflowMode", 1);
            m.SetFloat("_Surface", 0);
            m.SetColor("_BaseColor", col);
            m.SetTexture("_BaseMap", baseTex);
            m.SetTexture("_MainTex", baseTex);
            if (normalTex != null) { m.SetTexture("_BumpMap", normalTex); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP"); }
            else { m.SetTexture("_BumpMap", null); m.DisableKeyword("_NORMALMAP"); }
            m.SetFloat("_Metallic", 0f);
            m.SetTexture("_MetallicGlossMap", null);
            m.DisableKeyword("_METALLICSPECGLOSSMAP");
            m.SetFloat("_Smoothness", Smoothness(assetPath));
            if (assetPath.Contains("/HG_New_"))
            {
                if (m.name.ToLowerInvariant().Contains("glass")) m.SetFloat("_Smoothness", 0.8f);
                if (LibraryIntake.Flag(assetPath, "cut")) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest; }
                if (LibraryIntake.Flag(assetPath, "tree") && m.name.Contains("leaves")) { m.SetFloat("_AlphaClip", 1); m.SetFloat("_Cutoff", 0.4f); m.EnableKeyword("_ALPHATEST_ON"); m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest; m.SetFloat("_Cull", 0); m.SetFloat("_Smoothness", 0.05f); m.SetFloat("_SpecularHighlights", 0); m.EnableKeyword("_SPECULARHIGHLIGHTS_OFF"); }
                if (LibraryIntake.Flag(assetPath, "both")) { m.SetFloat("_Cull", 0); m.doubleSidedGI = true; }
            }
            m.SetColor("_EmissionColor", Color.black);
            m.SetTexture("_EmissionMap", null);
            m.DisableKeyword("_EMISSION");
            m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.EmissiveIsBlack;
        }

        Texture Resolve(TexturePropertyDescription t, string dir)
        {
            if (!string.IsNullOrEmpty(t.path))
            {
                var fn = t.path.Replace('\\', '/');
                fn = fn.Substring(fn.LastIndexOf('/') + 1);
                var p = dir + fn;
                context.DependsOnSourceAsset(p);
                var tex = AssetDatabase.LoadAssetAtPath<Texture>(p);
                if (tex != null) return tex;
            }
            return t.texture;
        }
    }

    /// <summary>
    /// Turns the triangles of a model that came inside out, so that no slope of a roof or gable is missing when looked at
    /// from outside. From the middle of each triangle rays go out on both sides: the side more of them get away from is the
    /// outside, and that is the side it should show.
    /// </summary>
    static class FaceTurner
    {
        public static int Turn(GameObject root)
        {
            var A = new List<Vector3>(); var E = new List<Vector3>(); var F = new List<Vector3>(); var parts = new List<(Mesh m, int sub, int first, int[] tri, bool mirrored)>();
            foreach (var mf in root.GetComponentsInChildren<MeshFilter>(true))
            {
                var m = mf.sharedMesh; if (m == null) continue; var v = m.vertices; var x = mf.transform.localToWorldMatrix; for (int i = 0; i < v.Length; i++) v[i] = x.MultiplyPoint3x4(v[i]);
                for (int s = 0; s < m.subMeshCount; s++) { var t = m.GetTriangles(s); parts.Add((m, s, A.Count, t, x.determinant < 0)); for (int i = 0; i + 2 < t.Length; i += 3) { A.Add(v[t[i]]); E.Add(v[t[i + 1]] - v[t[i]]); F.Add(v[t[i + 2]] - v[t[i]]); } }
            }
            int n = A.Count; var a = A.ToArray(); var e = E.ToArray(); var f = F.ToArray(); var flip = new bool[n];
            bool Free(Vector3 o, Vector3 d, int self)
            {
                for (int i = 0; i < n; i++)
                {
                    if (i == self) continue; var p = Vector3.Cross(d, f[i]); float det = Vector3.Dot(e[i], p); if (det > -1e-9f && det < 1e-9f) continue; float inv = 1 / det; var t = o - a[i]; float u = Vector3.Dot(t, p) * inv; if (u < 0 || u > 1) continue;
                    var q = Vector3.Cross(t, e[i]); float w = Vector3.Dot(d, q) * inv; if (w < 0 || u + w > 1) continue; if (Vector3.Dot(f[i], q) * inv > 1e-4f) return false;
                }
                return true;
            }
            System.Threading.Tasks.Parallel.For(0, n, i =>
            {
                var c = Vector3.Cross(e[i], f[i]); float len = c.magnitude; if (len < 2e-4f) return; var nn = c / len; var s1 = e[i].normalized; var s2 = Vector3.Cross(nn, s1); var o = a[i] + (e[i] + f[i]) / 3; int front = 0, back = 0;
                for (int k = 0; k < 7; k++) { float g = k * 0.9f; var side = k == 0 ? Vector3.zero : (s1 * Mathf.Cos(g) + s2 * Mathf.Sin(g)) * (k % 2 == 0 ? 0.5f : 1.1f); var d = (nn + side).normalized; if (Free(o + nn * 0.004f, d, i)) front++; d = (side - nn).normalized; if (Free(o - nn * 0.004f, d, i)) back++; }
                flip[i] = back > front + 1;
            });
            int turned = 0; var done = new List<Mesh>();
            foreach (var p in parts)
            {
                bool any = false; for (int i = 0; i * 3 + 2 < p.tri.Length; i++) if (flip[p.first + i]) { (p.tri[i * 3 + 1], p.tri[i * 3 + 2]) = (p.tri[i * 3 + 2], p.tri[i * 3 + 1]); any = true; turned++; }
                if (any) { p.m.SetTriangles(p.tri, p.sub, false); if (!done.Contains(p.m)) done.Add(p.m); }
            }
            foreach (var m in done) { m.RecalculateNormals(); m.RecalculateTangents(); }
            return turned;
        }
    }

    /// <summary>
    /// Takes the floating scraps off a mesh: pieces (triangles joined by shared corners) that are tiny next to the whole
    /// (under 0.5 % of its triangles) and lie wholly outside the main piece's bounds (grown by 2 % of its size).
    /// Real details (a chimney pot, a door handle) touch or sit inside the main body, so they stay.
    /// </summary>
    static class MeshScraps
    {
        static int Find(int[] p, int x) { while (p[x] != x) { p[x] = p[p[x]]; x = p[x]; } return x; }

        public static int Strip(Mesh m)
        {
            var v = m.vertices;
            if (v.Length == 0) return 0;
            float q = 1000f / Mathf.Max(1e-3f, m.bounds.size.magnitude);
            var weld = new Dictionary<Vector3Int, int>();
            var id = new int[v.Length];
            for (int i = 0; i < v.Length; i++)
            {
                var k = Vector3Int.RoundToInt(v[i] * q);
                if (!weld.TryGetValue(k, out var j)) { j = weld.Count; weld[k] = j; }
                id[i] = j;
            }
            var par = new int[weld.Count];
            for (int i = 0; i < par.Length; i++) par[i] = i;
            var subs = new int[m.subMeshCount][];
            for (int s = 0; s < subs.Length; s++)
            {
                subs[s] = m.GetTriangles(s);
                var t = subs[s];
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int a = Find(par, id[t[i]]);
                    par[Find(par, id[t[i + 1]])] = a;
                    par[Find(par, id[t[i + 2]])] = a;
                }
            }
            var count = new Dictionary<int, int>();
            var box = new Dictionary<int, Bounds>();
            int total = 0;
            foreach (var t in subs)
                for (int i = 0; i + 2 < t.Length; i += 3)
                {
                    int r = Find(par, id[t[i]]);
                    count.TryGetValue(r, out var n); count[r] = n + 1; total++;
                    var b = box.TryGetValue(r, out var bb) ? bb : new Bounds(v[t[i]], Vector3.zero);
                    b.Encapsulate(v[t[i]]); b.Encapsulate(v[t[i + 1]]); b.Encapsulate(v[t[i + 2]]);
                    box[r] = b;
                }
            int main = -1, best = 0;
            foreach (var kv in count) if (kv.Value > best) { best = kv.Value; main = kv.Key; }
            if (main < 0) return 0;
            var core = box[main];
            core.Expand(core.size.magnitude * 0.02f);
            var drop = new Dictionary<int, bool>();
            foreach (var kv in count)
                if (kv.Key != main && kv.Value < total * 0.005f && !core.Intersects(box[kv.Key])) drop[kv.Key] = true;
            if (drop.Count == 0) return 0;
            for (int s = 0; s < subs.Length; s++)
            {
                var t = subs[s];
                var keep = new List<int>(t.Length);
                for (int i = 0; i + 2 < t.Length; i += 3)
                    if (!drop.ContainsKey(Find(par, id[t[i]]))) { keep.Add(t[i]); keep.Add(t[i + 1]); keep.Add(t[i + 2]); }
                m.SetTriangles(keep, s);
            }
            m.RecalculateBounds();
            return drop.Count;
        }
    }

    /// <summary>
    /// Levels of detail for library meshes. Over the category's cap, a mesh is first simplified (Unity's
    /// MeshLodUtility) and the level just under the cap becomes its new base, unused vertices dropped; then anything
    /// still over 2,000 triangles gets a Mesh LOD chain, which the renderer picks from by screen size.
    /// </summary>
    static class MeshDetail
    {
        /// <summary>A per-model cap from a list (lines "sloyd_id triangles why"), or -1.</summary>
        static int Listed(string path, string list)
        {
            if (!File.Exists(list)) return -1;
            var folder = Path.GetFileName(Path.GetDirectoryName(path) ?? "");
            foreach (var raw in File.ReadAllLines(list))
            {
                var f = raw.Trim().Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries);
                if (f.Length < 2 || f[0].StartsWith("#")) continue;
                if (folder.StartsWith(f[0] + "_", StringComparison.Ordinal) && int.TryParse(f[1], out int cap)) return cap;
            }
            return -1;
        }

        /// <summary>Most triangles a model's full-detail mesh may have, by what it is (0: no cap, LODs only).</summary>
        public static int CapFor(string path)
        {
            int own = Listed(path, "Tools/Assets/detail.txt");
            if (own >= 0) return own;
            if (path.Contains("/03_ENVIRONMENTS/Buildings/") || path.Contains("/01_CHARACTERS/")) return 0;
            if (path.Contains("/02_VEHICLES/")) return 0;   // full detail kept: Dept 7 cuts wheels from it (LOD chain only)
            if (path.Contains("/08_NATURE/") || path.Contains("/Parks_Gardens_Playgrounds/")) return 12000;
            if (path.Contains("/Building_Parts/") || path.Contains("/Street_Furniture/") || path.Contains("/Fences_Gates/")) return 6000;
            if (path.Contains("/Food_") || path.Contains("/Drinks_") || path.Contains("/Jewellery_")) return 2000;
            return 4000;
        }

        public static int Triangles(Mesh m)
        {
            int t = 0;
            for (int s = 0; s < m.subMeshCount; s++)
                t += m.lodCount > 1 ? (int)m.GetLod(s, 0).indexCount / 3 : (int)m.GetIndexCount(s) / 3;
            return t;
        }

        static int TrianglesAt(Mesh m, int lod)
        {
            int t = 0;
            for (int s = 0; s < m.subMeshCount; s++) t += (int)m.GetLod(s, lod).indexCount / 3;
            return t;
        }

        public static void Apply(Mesh m, int cap)
        {
            if (m == null || m.vertexCount == 0) return;
            int tris = Triangles(m);
            if (cap > 0 && tris > cap)
            {
                UnityEditor.MeshLodUtility.GenerateMeshLods(m, 16);
                int pick = m.lodCount - 1;
                for (int l = 0; l < m.lodCount; l++) if (TrianglesAt(m, l) <= cap) { pick = l; break; }
                var subs = new List<int>[m.subMeshCount];
                for (int s = 0; s < subs.Length; s++) subs[s] = new List<int>(m.GetIndices(s, pick, true));
                Rebuild(m, subs);
            }
            if (Triangles(m) > 2000) UnityEditor.MeshLodUtility.GenerateMeshLods(m, 8);
            m.RecalculateBounds();
        }

        /// <summary>The mesh again with only these triangles and the vertices they use.</summary>
        static void Rebuild(Mesh m, List<int>[] subs)
        {
            var pos = new List<Vector3>(); m.GetVertices(pos);
            var nrm = new List<Vector3>(); m.GetNormals(nrm);
            var tan = new List<Vector4>(); m.GetTangents(tan);
            var col = new List<Color>(); m.GetColors(col);
            var uv0 = new List<Vector2>(); m.GetUVs(0, uv0);
            var uv1 = new List<Vector2>(); m.GetUVs(1, uv1);
            var map = new int[pos.Count];
            for (int i = 0; i < map.Length; i++) map[i] = -1;
            var p2 = new List<Vector3>(); var n2 = new List<Vector3>(); var t2 = new List<Vector4>(); var c2 = new List<Color>();
            var u0 = new List<Vector2>(); var u1 = new List<Vector2>();
            foreach (var list in subs)
                for (int i = 0; i < list.Count; i++)
                {
                    int v = list[i];
                    if (map[v] < 0)
                    {
                        map[v] = p2.Count;
                        p2.Add(pos[v]);
                        if (nrm.Count == pos.Count) n2.Add(nrm[v]);
                        if (tan.Count == pos.Count) t2.Add(tan[v]);
                        if (col.Count == pos.Count) c2.Add(col[v]);
                        if (uv0.Count == pos.Count) u0.Add(uv0[v]);
                        if (uv1.Count == pos.Count) u1.Add(uv1[v]);
                    }
                    list[i] = map[v];
                }
            string name = m.name;
            m.Clear();
            m.name = name;
            m.indexFormat = p2.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(p2);
            if (n2.Count == p2.Count) m.SetNormals(n2);
            if (t2.Count == p2.Count) m.SetTangents(t2);
            if (c2.Count == p2.Count) m.SetColors(c2);
            if (u0.Count == p2.Count) m.SetUVs(0, u0);
            if (u1.Count == p2.Count) m.SetUVs(1, u1);
            m.subMeshCount = subs.Length;
            for (int s = 0; s < subs.Length; s++) m.SetTriangles(subs[s], s, false);
        }
    }
}
