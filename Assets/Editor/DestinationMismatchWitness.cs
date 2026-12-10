using System;
using System.Linq;
using System.Reflection;
using Uptime.Connections;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class DestinationMismatchWitness
    {
        [MenuItem("Tools/Connections/Run Destination Mismatch Witness")]
        public static void Run()
        {
            foreach (string scene in new[] { "Connections", "ConnectionsAdvanced" })
                CheckScene(scene);
            Debug.Log("DestinationMismatchWitness PASS: Small and Advanced eligibility, " +
                "ordinary operations, composition, retargeting, fallback, and recording.");
        }

        private static void CheckScene(string scene)
        {
            EditorSceneManager.OpenScene("Assets/Scenes/" + scene + ".unity");
            var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var traffic = UnityEngine.Object.FindFirstObjectByType<ConnectionTrafficDirector>();
            var recorder = UnityEngine.Object.FindFirstObjectByType<ConnectionsRunRecorder>();
            Check(host != null && traffic != null && recorder != null, scene + " bindings");
            Check(traffic.InfectorDestinationMismatchWeight == 10f, scene + " serialized weight");
            FieldInfo weights = Field("ambientWeightOverrides");
            FieldInfo targets = Field("purposeTargetOverrides");
            FieldInfo mismatchWeight = Field("infectorDestinationMismatchWeight");
            var oldWeights = weights.GetValue(traffic);
            var oldTargets = targets.GetValue(traffic);
            var oldMismatchWeight = mismatchWeight.GetValue(traffic);
            try
            {
                traffic.AutoGenerationEnabled = false;
                traffic.RandomizeSeed = false;
                traffic.Seed = 1701;
                host.SetRunMode(ConnectionRunMode.Generated);
                foreach (ConnectionTrafficProfile purpose in traffic.Profiles.Where(p => p.purposeTemplate))
                {
                    weights.SetValue(traffic, traffic.Profiles.Where(p => p.purposeTemplate)
                        .Select(p => new AmbientWeightOverride
                            { profileId = p.id, weight = p.id == purpose.id ? 1f : 0f }).ToArray());
                    host.ResetSimulation();
                    ConnectionSpawnPlan plan = traffic.GenerateInfectorPlanForWitness(0f,
                        InfectorStructure.Standard, InfectorSignature.DestinationMismatch,
                        InfectorSignature.None, InfectionKind.PhantomLoad);
                    Check(plan != null, scene + " forced mismatch " + purpose.id);
                    host.ValidatePlan(plan);
                    ConnectionGenerationTrace trace = plan.GenerationTrace;
                    Check(trace.purposeId == purpose.id &&
                        trace.anomalies.SequenceEqual(new[] { "destination-mismatch" }) &&
                        trace.infector.primarySignature == "destination-mismatch" &&
                        trace.originalDestinationId != trace.mismatchedDestinationId &&
                        trace.mismatchedDestinationId == plan.Target.NodeId &&
                        trace.finalDestinationId == plan.Target.NodeId &&
                        trace.finalRouteNodeIds.SequenceEqual(plan.Route.Select(n => n.NodeId)) &&
                        trace.legitimateDestinationIds.SequenceEqual(traffic.EffectiveTargetIds(purpose)) &&
                        !trace.legitimateDestinationIds.Contains(plan.Target.NodeId) &&
                        trace.normalOperations.Length == plan.Operations.Length &&
                        plan.Operations.Select(o => o.DesiredLoad).SequenceEqual(
                            trace.normalOperations.Select(o => o.desiredLoad)) &&
                        plan.Operations.Select(o => o.Operation.ToString()).SequenceEqual(
                            trace.normalOperations.Select(o => o.kind)),
                        scene + " concrete mismatch preserves baseline " + purpose.id);
                    Check(plan.Operations.Last().TotalWork + .001f >=
                        trace.normalOperations.Last().totalWork &&
                        trace.infector.finalNominalDeliverySeconds + .001f >=
                        traffic.InfectorMinDeliverySeconds,
                        scene + " delivery window remains authoritative");
                    ConnectionSpawnPlan secondary = traffic.GenerateInfectorPlanForWitness(1f,
                        InfectorStructure.Standard, InfectorSignature.DestinationMismatch,
                        InfectorSignature.WorkLong, InfectionKind.PhantomLoad);
                    Check(secondary.GenerationTrace.anomalies.SequenceEqual(new[]
                        { "destination-mismatch", "work-deviation" }),
                        scene + " compatible secondary anomaly");
                    NodeView[] legal = traffic.EligibleDirectiveTargets(plan);
                    Check(legal.All(n => !trace.legitimateDestinationIds.Contains(n.NodeId)),
                        scene + " BREACH cannot erase mismatch");
                    if (legal.Length > 0)
                    {
                        ConnectionSpawnPlan redirected = traffic.RetargetHostilePlan(plan,
                            legal[0].NodeId);
                        Check(redirected.GenerationTrace.mismatchedDestinationId ==
                            trace.mismatchedDestinationId &&
                            redirected.GenerationTrace.finalDestinationId == redirected.Target.NodeId &&
                            redirected.GenerationTrace.finalRouteNodeIds.SequenceEqual(
                                redirected.Route.Select(n => n.NodeId)),
                            scene + " retargeted provenance");
                    }
                }
                ConnectionTrafficProfile chosen = traffic.Profiles.First(p => p.purposeTemplate);
                weights.SetValue(traffic, traffic.Profiles.Where(p => p.purposeTemplate)
                    .Select(p => new AmbientWeightOverride
                        { profileId = p.id, weight = p.id == chosen.id ? 1f : 0f }).ToArray());
                string secondTarget = host.Nodes.Where(n => traffic.IsInternalNode(n?.View))
                    .Select(n => n.View.NodeId)
                    .First(id => !traffic.EffectiveTargetIds(chosen).Contains(id));
                string firstTarget = traffic.EffectiveTargetIds(chosen)[0];
                targets.SetValue(traffic, new[] { new PurposeTargetOverride
                    { purposeId = chosen.id, eligibleTargetIds = new[] { firstTarget, secondTarget } } });
                host.ResetSimulation();
                ConnectionSpawnPlan multiple = traffic.GenerateInfectorPlanForWitness(0f,
                    InfectorStructure.Standard, InfectorSignature.DestinationMismatch,
                    InfectorSignature.None);
                Check(multiple.GenerationTrace.legitimateDestinationIds.Length == 2 &&
                    !multiple.GenerationTrace.legitimateDestinationIds.Contains(multiple.Target.NodeId),
                    scene + " all destinations in a multi-target PURPOSE are excluded");
                targets.SetValue(traffic, oldTargets);
                host.ResetSimulation();
                int naturalPrimary = 0;
                for (int i = 0; i < 180; i++)
                {
                    ConnectionSpawnPlan natural = traffic.GenerateInfectorPlanForWitness(i);
                    if (natural.GenerationTrace.infector.primarySignature == "destination-mismatch")
                    {
                        naturalPrimary++;
                        Check(!natural.GenerationTrace.legitimateDestinationIds.Contains(
                            natural.Target.NodeId), scene + " natural mismatch destination");
                    }
                }
                Check(naturalPrimary > 0, scene + " natural primary mismatch selection");
                traffic.Seed = 1701;
                host.ResetSimulation();
                string[] firstReplay = Enumerable.Range(0, 20)
                    .Select(i => JsonUtility.ToJson(traffic.GenerateInfectorPlanForWitness(i)
                        .GenerationTrace)).ToArray();
                host.ResetSimulation();
                string[] secondReplay = Enumerable.Range(0, 20)
                    .Select(i => JsonUtility.ToJson(traffic.GenerateInfectorPlanForWitness(i)
                        .GenerationTrace)).ToArray();
                Check(firstReplay.SequenceEqual(secondReplay),
                    scene + " seeded generation trace replay");
                recorder.BeginRun();
                var options = new ConnectionSpawnOverrides(ManualObjective.Delivery,
                    forceDestinationMismatch: true);
                ConnectionSpawnPlan combined = traffic.QueueProfile(chosen.id, options,
                    idMasked: true);
                Check(combined.IdentityMode == ConnectionIdentityMode.Masked &&
                    combined.GenerationTrace.infector.primarySignature == "destination-mismatch" &&
                    recorder.CurrentLog.events.Any(e => e.type == "plan_queued" &&
                        e.connectionId == combined.ConnectionId &&
                        e.definition.identityMode == "Masked" &&
                        e.generation.mismatchedDestinationId == combined.Target.NodeId),
                    scene + " developer combined reproduction and recorder");
                recorder.EndRun();

                string[] allInternal = host.Nodes.Where(n =>
                    traffic.IsInternalNode(n?.View)).Select(n => n.View.NodeId).ToArray();
                targets.SetValue(traffic, new[] { new PurposeTargetOverride
                    { purposeId = chosen.id, eligibleTargetIds = allInternal } });
                host.ResetSimulation();
                bool unavailable = false;
                try { traffic.GenerateInfectorPlanForWitness(0f,
                    InfectorStructure.Standard, InfectorSignature.DestinationMismatch,
                    InfectorSignature.None); }
                catch (InvalidOperationException) { unavailable = true; }
                Check(unavailable, scene + " unavailable forced signature fails cleanly");

                targets.SetValue(traffic, oldTargets);
                mismatchWeight.SetValue(traffic, 0f);
                host.ResetSimulation();
                for (int i = 0; i < 120; i++)
                {
                    ConnectionSpawnPlan plan = traffic.GenerateInfectorPlanForWitness(i);
                    Check(!plan.GenerationTrace.anomalies.Contains("destination-mismatch"),
                        scene + " zero weight excludes natural mismatch");
                }
            }
            finally
            {
                recorder.EndRun();
                weights.SetValue(traffic, oldWeights);
                targets.SetValue(traffic, oldTargets);
                mismatchWeight.SetValue(traffic, oldMismatchWeight);
                host.ResetSimulation();
            }
        }

        private static FieldInfo Field(string name) =>
            typeof(ConnectionTrafficDirector).GetField(name,
                BindingFlags.Instance | BindingFlags.NonPublic) ??
            throw new InvalidOperationException("Missing field " + name);

        private static void Check(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(
                "DestinationMismatchWitness: " + message);
        }
    }
}
