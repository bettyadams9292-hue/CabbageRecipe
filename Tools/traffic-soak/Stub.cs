// A stand-in for the few UnityEngine types the traffic simulation uses, so its soak can run outside the editor.
using System; using System.IO; using System.IO.Compression;
namespace UnityEngine {
  public class Object { public string name; public static void DestroyImmediate(Object o) {} public static void Destroy(Object o) {} }
  public class ScriptableObject : Object {} public class Mesh : Object {} public class Material : Object {} public class Transform : Object {}
  public enum RuntimeInitializeLoadType { SubsystemRegistration, BeforeSceneLoad, AfterSceneLoad, AfterAssembliesLoaded, BeforeSplashScreen }
  public class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t = 0) {} }
  public static class Time { public static float time, unscaledTime, realtimeSinceStartup, deltaTime = 1f / 30; public static int frameCount; }
  public static class Debug { public static void Log(object o) => Console.WriteLine(o); public static void LogWarning(object o) => Console.WriteLine(o); public static void LogError(object o) => Console.WriteLine(o); public static void Assert(bool b, string s = "") {} }
  public static class Resources { public static object Library; public static T Load<T>(string n) where T : class => (T)Library; }
  public static class Mathf {
    public const float PI = MathF.PI, Deg2Rad = PI / 180, Rad2Deg = 180 / PI, Infinity = float.PositiveInfinity, Epsilon = float.Epsilon;
    public static float Sin(float a) => MathF.Sin(a); public static float Cos(float a) => MathF.Cos(a); public static float Tan(float a) => MathF.Tan(a);
    public static float Atan2(float a, float b) => MathF.Atan2(a, b); public static float Acos(float a) => MathF.Acos(a); public static float Sqrt(float a) => MathF.Sqrt(a); public static float Pow(float a, float b) => MathF.Pow(a, b); public static float Exp(float a) => MathF.Exp(a);
    public static float Abs(float a) => MathF.Abs(a); public static int Abs(int a) => Math.Abs(a); public static float Min(float a, float b) => a < b ? a : b; public static float Max(float a, float b) => a > b ? a : b; public static int Min(int a, int b) => a < b ? a : b; public static int Max(int a, int b) => a > b ? a : b;
    public static float Floor(float a) => MathF.Floor(a); public static int FloorToInt(float a) => (int)MathF.Floor(a); public static int CeilToInt(float a) => (int)MathF.Ceiling(a); public static int RoundToInt(float a) => (int)MathF.Round(a);
    public static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v; public static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v; public static float Clamp01(float v) => Clamp(v, 0f, 1f);
    public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t); public static int NextPowerOfTwo(int v) { int p = 1; while (p < v) p <<= 1; return p; } public static float Sign(float a) => a >= 0 ? 1 : -1;
    public static float MoveTowards(float a, float b, float d) => Abs(b - a) <= d ? b : a + Sign(b - a) * d; public static float Repeat(float t, float l) => Clamp(t - Floor(t / l) * l, 0, l);
  }
  public struct Vector2 { public float x, y; public Vector2(float a, float b) { x = a; y = b; } public float magnitude => MathF.Sqrt(x * x + y * y); public static Vector2 zero => default; public static Vector2 operator -(Vector2 a, Vector2 b) => new Vector2(a.x - b.x, a.y - b.y); public static Vector2 operator +(Vector2 a, Vector2 b) => new Vector2(a.x + b.x, a.y + b.y); }
  public struct Vector2Int { public int x, y; public Vector2Int(int a, int b) { x = a; y = b; } }
  public struct Vector4 { public float x, y, z, w; public Vector4(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } public static Vector4 zero => default; }
  public struct Vector3 {
    public float x, y, z; public Vector3(float a, float b, float c) { x = a; y = b; z = c; }
    public static Vector3 zero => default; public static Vector3 one => new Vector3(1, 1, 1); public static Vector3 up => new Vector3(0, 1, 0); public static Vector3 forward => new Vector3(0, 0, 1); public static Vector3 back => new Vector3(0, 0, -1); public static Vector3 right => new Vector3(1, 0, 0); public static Vector3 left => new Vector3(-1, 0, 0);
    public float sqrMagnitude => x * x + y * y + z * z; public float magnitude => MathF.Sqrt(sqrMagnitude); public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } } public void Normalize() { this = normalized; }
    public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z); public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z); public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
    public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d); public static Vector3 operator *(float d, Vector3 a) => a * d; public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
    public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z; public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
    public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude; public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
    public static float Angle(Vector3 a, Vector3 b) { float d = MathF.Sqrt(a.sqrMagnitude * b.sqrMagnitude); return d < 1e-15f ? 0 : MathF.Acos(Mathf.Clamp(Dot(a, b) / d, -1f, 1f)) * Mathf.Rad2Deg; }
    public static float SignedAngle(Vector3 a, Vector3 b, Vector3 n) => Angle(a, b) * Mathf.Sign(Dot(n, Cross(a, b)));
    public override string ToString() => ToString("F2"); public string ToString(string f) => $"({x.ToString(f)}, {y.ToString(f)}, {z.ToString(f)})";
  }
  public struct Quaternion {
    public float x, y, z, w; public Quaternion(float a, float b, float c, float d) { x = a; y = b; z = c; w = d; } public static Quaternion identity => new Quaternion(0, 0, 0, 1);
    static Quaternion Axis(Vector3 n, float deg) { float h = deg * Mathf.Deg2Rad / 2, s = MathF.Sin(h); return new Quaternion(n.x * s, n.y * s, n.z * s, MathF.Cos(h)); }
    public static Quaternion Euler(float a, float b, float c) => Axis(Vector3.up, b) * Axis(Vector3.right, a) * Axis(Vector3.forward, c);
    public static Quaternion LookRotation(Vector3 f) { float yaw = MathF.Atan2(f.x, f.z) * Mathf.Rad2Deg, pitch = -MathF.Atan2(f.y, MathF.Sqrt(f.x * f.x + f.z * f.z)) * Mathf.Rad2Deg; return Euler(pitch, yaw, 0); }
    public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y, a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z, a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x, a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
    public static Vector3 operator *(Quaternion q, Vector3 v) { var u = new Vector3(q.x, q.y, q.z); var t = 2 * Vector3.Cross(u, v); return v + q.w * t + Vector3.Cross(u, t); }
  }
  public struct Rect { public float xMin, xMax, yMin, yMax; public Rect(float a, float b, float w, float h) { xMin = a; yMin = b; xMax = a + w; yMax = b + h; } }
  public struct RectInt { public int xMin, yMin, width, height; public RectInt(int a, int b, int w, int h) { xMin = a; yMin = b; width = w; height = h; } }
  public struct Bounds { public Vector3 center, size; public Bounds(Vector3 c, Vector3 s) { center = c; size = s; } }
  public struct Color { public float r, g, b, a; public Color(float x, float y, float z, float w = 1) { r = x; g = y; b = z; a = w; } public static Color grey => new Color(.5f, .5f, .5f); }
  public struct Color32 { public byte r, g, b, a; public Color32(byte x, byte y, byte z, byte w) { r = x; g = y; b = z; a = w; } }
  public static class ColorUtility { public static bool TryParseHtmlString(string s, out Color c) { c = Color.grey; return true; } }
  public enum TextureFormat { RGBA32, RGB24 }
  public class Texture2D : Object {
    int w, h; Color32[] px; public Texture2D(int a, int b, TextureFormat f, bool m) { w = a; h = b; } public void SetPixels32(Color32[] p) { px = p; } public void Apply() {}
    public byte[] EncodeToPNG() {
      var raw = new byte[(w * 3 + 1) * h]; int o = 0;
      for (int y = h - 1; y >= 0; y--) { raw[o++] = 0; for (int x = 0; x < w; x++) { var c = px[y * w + x]; raw[o++] = c.r; raw[o++] = c.g; raw[o++] = c.b; } }
      var z = new MemoryStream(); using (var d = new ZLibStream(z, CompressionLevel.Optimal, true)) d.Write(raw, 0, raw.Length);
      var f = new MemoryStream(); f.Write(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
      void Be(Stream s, uint v) { s.Write(new[] { (byte)(v >> 24), (byte)(v >> 16), (byte)(v >> 8), (byte)v }); }
      void Chunk(string t, byte[] data) { var b = new byte[data.Length + 4]; for (int i = 0; i < 4; i++) b[i] = (byte)t[i]; data.CopyTo(b, 4); uint c = 0xffffffff; foreach (var q in b) { c ^= q; for (int k = 0; k < 8; k++) c = (c & 1) != 0 ? 0xEDB88320 ^ (c >> 1) : c >> 1; } Be(f, (uint)data.Length); f.Write(b); Be(f, c ^ 0xffffffff); }
      var hd = new MemoryStream(); Be(hd, (uint)w); Be(hd, (uint)h); hd.Write(new byte[] { 8, 2, 0, 0, 0 });
      Chunk("IHDR", hd.ToArray()); Chunk("IDAT", z.ToArray()); Chunk("IEND", new byte[0]); return f.ToArray();
    }
  }
}
namespace HardGraft.Game.Traffic {
  using UnityEngine; using System.Collections.Generic; using System.Globalization;
  static class TrafficPreview { public static void Street(string p, TestTown t, ParkingPlan k, TrafficSim s, VehicleLibrary l, Vector3 a, Vector3 b) {} }
  static class Program {
    static void Main(string[] a) {
      CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
      var lib = new VehicleLibrary(); VehicleModel m = null;
      float F(string s) => float.Parse(s, CultureInfo.InvariantCulture);
      Vector3 V(string s) { var p = s.Trim('{', '}').Split(','); return new Vector3(F(p[0].Split(':')[1]), F(p[1].Split(':')[1]), F(p[2].Split(':')[1])); }
      foreach (var line in File.ReadAllLines(a[0])) {
        if (line.StartsWith("  - id: ")) { m = new VehicleModel { id = line.Substring(8).Trim() }; lib.models.Add(m); continue; }
        int c = line.IndexOf(": "); if (m == null || c < 0) continue; string k = line.Substring(0, c).Trim(), v = line.Substring(c + 2).Trim();
        switch (k) { case "name": m.name = v.Trim('\''); break; case "kind": m.kind = (VehicleKind)int.Parse(v); break; case "size": m.size = V(v); break; case "frontAxle": m.frontAxle = F(v); break; case "rearAxle": m.rearAxle = F(v); break; case "wheelRadius": m.wheelRadius = F(v); break; case "track": m.track = F(v); break; case "parked": m.parked = F(v); break; case "driving": m.driving = F(v); break; }
      }
      Resources.Library = lib;
      int runs = int.Parse(a[1]), collisions = 0, parked = 0, conflicts = 0, people = 0, sides = 0, waits = 0, stuck = 0; double km = 0, bend = 99, least = 999;
      var hours = new[] { 18, 14, 22 };
      for (uint s = 1; s <= runs; s++) {
        var w = System.Diagnostics.Stopwatch.StartNew(); int hour = hours[s % 3];
        var r = TrafficSoak.Run(s, 10, 44, hour, true, s == 1 && a.Length > 2 ? a[2] : null);
        Console.WriteLine($"--- seed {s}, {hour}:00, ran in {w.Elapsed.TotalSeconds:F1} s\n" + TrafficSoak.Report(r));
        collisions += r.collisions; parked += r.parkedHits; conflicts += r.conflicts; people += r.peopleHit; sides += r.walkedInto; waits += r.longWaits; stuck += r.taken; km += r.metres / 1000; bend = Math.Min(bend, r.closestAvenue); least = Math.Min(least, r.minCars);
      }
      bool bad = collisions + parked + conflicts + people > 0;
      Console.WriteLine($"{(bad ? "FAILED" : "PASSED")}: {runs} runs of 10 minutes, at least {least} cars, {km:F0} km: collisions {collisions}, parked cars touched {parked}, junction conflicts {conflicts}, people reached {people}\nalso: waits over a minute {waits}, removed as stuck {stuck}, walked into a car's side {sides}, closest pass on the distributor's bends {bend:F2} m");
      Environment.Exit(bad ? 1 : 0);
    }
  }
}
