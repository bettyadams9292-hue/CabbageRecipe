using System.Collections.Generic;
using HardGraft.Game;
using HardGraft.Game.Look;
using HardGraft.Game.Money;
using HardGraft.Game.People.Body;
using UMA;
using UnityEngine;

namespace HardGraft.People
{
    /// <summary>Dresses the player's rig in a UMA body wearing their saved look, and does it again when the look changes.</summary>
    public sealed class UmaPeople : MonoBehaviour
    {
        /// <summary>Off: everyone goes back to the old bodies.</summary>
        public static bool On = true;
        public static UmaPeople Current { get; private set; }
        public UmaBody Player { get; private set; }
        FightWorld world;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        static void Begin()
        {
            if (!On || !PeopleBridge.Ready) return;
            PeopleBridge.NewStage = UmaStage.Create;
            PeopleBridge.Body = rig => Current != null && Current.Player != null && Current.Player.rig == rig && Current.Player.Ready ? Current.Player.Bones : null;
            var go = new GameObject("People"); DontDestroyOnLoad(go); Current = go.AddComponent<UmaPeople>();
            Wallet.LookChanged += Current.Changed; MuscleSystem.Changed += Current.Changed;
        }
        void OnDestroy() { Wallet.LookChanged -= Changed; MuscleSystem.Changed -= Changed; if (Current == this) Current = null; }
        void Changed() { if (Player == null) return; var a = PeopleBridge.Mine(); Player.grown = Grown(a); Player.Wear(a); }
        static Dictionary<string, float> Grown(Appearance a) => MuscleSystem.Current != null ? UmaMuscles.Grown(MuscleSystem.Current.Mine, a.muscle) : null;

        void Update()
        {
            if (world == null) { world = FindAnyObjectByType<FightWorld>(); if (world == null) return; }
            if (world.Player == null || (Player != null && Player.rig != null && Player.rig.fighter == world.Player)) return;
            foreach (var a in world.Actors)
                if (a.fighter == world.Player && a.human != null)
                {
                    if (Player != null) Destroy(Player.gameObject);
                    var look = PeopleBridge.Mine(); Player = UmaBody.Create(a.human, look, Grown(look));
                }
        }
    }
}
