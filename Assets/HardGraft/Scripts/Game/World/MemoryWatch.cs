using System;
using Unity.Profiling;
using UnityEngine;
using UnityEngine.Profiling;

namespace HardGraft.Game.World
{
    /// <summary>
    /// What the game holds against what this computer can spare: 0 plenty, 1 getting full, 2 full. It has to come down a fair
    /// way before the level drops again, so the world doesn't breathe in and out.
    /// </summary>
    public sealed class MemoryWatch : IDisposable
    {
        ProfilerRecorder total, video;
        /// <summary>MB in use altogether, and in graphics.</summary>
        public long Used { get; private set; }
        public long Video { get; private set; }
        public readonly long soft, hard, videoSoft, videoHard;
        public int Level { get; private set; }

        public MemoryWatch()
        {
            total = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Total Used Memory"); video = ProfilerRecorder.StartNew(ProfilerCategory.Memory, "Gfx Used Memory");
            // 16 GB with other programs open: under 6 GB for us. Less where there's less.
            long system = Mathf.Max(4096, SystemInfo.systemMemorySize), card = Mathf.Max(2048, SystemInfo.graphicsMemorySize);
            soft = Math.Min(5600, system * 38 / 100); hard = Math.Min(6000, system * 43 / 100); videoSoft = card * 60 / 100; videoHard = card * 75 / 100;
        }

        public int Look()
        {
            Used = Math.Max(total.Valid ? total.LastValue : 0, Profiler.GetTotalAllocatedMemoryLong()) >> 20;
            Video = Math.Max(video.Valid ? video.LastValue : 0, Profiler.GetAllocatedMemoryForGraphicsDriver()) >> 20;
            int now = Used > hard || Video > videoHard ? 2 : Used > soft || Video > videoSoft ? 1 : 0;
            if (now < Level)
            {
                if (Level == 2 && (Used > hard - 300 || Video > videoHard - 300)) now = 2;
                else if (now == 0 && (Used > soft - 250 || Video > videoSoft - 250)) now = 1;
            }
            return Level = now;
        }

        public void Dispose() { total.Dispose(); video.Dispose(); }
    }
}
