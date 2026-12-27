using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using HardGraft.Game.Money;
using Newtonsoft.Json;
using Newtonsoft.Json.Converters;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Vehicles
{
    /// <summary>Where a part goes. The model's fixing point has the same name on every vehicle ("Socket Spoiler").</summary>
    public enum ModSlot { Wheels, Exhaust, Suspension, FrontBumper, RearBumper, Splitter, Skirts, Diffuser, Spoiler, Bonnet, Grille, Mirrors, Roof, Lights, PlateHolder, Seats, SteeringWheel, GearSelector, DashTrim, Performance }

    public enum PaintFinish { Gloss, Metallic, Satin, Matte, Pearl, ColourShift, Carbon, Chrome }

    /// <summary>One paint: its colour, its finish and, for pearl and colour-shift, the colour it turns towards.</summary>
    public sealed class Paint
    {
        public string hex = "#1E3A5C";
        [JsonConverter(typeof(StringEnumConverter))] public PaintFinish finish = PaintFinish.Metallic;
        public string shift;

        static readonly Regex Hex = new Regex("^#[0-9A-Fa-f]{6}$");
        public bool Valid => hex != null && Hex.IsMatch(hex) && (shift == null || Hex.IsMatch(shift));
        public Color Colour => ColorUtility.TryParseHtmlString(hex, out var c) ? c : Color.grey;
        public Color ShiftColour => shift != null && ColorUtility.TryParseHtmlString(shift, out var c) ? c : Colour;
    }

    /// <summary>A part you can buy. One asset may fit several vehicles; it fits none that it doesn't name.</summary>
    [CreateAssetMenu(menuName = "Hard Graft/Vehicle modification")]
    public sealed class VehicleModification : ScriptableObject
    {
        public string id, displayName;
        [TextArea] public string description;
        public int price;
        public ModSlot slot;
        [Tooltip("Vehicle ids this fits")] public List<string> fits = new List<string>();
        [Tooltip("What's put at the fixing point")] public GameObject prefab;
        [Tooltip("Parts of the standard car taken off while this is on")] public List<string> replaces = new List<string>();
        [Header("Wheels")] public int diameter = 17;
        public float width = 0.193f, tyreWidth = 0.215f, offset = 0.05f;
        [Header("Suspension: metres down from standard, and how far a coilover can be wound")] public float drop;
        public float dropMin, dropMax;
        [Header("Exhaust and engine")] public string soundProfile;
        public float power, grip, braking;
    }

    /// <summary>A vehicle: what it's made of, what can be painted and what fits it.</summary>
    [CreateAssetMenu(menuName = "Hard Graft/Vehicle definition")]
    public sealed class VehicleDefinition : ScriptableObject
    {
        public string id, displayName, category;
        public int price;
        public GameObject prefab;
        /// <summary>Fixed fleet (buses, police): never customised.</summary>
        public bool fixedLivery;
        [Tooltip("Zones that take paint: body, roof, bonnet, mirrors, spoiler, callipers, wheels")] public List<string> paintZones = new List<string> { "body" };
        public List<VehicleModification> modifications = new List<VehicleModification>();
        [Header("What keeps the tyres out of the arches (metres)")] public float archRadius = 0.354f;
        public float tyreRadius = 0.322f, archClearance = 0.012f, maxSpacer = 0.02f, maxRaise = 0.04f, maxCamber = 4f;
        public string defaultSound = "standard";

        public bool Fits(VehicleModification m) => m != null && !fixedLivery && modifications.Contains(m) && m.fits.Contains(id);
        public VehicleModification Find(string modId) => modifications.FirstOrDefault(m => m != null && m.id == modId);
    }

    /// <summary>One owned car as it stands: everything needed to build it again. Plain data, saved as JSON.</summary>
    public sealed class VehicleConfiguration
    {
        public string uid, vehicle;
        /// <summary>Paint by zone. A zone that isn't here wears the body's.</summary>
        public Dictionary<string, Paint> paint = new Dictionary<string, Paint> { ["body"] = new Paint() };
        /// <summary>What's fitted, by slot. A slot that isn't here is standard.</summary>
        public Dictionary<ModSlot, string> mods = new Dictionary<ModSlot, string>();
        /// <summary>Body down from standard (minus: up), spacers a side, in metres; camber in degrees, tops of the wheels in.</summary>
        public float drop, spacer, camber;
        public string plate = "";

        public VehicleConfiguration Copy() => JObject.FromObject(this).ToObject<VehicleConfiguration>(Reader);
        public bool Same(VehicleConfiguration o) => o != null && JToken.DeepEquals(JObject.FromObject(this), JObject.FromObject(o));
        // Replace: a saved dictionary takes the place of the default one, never adds to it.
        public static readonly JsonSerializer Reader = JsonSerializer.Create(new JsonSerializerSettings { ObjectCreationHandling = ObjectCreationHandling.Replace, MissingMemberHandling = MissingMemberHandling.Ignore });
        public Paint PaintFor(string zone) => paint.TryGetValue(zone, out var p) || paint.TryGetValue("body", out p) ? p : new Paint();
    }

    /// <summary>
    /// Registrations you choose. The game's own plates always hold an I or a Q where none is ever issued, so they can't be
    /// a real car's; a chosen one is a show plate in a made-up town. The shader draws the characters from the text.
    /// </summary>
    public static class PlateRules
    {
        public const int Min = 2, Max = 7;
        public static string Clean(string t) => new string((t ?? "").ToUpperInvariant().Where(c => c >= 'A' && c <= 'Z' || c >= '0' && c <= '9').ToArray());
        /// <summary>Null if it will do, or what's wrong with it in words for the player.</summary>
        public static string Problem(string t)
        {
            var c = Clean(t);
            if (c.Length < Min) return $"At least {Min} letters or numbers.";
            if (c.Length > Max) return $"No more than {Max} letters and numbers.";
            return c.Any(char.IsLetter) ? null : "It needs a letter in it.";
        }
        /// <summary>Spaced as it's worn: two letters and two numbers, then three letters.</summary>
        public static string Spaced(string t) { var c = Clean(t); return Regex.IsMatch(c, "^[A-Z]{2}[0-9]{2}[A-Z]{3}$") ? c.Substring(0, 4) + " " + c.Substring(4) : c; }
        /// <summary>Seven places for the shader, a short one in the middle.</summary>
        public static string Padded(string t) { var c = Clean(t); return c.PadLeft((Max + c.Length + 1) / 2).PadRight(Max); }
    }

    /// <summary>
    /// A car in the garage being changed. Every change is tried on a copy (<see cref="Preview"/>); nothing is spent or
    /// kept until <see cref="Buy"/>, and <see cref="Revert"/> puts it all back.
    /// </summary>
    public sealed class ModSession
    {
        public readonly VehicleDefinition car;
        readonly VehicleConfiguration owned;
        public VehicleConfiguration Preview { get; private set; }
        /// <summary>The look has changed: whoever draws the car builds it again.</summary>
        public event Action Changed;
        public const int RespraySmall = 120, ResprayFull = 450, PlateCost = 90, SetupCost = 60;

        public ModSession(VehicleDefinition car, VehicleConfiguration owned) { this.car = car; this.owned = owned; Preview = owned.Copy(); }

        PurchaseResult Done() { Changed?.Invoke(); return PurchaseResult.Ok; }

        public PurchaseResult Fit(VehicleModification m)
        {
            if (!car.Fits(m)) return PurchaseResult.No("That doesn't fit this car.");
            Preview.mods[m.slot] = m.id;
            if (m.slot == ModSlot.Suspension) Preview.drop = m.drop;
            Preview.drop = Mathf.Clamp(Preview.drop, -car.maxRaise, LowestDrop());
            return Done();
        }
        public PurchaseResult Remove(ModSlot slot) { Preview.mods.Remove(slot); if (slot == ModSlot.Suspension) Preview.drop = Preview.spacer = Preview.camber = 0; return Done(); }

        public PurchaseResult Respray(string zone, Paint p)
        {
            if (car.fixedLivery || !car.paintZones.Contains(zone)) return PurchaseResult.No("That part isn't painted.");
            if (p == null || !p.Valid) return PurchaseResult.No("That isn't a colour.");
            Preview.paint[zone] = p; return Done();
        }

        public PurchaseResult Plate(string text)
        {
            var wrong = PlateRules.Problem(text);
            if (wrong != null) return PurchaseResult.No(wrong);
            Preview.plate = PlateRules.Clean(text); return Done();
        }

        /// <summary>The furthest it goes down before a tyre meets its arch.</summary>
        public float LowestDrop() => Mathf.Max(0, car.archRadius - car.tyreRadius - car.archClearance) + 0.03f;   // the last 30 mm goes up inside the arch
        /// <summary>Ride height, spacers and camber, within what the fitted springs and the arches allow.</summary>
        public PurchaseResult Stance(float drop, float spacer, float camber)
        {
            var s = Preview.mods.TryGetValue(ModSlot.Suspension, out var id) ? car.Find(id) : null;
            if (s == null || s.dropMax <= s.dropMin) return PurchaseResult.No("You need coilovers to adjust that.");
            Preview.drop = Mathf.Clamp(drop, Mathf.Max(s.dropMin, -car.maxRaise), Mathf.Min(s.dropMax, LowestDrop()));
            Preview.spacer = Mathf.Clamp(spacer, 0, car.maxSpacer); Preview.camber = Mathf.Clamp(camber, 0, car.maxCamber);
            return Done();
        }

        /// <summary>What the changes come to. Parts already on the car, and going back to standard, cost nothing.</summary>
        public int Price()
        {
            int n = 0;
            foreach (var kv in Preview.mods) if (!owned.mods.TryGetValue(kv.Key, out var had) || had != kv.Value) n += car.Find(kv.Value)?.price ?? 0;
            foreach (var kv in Preview.paint) if (!owned.paint.TryGetValue(kv.Key, out var was) || !JToken.DeepEquals(JObject.FromObject(was), JObject.FromObject(kv.Value))) n += kv.Key == "body" ? ResprayFull : RespraySmall;
            if (Preview.plate != owned.plate) n += PlateCost;
            bool sprung = Preview.mods.TryGetValue(ModSlot.Suspension, out var a) && owned.mods.TryGetValue(ModSlot.Suspension, out var b) && a == b;
            if (sprung && (!Mathf.Approximately(Preview.drop, owned.drop) || !Mathf.Approximately(Preview.spacer, owned.spacer) || !Mathf.Approximately(Preview.camber, owned.camber))) n += SetupCost;
            return n;
        }

        public void Revert() { Preview = owned.Copy(); Changed?.Invoke(); }

        public PurchaseResult Buy()
        {
            if (Preview.Same(owned)) return PurchaseResult.No("Nothing's changed.");
            int n = Price();
            if (n > 0 && !Wallet.Pay(n)) return PurchaseResult.No($"You need {MoneyData.Gbp(n)}. {Wallet.PAY_ORDER}");
            var p = Preview.Copy();
            owned.paint = p.paint; owned.mods = p.mods; owned.drop = p.drop; owned.spacer = p.spacer; owned.camber = p.camber; owned.plate = p.plate;
            return Done();
        }
    }

    /// <summary>The cars you own, each with its own configuration, kept in the save under "garage".</summary>
    public sealed class GarageSystem : GameSystem
    {
        public sealed class State { public List<VehicleConfiguration> cars = new List<VehicleConfiguration>(); public string current; public int made; }
        public State S { get; private set; } = new State();

        public override string SaveKey => "garage";
        public override JToken Save() => S.cars.Count == 0 && S.made == 0 ? null : JObject.FromObject(S);
        public override void Load(JToken saved)
        {
            S = saved?.ToObject<State>(VehicleConfiguration.Reader) ?? new State();
            S.cars.RemoveAll(c => c == null || string.IsNullOrEmpty(c.uid) || string.IsNullOrEmpty(c.vehicle));
        }
        public override void NewGame() => S = new State();

        public VehicleConfiguration Get(string uid) => S.cars.FirstOrDefault(c => c.uid == uid);
        public VehicleConfiguration Add(VehicleDefinition car, Paint paint, string plate)
        {
            var c = new VehicleConfiguration { uid = "car" + ++S.made, vehicle = car.id, plate = PlateRules.Clean(plate) };
            if (paint != null && paint.Valid) c.paint["body"] = paint;
            S.cars.Add(c); S.current = S.current ?? c.uid; return c;
        }
        /// <summary>Into the garage with it: null for a car that isn't yours or can't be changed.</summary>
        public ModSession Open(string uid, VehicleDefinition car) { var c = Get(uid); return c == null || car == null || car.fixedLivery || car.id != c.vehicle ? null : new ModSession(car, c); }
    }
}
