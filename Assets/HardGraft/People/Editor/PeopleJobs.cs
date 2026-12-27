using System;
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
                    case "about": return ClothesMaker.About((string)j["what"]);
                    case "shoot": return PeopleStudio.Shoot((string)j["folder"], (string)j["name"], Appearance.Sanitise(j["look"] as JObject), (string)j["views"] ?? "full,face", Map<float>(j["dna"]), Map<string>(j["wear"]), (int?)j["w"] ?? 900, (int?)j["h"] ?? 1200, (bool?)j["tpose"] ?? false, Map<float>(j["grown"]));
                }
                return "no such job";
            }
            catch (Exception e) { return e.ToString(); }
        }
    }
}
