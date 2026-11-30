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
        public float StartsAtSeconds { get; }
        public IReadOnlyList<CompanyEventInstruction> Instructions { get; }
        public CompanyEventPlan(string id, float startsAtSeconds, params CompanyEventInstruction[] instructions)
        {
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
            Id = id; StartsAtSeconds = startsAtSeconds;
            Instructions = Array.AsReadOnly((CompanyEventInstruction[])instructions.Clone());
        }
    }

    [Serializable] public sealed class CompanyBurst
    {
        [Min(0)] public float afterSeconds;
        public string purposeId;
        [Min(1)] public int quantity;
    }

    [Serializable] public sealed class PromotionalEmailSettings
    {
        [Min(0)] public float startsAtSeconds = 60;
        [Min(.01f)] public float ambientCapMeanSeconds = 60;
        [Min(0)] public float capDurationSeconds = 60;
        [Range(0,1)] public float importantChance = .25f;
        public string openingMessage = "We've got a major promotion today. Keep the site running.";
        public string launchMessage = "Email's out. Site better work.";
        public CompanyBurst[] bursts = {
            new() { afterSeconds = 2, purposeId = "product-lookup", quantity = 3 },
            new() { afterSeconds = 15, purposeId = "product-lookup", quantity = 2 },
            new() { afterSeconds = 30, purposeId = "order-submit", quantity = 2 } };
    }

    // First static authored constructor; no shift progression/context/scaling framework.
    public static class PromotionalEmailEventConstructor
    {
        public static CompanyEventPlan Build(PromotionalEmailSettings settings)
        {
            if (settings == null || !float.IsFinite(settings.startsAtSeconds) || settings.startsAtSeconds < 0 ||
                !float.IsFinite(settings.capDurationSeconds) || settings.capDurationSeconds < 0 || settings.bursts == null)
                throw new ArgumentException("Invalid promotional email settings.");
            var instructions = new List<CompanyEventInstruction> {
                new() { id="opening", kind=CompanyInstructionKind.InstantMessage, message=settings.openingMessage },
                new() { id="email-sent", afterSeconds=settings.startsAtSeconds, kind=CompanyInstructionKind.InstantMessage, message=settings.launchMessage },
                new() { id="cap-demand", afterSeconds=settings.startsAtSeconds, kind=CompanyInstructionKind.AcquireAmbientCap, capId="ambient", capMeanSeconds=settings.ambientCapMeanSeconds } };
            for (int i=0;i<settings.bursts.Length;i++)
            {
                var burst=settings.bursts[i];
                if (burst==null || !float.IsFinite(burst.afterSeconds) || burst.afterSeconds<0) throw new ArgumentException("Invalid burst.");
                instructions.Add(new CompanyEventInstruction { id="burst-"+i, afterSeconds=settings.startsAtSeconds+burst.afterSeconds,
                    kind=CompanyInstructionKind.SpawnLegitimate, purposeId=burst.purposeId, quantity=burst.quantity, importantChance=settings.importantChance });
            }
            instructions.Add(new CompanyEventInstruction { id="release-demand", afterSeconds=settings.startsAtSeconds+settings.capDurationSeconds,
                kind=CompanyInstructionKind.ReleaseAmbientCap, capId="ambient" });
            return new CompanyEventPlan("promotional-email",0,instructions.ToArray());
        }
    }
}
