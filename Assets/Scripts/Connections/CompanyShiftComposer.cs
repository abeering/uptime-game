using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public enum CompanyContentVariant { Advanced, Small }
    public enum CompanyOperationsMode { Disabled, StandalonePromotion, ProceduralShift }
    public enum CompanyCircumstance { Random, ProductLaunch, FinancialAudit, AccidentalVirality }

    [Serializable] public sealed class CompanyShiftSettings
    {
        public CompanyCircumstance forceCircumstance;
        [Range(1,3)] public int eventCount = 2;
        [Min(0)] public float briefingDelaySeconds = 5;
        [Min(0)] public float firstEventMinSeconds = 45, firstEventMaxSeconds = 60;
        [Min(0)] public float eventGapMinSeconds = 45, eventGapMaxSeconds = 70;
    }
    [Serializable] public sealed class CompanyEventManifest
    {
        public string instanceId, eventTypeId;
        public int arrivalSeed, plannedRequestCount;
        public float startsAtSeconds, firstTrafficAtSeconds, lastTrafficAtSeconds;
    }
    [Serializable] public sealed class CompanyShiftRecord
    {
        public string circumstanceId;
        public CompanyContentVariant contentVariant;
        public int compositionSeed, placementSeed;
        public float briefingAtSeconds;
        public CompanyEventManifest[] events;
    }
    public sealed class CompanyShiftPlan
    {
        public string CircumstanceId { get; }
        public CompanyContentVariant ContentVariant { get; }
        public CompanyEventPlan Briefing { get; }
        public IReadOnlyList<CompanyEventPlan> Events { get; }
        public IReadOnlyList<int> ArrivalSeeds { get; }
        public int CompositionSeed { get; }
        public int PlacementSeed { get; }
        internal CompanyShiftPlan(string circumstance,CompanyEventPlan briefing,List<CompanyEventPlan> events,List<int> seeds,int compositionSeed,int placementSeed,CompanyContentVariant variant)
        {
            CircumstanceId=circumstance;ContentVariant=variant;Briefing=briefing;Events=events.AsReadOnly();ArrivalSeeds=seeds.AsReadOnly();
            CompositionSeed=compositionSeed;PlacementSeed=placementSeed;
        }
        public CompanyShiftRecord Record()
        {
            var record=new CompanyShiftRecord { circumstanceId=CircumstanceId, contentVariant=ContentVariant, compositionSeed=CompositionSeed, placementSeed=PlacementSeed,
                briefingAtSeconds=Briefing.StartsAtSeconds, events=new CompanyEventManifest[Events.Count] };
            for(int n=0;n<Events.Count;n++)
            {
                var plan=Events[n];var e=new CompanyEventManifest { instanceId=plan.Id,eventTypeId=plan.EventTypeId,arrivalSeed=ArrivalSeeds[n],startsAtSeconds=plan.StartsAtSeconds,
                    firstTrafficAtSeconds=-1,lastTrafficAtSeconds=-1 };
                foreach(var i in plan.Instructions)if(i.kind==CompanyInstructionKind.SpawnLegitimate)
                {
                    float at=plan.StartsAtSeconds+i.afterSeconds;
                    e.firstTrafficAtSeconds=e.firstTrafficAtSeconds<0?at:Math.Min(at,e.firstTrafficAtSeconds);
                    e.lastTrafficAtSeconds=Math.Max(e.lastTrafficAtSeconds,at);e.plannedRequestCount+=i.quantity;
                }
                record.events[n]=e;
            }
            return record;
        }
    }
    // No model/host input: composition is frozen independently of performance, threats and WORK progress.
    public static class CompanyShiftComposer
    {
        public static CompanyEventPlan StandalonePromotion(PromotionalEmailSettings settings,System.Random arrivals=null,CompanyContentVariant variant=CompanyContentVariant.Advanced)
        {
            if(settings==null || !float.IsFinite(settings.startsAtSeconds) || settings.startsAtSeconds<0 ||
                !float.IsFinite(settings.openingDelaySeconds) || settings.openingDelaySeconds<0 ||
                !float.IsFinite(settings.capDurationSeconds) || settings.capDurationSeconds<0)
                throw new ArgumentException("Invalid standalone promotion settings.");
            var activity=CompanyBusinessEvents.Build("promotional-email","promotional-email",settings.startsAtSeconds,
                arrivals??new System.Random(1701^0x43E7031),settings,variant);
            var instructions=new List<CompanyEventInstruction> { new() { id="opening",afterSeconds=settings.openingDelaySeconds,
                kind=CompanyInstructionKind.InstantMessage,message=settings.openingMessage } };
            foreach(var instruction in activity.Instructions)
            {
                var i=instruction;i.afterSeconds+=activity.StartsAtSeconds;
                if(i.id=="announcement")i.id="email-sent";
                instructions.Add(i);
            }
            return new CompanyEventPlan("promotional-email","promotional-email",0,instructions.ToArray());
        }
        public static CompanyShiftPlan Compose(CompanyShiftSettings settings,int seed,PromotionalEmailSettings promotion,CompanyContentVariant variant=CompanyContentVariant.Advanced)
        {
            if(settings==null || !Enum.IsDefined(typeof(CompanyCircumstance),settings.forceCircumstance) || settings.eventCount<1 || settings.eventCount>3 || !Enum.IsDefined(typeof(CompanyContentVariant),variant) ||
                !ValidRange(settings.firstEventMinSeconds,settings.firstEventMaxSeconds) || !ValidRange(settings.eventGapMinSeconds,settings.eventGapMaxSeconds) ||
                !float.IsFinite(settings.briefingDelaySeconds) || settings.briefingDelaySeconds<0)
                throw new ArgumentException("Invalid shift composition settings (one to three distinct events).");
            int compositionSeed=unchecked(seed^0x43E7041),placementSeed=unchecked(seed^0x43E7051);
            var selection=new System.Random(compositionSeed);var placement=new System.Random(placementSeed);
            var circumstance=settings.forceCircumstance==CompanyCircumstance.Random?(CompanyCircumstance)(1+selection.Next(3)):settings.forceCircumstance;
            string id=CompanyBusinessEvents.CircumstanceId(circumstance);
            var pool=CompanyBusinessEvents.Pool(circumstance,variant);
            if(settings.eventCount>pool.Length)throw new ArgumentException("Event count exceeds the selected content pool; choose one or two for Small.");
            var events=new List<CompanyEventPlan>();var seeds=new List<int>();
            float start=Between(placement,settings.firstEventMinSeconds,settings.firstEventMaxSeconds);
            for(int n=0;n<settings.eventCount;n++)
            {
                int chosen=selection.Next(n,pool.Length);(pool[n],pool[chosen])=(pool[chosen],pool[n]);
                string instance="shift-event-"+(n+1).ToString("D2",System.Globalization.CultureInfo.InvariantCulture);
                int arrivalSeed=InstanceArrivalSeed(seed,instance);seeds.Add(arrivalSeed);
                events.Add(CompanyBusinessEvents.Build(pool[n],instance,start,new System.Random(arrivalSeed),promotion,variant));
                start+=Between(placement,settings.eventGapMinSeconds,settings.eventGapMaxSeconds);
            }
            var briefing=new CompanyEventPlan("shift-briefing","shift-briefing",settings.briefingDelaySeconds,
                new CompanyEventInstruction { id="briefing",kind=CompanyInstructionKind.InstantMessage,message=CompanyBusinessEvents.Briefing(circumstance) });
            return new CompanyShiftPlan(id,briefing,events,seeds,compositionSeed,placementSeed,variant);
        }
        public static int InstanceArrivalSeed(int seed,string instance)
        {
            unchecked { uint hash=(uint)(seed^0x43E7031);foreach(char c in instance)hash=(hash^c)*16777619u;return (int)hash; }
        }
        private static bool ValidRange(float min,float max)=>float.IsFinite(min)&&float.IsFinite(max)&&min>=0&&max>=min;
        private static float Between(System.Random random,float min,float max)=>min+(max-min)*(float)random.NextDouble();
    }
}
