#if UNITY_EDITOR
using System;
using System.IO;
using System.Threading;
using UnityEngine;

namespace HardGraft.Game.Validation
{
    /// <summary>
    /// While a check runs: if the game stops ticking for longer than a slow load ever takes, some loop isn't going to
    /// end. Break it by aborting the call it's in, so the editor lives and the console shows where it was. Checks only;
    /// never part of the game.
    /// </summary>
    public sealed class LoopBreaker : MonoBehaviour
    {
        const double Patience = 40;
        static string doing = "";
        long beat;
        volatile bool stop;
        string file;

        /// <summary>What the check is about to do: written at once, so it survives whatever happens next.</summary>
        public static void Doing(string what) { doing = what; }

        public static LoopBreaker Watch(GameObject on, string folder)
        {
            var w = on.AddComponent<LoopBreaker>();
            w.file = Path.Combine(folder, "stuck.txt");
            w.beat = DateTime.UtcNow.Ticks;
            var main = Thread.CurrentThread;
            new Thread(() => w.Run(main)) { IsBackground = true, Name = "HG loop breaker" }.Start();
            return w;
        }

        void Update() => Interlocked.Exchange(ref beat, DateTime.UtcNow.Ticks);
        void OnDestroy() => stop = true;

        void Run(Thread main)
        {
            while (!stop)
            {
                Thread.Sleep(500);
                double quiet = (DateTime.UtcNow.Ticks - Interlocked.Read(ref beat)) / 1e7;
                if (quiet < Patience || stop) continue;
                try
                {
                    File.AppendAllText(file, $"no frame for {quiet:0} s while: {doing}\n");
                    main.Abort();
                }
                catch (Exception e) { File.AppendAllText(file, "couldn't break it: " + e.Message + "\n"); return; }
                Interlocked.Exchange(ref beat, DateTime.UtcNow.Ticks);
            }
        }
    }
}
#endif
