using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public enum CompanyInstructionKind { InstantMessage, AcquireAmbientCap, SpawnLegitimate, ReleaseAmbientCap }

    [Serializable] public struct CompanyEventInstruction
    {
        public string id;
        public float afterSeconds;
        public CompanyInstructionKind kind;
        public string purposeId, capId, message;
        public int quantity;
        public float importantChance, capMeanSeconds;
    }

    // Concrete immutable schedule. Instructions are values, not references to Inspector tuning.
    public sealed class CompanyEventPlan
    {
        public string Id { get; }
        public string EventTypeId { get; }
        public float StartsAtSeconds { get; }
        public IReadOnlyList<CompanyEventInstruction> Instructions { get; }
        public CompanyEventPlan(string id, float startsAtSeconds, params CompanyEventInstruction[] instructions)
            : this(id, id, startsAtSeconds, instructions) { }
        public CompanyEventPlan(string id, string eventTypeId, float startsAtSeconds, params CompanyEventInstruction[] instructions)
        {
            if (string.IsNullOrWhiteSpace(eventTypeId)) throw new ArgumentException("Event type needs a stable ID.");
            if (string.IsNullOrWhiteSpace(id) || !float.IsFinite(startsAtSeconds) || startsAtSeconds < 0 || instructions == null)
                throw new ArgumentException("A company plan needs an ID, nonnegative start and instructions.");
            var names = new HashSet<string>(StringComparer.Ordinal);
            foreach (var i in instructions)
                if (string.IsNullOrWhiteSpace(i.id) || !names.Add(i.id) || !float.IsFinite(i.afterSeconds) || i.afterSeconds < 0 || !float.IsFinite(startsAtSeconds+i.afterSeconds) ||
                    !Enum.IsDefined(typeof(CompanyInstructionKind), i.kind) ||
                    i.kind == CompanyInstructionKind.SpawnLegitimate && (i.quantity < 1 || string.IsNullOrWhiteSpace(i.purposeId) || !float.IsFinite(i.importantChance) || i.importantChance < 0 || i.importantChance > 1) ||
                    i.kind == CompanyInstructionKind.AcquireAmbientCap && (!float.IsFinite(i.capMeanSeconds) || i.capMeanSeconds <= 0 || string.IsNullOrWhiteSpace(i.capId)) ||
                    i.kind == CompanyInstructionKind.ReleaseAmbientCap && string.IsNullOrWhiteSpace(i.capId) ||
                    i.kind == CompanyInstructionKind.InstantMessage && string.IsNullOrWhiteSpace(i.message))
                    throw new ArgumentException("Invalid or duplicate company instruction.");
            Id = id; EventTypeId = eventTypeId; StartsAtSeconds = startsAtSeconds;
            Instructions = Array.AsReadOnly((CompanyEventInstruction[])instructions.Clone());
        }
    }

    public enum CompanyArrivalPattern { Burst, Irregular, Sustained }

    [Serializable] public sealed class CompanyBurst
    {
        public CompanyArrivalPattern pattern;
        [Min(0)] public float afterSeconds;
        [Min(0)] public float untilSeconds;
        public string purposeId;
        [Min(1)] public int quantity;
        [Range(0,1)] public float importantChance;
        [Min(.01f)] public float meanIntervalSeconds = 5;
    }

    [Serializable] public sealed class PromotionalEmailSettings
    {
        [Min(0)] public float openingDelaySeconds = 5;
        [Min(0)] public float startsAtSeconds = 60;
        [Min(.01f)] public float ambientCapMeanSeconds = 60;
        [Min(0)] public float capDurationSeconds = 60;
        public string openingMessage = "We've got a major promotion today. Keep the site running.";
        public string launchMessage = "Email's out. Site better work.";
        public CompanyBurst[] bursts = {
            new() { afterSeconds = 2, purposeId = "product-lookup", quantity = 2, importantChance = .5f },
            new() { pattern = CompanyArrivalPattern.Irregular, afterSeconds = 18, untilSeconds = 55, purposeId = "product-lookup", quantity = 3, importantChance = .5f },
            new() { pattern = CompanyArrivalPattern.Irregular, afterSeconds = 30, untilSeconds = 60, purposeId = "order-submit", quantity = 2, importantChance = .75f } };
    }

    // Retained standalone-fixture entry point. Briefing ownership lives above event activities.
    public static class PromotionalEmailEventConstructor
    {
        public static CompanyEventPlan Build(PromotionalEmailSettings settings, System.Random arrivals = null)
            => CompanyShiftComposer.StandalonePromotion(settings, arrivals);
    }

    // Shared materialization only: each event owns its chosen rhythms, PURPOSEs and probabilities.
    public static class CompanyArrivalPlanBuilder
    {
        public static void Append(List<CompanyEventInstruction> instructions, CompanyBurst[] groups, float offset, System.Random arrivals)
        {
            if(groups==null || arrivals==null)throw new ArgumentException("Arrival groups and RNG are required.");
            for (int i=0;i<groups.Length;i++)
            {
                var group=groups[i];
                if (group==null || !float.IsFinite(group.afterSeconds) || group.afterSeconds<0 ||
                    !Enum.IsDefined(typeof(CompanyArrivalPattern), group.pattern) ||
                    !float.IsFinite(group.importantChance) || group.importantChance<0 || group.importantChance>1)
                    throw new ArgumentException("Invalid arrival group.");
                void Add(float relative, int quantity, string suffix) => instructions.Add(new CompanyEventInstruction {
                    id="burst-"+i+suffix, afterSeconds=offset+relative,
                    kind=CompanyInstructionKind.SpawnLegitimate, purposeId=group.purposeId, quantity=quantity, importantChance=group.importantChance });
                if (group.pattern==CompanyArrivalPattern.Burst) { Add(group.afterSeconds,group.quantity,""); continue; }
                if (!float.IsFinite(group.untilSeconds) || group.untilSeconds<=group.afterSeconds)
                    throw new ArgumentException("Arrival window must end after its start.");
                if (group.pattern==CompanyArrivalPattern.Irregular)
                {
                    if (group.quantity<1) throw new ArgumentException("Irregular arrivals need a positive quantity.");
                    // Stratified bounded jitter preserves count and a developing pattern without a dump.
                    for(int n=0;n<group.quantity;n++)
                        Add(group.afterSeconds+(group.untilSeconds-group.afterSeconds)*(n+.15f+.7f*(float)arrivals.NextDouble())/group.quantity,1,"-"+n);
                }
                else
                {
                    if (!float.IsFinite(group.meanIntervalSeconds) || group.meanIntervalSeconds<.01f)
                        throw new ArgumentException("Sustained arrivals need a positive mean interval (at least 0.01s).");
                    double at=group.afterSeconds;
                    for(int n=0;at<group.untilSeconds;n++)
                    {
                        if(n>=10000)throw new ArgumentException("Arrival window exceeds the concrete-plan limit.");
                        Add((float)at,1,"-"+n);
                        at+=Math.Max(.000001,-Math.Log(1-arrivals.NextDouble())*group.meanIntervalSeconds);
                    }
                }
            }
        }
    }
}
