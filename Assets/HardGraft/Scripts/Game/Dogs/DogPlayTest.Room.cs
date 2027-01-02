#if UNITY_EDITOR
using System.Linq;
using HardGraft.Sim;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace HardGraft.Game.Dogs
{
    /// <summary>
    /// Fighting and moving are looked at in a bare room: the game's own camera, light, fight and people, and a floor. No town, no
    /// traffic, no crowd, no screens, so a run holds a fraction of the memory and starts in seconds. Whatever needs the town still gets it.
    /// </summary>
    public sealed partial class DogPlayTest
    {
        const string ROOM = "Assets/HardGraft/People/Tests/FightRoom.unity";
        static readonly string[] IN_ROOM = { "strikes", "holds", "reacts", "poking", "flow", "getups", "moves", "strides", "bodily", "climb" };
        /// <summary>In the room, not the town: there's no area, no dogs and no screens.</summary>
        bool bare;

        /// <summary>The scene the next play starts in: the room if every part can be done there, the one that's open if not.</summary>
        static void Where(string parts)
        {
            bool room = parts.Split(',').All(p => IN_ROOM.Contains(p.Split(':', '/')[0]));
            EditorSceneManager.playModeStartScene = room ? AssetDatabase.LoadAssetAtPath<SceneAsset>(ROOM) : null;
        }

        void Room()
        {
            bare = true; ctx = new GameContext { world = FindAnyObjectByType<FightWorld>() };
            GameSession.NewGame(); Money.Wallet.S = Money.Wallet.Fresh();
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane); floor.name = "Floor"; floor.transform.localScale = Vector3.one * 40; Destroy(floor.GetComponent<Collider>());
            var paint = floor.GetComponent<MeshRenderer>().material; paint.color = new Color(0.36f, 0.37f, 0.38f); paint.SetFloat("_Smoothness", 0.15f);
            var you = ctx.world.SpawnPlayer(Vector3.zero, 0); GameSession.ApplyCharacter(you); GameSession.ApplyModifiers(you);
        }

        /// <summary>Somewhere to start a part from: the first street with nothing on it, or the middle of the room.</summary>
        void Fresh()
        {
            if (!bare) { Hud.Current.CloseAll(); D.NewGame(); ctx.areas.Arrive("t1d1", "", false); return; }
            foreach (var f in ctx.world.Sim.fighters.Where(x => x != P).ToList()) Out(f);
            P.grapple = null; P.vel = default; P.pos = P.prevPos = default; P.fwd = new V2(0, 1); P.SetState("idle"); P.vitals.Reset();
        }

        /// <summary>Gone from the world, with nothing dropped.</summary>
        void Out(Fighter f)
        {
            if (!bare) { ctx.areas.TakeOut(f); return; }
            if (f.grapple != null) Grapple.End(f, ctx.world.Sim.bus, "release");
            ctx.world.Sim.Remove(f); ctx.world.Tokens.Release(f); var a = ctx.world.Actors.FirstOrDefault(x => x.fighter == f); if (a == null) return;
            ctx.world.Actors.Remove(a); Destroy(a.ViewTransform.gameObject);
        }

        /// <summary>Which way's along the street, for the camera.</summary>
        float Along { get { if (bare) return 0; var a = ctx.areas.HereFrame.World(0, 0); var b = ctx.areas.HereFrame.World(10, 0); return Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg; } }
    }
}
#endif
