using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class CommandRecordingWitness
    {
        private const string Evidence = "Docs/Review/ConnectionsCompleteCommandRecordingV0";
        private static readonly BindingFlags Private = BindingFlags.Instance | BindingFlags.NonPublic;
        private static readonly List<string> checks = new();
        private static void Check(bool condition, string label)
        {
            checks.Add((condition ? "PASS " : "FAIL ") + label);
            if (!condition) throw new InvalidOperationException(label);
        }
        private static void Submit(Terminal terminal, string raw) =>
            typeof(Terminal).GetMethod("HandleSubmit", Private).Invoke(terminal, new object[] { raw });
        private static RunEvent[] Events(ConnectionsRunRecorder recorder, string type) =>
            recorder.CurrentLog.events.Where(e => e.type == type).ToArray();

        [MenuItem("Tools/Connections/Run Complete Command Recording Witness")]
        public static void Run()
        {
            checks.Clear(); Directory.CreateDirectory(Evidence);
            try
            {
                foreach (string scene in CanonicalSceneAuthoring.Scenes) Scene(scene);
            }
            finally { File.WriteAllLines(Evidence + "/checks.txt", checks); }
            Debug.Log("CommandRecordingWitness PASS: " + checks.Count + " assertions in both canonical scenes.");
        }

        private static void Scene(string path)
        {
            EditorSceneManager.OpenScene(path);
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var traffic = host.GetComponent<ConnectionTrafficDirector>();
            var recorder = host.Recorder;
            var terminal = UnityEngine.Object.FindFirstObjectByType<Terminal>();
            Check(host != null && recorder != null && terminal != null, path + " scene services");
            traffic.AutoGenerationEnabled = false;
            traffic.HostileGenerationEnabled = false;
            traffic.RandomizeSeed = false;
            traffic.Seed = 1701;
            typeof(SimulationHost).GetField("connectionTravelSecondsPerLink", Private).SetValue(host, .000001f);
            host.SetRunMode(ConnectionRunMode.Generated);
            recorder.BeginRun();
            string firstPath = recorder.OutputPath;
            NodeView Node(string id) => host.FindNodeResources(id).View;
            NodeView[] route = host.FindNodeResources("WEB") != null ?
                new[] { Node("EXT1"), Node("WEB"), Node("API"), Node("DB") } :
                new[] { Node("EXT1"), Node("API"), Node("DB") };
            var logs = Enumerable.Range(1, 7).Select(n => new PlannedOperationLog(n * .0001f,
                "witness-" + n, "OBSERVED")).ToArray();
            LogicalConnectionState Register(string id, PlannedOperationLog[] entries,
                ConnectionIdentityMode identity = ConnectionIdentityMode.Normal) =>
                host.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(
                    host.SimulationTimeSeconds, id, route, "command-recording-witness",
                    "Diagnostic", new[] { new OperationStage(OperationKind.Read, 1000f, 10f,
                        "Long investigation", logs: entries) }, identity != ConnectionIdentityMode.Normal,
                    identitySeed: 91, identityMode: identity)));
            var first = Register("a1", logs);
            var second = Register("b2", Array.Empty<PlannedOperationLog>());
            var reactive = Register("r1", Array.Empty<PlannedOperationLog>(),
                ConnectionIdentityMode.ReactiveMisdirection);
            string alias = reactive.KnownIdentity;
            Check(alias != "r1" && host.FindConnection(alias) == null, path + " reactive alias is not canonical lookup");

            int baselineEvents = recorder.EventCount;
            Submit(terminal, " \t ");
            Check(recorder.EventCount == baselineEvents, path + " blank input creates no submission");
            Submit(terminal, "  HeLp \t ");
            Submit(terminal, "wat-ever");
            Submit(terminal, "inspect --bad a1");
            Submit(terminal, "i " + alias);
            Submit(terminal, "i -v A1 b2");
            var submissions = Events(recorder, "command_submitted");
            var bound = Events(recorder, "investigation_bound");
            Check(submissions.Length == 5 && submissions[0].command == "  HeLp \t " &&
                submissions[0].commandVerb == "help" && submissions[1].commandVerb == "wat-ever" &&
                submissions[3].commandVerb == "inspect" && submissions[4].commandVerb == "inspect" &&
                submissions.All(e => e.timeSeconds == host.SimulationTimeSeconds),
                path + " exact text, canonical verb, timestamp and every attempted command");
            Check(bound.Length == 1 && bound[0].investigation.submissionSequence == submissions[4].sequence &&
                bound[0].investigation.kind == "inspect" && bound[0].investigation.inspectMode == "Verbose" &&
                bound[0].investigation.requestedVisibleIds.SequenceEqual(new[] { "A1", "b2" }) &&
                bound[0].investigation.resolvedConnectionIds.SequenceEqual(new[] { "a1", "b2" }),
                path + " successful multi-target verbose inspect binds canonical and requested identities");
            var failed = Events(recorder, "player_action").Single(e => e.command == "i " + alias);
            var reaction = recorder.CurrentLog.events.Single(e => e.type == "identity_alias_changed" &&
                e.attemptedIdentity == alias);
            Check(!failed.success && failed.connectionId == alias && reaction.actionSequence == failed.sequence &&
                reaction.sequence > failed.sequence && !bound.Any(e => e.investigation.submissionSequence == submissions[3].sequence),
                path + " alias failure keeps existing action-sequence and reactive identity provenance");

            host.StepSimulation(1f);
            Check(first.EmittedLogs.Count == 7 && second.EmittedLogs.Count == 0,
                path + " fixture has seven earned LOGS entries and one explicit empty connection: " +
                first.EmittedLogs.Count + "/" + second.EmittedLogs.Count + " lifecycle=" + first.Lifecycle +
                " work=" + first.CompletedWork + " time=" + host.SimulationTimeSeconds);
            int beforeCommands = recorder.SnapshotCount;
            Submit(terminal, "logs -n 2 a1");
            Submit(terminal, "logs b2");
            Submit(terminal, "logs b2");
            Submit(terminal, "logs -n 0 a1");
            Check(recorder.SnapshotCount == beforeCommands,
                path + " investigations and malformed commands add no full-network snapshots");
            Submit(terminal, "kill a1 b2");
            var after = recorder.CurrentLog.events;
            submissions = after.Where(e => e.type == "command_submitted").ToArray();
            bound = after.Where(e => e.type == "investigation_bound").ToArray();
            var tail = bound.Single(e => e.investigation.kind == "logs" &&
                e.investigation.resolvedConnectionIds[0] == "a1").investigation;
            Check(tail.submissionSequence == submissions.Single(e => e.command == "logs -n 2 a1").sequence &&
                tail.logsTailCount == 2 && tail.logsFirstSequence == 6 && tail.logsLastSequence == 7 &&
                !tail.logsEmpty && tail.requestedVisibleIds.SequenceEqual(new[] { "a1" }),
                path + " LOGS initial binding records exact selected tail range");
            var empty = bound.Where(e => e.investigation.kind == "logs" &&
                e.investigation.resolvedConnectionIds[0] == "b2").ToArray();
            Check(empty.Length == 2 && empty.All(e => e.investigation.logsTailCount == 5 &&
                e.investigation.logsEmpty && e.investigation.logsFirstSequence == -1 &&
                e.investigation.logsLastSequence == -1) &&
                empty.Select(e => e.investigation.submissionSequence).Distinct().Count() == 2,
                path + " repeated empty LOGS panels retain separate submission links");
            var kill = submissions.Single(e => e.command == "kill a1 b2");
            var actions = after.Where(e => e.type == "player_action" && e.command == "kill a1 b2").ToArray();
            Check(actions.Length == 2 && actions.All(e => e.success && e.sequence > kill.sequence) &&
                actions.Select(e => e.connectionId).SequenceEqual(new[] { "a1", "b2" }) &&
                submissions.Count(e => e.command == "kill a1 b2") == 1 &&
                !bound.Any(e => e.investigation.submissionSequence ==
                    submissions.Single(s => s.command == "logs -n 0 a1").sequence),
                path + " one multi-target submission, separate actions, malformed LOGS unbound");
            Submit(terminal, "k a1");
            Submit(terminal, "notifytest bad");
            var secondary = recorder.CurrentLog.events;
            Check(secondary.Any(e => e.type == "command_submitted" && e.command == "k a1" &&
                    e.commandVerb == "kill") &&
                secondary.Any(e => e.type == "player_action" && e.command == "k a1" && !e.success) &&
                secondary.Any(e => e.type == "command_submitted" && e.command == "notifytest bad" &&
                    e.commandVerb == "notifytest"),
                path + " failed repeated kill alias and malformed developer command are submitted");

            int beforeMark = recorder.SnapshotCount;
            Submit(terminal, "mark investigation checkpoint");
            Submit(terminal, "log save");
            var saved = recorder.CurrentLog;
            var marker = saved.events.Single(e => e.type == "marker");
            var markSubmit = saved.events.Single(e => e.type == "command_submitted" &&
                e.command == "mark investigation checkpoint");
            var saveSubmit = saved.events.Single(e => e.type == "command_submitted" && e.command == "log save");
            Check(marker.sequence == markSubmit.sequence + 1 &&
                saved.snapshots[marker.snapshotIndex].timeSeconds == markSubmit.timeSeconds &&
                recorder.SnapshotCount == beforeMark + 1 && saveSubmit.sequence > marker.sequence,
                path + " mark and save submissions precede their marker snapshot and flush boundary");
            Check(recorder.PeakPendingBytes <= ConnectionsRunJournal.DefaultCapacityBytes &&
                recorder.PeakPendingRecords <= ConnectionsRunJournal.DefaultCapacityRecords,
                path + " command telemetry stays inside existing bounded journal queue");
            Submit(terminal, "restart");
            var old = recorder.CurrentLog;
            Check(old.events.Last(e => e.type == "command_submitted").command == "restart" &&
                old.events.Select(e => e.sequence).SequenceEqual(Enumerable.Range(1, old.events.Count)),
                path + " restart submission is in the old ordered event stream");
            recorder.EndRun();
            string journal = recorder.JournalPath;
            string alternate = Path.Combine(Path.GetDirectoryName(journal),
                "command-recording-export-" + Guid.NewGuid().ToString("N") + ".json");
            try
            {
                ConnectionsJournalExport.Convert(journal, alternate);
                var converted = JsonUtility.FromJson<ConnectionsRunLog>(File.ReadAllText(alternate));
                Check(converted.events.Count == old.events.Count &&
                    converted.events.Select(JsonUtility.ToJson).SequenceEqual(old.events.Select(JsonUtility.ToJson)) &&
                    converted.snapshots.Count == old.snapshots.Count,
                    path + " incremental journal and independent export preserve ordered command/provenance events");
            }
            finally { if (File.Exists(alternate)) File.Delete(alternate); }
            File.WriteAllText(Evidence + "/" + host.gameObject.scene.name + "-events.json",
                JsonUtility.ToJson(new CommandEvidence { events = old.events.Where(e =>
                    e.type == "command_submitted" || e.type == "investigation_bound" ||
                    e.type == "player_action" || e.type == "identity_alias_changed" &&
                    e.attemptedIdentity != null || e.type == "marker")
                    .Select(e => new CommandEvidenceEntry { sequence = e.sequence,
                        timeSeconds = e.timeSeconds, type = e.type, command = e.command,
                        commandVerb = e.commandVerb, investigation = e.investigation,
                        connectionId = e.connectionId, success = e.success,
                        actionSequence = e.actionSequence, attemptedIdentity = e.attemptedIdentity,
                        note = e.note }).ToArray() }, true));
            int finalizedCount = recorder.EventCount;
            Submit(terminal, "log save");
            Check(recorder.EventCount == finalizedCount && !recorder.IsRecording &&
                recorder.OutputPath == firstPath, path + " finalized recording stays closed on log save");
            recorder.BeginRun();
            Check(recorder.IsRecording && recorder.OutputPath != firstPath,
                path + " next recording owns a distinct path after restart boundary");
            long serializedBefore = recorder.SerializedCharacters;
            int snapshotsBefore = recorder.SnapshotCount;
            var timer = System.Diagnostics.Stopwatch.StartNew();
            for (int n = 0; n < 100; n++)
                recorder.RecordCommandSubmitted("performance sample " + n, "performance");
            timer.Stop();
            Check(recorder.IsRecording && recorder.EventCount == 100 &&
                recorder.SnapshotCount == snapshotsBefore &&
                recorder.PeakPendingBytes <= ConnectionsRunJournal.DefaultCapacityBytes &&
                recorder.PeakPendingRecords <= ConnectionsRunJournal.DefaultCapacityRecords,
                path + " 100 scoped submission appends stay bounded with no snapshots (" +
                timer.ElapsedMilliseconds + " ms; " +
                (recorder.SerializedCharacters - serializedBefore) + " serialized characters)");
            recorder.RecordingEnabled = false;
            int beforeDisabledSubmit = recorder.EventCount;
            Submit(terminal, "help");
            Check(!recorder.IsRecording && recorder.EventCount == beforeDisabledSubmit,
                path + " disabled recorder accepts no submissions");
            recorder.EndRun();
        }

        [Serializable] private sealed class CommandEvidence { public CommandEvidenceEntry[] events; }
        [Serializable] private sealed class CommandEvidenceEntry
        {
            public int sequence, actionSequence;
            public float timeSeconds;
            public string type, command, commandVerb, connectionId, attemptedIdentity, note;
            public bool success;
            public InvestigationRecord investigation;
        }
    }
}
