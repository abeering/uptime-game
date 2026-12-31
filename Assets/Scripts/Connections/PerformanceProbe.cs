using System;
using System.Diagnostics;
using Unity.Profiling;
using UnityEngine;

namespace Uptime.Connections
{
    // Inclusive scopes. Totals from nested scopes must never be added together.
    public enum PerformanceArea
    {
        Simulation, Displays, Traffic, Layout, LaneOrder, IdentityLayout, IdentityTick,
        PayloadRender, PayloadCreate, PayloadDestroy, PathMesh, LogicalVisual,
        RecorderSubmit, RecorderSnapshot, TopologyLoad, TopologyParse, TopologyBind, RailMesh, PillMesh, Count
    }

    public static class PerformanceProbe
    {
        public static bool Enabled;
        // Only set by the explicitly invoked investigation runner; never serialized gameplay policy.
        public static bool SuppressLayout, SuppressPayload;
        private const int Areas = (int)PerformanceArea.Count;
        private static readonly long[] Ticks = new long[2 * Areas];
        private static readonly long[] Bytes = new long[2 * Areas];
        private static readonly int[] Calls = new int[2 * Areas];
        private static readonly int[] FrameNumbers = { -1, -1 };
        private static readonly ProfilerMarker[] Markers = MakeMarkers();
        private static ProfilerMarker[] MakeMarkers()
        {
            var result = new ProfilerMarker[(int)PerformanceArea.Count];
            for (int i = 0; i < result.Length; i++)
                result[i] = new ProfilerMarker("Uptime." + (PerformanceArea)i);
            return result;
        }
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Reset()
        { Enabled = SuppressLayout = SuppressPayload = false; Clear(); }
        internal static void Clear()
        { Array.Clear(Ticks, 0, Ticks.Length); Array.Clear(Bytes, 0, Bytes.Length); Array.Clear(Calls, 0, Calls.Length); FrameNumbers[0] = FrameNumbers[1] = -1; }
        internal static void CopyFrame(int frame, long[] ticks, long[] bytes, int[] calls, int offset)
        {
            int slot = frame & 1;
            if (FrameNumbers[slot] != frame)
            { Array.Clear(ticks, offset, Areas); Array.Clear(bytes, offset, Areas); Array.Clear(calls, offset, Areas); return; }
            Array.Copy(Ticks, slot * Areas, ticks, offset, Areas);
            Array.Copy(Bytes, slot * Areas, bytes, offset, Areas);
            Array.Copy(Calls, slot * Areas, calls, offset, Areas);
        }
        public static Scope Measure(PerformanceArea area) => new Scope(area);
        public readonly struct Scope : IDisposable
        {
            private readonly int index;
            private readonly int frame;
            private readonly long start, allocated;
            private readonly bool active;
            internal Scope(PerformanceArea area)
            {
                index = (int)area; active = Enabled; frame = active ? Time.frameCount : 0;
                start = allocated = 0;
                if (!active) return;
                Markers[index].Begin();
                start = Stopwatch.GetTimestamp(); allocated = GC.GetAllocatedBytesForCurrentThread();
            }
            public void Dispose()
            {
                if (!active) return;
                int slot = frame & 1, offset = slot * Areas;
                if (FrameNumbers[slot] != frame)
                {
                    Array.Clear(Ticks, offset, Areas); Array.Clear(Bytes, offset, Areas); Array.Clear(Calls, offset, Areas);
                    FrameNumbers[slot] = frame;
                }
                Ticks[offset + index] += Stopwatch.GetTimestamp() - start;
                Bytes[offset + index] += GC.GetAllocatedBytesForCurrentThread() - allocated;
                Calls[offset + index]++;
                Markers[index].End();
            }
        }
    }
}
