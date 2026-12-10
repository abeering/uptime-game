using System;
using System.Collections;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class RunDirectorWitness
    {
        private static void Check(bool condition, string label)
        {
            if (!condition) throw new Exception("Run V0 witness: " + label);
            Debug.Log("PASS Run V0: " + label);
        }

        private static void Near(float actual, float expected, string label)
        {
            Check(Math.Abs(actual - expected) < .002f, label +
                " expected " + expected + " observed " + actual);
        }

        [MenuItem("Tools/Connections/Run Run V0 Witness")]
        public static void Run()
        {
            var config = new RunConfiguration { randomizeRunSeed = false };
            ShiftSettings first = RunDirector.Resolve(config, 1701, 1);
            ShiftSettings second = RunDirector.Resolve(config, 1701, 2);
            ShiftSettings third = RunDirector.Resolve(config, 1701, 3);
            ShiftSettings fifth = RunDirector.Resolve(config, 1701, 5);
            ShiftSettings sixth = RunDirector.Resolve(config, 1701, 6);
            Near(first.legitimateMeanSeconds, 23.225807f, "first legitimate mean");
            Near(first.hostileMeanSeconds, 45f, "first hostile mean");
            Near(first.creditTarget, 800f, "first CREDIT");
            Near(second.legitimateMeanSeconds, 18.580646f, "second legitimate mean");
            Near(second.hostileMeanSeconds, 36f, "second hostile mean");
            Near(second.creditTarget, 1000f, "second CREDIT");
            Near(fifth.legitimateMeanSeconds, 9.51329f, "fifth legitimate mean");
            Near(fifth.hostileMeanSeconds, 18.432f, "fifth hostile mean");
            Near(fifth.creditTarget, 1953.125f, "fifth CREDIT");
            Check(third.topology == RunTopology.Advanced && second.topology == RunTopology.Small,
                "expansion at shift three");
            Check(sixth.shiftNumber == 6 && sixth.creditTarget > fifth.creditTarget,
                "advancement continues past five");
            Check(RunDirector.Resolve(config, 1701, 5).shiftSeed == fifth.shiftSeed &&
                RunDirector.Resolve(config, 1701, 5).creditTarget == fifth.creditTarget,
                "direct entry equals sequential resolution");
            config.legitimateGrowth = config.hostileGrowth = config.eventGrowth = config.creditGrowth = 0;
            ShiftSettings zero = RunDirector.Resolve(config, 1701, 5);
            Near(zero.legitimateMeanSeconds, first.legitimateMeanSeconds, "zero growth legitimate mean");
            Near(zero.eventGapMinSeconds, 65f, "zero growth company gap");
            Near(zero.creditTarget, 800f, "zero growth CREDIT");
            config.topologyPolicy = RunTopologyPolicy.FixedSmall;
            Check(RunDirector.Resolve(config, 1701, 6).topology == RunTopology.Small,
                "fixed Small later shift");
            config.topologyPolicy = RunTopologyPolicy.FixedAdvanced;
            Check(RunDirector.Resolve(config, 1701, 1).topology == RunTopology.Advanced,
                "fixed Advanced first shift");
            bool rejected = false;
            try { RunDirector.Resolve(new RunConfiguration(), 1701, 10000); }
            catch (ArgumentOutOfRangeException) { rejected = true; }
            Check(rejected, "nonfinite effective settings rejected");
            bool confirmationReleased = false;
            Check(!RunDirector.AcceptFreshConfirmation(ref confirmationReleased, true, true),
                "held final command Enter cannot confirm preparation");
            Check(!RunDirector.AcceptFreshConfirmation(ref confirmationReleased, false, false) &&
                confirmationReleased, "release arms the next confirmation");
            Check(RunDirector.AcceptFreshConfirmation(ref confirmationReleased, true, true) &&
                !RunDirector.AcceptFreshConfirmation(ref confirmationReleased, true, true),
                "fresh Enter confirms exactly once");
            foreach (string path in new[] { "Assets/Scenes/Connections.unity", "Assets/Scenes/ConnectionsAdvanced.unity" })
            {
                EditorSceneManager.OpenScene(path);
                var host = UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                var run = host.GetComponent<RunDirector>();
                Check(run != null && !run.RunEnabled, path + " retains standalone default");
                Check(UnityEngine.Object.FindFirstObjectByType<Terminal>() != null,
                    path + " has terminal workspace");
                var effective = RunDirector.Resolve(new RunConfiguration(), 1701,
                    path.Contains("Advanced") ? 5 : 2);
                var traffic = host.GetComponent<ConnectionTrafficDirector>();
                var company = host.GetComponent<CompanyOperationsDirector>();
                traffic.SetRunDemand(effective.legitimateMeanSeconds,
                    effective.hostileMeanSeconds, effective.shiftSeed);
                host.SetShiftWorkTarget(effective.creditTarget);
                company.ApplyRunSettings(effective);
                host.ResetSimulation();
                Check(company.CurrentShiftPlan?.Events.Count == 20,
                    path + " composes the bounded company manifest");
                Check(company.CurrentShiftPlan.Events[0].StartsAtSeconds >= 45 &&
                    company.CurrentShiftPlan.Events[0].StartsAtSeconds <= 60,
                    path + " preserves first event timing");
                float gap = company.CurrentShiftPlan.Events[1].StartsAtSeconds -
                    company.CurrentShiftPlan.Events[0].StartsAtSeconds;
                Check(gap >= effective.eventGapMinSeconds - .001f &&
                    gap <= effective.eventGapMaxSeconds + .001f,
                    path + " scales subsequent company gap");
                company.Schedule(new CompanyEventPlan("run-cap-check", 100f,
                    new CompanyEventInstruction { id = "cap", kind = CompanyInstructionKind.AcquireAmbientCap,
                        capId = "test", capMeanSeconds = 80f }));
                var pending = (IEnumerable)typeof(CompanyOperationsDirector).GetField("pending",
                    BindingFlags.Instance | BindingFlags.NonPublic).GetValue(company);
                float scheduledCap = -1;
                foreach (object item in pending)
                {
                    if ((string)item.GetType().GetField("EventId").GetValue(item) != "run-cap-check") continue;
                    var instruction = (CompanyEventInstruction)item.GetType().GetField("Instruction").GetValue(item);
                    scheduledCap = instruction.capMeanSeconds;
                    break;
                }
                Near(scheduledCap, 80f / effective.legitimateMultiplier,
                    path + " scales event-owned ambient mean cap");
                host.StepSimulation(4f);
                host.PrepareSimulation();
                Check(host.SimulationTimeSeconds == 0 && host.RuntimeConnections.Count == 0 &&
                    host.Infections.Count == 0 && host.ActiveClean == null && host.ActiveScan == null &&
                    host.ProbedLink == null && host.OverclockedNode == null &&
                    host.CreditedWork == 0 && traffic.BusinessDemand.arrived == 0 &&
                    company.PendingInstructionCount == 0,
                    path + " preparation clears operational state without starting company work");
            }
            Debug.Log("Run V0 witness passed.");
        }
    }
}
