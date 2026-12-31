using System;
using System.Collections;
using System.IO;
using HardGraft.Game.Core;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// Looks for the screen going white: stands in the streets and turns right round, a few degrees a frame, in sun, low sun and just after rain. Each way it looks at the picture twice:
    /// as the lights make it (which pixels are broken, which are far too bright) and as the player gets it (how much of the screen is white). The worst are kept as pictures.
    /// </summary>
    public sealed partial class PerfProbe
    {
        const int WhiteW = 960, WhiteH = 540, Turn = 6;

        IEnumerator White(JObject results, string pics)
        {
            var raw = new RenderTexture(WhiteW, WhiteH, 32, RenderTextureFormat.ARGBFloat, RenderTextureReadWrite.Linear); raw.Create();
            var shown = new RenderTexture(WhiteW, WhiteH, 32, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); shown.Create();
            var readRaw = new Texture2D(WhiteW, WhiteH, TextureFormat.RGBAFloat, false, true); var readShown = new Texture2D(WhiteW, WhiteH, TextureFormat.RGB24, false);
            var data = cam.GetComponent("UniversalAdditionalCameraData"); var effects = data.GetType().GetProperty("renderPostProcessing"); /* this assembly doesn't know URP */ bool post = (bool)effects.GetValue(data); double clock = GameSession.Clock, day = Math.Floor(clock / 1440) * 1440;
            var kinds = new (string name, float hour, WeatherSystem.State w)[]
            {
                ("fine, 13:00", 13, WeatherSystem.Fine), ("fine, 08:30", 8.5f, WeatherSystem.Fine), ("fine, 17:30", 17.5f, WeatherSystem.Fine), ("sun on wet streets, 11:00", 11, new WeatherSystem.State { cloud = 0.35f, gloom = 0.05f, wet = 1 }), ("overcast, 13:00", 13, WeatherSystem.Overcast),
            };
            var rows = new JArray(); results["white"] = rows;
            foreach (var street in new[] { "estate", "residential", "high_street", "nightlife", "market" })
            {
                if (!Stand(street, 10, 1.7f, 0, 2)) continue;
                yield return Settle(); var at = cam.transform.position; var first = cam.transform.rotation;
                foreach (var k in kinds)
                {
                    WeatherSystem.Force = k.w; GameSession.Clock = day + k.hour * 60; for (int f = 0; f < 12; f++) { Hold(); yield return null; }
                    int broken = 0, brokenViews = 0, hotViews = 0, worstYaw = 0, n = 0; float top = 0, worstWhite = 0, sumWhite = 0, jump = 0, last = -1; double hot = 0; byte[] png = null, marked = null; int most_ = 0; bool[] mark = new bool[WhiteW * WhiteH];
                    for (int yaw = 0; yaw < 360; yaw += Turn)
                    {
                        cam.transform.SetPositionAndRotation(at, Quaternion.AngleAxis(yaw, Vector3.up) * first);
                        effects.SetValue(data, false); cam.targetTexture = raw; Hold(); yield return new WaitForEndOfFrame();
                        RenderTexture.active = raw; readRaw.ReadPixels(new Rect(0, 0, WhiteW, WhiteH), 0, 0); RenderTexture.active = null; int bad = 0, over = 0, at_ = 0; float most = 0;
                        foreach (var c in readRaw.GetRawTextureData<Vector4>()) { float m = c.x + c.y + c.z; bool no = float.IsNaN(m) || float.IsInfinity(m); mark[at_++] = no; if (no) { bad++; continue; } m = Mathf.Max(c.x, Mathf.Max(c.y, c.z)); if (m > most) most = m; if (m > 4) over++; }
                        yield return null;
                        effects.SetValue(data, post); cam.targetTexture = shown; Hold(); yield return new WaitForEndOfFrame();
                        RenderTexture.active = shown; readShown.ReadPixels(new Rect(0, 0, WhiteW, WhiteH), 0, 0); RenderTexture.active = null; var sx = readShown.GetPixels32(); int white = 0;
                        foreach (var c in sx) if (c.r > 226 && c.g > 226 && c.b > 222) white++;
                        float share = 100f * white / sx.Length; n++; sumWhite += share; if (last >= 0) jump = Mathf.Max(jump, Mathf.Abs(share - last)); last = share;
                        if (bad > most_) { most_ = bad; for (int i = 0; i < sx.Length; i++) if (mark[i]) for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int o = i + dy * WhiteW + dx; if (o >= 0 && o < sx.Length) sx[o] = new Color32(255, 0, 255, 255); } var t = new Texture2D(WhiteW, WhiteH, TextureFormat.RGB24, false); t.SetPixels32(sx); marked = t.EncodeToPNG(); Destroy(t); }
                        broken += bad; if (bad > 0) brokenViews++; hot += over; if (over > 60) hotViews++; top = Mathf.Max(top, most);
                        if (share > worstWhite || png == null) { worstWhite = share; worstYaw = yaw; png = readShown.EncodeToPNG(); }
                        yield return null;
                    }
                    Directory.CreateDirectory(pics); File.WriteAllBytes(Path.Combine(pics, street + "-" + k.name.Replace(", ", "-").Replace(":", "").Replace(" ", "-") + ".png"), png);
                    if (marked != null) File.WriteAllBytes(Path.Combine(pics, "broken-" + street + "-" + k.name.Replace(", ", "-").Replace(":", "").Replace(" ", "-") + ".png"), marked);
                    rows.Add(new JObject { ["street"] = street, ["light"] = k.name, ["views"] = n, ["brokenPixels"] = broken, ["viewsWithBroken"] = brokenViews, ["brightest"] = Math.Round(top, 1), ["over4Pixels"] = hot, ["viewsWithGlare"] = hotViews, ["whitePercentMean"] = Math.Round(sumWhite / n, 3), ["whitePercentWorst"] = Math.Round(worstWhite, 3), ["worstYaw"] = worstYaw, ["biggestJump"] = Math.Round(jump, 3), ["memMB"] = UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() >> 20 });
                }
            }
            effects.SetValue(data, post); WeatherSystem.Force = null; GameSession.Clock = clock; cam.targetTexture = full; raw.Release(); shown.Release(); Destroy(raw); Destroy(shown); Destroy(readRaw); Destroy(readShown);
        }
    }
}
