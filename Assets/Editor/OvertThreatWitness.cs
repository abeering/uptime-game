using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class OvertThreatWitness
    {
        private const string Evidence = "Docs/Review/ConnectionsOvertThreatsV1";
        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        [MenuItem("Tools/Connections/Run Overt Threat Witness")]
        public static void Run()
        {
            var rows = new List<string> {
                "scene,seed,signature,secondary,structure,target,normal_load,productive_load,peak_excess,peak_total,matched_legitimate,peak_ratio,signature_ratio,target_capacity,onset,visible_at,post_excursion_seconds,conservative_seconds,nominal_seconds,work_added"
            };
            var carrierRows = new List<string> { "scene,carrier,behavior,count" };
            foreach (string scene in CanonicalSceneAuthoring.Scenes)
            {
                EditorSceneManager.OpenScene(scene);
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                host.enabled = false;
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                traffic.RandomizeSeed = false;
                traffic.AutoGenerationEnabled = false;
                bool small = scene == CanonicalSceneAuthoring.Scenes[0];
                Check(traffic.InfectorHighLoadWeight == 35f &&
                    traffic.InfectorWavingWeight == (small ? 25f : 20f) &&
                    traffic.InfectorSpikingWeight == (small ? 25f : 20f) &&
                    traffic.InfectorOverloadWeight == 15f &&
                    traffic.InfectorLowLoadWeight == (small ? 0f : 3f) &&
                    traffic.InfectorOperationWeight == (small ? 0f : 5f) &&
                    traffic.InfectorWorkLongWeight == (small ? 0f : 2f),
                    "canonical overt signature weights");
                foreach (InfectorSignature first in new[] { InfectorSignature.HighLoad,
                    InfectorSignature.LowLoad, InfectorSignature.Spiking,
                    InfectorSignature.Overload, InfectorSignature.Waving })
                foreach (InfectorSignature second in new[] { InfectorSignature.HighLoad,
                    InfectorSignature.LowLoad, InfectorSignature.Spiking,
                    InfectorSignature.Overload, InfectorSignature.Waving })
                {
                    bool rejected = false;
                    try { traffic.GenerateInfectorPlanForWitness(0f,
                        InfectorStructure.Standard, first, second); }
                    catch (ArgumentException) { rejected = true; }
                    Check(rejected, "multiple LOAD signatures were accepted");
                }
                foreach (InfectorSignature temporalSignature in new[] {
                    InfectorSignature.Spiking, InfectorSignature.Overload })
                {
                    bool foundAppend = false;
                    for (int seed = 700; seed < 730 && !foundAppend; seed++)
                    {
                        traffic.Seed = seed;
                        host.ResetSimulation();
                        ConnectionSpawnPlan plan = traffic.GenerateInfectorPlanForWitness(0f,
                            InfectorStructure.Standard, temporalSignature,
                            InfectorSignature.OperationDeviation);
                        if (plan.Operations.Length !=
                            plan.GenerationTrace.normalOperations.Length + 1) continue;
                        foundAppend = true;
                        Check(plan.Operations.SelectMany(o => o.Behaviors).Count(b =>
                            b.NonproductiveLoad && b.Id == temporalSignature.ToString().ToUpperInvariant()) == 1,
                            "appended operation copied a selected temporal behavior");
                    }
                    Check(foundAppend, "operation deviation append was not sampled");
                }
                foreach (int seed in new[] { 1701, 1702, 3141, 9001, 42, 2026, 2046222214, 1061150862 })
                {
                    traffic.Seed = seed;
                    host.ResetSimulation();
                    for (int i = 0; i < 128; i++)
                    {
                        ConnectionSpawnPlan plan = traffic.GenerateInfectorPlanForWitness(i);
                        InfectorGenerationRecord record = plan.GenerationTrace.infector;
                        Check(record != null && plan.Operations.Last().EffectOnCompletion ==
                            CompletionEffect.InfectionDelivery, "missing INFECTOR delivery");
                        Check(record.normalSourceOperationIndexes.Length == plan.Operations.Length &&
                            record.normalSourceOperationIndexes.All(source => source >= 0 &&
                                source < plan.GenerationTrace.normalOperations.Length),
                            "normal operation provenance missing");
                        if (record.structure == "DELAYED")
                        {
                            Check(plan.Operations.Length == plan.GenerationTrace.normalOperations.Length + 1,
                                "DELAYED preparation length");
                            for (int op = 0; op < plan.GenerationTrace.normalOperations.Length; op++)
                                Check(plan.Operations[op].TotalWork ==
                                    plan.GenerationTrace.normalOperations[op].totalWork &&
                                    plan.Operations[op].DesiredLoad ==
                                    plan.GenerationTrace.normalOperations[op].desiredLoad,
                                    "DELAYED preparation changed");
                        }
                        bool temporal = record.primarySignature == "spiking" ||
                            record.primarySignature == "overload" || record.primarySignature == "waving" ||
                            record.secondarySignature == "spiking" ||
                            record.secondarySignature == "overload" || record.secondarySignature == "waving";
                        if (temporal)
                        {
                            Check(record.finalConservativeDeliverySeconds >= 24.999f,
                                "temporal delivery shorter than minimum");
                            Check(record.temporalOperationIndex >= 0 &&
                                record.temporalPostExcursionSeconds >= 1.999f,
                                "temporal excursion has no meaningful stage window");
                            foreach (GeneratedKeywordSelection selected in plan.GenerationTrace.selectedKeywords)
                                Check(plan.Operations[selected.operationIndex].Behaviors.Any(b =>
                                    b.Id == selected.behaviorId && b.NonproductiveLoad),
                                    "selected temporal behavior missing or productive");
                        }
                        float PeakExcess(OperationStage operation) => operation.Behaviors
                            .Where(b => b.NonproductiveLoad).Select(b => b.Kind ==
                                ConnectionBehaviorKind.Waving ? b.MaximumLoadOffset : b.LoadDelta)
                            .DefaultIfEmpty(0f).Max();
                        int peakIndex = Enumerable.Range(0, plan.Operations.Length)
                            .OrderByDescending(op => plan.Operations[op].DesiredLoad +
                                PeakExcess(plan.Operations[op])).First();
                        OperationStage peak = plan.Operations[peakIndex];
                        float normalLoad = plan.GenerationTrace.normalOperations[
                            record.normalSourceOperationIndexes[peakIndex]].desiredLoad;
                        float peakExcess = PeakExcess(peak);
                        float peakTotal = peak.DesiredLoad + peakExcess;
                        float matchedLegitimate = normalLoad * traffic.LegitimateWorkloadMultiplier;
                        float capacity = host.Nodes.Single(n => n.View == plan.Target).LoadCapacity;
                        float signatureRatio = Enumerable.Range(0, plan.Operations.Length)
                            .Max(op => (plan.Operations[op].DesiredLoad +
                                PeakExcess(plan.Operations[op])) /
                                (plan.GenerationTrace.normalOperations[
                                    record.normalSourceOperationIndexes[op]].desiredLoad *
                                    traffic.LegitimateWorkloadMultiplier));
                        float onset = plan.Operations.SelectMany(o => o.Behaviors)
                            .Where(b => b.NonproductiveLoad)
                            .Select(b => b.Kind == ConnectionBehaviorKind.Spiking ?
                                b.SpikeInitialDelaySeconds : b.StartAfterSeconds)
                            .DefaultIfEmpty(0f).Min();
                        rows.Add(string.Join(",", scene, seed, record.primarySignature,
                            record.secondarySignature, record.structure, plan.Target.NodeId,
                            normalLoad.ToString("R"), peak.DesiredLoad.ToString("R"),
                            peakExcess.ToString("R"), peakTotal.ToString("R"),
                            matchedLegitimate.ToString("R"),
                            (peakTotal / matchedLegitimate).ToString("R"),
                            signatureRatio.ToString("R"), capacity.ToString("R"),
                            onset.ToString("R"), record.temporalVisibleAtSeconds.ToString("R"),
                            record.temporalPostExcursionSeconds.ToString("R"),
                            record.finalConservativeDeliverySeconds.ToString("R"),
                            record.finalNominalDeliverySeconds.ToString("R"),
                            record.deliveryWindowWorkAdded.ToString("R")));
                    }
                    host.ResetSimulation();
                    string first = JsonUtility.ToJson(traffic.GenerateInfectorPlanForWitness(0).GenerationTrace);
                    host.ResetSimulation();
                    Check(first == JsonUtility.ToJson(traffic.GenerateInfectorPlanForWitness(0).GenerationTrace),
                        "INFECTOR seeded replay");
                }
                foreach (InfectorSignature signature in new[] { InfectorSignature.Spiking,
                    InfectorSignature.Overload, InfectorSignature.Waving })
                {
                    traffic.Seed = 1701;
                    host.ResetSimulation();
                    ConnectionSpawnPlan plan = traffic.GenerateInfectorPlanForWitness(0f,
                        InfectorStructure.Delayed, signature, InfectorSignature.None,
                        InfectionKind.PhantomLoad);
                    LogicalConnectionState state = host.RegisterConnection(
                        LogicalConnectionDefinition.FromPlan(plan));
                    float initialWork = state.CompletedWork;
                    bool sawExcess = false;
                    while (!state.IsComplete && host.SimulationTimeSeconds < 180f)
                    {
                        host.StepSimulation(.1f);
                        sawExcess |= state.NonproductiveRequestedLoad > .1f;
                        if (sawExcess)
                            Check(state.CompletedWork > initialWork &&
                                state.ActualWorkRate <= state.ProductiveRequestedLoad + .01f,
                                "excess LOAD accelerated WORK");
                    }
                    Check(sawExcess && state.Resolution == ConnectionResolution.Completed &&
                        host.Infections.Count == 1, "temporal INFECTOR did not deliver");
                }
                traffic.Seed = 1701;
                host.ResetSimulation();
                Check(traffic.GeneratePayloadLauncherPlan(0f).Operations[0].Behaviors.Length == 0,
                    "explicit launcher changed");
                Check(traffic.GeneratePortScanPlan(0f, 2f, 14f, 10f).Operations[0].Behaviors.Length == 0,
                    "explicit scan changed");
                Check(traffic.GenerateDuelCarrierPlan(0f).Operations[0].Behaviors.Length == 0,
                    "explicit intrusion changed");
                foreach (ConnectionSpawnPlan carrier in new[] {
                    traffic.GeneratePayloadLauncherPlan(0f, true),
                    traffic.GeneratePortScanPlan(0f, 2f, 14f, 10f, overtBehavior: true),
                    traffic.GenerateDuelCarrierPlan(0f, overtBehavior: true) })
                {
                    Check(carrier.GenerationTrace.selectedKeywords.Length == 1 &&
                        carrier.Operations[0].Behaviors.Single().NonproductiveLoad &&
                        carrier.Operations[0].TotalWork ==
                            carrier.GenerationTrace.normalOperations[0].totalWork,
                        "ambient carrier behavior or duration missing");
                }
                foreach (int carrierKind in new[] { 0, 1, 2 })
                {
                    host.ResetSimulation();
                    host.Recorder.RecordingEnabled = true;
                    host.Recorder.BeginRun();
                    if (carrierKind == 0)
                    {
                        TrafficConfiguration metadata = host.Recorder.CurrentLog.run.traffic;
                        Check(metadata.infectorSpikingWeight == traffic.InfectorSpikingWeight &&
                            metadata.infectorOverloadWeight == traffic.InfectorOverloadWeight &&
                            metadata.overtThreatTuning != null &&
                            metadata.overtThreatTuning.highLoadMultiplier[0] == 4f &&
                            metadata.overtThreatTuning.highLoadMultiplier[1] == 5f,
                            "run metadata omitted overt tuning");
                    }
                    ConnectionSpawnPlan carrier = carrierKind == 0 ?
                        traffic.GeneratePayloadLauncherPlan(0f, true) : carrierKind == 1 ?
                        traffic.GeneratePortScanPlan(0f, 2f, 14f, 10f, overtBehavior: true) :
                        traffic.GenerateDuelCarrierPlan(0f, overtBehavior: true);
                    CompletionEffect emitted = CompletionEffect.None;
                    Action<ConnectionEffectOccurrence> observe = occurrence =>
                    {
                        if (occurrence.ConnectionId == carrier.ConnectionId)
                            emitted = occurrence.Type;
                    };
                    host.EffectOccurred += observe;
                    LogicalConnectionState state = host.RegisterConnection(
                        LogicalConnectionDefinition.FromPlan(carrier));
                    bool sawExcess = false;
                    while (!state.IsComplete && host.SimulationTimeSeconds < 50f)
                    {
                        host.StepSimulation(.1f);
                        sawExcess |= state.NonproductiveRequestedLoad > .1f;
                    }
                    Check(sawExcess && state.Resolution == ConnectionResolution.Completed,
                        "ambient carrier did not complete after excess LOAD");
                    host.EffectOccurred -= observe;
                    Check(emitted == carrier.Operations[0].EffectOnCompletion,
                        "ambient carrier completion effect was not emitted");
                    Check(carrierKind == 0 ? host.Payloads.Payloads.Count > 0 :
                        carrierKind == 1 ? host.ConditionFor(carrier.Target,
                            ConditionKind.PortScanned) != null :
                        true, "ambient carrier applied effect missing: " + carrierKind);
                }
                foreach (int carrierKind in new[] { 0, 1, 2 })
                {
                    traffic.Seed = 1701;
                    host.ResetSimulation();
                    var counts = new Dictionary<ConnectionBehaviorKind, int>();
                    for (int i = 0; i < 120; i++)
                    {
                        ConnectionSpawnPlan carrier = carrierKind == 0 ?
                            traffic.GeneratePayloadLauncherPlan(i, true) : carrierKind == 1 ?
                            traffic.GeneratePortScanPlan(i, 2f, 14f, 10f, overtBehavior: true) :
                            traffic.GenerateDuelCarrierPlan(i, overtBehavior: true);
                        ConnectionBehaviorKind kind = carrier.Operations[0].Behaviors.Last().Kind;
                        TimedModifierBehaviorDefinition behavior = carrier.Operations[0].Behaviors.Last();
                        float load = kind == ConnectionBehaviorKind.Waving ?
                            behavior.MaximumLoadOffset : behavior.LoadDelta;
                        float onset = kind == ConnectionBehaviorKind.Spiking ?
                            behavior.SpikeInitialDelaySeconds : behavior.StartAfterSeconds;
                        Check(behavior.NonproductiveLoad && load >= 3f && load <= 5f &&
                            onset >= .5f && onset <= 1.5f &&
                            (kind != ConnectionBehaviorKind.Spiking ||
                                behavior.NormalIntervalSeconds == 2f &&
                                behavior.ElevatedIntervalSeconds == 2f) &&
                            (kind != ConnectionBehaviorKind.Waving ||
                                behavior.MinimumLoadOffset == 0f &&
                                behavior.WavePeriodSeconds >= 4f &&
                                behavior.WavePeriodSeconds <= 6f),
                            "carrier magnitude, onset or rhythm outside configured range");
                        counts[kind] = counts.TryGetValue(kind, out int count) ? count + 1 : 1;
                    }
                    foreach (ConnectionBehaviorKind kind in new[] { ConnectionBehaviorKind.Spiking,
                        ConnectionBehaviorKind.Overload, ConnectionBehaviorKind.Waving })
                    {
                        int count = counts.TryGetValue(kind, out int value) ? value : 0;
                        Check(count > 20 && count < 60, "carrier behavior selection not balanced");
                        carrierRows.Add(string.Join(",", scene, carrierKind == 0 ?
                            "payload-launcher" : carrierKind == 1 ? "reconnaissance" :
                            "intrusion", kind, count));
                    }
                }
            }
            Directory.CreateDirectory(Evidence);
            File.WriteAllLines(Evidence + "/generated-samples.csv", rows);
            File.WriteAllLines(Evidence + "/carrier-selection.csv", carrierRows);
            Debug.Log("OvertThreatWitness PASS: " + (rows.Count - 1) + " generated INFECTOR samples and controlled behavior checks.");
        }
    }
}
