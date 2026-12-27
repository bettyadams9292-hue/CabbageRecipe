using System;
using UMA;
using UnityEngine;
using System.Collections.Generic;
using HardGraft.Game.Look;
using Newtonsoft.Json.Linq;
using UnityEditor;

namespace HardGraft.People
{
    /// <summary>
    /// The people tools by name, so a script or a test can ask for them:
    /// {"do":"index"} {"do":"clothes"} {"do":"about","what":"hg_hoodie"}
    /// {"do":"shoot","folder":"Logs/x","name":"a","look":{…},"views":"full,face","dna":{…},"wear":{…},"grown":{…}}
    /// </summary>
    public static class PeopleJobs
    {
        [InitializeOnLoadMethod] static void Begin() { PeopleBridge.Job = Do; }

        static Dictionary<string, T> Map<T>(JToken j) => j is JObject o ? o.ToObject<Dictionary<string, T>>() : null;
        /// <summary>Where each piece of the body lies at rest, and where its skin lies on the texture.</summary>
        /// <summary>Every layer of skin and cloth on a person, in the order they go on.</summary>
        static string Layers(Appearance a)
        {
            var go = PeopleStudio.Make(a, Vector3.zero); var o = "";
            foreach (var s in go.GetComponent<UMA.CharacterSystem.DynamicCharacterAvatar>().umaData.umaRecipe.slotDataList)
            {
                if (s == null || s.asset == null) continue;
                o += "\n" + s.slotName + ":"; foreach (var l in s.GetOverlayList()) o += " " + l.overlayName + "(" + l.asset.rect.width + "," + l.colorData.channelMask[0].a.ToString("F2") + ")";
            }
            UnityEngine.Object.DestroyImmediate(go); return o;
        }
        static string Bones(UMAMeshData m)
        {
            var names = new Dictionary<int, string>(); foreach (var b in m.umaBones) names[b.hash] = b.name; var o = "";
            for (int i = 0; i < m.bindPoses.Length; i++) { var p = m.bindPoses[i].inverse.GetColumn(3); o += " " + (names.TryGetValue(m.boneNameHashes[i], out var n) ? n : "?") + ((Vector3)p).ToString("F3"); }
            return o;
        }
        static string Layout(string raceName)
        {
            var o = new System.Text.StringBuilder(); var race = UMAAssetIndexer.Instance.GetAsset<RaceData>(raceName);
            if (!UMARigRestPose.TryFromRace(race, out var rig, out var why)) return why;
            foreach (var b in UMA.Editors.UMAMeshHideAutoGenerator.CollectBodySlots(race, rig))
            {
                var m = b.BaseSlot.meshData; Vector3 lo = Vector3.one * 9, hi = -lo; foreach (var p in m.vertices) { lo = Vector3.Min(lo, p); hi = Vector3.Max(hi, p); }
                Vector3 l2 = Vector3.one * 9, h2 = -l2; foreach (var p in b.Positions) { l2 = Vector3.Min(l2, p); h2 = Vector3.Max(h2, p); }
                Vector2 u0 = Vector2.one * 9, u1 = -u0; foreach (var p in m.uv) { u0 = Vector2.Min(u0, p); u1 = Vector2.Max(u1, p); }
                o.Append(b.BaseSlot.slotName + " " + m.vertices.Length + " own " + lo.ToString("F3") + hi.ToString("F3") + " standing " + l2.ToString("F3") + h2.ToString("F3") + " uv " + u0.ToString("F2") + u1.ToString("F2") + Bones(m) + "\n");
            }
            return o.ToString();
        }

        public static string Do(string json)
        {
            try
            {
                var j = JObject.Parse(json); PeopleBridge.Ready.ToString();
                switch ((string)j["do"])
                {
                    case "index": return ClothesMaker.Index();
                    case "clothes": return ClothesMaker.Make();
                    case "hides": return ClothesMaker.Hides();
                    case "layers": return Layers(Appearance.Sanitise(j["look"] as JObject));
                    case "kit": { var said = new System.Text.StringBuilder(); UmaKit.Tell = x => said.Append(x); try { PeopleStudio.Shoot((string)j["folder"], (string)j["name"], Appearance.Sanitise(j["look"] as JObject), "face", null, null, 300, 300); } finally { UmaKit.Tell = null; } return said.ToString(); }
                    case "layout": return Layout((string)j["race"]);
                    case "about": return ClothesMaker.About((string)j["what"]);
                    case "shoot": return PeopleStudio.Shoot((string)j["folder"], (string)j["name"], Appearance.Sanitise(j["look"] as JObject), (string)j["views"] ?? "full,face", Map<float>(j["dna"]), Map<string>(j["wear"]), (int?)j["w"] ?? 900, (int?)j["h"] ?? 1200, (bool?)j["tpose"] ?? false, Map<float>(j["grown"]));
                }
                return "no such job";
            }
            catch (Exception e) { return e.ToString(); }
        }
    }
}
