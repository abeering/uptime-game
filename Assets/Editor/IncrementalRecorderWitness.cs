using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class IncrementalRecorderWitness
    {
        public const string Evidence = "Docs/Review/ConnectionsIncrementalRecorderV1";
        private static readonly List<string> checks = new();
        private static void Check(bool ok, string message)
        { checks.Add((ok ? "PASS " : "FAIL ")+message); if (!ok) throw new InvalidOperationException(message); }
        [MenuItem("Tools/Connections/Run Incremental Recorder Witness")]
        public static void Run()
        {
            checks.Clear(); Directory.CreateDirectory(Evidence);
            try { JournalReliability(); RecorderWitness.Run(); RecorderPolicyEvidenceWitness.Run(); GameplayParity(); Lifecycle(); }
            finally { File.WriteAllLines(Evidence+"/correctness-checks.txt", checks); }
            Debug.Log("IncrementalRecorderWitness PASS: "+checks.Count+" checks plus Recorder/Policy witnesses.");
        }
        private static string RunLine(string id) => ConnectionsRunJournal.Record("run", "{\"runId\":\""+id+"\",\"lastSavedUtc\":\"\",\"endedUtc\":\"\"}");
        private static void JournalReliability()
        {
            string folder = Path.Combine(Path.GetTempPath(), "uptime-journal-"+Guid.NewGuid().ToString("N")); Directory.CreateDirectory(folder);
            try
            {
                string journal = folder+"/interrupted.ndjson", json=folder+"/interrupted.json";
                File.WriteAllText(journal,RunLine("interrupted")+"\n"+ConnectionsRunJournal.Record("snapshot","{\"timeSeconds\":1}")+"\n"+
                    ConnectionsRunJournal.Record("event","{\"sequence\":1,\"type\":\"marker\",\"note\":\"exact \\n λ note\",\"snapshotIndex\":0}")+"\n{\"journalVersion\":1,\"kind\":\"end\",\"data\":\"torn");
                ConnectionsJournalExport.Convert(journal,json);
                var recovered=JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(json));
                Check(recovered.events.Count==1 && recovered.snapshots.Count==1 && recovered.events[0].note=="exact \n λ note" &&
                    recovered.events[0].snapshotIndex==0 && string.IsNullOrEmpty(recovered.run.endedUtc),"truncated tail recovers complete records, exact Unicode/newline note/reference, no normal end");
                var broken=new ConnectionsRunJournal(folder+"/disk.ndjson",folder+"/disk.json",open:_=>throw new IOException("injected unavailable disk"));
                broken.Append(RunLine("disk")); Check(broken.Join(2000)&&broken.Error.Contains("injected unavailable disk")&&broken.PendingBytes==0,"writer exception is contained; queued storage released");
                using(var release=new ManualResetEvent(false))
                {
                    string bound=folder+"/bounded.ndjson", boundJson=folder+"/bounded.json";
                    var bounded=new ConnectionsRunJournal(bound,boundJson,capacityBytes:2048,capacityRecords:2,
                        open:p=>{if(!release.WaitOne(2000))throw new TimeoutException();return new FileStream(p,FileMode.CreateNew,FileAccess.Write,FileShare.Read);});
                    try
                    {
                        Check(bounded.Append(RunLine("bounded"))>0&&bounded.Append(ConnectionsRunJournal.Record("event","{\"sequence\":1,\"type\":\"accepted\"}"))>0,"bounded producer accepts complete owned records in order");
                        Check(bounded.Append(ConnectionsRunJournal.Record("event","{\"sequence\":2}"))==0&&bounded.Error.Contains("capacity exceeded")&&bounded.PendingBytes<=2048&&bounded.PendingRecords<=2,"backpressure fails immediately at fixed capacity instead of blocking or growing");
                    }
                    finally {release.Set();}
                    Check(bounded.Join(2000),"bounded failure drains previously accepted records and finishes");
                    var prefix=JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(boundJson));
                    Check(prefix.events.Count==1&&prefix.events[0].type=="accepted"&&string.IsNullOrEmpty(prefix.run.endedUtc),"saturation preserves prefix and leaves failed run interrupted");
                }
                var large=new ConnectionsRunJournal(folder+"/large.ndjson",folder+"/large.json",capacityBytes:1024);
                Check(large.Append(new string('x',1025))==0&&large.PendingBytes==0,"one oversized record is rejected without unbounded queue storage");large.Complete();large.Join(2000);
            }
            finally {Directory.Delete(folder,true);}
        }
        private static void GameplayParity()
        {
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            {
                string previous = null;
                foreach (bool enabled in new[] { false, true })
                {
                    EditorSceneManager.OpenScene(scene);
                    var h = UnityEngine.Object.FindFirstObjectByType<SimulationHost>(); var r = h.Recorder;
                    var t = h.GetComponent<ConnectionTrafficDirector>(); t.RandomizeSeed = false; t.Seed = 1701;
                    r.RecordingEnabled = enabled; h.ResetSimulation(); r.BeginRun(); h.GetComponent<CompanyOperationsDirector>().BeginRun();
                    var trace = new System.Text.StringBuilder();
                    var definition = typeof(ConnectionsRunRecorder).GetMethod("Definition", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Static);
                    h.ConnectionRegistered += state => trace.Append(JsonUtility.ToJson(definition.Invoke(null, new object[] { state.Definition })));
                    for (int i = 0; i < 6000; i++)
                    {
                        if (i == 500) h.TrySetApiPurpose("product-lookup", out _);
                        if (i == 1000) h.TrySetCachePurpose("product-lookup", out _);
                        if (i == 3000)
                        {
                            var target = h.RuntimeConnections.FirstOrDefault(c => c.IsLive && !c.IsHostile);
                            if (target != null) h.KillConnection(target.ConnectionId);
                        }
                        h.StepSimulation(.02f);
                        if (i % 50 != 0) continue;
                        trace.Append(JsonUtility.ToJson(h.Shift));
                        foreach (var state in h.RuntimeConnections)
                            trace.Append(FormattableString.Invariant($"|{state.ConnectionId}/{state.Lifecycle}/{state.CurrentOperationIndex}/{state.CompletedWork:R}/{state.DesiredLoad:R}/{state.AllocatedLoad:R}/{state.ActualWorkRate:R}"));
                        foreach (var node in h.Nodes)
                            trace.Append(FormattableString.Invariant($"|{node.View.NodeId}/{node.RequestedLoad:R}/{node.AllocatedLoad:R}"));
                    }
                    r.EndRun();
                    string observed = trace.ToString();
                    if (previous != null) Check(previous == observed, scene + " generated seed1701: exact definitions, every-second WORK/LOAD/lifecycle/shift parity through API/CACHE/kill interventions (recorded vs disabled)");
                    previous = observed;
                }
            }
        }
        private static void Lifecycle()
        {
            EditorSceneManager.OpenScene("Assets/Scenes/Connections.unity");
            var h=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();var r=h.Recorder;var t=h.GetComponent<ConnectionTrafficDirector>();
            t.RandomizeSeed=false;t.Seed=1701;CompanyOperationsWitness.Set(h.GetComponent<CompanyOperationsDirector>(),"mode",CompanyOperationsMode.ProceduralShift);h.ResetSimulation();r.BeginRun();h.GetComponent<CompanyOperationsDirector>().BeginRun();
            string previous=null;var ids=new HashSet<string>();
            for(int i=0;i<4;i++)
            {
                if(i>0){h.ResetSimulation();r.BeginRun();h.GetComponent<CompanyOperationsDirector>().BeginRun();}
                h.StepSimulation(.1f);r.CaptureSnapshot(h.SimulationTimeSeconds);
                string note="  exact note \\"+i+"\nλ  ";Check(r.Mark(note),"marker flush accepted "+i);
                Check(r.Save(true)&&r.Save(true)&&r.FlushAndExportForDiagnostics(),"repeated flush requests complete without duplicate records "+i);
                var log=r.CurrentLog;var marker=log.events.Single(e=>e.type=="marker");
                Check(marker.note==note&&log.snapshots[marker.snapshotIndex].timeSeconds==marker.timeSeconds,"marker exact note and immediate authoritative snapshot "+i);
                Check(log.events.Select(e=>e.sequence).SequenceEqual(Enumerable.Range(1,log.events.Count)),"exact event sequence "+i);
                Check(log.run.companyShift.events.Length==20&&log.events.Any(e=>e.type=="company_shift_planned"),"post-BeginRun company manifest/event preserved "+i);
                Check(ids.Add(log.run.runId)&&r.OutputPath!=previous,"restart owns distinct files "+i);previous=r.OutputPath;
                r.EndRun();Check(r.WritesFinished&&r.PendingRecords==0&&!string.IsNullOrEmpty(r.CurrentLog.run.endedUtc),"finalization drains pending writes and exports normal end "+i);
            }
            r.RecordingEnabled=false;r.BeginRun();Check(!r.IsRecording,"disabled recording creates no journal");
            r.RecordingEnabled=true;r.BeginRun();Check(r.IsRecording,"recording enable supports subsequent run");r.EndRun();
            Check(r.PeakPendingBytes<=ConnectionsRunJournal.DefaultCapacityBytes&&r.PeakPendingRecords<=ConnectionsRunJournal.DefaultCapacityRecords,"observed recorder queue stays within both bounds");
        }
        public static void FinalChecks()
        {
            RecorderPerformanceWitness.AllocationProbe(); Run(); InfectionWitness.Run(); ScanWitness.Run(); DuelConcessionWitness.Run(); PayloadSpawnerWitness.Run();
        }
        public static void Regressions()
        {
            Run(); SmallReadableBaselineWitness.Regressions();
        }
    }
}
