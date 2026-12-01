using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Uptime.Connections.EditorTools
{
    // Opt-in instrumented validation copy only: see scripts/profile_run_recorder.py.
    [InitializeOnLoad] public static class RecorderPerformanceWitness
    {
        private const string Pending = "Uptime.RecorderPerformance";
        static RecorderPerformanceWitness() => EditorApplication.update += Launch;
        public static void AllocationProbe()
        {
            long before = GC.GetAllocatedBytesForCurrentThread();
            var allocation = new byte[100000];
            long difference = GC.GetAllocatedBytesForCurrentThread() - before;
            GC.KeepAlive(allocation);
            Directory.CreateDirectory("Docs/Review/ConnectionsIncrementalRecorderV1");
            File.WriteAllText("Docs/Review/ConnectionsIncrementalRecorderV1/allocation-probe.txt",
                "Explicit byte[100000] allocation; GC.GetAllocatedBytesForCurrentThread delta="+difference+" bytes. Zero means unavailable, not allocation-free.\n");
        }
        public static void Run()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            SessionState.SetBool(Pending, true); EditorApplication.isPlaying = true;
        }
        private static void Launch()
        {
            if (!SessionState.GetBool(Pending, false) || !Application.isPlaying) return;
            SessionState.SetBool(Pending, false);
            new GameObject("Recorder performance witness").AddComponent<RecorderPerformanceRunner>();
        }
    }
    public sealed class RecorderPerformanceRunner : MonoBehaviour
    {
        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;
        private static Type Probe => typeof(ConnectionsRunRecorder).Assembly.GetType("Uptime.Connections.RecorderProfileProbe");
        private static long Value(string name) => (long)Probe.GetField(name).GetValue(null);
        private static void Clear() => Probe.GetMethod("Clear").Invoke(null, null);
        private static double Millis(long ticks) => ticks * 1000.0 / Stopwatch.Frequency;
        private static void Set(object obj, string name, object value) => obj.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).SetValue(obj, value);
        private static string Arg(string name, string fallback)
        { var args = Environment.GetCommandLineArgs(); int i = Array.IndexOf(args, name); return i >= 0 && i+1 < args.Length ? args[i+1] : fallback; }
        private string Root => Arg("-recorderEvidence", "/tmp/uptime-recorder-evidence");
        private IEnumerator Start()
        {
            DontDestroyOnLoad(gameObject); Application.runInBackground = true;
            Application.targetFrameRate = 60; QualitySettings.vSyncCount = 0; Time.timeScale = 0;
            Directory.CreateDirectory(Root);
            var routine = Measure(); Exception failure = null;
            while (true)
            {
                bool more; try { more = routine.MoveNext(); } catch (Exception e) { failure = e; break; }
                if (!more) break; yield return routine.Current;
            }
            if (failure != null) UnityEngine.Debug.LogException(failure);
            EditorApplication.Exit(failure == null ? 0 : 1);
        }
        private IEnumerator Measure()
        {
            if (Probe == null) throw new Exception("Run profile_run_recorder.py on the validation copy first.");
            string variant = Arg("-recorderVariant", "legacy");
            bool stressOnly = Arg("-recorderStressOnly", "false") == "true";
            foreach (string scene in new[] { "Connections", "ConnectionsAdvanced" })
            foreach (bool enabled in new[] { false, true })
            {
                if (stressOnly) continue;
                Time.timeScale = 0;
                EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/"+scene+".unity", new LoadSceneParameters(LoadSceneMode.Single)); yield return null;
                var h = FindFirstObjectByType<SimulationHost>(); var r = h.Recorder; var t = h.GetComponent<ConnectionTrafficDirector>();
                t.RandomizeSeed = false; t.Seed = 1701; r.RecordingEnabled = enabled; h.ResetSimulation();
                var rows = new List<string> { "real_seconds,simulation_seconds,frame_ms,recorder_ms,recorder_gc_bytes,save_ms,snapshot_ms,pending_bytes,pending_records,event_count,snapshot_count,mono_used_bytes" };
                string name = variant+"-"+scene+"-"+(enabled ? "enabled" : "disabled");
                double start = Time.realtimeSinceStartupAsDouble, previous = start; int action = 0;
                Clear(); Time.timeScale = 1;
                while (Time.realtimeSinceStartupAsDouble-start < 100 && !h.RunEnded)
                {
                    yield return null;
                    double now = Time.realtimeSinceStartupAsDouble;
                    long Count(string property, bool snapshots = false)
                    {
                        var prop = typeof(ConnectionsRunRecorder).GetProperty(property);
                        if (prop != null) return Convert.ToInt64(prop.GetValue(r));
                        var log = (ConnectionsRunLog)typeof(ConnectionsRunRecorder).GetProperty("CurrentLog").GetValue(r);
                        return log == null ? 0 : snapshots ? log.snapshots.Count : log.events.Count;
                    }
                    rows.Add(string.Join(",", new object[] { (now-start).ToString("F6",Inv), h.SimulationTimeSeconds.ToString("F6",Inv), ((now-previous)*1000).ToString("F6",Inv),
                        Millis(Value("Ticks")).ToString("F6",Inv),Value("Bytes"),Millis(Value("SaveTicks")).ToString("F6",Inv),Millis(Value("SnapshotTicks")).ToString("F6",Inv),
                        typeof(ConnectionsRunRecorder).GetProperty("PendingBytes")?.GetValue(r) ?? 0,
                        typeof(ConnectionsRunRecorder).GetProperty("PendingRecords")?.GetValue(r) ?? 0, Count("EventCount"),Count("SnapshotCount",true), UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong() }));
                    previous = now; Clear();
                    if (action == 0 && h.SimulationTimeSeconds >= 20) { h.TrySetApiPurpose("product-lookup",out _); action++; }
                    if (action == 1 && h.SimulationTimeSeconds >= 40) { h.TrySetCachePurpose("product-lookup",out _); action++; }
                    if (action == 2 && h.SimulationTimeSeconds >= 65) { if(enabled)r.Mark("profile marker exact note"); action++; }
                    if (action == 3 && h.SimulationTimeSeconds >= 70) { if(enabled)r.Save(true); action++; }
                }
                Time.timeScale = 0; var clock = Stopwatch.StartNew(); r.EndRun(); clock.Stop();
                File.WriteAllLines(Path.Combine(Root,name+"-frames.csv"), rows);
                File.AppendAllText(Path.Combine(Root,"finalization.csv"), name+","+clock.Elapsed.TotalMilliseconds.ToString("F6",Inv)+","+(File.Exists(r.OutputPath) ? new FileInfo(r.OutputPath).Length : 0)+","+h.SimulationTimeSeconds.ToString(Inv)+","+h.Ending+"\n");
                if(enabled) File.Copy(r.OutputPath,Path.Combine(Root,name+".json"),true);
                yield return null;
            }
            if (Arg("-recorderFramesOnly", "false") == "true") yield break;
            // Controlled stress: explicit 0.1s simulation steps, NOT frame-time evidence.
            Time.timeScale=0; EditorSceneManager.LoadSceneInPlayMode("Assets/Scenes/ConnectionsAdvanced.unity",new LoadSceneParameters(LoadSceneMode.Single)); yield return null;
            var host=FindFirstObjectByType<SimulationHost>(); var recorder=host.Recorder; var director=host.GetComponent<ConnectionTrafficDirector>();
            director.RandomizeSeed=false;director.Seed=1701;director.HostileGenerationEnabled=false;
            Set(host,"shiftEnabled",false); ((IntegrityTuning)typeof(SimulationHost).GetField("integrityTuning",BindingFlags.Instance|BindingFlags.NonPublic).GetValue(host)).enabled=false; Set(host.GetComponent<CompanyOperationsDirector>(),"mode",CompanyOperationsMode.Disabled);
            recorder.RecordingEnabled=true; host.ResetSimulation();
            var lines=new List<string>{"simulation_seconds,recorder_ms,recorder_gc_bytes,save_ms,event_count,snapshot_count,mono_used_bytes,pending_bytes,pending_records,peak_pending_bytes,peak_pending_records,serialization_ticks,serialized_characters,worker_write_ticks"};
            var throughput=Stopwatch.StartNew();
            for(int window=0;window<6;window++)
            {
                Clear();
                for(int step=0;step<3000;step++) { host.StepSimulation(.1f); if(step%300==299)recorder.SaveIfDue(Time.realtimeSinceStartupAsDouble+host.SimulationTimeSeconds); }
                var prop=typeof(ConnectionsRunRecorder).GetProperty("EventCount"); var old=prop==null?recorder.CurrentLog:null;
                lines.Add(string.Join(",",host.SimulationTimeSeconds.ToString(Inv),Millis(Value("Ticks")).ToString("F6",Inv),Value("Bytes"),Millis(Value("SaveTicks")).ToString("F6",Inv),
                    prop?.GetValue(recorder)??old.events.Count,typeof(ConnectionsRunRecorder).GetProperty("SnapshotCount")?.GetValue(recorder)??old.snapshots.Count,UnityEngine.Profiling.Profiler.GetMonoUsedSizeLong(),
                    typeof(ConnectionsRunRecorder).GetProperty("PendingBytes")?.GetValue(recorder)??0,
                    typeof(ConnectionsRunRecorder).GetProperty("PendingRecords")?.GetValue(recorder)??0,
                    typeof(ConnectionsRunRecorder).GetProperty("PeakPendingBytes")?.GetValue(recorder)??0,
                    typeof(ConnectionsRunRecorder).GetProperty("PeakPendingRecords")?.GetValue(recorder)??0,
                    typeof(ConnectionsRunRecorder).GetProperty("SerializationTicks")?.GetValue(recorder)??0,
                    typeof(ConnectionsRunRecorder).GetProperty("SerializedCharacters")?.GetValue(recorder)??0,
                    typeof(ConnectionsRunRecorder).GetProperty("WriteTicks")?.GetValue(recorder)??0));
                yield return null;
            }
            throughput.Stop();var end=Stopwatch.StartNew();recorder.EndRun();end.Stop();
            File.WriteAllLines(Path.Combine(Root,variant+"-stress.csv"),lines);
            File.WriteAllText(Path.Combine(Root,variant+"-writer.txt"),"journal_bytes="+(File.Exists(Path.ChangeExtension(recorder.OutputPath,".ndjson"))?new FileInfo(Path.ChangeExtension(recorder.OutputPath,".ndjson")).Length:0)+"\nworker_export_ticks="+(typeof(ConnectionsRunRecorder).GetProperty("ExportTicks")?.GetValue(recorder)??0)+"\nstopwatch_frequency="+Stopwatch.Frequency+"\n");
            File.Copy(recorder.OutputPath,Path.Combine(Root,variant+"-stress.json"),true);
            File.AppendAllText(Path.Combine(Root,"finalization.csv"),variant+"-stress,"+end.Elapsed.TotalMilliseconds.ToString("F6",Inv)+","+new FileInfo(recorder.OutputPath).Length+","+throughput.Elapsed.TotalMilliseconds.ToString("F6",Inv)+",accelerated\n");
            UnityEngine.Debug.Log("RecorderPerformanceWitness PASS "+variant);
        }
    }
}
