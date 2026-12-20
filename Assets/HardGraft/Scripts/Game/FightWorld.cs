using System.Collections.Generic;
using HardGraft.Sim;
using UnityEngine;

namespace HardGraft.Game
{
    /// <summary>
    /// Runs the simulation at the web game's fixed 60 Hz (accumulated from real time, so fights play the same at any
    /// frame rate), feeds it the player's input and each enemy's brain, and draws the fighters between steps.
    /// </summary>
    public sealed class FightWorld : MonoBehaviour
    {
        public sealed class Actor
        {
            public Fighter fighter;
            public FighterAI brain;
            public FighterView view;
            public Archetype archetype;
            public string say;
            public float sayUntil;
        }

        public LayerMask solid = 1;   // Default layer: walls, bins, cars
        public LayerMask ground = 0;  // Road and pavement surfaces (none: flat at y = 0)
        public CameraRig cameraRig;
        public uint seed = 12345;

        public Simulation Sim { get; private set; }
        public Fighter Player { get; private set; }
        public readonly List<Actor> Actors = new List<Actor>();
        public PhysicsArena Arena { get; private set; }
        public AttackTokens Tokens { get; private set; }
        public System.Action<SimEvent> OnEvent;

        readonly PlayerInput input = new PlayerInput();
        readonly Dictionary<int, CommandFrame> commands = new Dictionary<int, CommandFrame>();
        float acc;
        int nextId = 1;

        void Awake()
        {
            _ = GameData.Combat;
            Arena = new PhysicsArena(solid);
            Sim = new Simulation(Arena, seed);
            Tokens = new AttackTokens();
            Sim.bus.Any += e => OnEvent?.Invoke(e);
        }

        public Fighter SpawnPlayer(Vector3 at, float yawDeg, string style = "street")
        {
            var data = GameData.Combat;
            var f = new Fighter(new FighterConfig
            {
                id = nextId++, name = "You", team = "player",
                attributes = Attributes.All(6), level = 2,
                style = data.Style(style),
                x = at.x, z = at.z, yaw = yawDeg * Mathf.Deg2Rad,
                // The story-mode player gets a moment's grace after a hold, as in the web game.
                grabProtectFrames = 90,
            });
            Sim.Add(f);
            Player = f;
            var view = FighterView.Create(f, new Color(0.12f, 0.2f, 0.42f), new Color(0.15f, 0.15f, 0.17f));
            Actors.Add(new Actor { fighter = f, view = view });
            if (cameraRig != null)
            {
                cameraRig.follow = view.transform;
                cameraRig.yaw = yawDeg;
            }
            return f;
        }

        public Fighter SpawnEnemy(string archetypeId, Vector3 at, float yawDeg)
        {
            var data = GameData.Combat;
            var a = data.Archetypes[archetypeId];
            var f = new Fighter(new FighterConfig
            {
                id = nextId++, name = a.name, team = "enemy",
                attributes = a.attributes, level = a.level,
                style = data.Style(a.style),
                secondaryStyle = a.secondaryStyle != null ? data.Style(a.secondaryStyle) : null,
                weapon = a.weapon,
                x = at.x, z = at.z, yaw = yawDeg * Mathf.Deg2Rad,
            });
            Sim.Add(f);
            var brain = new FighterAI(f, a, Sim.rng, Tokens, Arena);
            var rnd = new System.Random(f.id * 7919);
            var top = Color.HSVToRGB((float)rnd.NextDouble(), 0.55f, 0.35f + 0.3f * (float)rnd.NextDouble());
            var view = FighterView.Create(f, top, new Color(0.2f, 0.22f, 0.3f));
            var actor = new Actor { fighter = f, brain = brain, view = view, archetype = a };
            brain.onSay = (text, kind) => { actor.say = text; actor.sayUntil = Time.time + 2.2f; };
            Actors.Add(actor);
            return f;
        }

        void Update()
        {
            // A script recompile in play mode wipes the sim (it isn't serialised): stay still until play restarts.
            if (Sim == null) return;
            input.Poll();
            if (cameraRig != null) cameraRig.Look(input.LookX, input.LookY);

            acc = Mathf.Min(acc + Time.deltaTime, 0.25f);
            while (acc >= K.DT)
            {
                commands.Clear();
                foreach (var a in Actors)
                {
                    if (a.brain != null) commands[a.fighter.id] = a.brain.Think(Sim.frame + 1);
                    else if (a.fighter == Player) commands[a.fighter.id] = input.Consume(cameraRig != null ? cameraRig.yaw : 0);
                }
                Sim.Step(commands);
                acc -= K.DT;
            }

            float alpha = acc / K.DT;
            foreach (var a in Actors) a.view.Render(alpha, GroundAt(a.view.transform.position), Time.deltaTime);
        }

        /// <summary>The ground under a point (the sim's heights are above it). Only the ground layers count, so a bin or a car never lifts anyone.</summary>
        float GroundAt(Vector3 p)
        {
            if (ground == 0) return 0;
            var from = new Vector3(p.x, 50f, p.z);
            return Physics.Raycast(from, Vector3.down, out var hit, 100f, ground, QueryTriggerInteraction.Ignore) ? hit.point.y : 0;
        }
    }
}
