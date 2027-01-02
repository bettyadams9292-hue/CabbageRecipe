using System;
using HardGraft.Game.Areas;
using HardGraft.Game.Money;
using HardGraft.Sim;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace HardGraft.Game.Look
{
    /// <summary>
    /// What the game asks of whatever builds its people (Assets/HardGraft/People, on UMA), without knowing what that is:
    /// a picture of someone for the creator. Nothing set, and the game carries on with the old bodies.
    /// </summary>
    public static class PeopleBridge
    {
        /// <summary>A person stood in a studio, drawn to a picture.</summary>
        public interface IStage
        {
            Texture Picture { get; }
            /// <summary>Being put together: the picture's still the last one, or empty.</summary>
            bool Busy { get; }
            void Size(int width, int height);
            void Show(Appearance a);
            /// <summary>full, upper, face or feet.</summary>
            void Frame(string part);
            void Turn(float degrees);
            /// <summary>Turned to here: 0 facing you, 90 side on, 180 from behind.</summary>
            void Facing(float degrees);
            /// <summary>studio, street or daylight.</summary>
            void Light(string kind);
            void Zoom(float by);
            void End();
        }
        public static Func<IStage> NewStage;
        /// <summary>The body worn over a rig, by bone name; null while it's being put together or if there isn't one.</summary>
        public static Func<HumanRigView, System.Collections.Generic.IDictionary<string, Transform>> Body;
        /// <summary>Has the body over this rig got its top and bottoms on? Asked before anyone's pictured.</summary>
        public static Func<HumanRigView, bool> Clothed;
        /// <summary>How far anyone fighting is into anyone else, metres: as they were posed, once it's been put right, how far that moved them, and what was in what.</summary>
        public static Func<(float before, float after, float moved, string what)> Touching;
        /// <summary>The furthest anything that should have hold of the other one is off them, metres, and what.</summary>
        public static Func<(float gap, string what)> Loose;
        /// <summary>For the tests: how far a fist, foot, knee, elbow, head or both hands (and which side) of one is off the other, as they're drawn, metres, and what of them it's nearest.</summary>
        public static Func<HumanRigView, HumanRigView, string, int, (float gap, string what)> Lands;
        /// <summary>For trying things out: how many times as fast as a body moves they're let get out of the way.</summary>
        public static float Quick = 1;
        /// <summary>For the tests, after Through: how far the lowest of each one's hips, back and thighs is off the ground, metres.</summary>
        public static (float a, float b) Seat;
        /// <summary>For the tests: nearest the first one's fist is to the middle of the other's face, as posed and once nobody's in anybody.</summary>
        public static (float posed, float shown) Fist;
        /// <summary>For the tests: every joint of somebody's that's further round than a body goes, and by how many degrees.</summary>
        public static Action<HumanRigView, System.Collections.Generic.List<(string joint, float over)>> Strain;
        /// <summary>For the tests: how far what's drawn of somebody pokes out of what they're worked out as, bone by bone.</summary>
        public static Func<HumanRigView, string> Poking;
        /// <summary>One person's skin and clothes against another's, point by point: how deep the deepest is, metres, how many points (of one in six) are over a centimetre in, and on which bone. Slow: for the tests.</summary>
        public static Func<HumanRigView, HumanRigView, (float deep, int points, string where)> Through;
        /// <summary>Bodies solid or not (they are: only the tests turn it off, to see the difference).</summary>
        public static Action<bool> Solid;
        /// <summary>What building someone took, for the play tests to write down.</summary>
        public static Action<string> Said;
        /// <summary>People have bodies that physics works on (a prototype: off). Set it with Bodies; the rest's for trying it and for the tests.</summary>
        public static bool Bodily;
        public static Action<bool> Bodies;
        /// <summary>Push them, in newton seconds; and keep somebody's body awake, held to the pose.</summary>
        public static Action<HumanRigView, Vector3> Shoved; public static Action<HumanRigView, bool> Awake;
        /// <summary>Awake or not, the furthest anything's off the pose, how far a joint's come apart (metres) and how fast they're going.</summary>
        public static Func<HumanRigView, (bool awake, float off, float parted, float going)> BodyNow;
        /// <summary>What they took last frame, milliseconds, and how many were awake.</summary>
        public static Func<(float ms, int going)> BodyCost;
#if UNITY_EDITOR
        /// <summary>The people tools' own jobs (making clothes, studio pictures, measuring), asked for as JSON. Set by HardGraft.People.Editor.</summary>
        public static Func<string, string> Job;
#endif

        /// <summary>The lists to pick from and the starting looks (written from the web game's own, People/Resources/People/look_options).</summary>
        public static bool Ready
        {
            get
            {
                if (LookData.Current != null && LookData.Current.options != null) return true;
                var t = Resources.Load<TextAsset>("People/look_options");
                if (t != null) LookData.Read(t.text);
                return LookData.Current != null && LookData.Current.options != null;
            }
        }

        /// <summary>The player's look as saved, mended if it's old or half there.</summary>
        public static Appearance Mine()
        {
            var raw = Wallet.S != null ? Wallet.S.appearance : null;
            if (raw == null || !raw.HasValues) raw = GameSession.Character != null ? GameSession.Character.appearance : null;
            return Appearance.Sanitise(raw);
        }

        static readonly string[] WearSlots = { "back", "top", "bottoms", "shoes", "head", "face", "neck", "wrist", "bracelet", "ears", "earbuds", "hands", "finger", "waist", "mouth" };

        /// <summary>How the player looks right now: their own look with whatever they're wearing on top (Progress.appearance in the web game). For drawing only: what's kept and edited is Mine.</summary>
        public static Appearance Worn()
        {
            var a = Mine(); var worn = GameSession.Worn; if (worn == null) return a;
            foreach (var slot in WearSlots)
            {
                if (!worn.TryGetValue(slot, out var st) || st == null) continue;
                var w = Areas.ItemData.Get(st.id)?.wear; if (w == null) continue; string colour = st.colour ?? w.colour; bool dyed = !string.IsNullOrEmpty(colour);
                if (w.top != null) { a.top = w.top; if (dyed) a.topColour = colour; }
                if (w.bottoms != null) { a.bottoms = w.bottoms; if (dyed) a.bottomsColour = colour; }
                if (w.shoes != null) { a.shoes = w.shoes; if (dyed) a.shoesColour = colour; }
                if (w.accessory == null) continue;
                if (!a.accessories.Contains(w.accessory)) a.accessories.Add(w.accessory);
                if (w.chain != null) a.chainColour = w.chain;
                if (dyed && (slot == "head" || (slot == "face" && w.accessory == "snood"))) a.headColour = colour;
            }
            return a;
        }

        /// <summary>Keep a look as the player's own, in both places a save has it, and tell whoever draws them.</summary>
        public static void Keep(Appearance a)
        {
            var j = JObject.Parse(a.ToJson());
            Wallet.S.appearance = j;
            if (GameSession.Character != null) GameSession.Character.appearance = (JObject)j.DeepClone();
            Wallet.RaiseLook();
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void Forget() { NewStage = null; Body = null; Said = null; Clothed = null; }
    }
}
