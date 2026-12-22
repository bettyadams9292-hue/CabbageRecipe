using System;
using System.Collections.Generic;
using UnityEngine;

namespace HardGraft.Game.Traffic
{
    public enum VehicleKind { Car, Van, Pickup, Bus }

    /// <summary>
    /// One vehicle ready to drive: body and wheel split apart from the library's one-piece model, levels of detail, the
    /// places of its axles, lamps and plates. Its origin is on the ground at its middle, bonnet to +Z. Made by VehicleBake.
    /// </summary>
    [Serializable]
    public sealed class VehicleModel
    {
        public string id, name;
        public VehicleKind kind;
        /// <summary>Bodywork in metres: x without the mirrors, y the height, z the length.</summary>
        public Vector3 size;
        public float frontAxle, rearAxle, wheelRadius;
        /// <summary>Middle of a wheel out from the centre line.</summary>
        public float track;
        public Vector3 head, tail;
        public Mesh[] body, wheel;
        public Material material;
        /// <summary>Takes a new colour (the texture's own paint could be told apart).</summary>
        public bool paintable;
        /// <summary>How common it is among cars parked and cars driving.</summary>
        public float parked = 1, driving = 1;
        public float Wheelbase => frontAxle - rearAxle;
    }

    /// <summary>The vehicles (Resources/VehicleLibrary), the colours they come in and the plates they wear.</summary>
    public sealed class VehicleLibrary : ScriptableObject
    {
        public List<VehicleModel> models = new List<VehicleModel>();
        public Material glow;

        static VehicleLibrary cached;
        public static VehicleLibrary Load() => cached != null ? cached : cached = Resources.Load<VehicleLibrary>("VehicleLibrary");

        /// <summary>
        /// Paint by share of cars on UK roads: black 20.3% and black + grey + blue 55.5% are SMMT Motorparc 2025; how
        /// the rest divides is our estimate. An older, north-eastern town: a little more silver, blue and red.
        /// </summary>
        static readonly (string hex, float share)[] Colours =
        {
            ("15171a", 14), ("1c1e24", 6.3f),                                   // blacks
            ("55595e", 10), ("3c4147", 6), ("73777a", 2.2f),                    // greys
            ("1d3a6e", 8), ("16264a", 5), ("3f6f9f", 4),                        // blues
            ("d6d7d4", 15), ("a3a7aa", 13),                                     // white, silver
            ("8c1518", 6), ("5a1016", 3),                                       // reds
            ("20402f", 2), ("7a8a74", 0.6f), ("b8a98a", 1.6f), ("c65a14", 0.9f), ("c9a51c", 0.6f), ("4a2a55", 0.8f), ("5b4532", 1),
        };

        public static Color Paint(uint h)
        {
            float total = 0;
            foreach (var c in Colours) total += c.share;
            float at = Rand(h, 1) * total;
            foreach (var c in Colours) if ((at -= c.share) <= 0) { ColorUtility.TryParseHtmlString("#" + c.hex, out var o); return o; }
            return Color.grey;
        }

        /// <summary>A vehicle by its share; <paramref name="driving"/> for traffic. Never a bus: those are asked for.</summary>
        public VehicleModel Pick(uint h, bool driving)
        {
            float total = 0;
            foreach (var m in models) if (m.kind != VehicleKind.Bus) total += driving ? m.driving : m.parked;
            float at = Rand(h, 2) * total;
            foreach (var m in models)
            {
                if (m.kind == VehicleKind.Bus) continue;
                if ((at -= driving ? m.driving : m.parked) <= 0) return m;
            }
            return models[0];
        }

        public VehicleModel Bus { get { foreach (var m in models) if (m.kind == VehicleKind.Bus) return m; return null; } }

        public static uint Hash(uint a, uint b)
        {
            uint h = a * 2654435761u ^ (b + 0x9e3779b9u) * 2246822519u;
            h ^= h >> 15; h *= 2246822507u; h ^= h >> 13; h *= 3266489909u;
            return h ^ (h >> 16);
        }
        /// <summary>0 to 1, always the same for the same two numbers.</summary>
        public static float Rand(uint h, uint salt) => (Hash(h, salt) & 0xffffff) / 16777216f;

        const string Letters = "ABCDEFGHJKLMNOPRSTUVWXYZ";
        /// <summary>
        /// A plate in today's style (two letters, two figures, three letters) that no car can have: one of the last three
        /// is always an I or a Q, which are never issued there. Figures say a year: 02-26 for spring, 52-75 for autumn.
        /// </summary>
        public static string PlateText(uint h)
        {
            var c = new char[7];
            c[0] = 'N';                                                          // the North
            c[1] = Letters[(int)(Hash(h, 11) % (uint)Letters.Length)];
            int year = 4 + (int)(20 * Mathf.Sqrt(Rand(h, 12)));                  // more newer cars than old ones
            if ((Hash(h, 13) & 1) == 0) year += 50;
            c[2] = (char)('0' + year / 10); c[3] = (char)('0' + year % 10);
            for (uint i = 0; i < 3; i++) c[4 + i] = Letters[(int)(Hash(h, 14 + i) % (uint)Letters.Length)];
            c[4 + Hash(h, 17) % 3] = (Hash(h, 18) & 1) == 0 ? 'Q' : 'I';
            return new string(c);
        }

        public const string Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        static float Code(char c) { int i = Characters.IndexOf(c); return i < 0 ? 36 : i; }
        /// <summary>A plate as the shader wants it (w: how dirty the car is).</summary>
        public static Vector4 Pack(string p, float dirt) => new Vector4(
            Code(p[0]) * 40 + Code(p[1]), Code(p[2]) * 40 + Code(p[3]), (Code(p[4]) * 40 + Code(p[5])) * 40 + Code(p[6]), dirt);
    }
}
