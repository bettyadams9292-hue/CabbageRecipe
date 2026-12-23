using System;
using System.Collections.Generic;
using UnityEngine;

// The contracts between departments (Docs/ARCHITECTURE.md). Owned by the Project Director: ask before changing.
// Everything here is world space: metres, Y up, +Z north, +X east. Pavement surface y = 0, carriageway y = -0.12.
namespace HardGraft.Game.World
{
    public enum RoadClass { Main, Avenue, Residential, Close, Service, BackLane, Shopping, Footpath }
    public enum JunctionKind { End, TurningHead, Bend, Tee, Cross, MiniRoundabout, Roundabout, Merge }
    public enum Priority { None, GiveWay, Stop, Signals }
    [Flags] public enum KerbUse { None = 0, Parking = 1, DoubleYellow = 2, SingleYellow = 4, BusStop = 8, DroppedKerb = 16, Loading = 32 }

    /// <summary>Where roads meet or finish. Every road end is a node; an End that isn't on purpose fails validation.</summary>
    public sealed class RoadNode
    {
        public int id;
        public Vector3 at;
        public JunctionKind kind;
        /// <summary>Roads meeting here, clockwise from north.</summary>
        public List<int> roads = new List<int>();
        /// <summary>The junction's carriageway outline, kerb line to kerb line, rounded corners included.</summary>
        public Vector3[] outline;
        /// <summary>Why a dead end is there ("close", "gate", "level edge"); empty is a mistake.</summary>
        public string reason;
    }

    /// <summary>One road between two nodes.</summary>
    public sealed class RoadEdge
    {
        public int id, from, to;
        public string name, zone;
        public RoadClass cls;
        /// <summary>Centre line, from -> to, evenly stepped, trimmed to the junction mouths.</summary>
        public Vector3[] centre;
        /// <summary>Kerb to kerb; pavement widths left and right of from -> to (0: none).</summary>
        public float width, paveL, paveR;
        public float speedMph = 30;
        /// <summary>Cars only go from -> to.</summary>
        public bool oneWay;
        public bool cars = true, people = true;
        /// <summary>How cars give way arriving at each end.</summary>
        public Priority atFrom, atTo;
        public List<KerbRun> kerbs = new List<KerbRun>();
        /// <summary>The game's own street laid along it (level id), or null.</summary>
        public string street;
    }

    /// <summary>What a stretch of kerb is for, by distance along the centre line.</summary>
    public sealed class KerbRun { public bool left; public float a, b; public KerbUse use; }

    /// <summary>A lane cars follow, on the left of the road, ready to drive: also the turns through junctions.</summary>
    public sealed class Lane
    {
        public int id, road = -1, node = -1;
        public Vector3[] path;
        public int[] next;
        public float speed;
        /// <summary>Turns: the lanes that have priority over this one.</summary>
        public int[] yieldTo;
    }

    /// <summary>A walkable line along the middle of a pavement, path or crossing; ends join at shared WalkNodes.</summary>
    public sealed class WalkEdge { public int id, a, b, road = -1; public Vector3[] path; public float width; public bool crossing, zebra; }
    public sealed class WalkNode { public int id; public Vector3 at; public List<int> edges = new List<int>(); }

    /// <summary>When a neighbourhood was built. It decides its streets, plots, building lines and houses.</summary>
    public enum Era { Historic, Victorian, Edwardian, Interwar, PostWar, LateTwentieth, Contemporary }
    public enum Frontage { OnPavement, Forecourt, WalledGarden, OpenGarden, Driveway, Shopfront, Yard }

    public enum PlotUse { Terrace, Semi, Detached, Flats, Tower, Shops, Pub, Retail, Industrial, Civic, School, Church, Garage, Open }

    /// <summary>A piece of land with a road frontage, for exactly one building (or terrace house) and its gardens.</summary>
    public sealed class Plot
    {
        public int id, road;
        public string zone;
        public PlotUse use;
        /// <summary>Middle of the front boundary (back of pavement), and the way the house faces (to the road).</summary>
        public Vector3 front, facing;
        public float width, depth, setback;
        /// <summary>Plots of one row share a terrace id: one style, joined party walls. -1 stands alone.</summary>
        public int row = -1, index;
        public bool corner, driveway, backLane;
        /// <summary>
        /// Which side the drive is on, seen from the house looking out: -1 left, +1 right, 0 none. The town plan says:
        /// semis on their outer sides, away from the shared wall; corner plots away from the junction.
        /// </summary>
        public int driveSide;
        /// <summary>Real addresses: odd one side, even the other.</summary>
        public int number;
        public int seed;
        public Era era;
        public Frontage frontage;
        /// <summary>The plot's own boundary, front left first, clockwise from above. Plots never overlap.</summary>
        public Vector3[] outline;
        /// <summary>The block it was cut from, and its neighbourhood's profile.</summary>
        public int block = -1;
        public string profile;
    }

    /// <summary>Land enclosed by streets, lanes or a boundary, cut into plots.</summary>
    public sealed class UrbanBlock { public int id; public string zone; public Vector3[] outline; public int[] roads, plots; }

    /// <summary>
    /// How one kind of neighbourhood is built (Resources/World/neighbourhoods.json; the user's Agent 2 directive, 8 and 13).
    /// Ranges are (least, most) in metres; mixes are building kinds with weights.
    /// </summary>
    public sealed class NeighbourhoodProfile
    {
        public string id, name, typology, streetPattern, parking, rearGarden;
        public Era era;
        public float dwellingsPerHectare, carriageway, footway, greenShare;
        public Vector2 plotWidth, plotDepth, setback, height, blockLength, blockDepth;
        public Frontage[] frontages;
        public bool backLanes;
        public Dictionary<string, float> dominant = new Dictionary<string, float>(), secondary = new Dictionary<string, float>(), occasional = new Dictionary<string, float>();
        public string[] materials, roofs;
        /// <summary>Profiles that may meet this one directly; any others need a street, green or railway between.</summary>
        public string[] neighbours;
    }

    /// <summary>The planning layers behind the map, for buildings, validation and overlays.</summary>
    public interface ITownFabric
    {
        IReadOnlyList<UrbanBlock> Blocks { get; }
        IReadOnlyDictionary<string, NeighbourhoodProfile> Profiles { get; }
    }

    /// <summary>A green, park, square, car park, pitch, river bank: land that's open on purpose.</summary>
    public sealed class OpenLand { public int id; public string name, zone, kind; public Vector3[] outline; }

    /// <summary>A district you can tell you're in.</summary>
    public sealed class Zone { public string id, name, character; public Vector3[] outline; public List<(Vector3 at, Vector3 facing)> waysIn = new List<(Vector3, Vector3)>(); }

    /// <summary>
    /// The town as data, made by Agent 2 before anything is drawn and never changed after. Everyone else only reads.
    /// </summary>
    public interface ITownMap
    {
        /// <summary>Goes up when the plan's data changes; part of the seed for anything generated from it.</summary>
        int Version { get; }
        IReadOnlyList<RoadNode> Nodes { get; }
        IReadOnlyList<RoadEdge> Roads { get; }
        IReadOnlyList<Lane> Lanes { get; }
        IReadOnlyList<WalkNode> WalkNodes { get; }
        IReadOnlyList<WalkEdge> Walks { get; }
        IReadOnlyList<Plot> Plots { get; }
        IReadOnlyList<OpenLand> Open { get; }
        IReadOnlyList<Zone> Zones { get; }
        Zone ZoneAt(Vector3 p);
        /// <summary>Nearest road and how far along and to the side (+ right) the point is.</summary>
        bool NearestRoad(Vector3 p, float within, out RoadEdge road, out float along, out float side);
        /// <summary>A point in one of the game's streets (its own x, z) in the world: BrackWorld.StreetPoint.</summary>
        bool StreetPoint(string level, float x, float z, out Vector3 at, out Quaternion facingEast);
    }

    /// <summary>Set once the map is ready; Changed fires then (and again if an editor tool rebuilds it).</summary>
    public static class Town
    {
        public static ITownMap Map { get; private set; }
        public static event Action Changed;
        public static void Set(ITownMap map) { Map = map; Changed?.Invoke(); }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Reset() { Map = null; Changed = null; }
    }

    /// <summary>
    /// Something that fills the world in square cells round the player (buildings, streetscape, parked cars). Agent 8's
    /// streamer calls these, a little each frame; a cell must come out the same every time from the map and its seed.
    /// </summary>
    public interface IWorldLayer
    {
        string Name { get; }
        /// <summary>Lower first: ground 0, buildings 10, streetscape 20, parked cars 30.</summary>
        int Order { get; }
        /// <summary>How far away its cells are wanted.</summary>
        float Radius { get; }
        /// <summary>Build a cell under parent, yielding between small pieces of work.</summary>
        System.Collections.IEnumerator Build(RectInt cell, Bounds area, Transform parent);
        void Unload(RectInt cell);
    }

    /// <summary>
    /// Who is where on the road and pavement, so cars and people see each other without knowing each other's code.
    /// People, cars and the player write themselves in every step; traffic and pedestrians read.
    /// </summary>
    public enum MoverKind { Player, Person, Car }
    public struct Mover { public int id; public MoverKind kind; public Vector3 at, velocity; public float radius, length; }
    public interface IMoverField
    {
        void Report(in Mover m);
        void Remove(int id);
        /// <summary>Fills results with movers within radius; returns how many. Allocates nothing.</summary>
        int Near(Vector3 at, float radius, Mover[] results);
    }
    public static class Movers { public static IMoverField Field { get; set; } }
}
