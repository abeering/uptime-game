using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine;
using UnityEngine.Profiling;

namespace Uptime.Connections
{
    // Opt-in, bounded in-memory samples; file I/O only on StopCapture/disable.
    [DefaultExecutionOrder(-2000)]
    [AddComponentMenu("Uptime/Connections/Performance Diagnostics")]
    public sealed class PerformanceDiagnostics : MonoBehaviour
    {
        private const int Capacity = 36000;
        private const int Areas = (int)PerformanceArea.Count;
        private struct Frame
        {
            public int number, active, payloads, pills, summaries, solves, gc0, gc1, gc2;
            public double real, sim, ms, sampleUs, gpuMs, cpuMs, renderMs;
            public long managed, native;
            public string stage;
        }
        private readonly struct Counter
        {
            public readonly string name;
            public readonly ProfilerRecorder recorder;
            public Counter(string n, ProfilerRecorder r) { name = n; recorder = r; }
        }
        private Frame[] frames;
        private long[] ticks, bytes;
        private int[] calls;
        private readonly List<Counter> counters = new();
        private long[] counterSamples;
        private readonly FrameTiming[] timing = new FrameTiming[1];
        private SimulationHost host;
        private IdentityPresenter identities;
        private LogicalPathPresenter paths;
        private int count, last0, last1, last2;
        private string output;
        private double previousReal;
        private bool running;
        private bool started;
        public string Stage { get; set; } = "gameplay";
        public string OutputPath => output;
        public bool Instrumentation { get; set; } = true;
        public bool Lightweight { get; set; }

        private void Start()
        {
            started = true;
            if (!running) BeginCapture(GetComponent<SimulationHost>(), null);
        }
        private void OnEnable()
        { if (started && !running) BeginCapture(GetComponent<SimulationHost>(), null); }
        public void BeginCapture(SimulationHost simulation, string path)
        {
            if (running) throw new InvalidOperationException("Capture already active");
            host = simulation;
            identities = FindFirstObjectByType<IdentityPresenter>();
            paths = FindFirstObjectByType<LogicalPathPresenter>();
            output = path ?? Path.ChangeExtension(host?.Recorder?.JournalPath ??
                Path.Combine(Application.persistentDataPath, "performance"), DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff") + ".performance.csv");
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(output)));
            frames = new Frame[Capacity]; ticks = new long[Capacity * Areas];
            bytes = new long[ticks.Length]; calls = new int[ticks.Length];
            var handles = new List<ProfilerRecorderHandle>();
            ProfilerRecorderHandle.GetAvailable(handles);
            var available = new StringBuilder("name,unit,category\n");
            foreach (var handle in handles)
            {
                var desc = ProfilerRecorderHandle.GetDescription(handle);
                available.Append('"').Append(desc.Name.Replace("\"", "\"\"")).Append("\",")
                    .Append(desc.UnitType).Append(',').Append(desc.Category.Name).Append('\n');
                if (Lightweight || Array.IndexOf(WantedCounters, desc.Name) < 0 || counters.Exists(c => c.name == desc.Name)) continue;
                counters.Add(new Counter(desc.Name, new ProfilerRecorder(handle, 1,
                    ProfilerRecorderOptions.StartImmediately | ProfilerRecorderOptions.WrapAroundWhenCapacityReached |
                    ProfilerRecorderOptions.SumAllSamplesInFrame)));
            }
            string counterPath = Path.Combine(Path.GetDirectoryName(Path.GetFullPath(output)), "available-counters.csv");
            if (!File.Exists(counterPath)) File.WriteAllText(counterPath, available.ToString());
            counterSamples = new long[Capacity * counters.Count];
            last0 = GC.CollectionCount(0); last1 = GC.CollectionCount(1); last2 = GC.CollectionCount(2);
            PerformanceProbe.Clear(); PerformanceProbe.Enabled = Instrumentation;
            count = 0; running = true; previousReal = Time.realtimeSinceStartupAsDouble;
            WriteEnvironment();
        }
        private static readonly string[] WantedCounters = {
            "Main Thread", "Render Thread", "CPU Main Thread Frame Time", "CPU Render Thread Frame Time",
            "GC Allocated In Frame", "GC.Collect", "GarbageCollectIncremental", "Canvas.BuildBatch",
            "Canvas.SendWillRenderCanvases", "UI.Layout", "UI.Render", "TMP.GenerateTextMesh",
            "Object.Instantiate", "Object.Destroy", "Gfx.WaitForPresentOnGfxThread", "WaitForTargetFPS",
            "GC.Alloc", "Instantiate", "Destroy", "TMP.GenerateText", "CanvasUpdate.PreRender", "CanvasUpdate.Layout"
        };
        private void Update()
        {
            if (!running) return;
            long begin = Stopwatch.GetTimestamp();
            int slot = count % Capacity;
            int active = 0, payloads = 0;
            if (host?.RuntimeConnections != null)
                for (int i = 0; i < host.RuntimeConnections.Count; i++) if (host.RuntimeConnections[i].IsLive) active++;
            if (host?.Payloads != null)
                for (int i = 0; i < host.Payloads.Payloads.Count; i++) if (host.Payloads.Payloads[i].Phase != PayloadPhase.Resolved) payloads++;
            if (Lightweight)
            {
                double wallNow = Time.realtimeSinceStartupAsDouble;
                frames[slot] = new Frame { number = Time.frameCount - 1, real = wallNow,
                    sim = host?.SimulationTimeSeconds ?? 0, ms = (wallNow - previousReal) * 1000.0,
                    active = active, payloads = payloads, stage = Stage,
                    pills = -1, summaries = -1, solves = -1,
                    managed = -1, native = -1, gpuMs = -1, cpuMs = -1, renderMs = -1,
                    gc0 = -1, gc1 = -1, gc2 = -1,
                    sampleUs = (Stopwatch.GetTimestamp() - begin) * 1e6 / Stopwatch.Frequency };
                previousReal = wallNow; count++; return;
            }
            int pills = 0, summaries = 0;
            if (identities != null) identities.PerformanceCounts(out pills, out summaries);
            int g0 = GC.CollectionCount(0), g1 = GC.CollectionCount(1), g2 = GC.CollectionCount(2);
            double now = Time.realtimeSinceStartupAsDouble;
            var sample = new Frame { number = Time.frameCount - 1, real = now,
                sim = host?.SimulationTimeSeconds ?? 0, ms = (now - previousReal) * 1000.0,
                active = active, payloads = payloads, pills = pills, summaries = summaries,
                solves = paths != null ? paths.PerformanceSolveCount : 0, gc0 = g0 - last0, gc1 = g1 - last1, gc2 = g2 - last2,
                managed = Profiler.GetMonoUsedSizeLong(), native = Profiler.GetTotalAllocatedMemoryLong(),
                stage = Stage, gpuMs = -1, cpuMs = -1, renderMs = -1 };
            last0 = g0; last1 = g1; last2 = g2;
            previousReal = now;
            if (FrameTimingManager.GetLatestTimings(1, timing) > 0)
            { sample.gpuMs = timing[0].gpuFrameTime; sample.cpuMs = timing[0].cpuMainThreadFrameTime; sample.renderMs = timing[0].cpuRenderThreadFrameTime; }
            FrameTimingManager.CaptureFrameTimings();
            PerformanceProbe.CopyFrame(Time.frameCount - 1, ticks, bytes, calls, slot * Areas);
            for (int i = 0; i < counters.Count; i++)
                counterSamples[slot * counters.Count + i] = counters[i].recorder.Count > 0 ? counters[i].recorder.LastValue : -1;
            sample.sampleUs = (Stopwatch.GetTimestamp() - begin) * 1e6 / Stopwatch.Frequency;
            frames[slot] = sample; count++;
        }
        private void WriteEnvironment()
        {
            var data = new EnvironmentInfo {
                unity = Application.unityVersion, editor = Application.isEditor, development = UnityEngine.Debug.isDebugBuild,
                batch = Application.isBatchMode, machine = SystemInfo.deviceModel, os = SystemInfo.operatingSystem,
                cpu = SystemInfo.processorType, gpu = SystemInfo.graphicsDeviceName, api = SystemInfo.graphicsDeviceType.ToString(),
                resolution = Screen.width + "x" + Screen.height, quality = QualitySettings.names[QualitySettings.GetQualityLevel()],
                vSync = QualitySettings.vSyncCount, targetFps = Application.targetFrameRate,
                fixedDelta = Time.fixedDeltaTime, timeScale = Time.timeScale,
                utc = DateTime.UtcNow.ToString("O"), instrumentation = Instrumentation,
                journal = host?.Recorder?.JournalPath, memoryMb = SystemInfo.systemMemorySize,
                graphicsMemoryMb = SystemInfo.graphicsMemorySize,
                msaa = QualitySettings.antiAliasing, pixelLightCount = QualitySettings.pixelLightCount,
                pipeline = UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ?
                    UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "Built-in",
                focused = Application.isFocused,
                lightweight = Lightweight,
                allocationProbe = AllocationProbe(), frameTimingEnabled = FrameTimingManager.IsFeatureEnabled()
            };
            File.WriteAllText(output + ".environment.json", JsonUtility.ToJson(data, true));
        }
        private static long AllocationProbe()
        { long start = GC.GetAllocatedBytesForCurrentThread(); var test = new byte[100000]; long result = GC.GetAllocatedBytesForCurrentThread() - start; GC.KeepAlive(test); return result; }
        [Serializable] private sealed class EnvironmentInfo
        {
            public string unity, machine, os, cpu, gpu, api, resolution, quality, utc, journal, pipeline;
            public bool editor, development, batch, instrumentation, frameTimingEnabled, focused, lightweight;
            public int vSync, targetFps, memoryMb, graphicsMemoryMb, msaa, pixelLightCount;
            public float fixedDelta, timeScale;
            public long allocationProbe;
        }
        public void StopCapture()
        {
            if (!running) return;
            running = false; PerformanceProbe.Enabled = false;
            using (var writer = new StreamWriter(output, false, new UTF8Encoding(false)))
            {
                writer.Write("frame,real_s,simulation_s,frame_ms,stage,active,payloads,pills,summaries,lane_solves,gc0,gc1,gc2,managed_bytes,native_bytes,sampler_us,gpu_ms,ft_main_ms,ft_render_ms");
                for (int i = 0; i < Areas; i++) writer.Write("," + (PerformanceArea)i + "_ms," + (PerformanceArea)i + "_bytes," + (PerformanceArea)i + "_calls");
                foreach (var counter in counters) writer.Write(",\"" + counter.name + "\"");
                writer.WriteLine();
                for (int n = Math.Max(0, count - Capacity); n < count; n++)
                {
                    int slot = n % Capacity; var f = frames[slot];
                    writer.Write(FormattableString.Invariant($"{f.number},{f.real:F6},{f.sim:F6},{f.ms:F6},{f.stage},{f.active},{f.payloads},{f.pills},{f.summaries},{f.solves},{f.gc0},{f.gc1},{f.gc2},{f.managed},{f.native},{f.sampleUs:F3},{f.gpuMs:F6},{f.cpuMs:F6},{f.renderMs:F6}"));
                    for (int i = 0; i < Areas; i++)
                    { int k = slot * Areas + i; writer.Write("," + (ticks[k] * 1000.0 / Stopwatch.Frequency).ToString("F6", CultureInfo.InvariantCulture) + "," + bytes[k] + "," + calls[k]); }
                    for (int i = 0; i < counters.Count; i++) writer.Write("," + counterSamples[slot * counters.Count + i]);
                    writer.WriteLine();
                }
            }
            File.WriteAllText(output + ".capture.json", "{\"observedFrames\":" + count + ",\"retainedFrames\":" + Math.Min(count, Capacity) + ",\"overwrittenFrames\":" + Math.Max(0, count - Capacity) + "}");
            foreach (var counter in counters) counter.recorder.Dispose();
            counters.Clear(); frames = null; ticks = bytes = counterSamples = null; calls = null;
        }
        private void OnDisable() => StopCapture();
    }
}
