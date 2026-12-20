using System.Linq;
using HardGraft.Sim;
using UnityEngine;
using UnityEngine.InputSystem;

namespace HardGraft.Game
{
    /// <summary>
    /// The vertical slice's one encounter: the web game's first street fight ("lads", world/levels.ts): walk up to the
    /// estate lads and the street locks; one lad to learn on, then two; reward £30 and 80 XP. The 2.5D lock
    /// (x 10 to 34) becomes a ring of the same width round the spot.
    /// </summary>
    public sealed class SliceDirector : MonoBehaviour
    {
        public FightWorld world;
        public Hud hud;
        public Transform playerStart;
        public Transform fightSpot;
        public float triggerRadius = 9f;
        public float lockRadius = 12f;

        static readonly string[][] Waves = { new[] { "thug" }, new[] { "hothead", "thug" } };

        int wave = -1;
        bool cleared;

        void Start()
        {
            world.SpawnPlayer(playerStart.position, playerStart.eulerAngles.y);
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
            hud.Banner("GET PAST THE ESTATE LADS");
        }

        void SpawnWave(int i)
        {
            wave = i;
            var c = fightSpot.position;
            var names = Waves[i];
            for (int k = 0; k < names.Length; k++)
            {
                float ang = (k - (names.Length - 1) / 2f) * 0.9f;
                var toPlayer = (GameData.ToUnity(world.Player.pos) - c);
                toPlayer.y = 0;
                var baseDir = toPlayer.sqrMagnitude > 0.01f ? toPlayer.normalized : fightSpot.forward;
                var dir = Quaternion.Euler(0, ang * Mathf.Rad2Deg, 0) * -baseDir;
                var at = c + dir * 2.5f;
                world.SpawnEnemy(names[k], at, Quaternion.LookRotation(-dir).eulerAngles.y);
            }
            hud.Banner(i == 0 ? "ONE LAD TO LEARN ON" : "HERE COME HIS MATES");
        }

        void Update()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            if (kb != null && kb.escapeKey.wasPressedThisFrame) { Cursor.lockState = CursorLockMode.None; Cursor.visible = true; }
            if (mouse != null && mouse.leftButton.wasPressedThisFrame && Cursor.lockState != CursorLockMode.Locked) { Cursor.lockState = CursorLockMode.Locked; Cursor.visible = false; }
            if (kb != null && kb.rKey.wasPressedThisFrame) ResetSlice();
            UpdateEncounter();
        }

        /// <summary>Start the fight when you walk up, bring on the next wave, and clear the street when they're all down.</summary>
        public void UpdateEncounter()
        {
            var p = world.Player;
            if (p == null) return;
            var pos = GameData.ToUnity(p.pos);

            if (wave < 0 && !cleared && Vector3.Distance(new Vector3(pos.x, 0, pos.z), new Vector3(fightSpot.position.x, 0, fightSpot.position.z)) < triggerRadius)
            {
                world.Arena.lockCentre = fightSpot.position;
                world.Arena.lockRadius = lockRadius;
                SpawnWave(0);
            }
            if (wave >= 0 && !cleared)
            {
                bool allDown = world.Actors.Where(a => a.brain != null).All(a => a.fighter.IsKO);
                if (allDown)
                {
                    if (wave + 1 < Waves.Length) SpawnWave(wave + 1);
                    else
                    {
                        cleared = true;
                        world.Arena.lockRadius = 0;
                        hud.Banner("STREET CLEARED  ·  +£30  ·  +80 XP");
                    }
                }
            }
        }

        void ResetSlice()
        {
            foreach (var a in world.Actors.Where(a => a.brain != null).ToList())
            {
                world.Sim.Remove(a.fighter);
                world.Tokens.Release(a.fighter);
                Destroy(a.ViewTransform.gameObject);
                world.Actors.Remove(a);
            }
            world.Player.Respawn();
            world.Arena.lockRadius = 0;
            wave = -1;
            cleared = false;
            hud.Banner("GET PAST THE ESTATE LADS");
        }
    }
}
