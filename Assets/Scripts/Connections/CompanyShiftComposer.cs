using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Uptime.Connections
{
    public enum CompanyContentVariant { Advanced, Small }
    public enum CompanyOperationsMode { Disabled, StandalonePromotion, ProceduralShift }
    public enum CompanyCircumstance { Random, ProductLaunch, FinancialAudit, AccidentalVirality }

    [Serializable] public sealed class CompanyShiftSettings
    {
        public CompanyCircumstance forceCircumstance;
        [Min(1)] public int eventCount = 20;
        [Min(0)] public float briefingDelaySeconds = 5;
        [Min(0)] public float firstEventMinSeconds = 45, firstEventMaxSeconds = 60;
        [Min(0)] public float eventGapMinSeconds = 45, eventGapMaxSeconds = 70;
    }
    [Serializable] public sealed class CompanyEventManifest
    {
        public string instanceId, eventTypeId;
        public bool repeatable;
        public int openingSequenceIndex = -1;
        public string selectionSource;
        public int arrivalSeed, plannedRequestCount;
        public float startsAtSeconds, firstTrafficAtSeconds, lastTrafficAtSeconds;
    }
    [Serializable] public sealed class CompanyShiftRecord
    {
        public string circumstanceId;
        public string compositionPolicy;
        public string[] openingEventTypeIds;
        public CompanyContentVariant contentVariant;
        public int compositionSeed, placementSeed;
        public float briefingAtSeconds;
        public CompanyEventManifest[] events;
        public string[] compatibilityDecisions;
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
        private readonly IReadOnlyList<CompanyEventSelection> selections;
        private readonly string[] opening;
        private readonly string[] compatibilityDecisions;
        internal CompanyShiftPlan(string circumstance,CompanyEventPlan briefing,List<CompanyEventPlan> events,List<int> seeds,
            List<CompanyEventSelection> choices,string[] openingSequence,int compositionSeed,int placementSeed,CompanyContentVariant variant,
            string[] decisions)
        {
            CircumstanceId=circumstance;ContentVariant=variant;Briefing=briefing;Events=events.AsReadOnly();ArrivalSeeds=seeds.AsReadOnly();
            selections=choices.AsReadOnly();opening=(string[])openingSequence.Clone();
            compatibilityDecisions=decisions;
            CompositionSeed=compositionSeed;PlacementSeed=placementSeed;
        }
        public CompanyShiftRecord Record()
        {
            var record=new CompanyShiftRecord { circumstanceId=CircumstanceId, compositionPolicy=CompanyShiftComposer.CompositionPolicy,
                openingEventTypeIds=(string[])opening.Clone(), contentVariant=ContentVariant, compositionSeed=CompositionSeed, placementSeed=PlacementSeed,
                compatibilityDecisions=(string[])compatibilityDecisions.Clone(),
                briefingAtSeconds=Briefing.StartsAtSeconds, events=new CompanyEventManifest[Events.Count] };
            for(int n=0;n<Events.Count;n++)
            {
                var plan=Events[n];var choice=selections[n];var e=new CompanyEventManifest { instanceId=plan.Id,eventTypeId=plan.EventTypeId,
                    repeatable=choice.Repeatable,openingSequenceIndex=choice.OpeningSequenceIndex,selectionSource=choice.Source,
                    arrivalSeed=ArrivalSeeds[n],startsAtSeconds=plan.StartsAtSeconds,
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
    public readonly struct CompanyEventSelection
    {
        public string TypeId { get; }
        public bool Repeatable { get; }
        public int OpeningSequenceIndex { get; }
        public string Source { get; }
        public CompanyEventSelection(string typeId,bool repeatable,int openingSequenceIndex,string source)
        { TypeId=typeId;Repeatable=repeatable;OpeningSequenceIndex=openingSequenceIndex;Source=source; }
    }
    // No model/host input: composition is frozen independently of performance, threats and WORK progress.
    public static class CompanyShiftComposer
    {
        public const string CompositionPolicy = "opening_sequence_recurrence_v0";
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
        public static CompanyShiftPlan Compose(CompanyShiftSettings settings,int seed,PromotionalEmailSettings promotion,
            CompanyContentVariant variant=CompanyContentVariant.Advanced,IReadOnlyCollection<string> availablePurposes=null)
        {
            if(settings==null || !Enum.IsDefined(typeof(CompanyCircumstance),settings.forceCircumstance) || settings.eventCount<1 || !Enum.IsDefined(typeof(CompanyContentVariant),variant) ||
                !ValidRange(settings.firstEventMinSeconds,settings.firstEventMaxSeconds) || !ValidRange(settings.eventGapMinSeconds,settings.eventGapMaxSeconds) ||
                !float.IsFinite(settings.briefingDelaySeconds) || settings.briefingDelaySeconds<0)
                throw new ArgumentException("Invalid shift composition settings.");
            int compositionSeed=unchecked(seed^0x43E7041),placementSeed=unchecked(seed^0x43E7051);
            var selection=new System.Random(compositionSeed);var placement=new System.Random(placementSeed);
            var circumstance=settings.forceCircumstance==CompanyCircumstance.Random?(CompanyCircumstance)(1+selection.Next(3)):settings.forceCircumstance;
            string id=CompanyBusinessEvents.CircumstanceId(circumstance);
            var catalog=CompanyBusinessEvents.Catalog(circumstance,variant);
            var opening=CompanyBusinessEvents.Opening(circumstance,variant);
            var decisions=new List<string>();
            if(availablePurposes!=null)
            {
                var allowed=new HashSet<string>(availablePurposes,StringComparer.OrdinalIgnoreCase);
                var compatible=new List<CompanyEventTypeDefinition>();
                foreach(var entry in catalog)
                {
                    var probe=CompanyBusinessEvents.Build(entry.Id,"compatibility-probe",0,new System.Random(0),promotion,variant);
                    if(probe.Instructions.All(i=>i.kind!=CompanyInstructionKind.SpawnLegitimate || allowed.Contains(i.purposeId)))
                        compatible.Add(entry);
                    else decisions.Add("excluded "+entry.Id+": destination PURPOSE absent");
                }
                catalog=compatible.ToArray();
                if(catalog.Length==0 || !catalog.Any(e=>e.Repeatable))
                    throw new InvalidOperationException("Snapshot has no sustainable compatible company event catalog for "+id);
                var replacement=catalog.First(e=>e.Repeatable).Id;
                for(int n=0;n<opening.Length;n++)
                    if(!catalog.Any(e=>e.Id==opening[n]))
                    {
                        decisions.Add("opening["+n+"] "+opening[n]+" -> "+replacement);
                        opening[n]=replacement;
                    }
            }
            var choices=SelectEventTypes(catalog,opening,settings.eventCount,selection);
            var events=new List<CompanyEventPlan>(choices.Count);var seeds=new List<int>(choices.Count);
            float start=Between(placement,settings.firstEventMinSeconds,settings.firstEventMaxSeconds);
            for(int n=0;n<choices.Count;n++)
            {
                string instance="shift-event-"+(n+1).ToString("D2",System.Globalization.CultureInfo.InvariantCulture);
                int arrivalSeed=InstanceArrivalSeed(seed,instance);seeds.Add(arrivalSeed);
                events.Add(CompanyBusinessEvents.Build(choices[n].TypeId,instance,start,new System.Random(arrivalSeed),promotion,variant));
                start+=Between(placement,settings.eventGapMinSeconds,settings.eventGapMaxSeconds);
            }
            var briefing=new CompanyEventPlan("shift-briefing","shift-briefing",settings.briefingDelaySeconds,
                new CompanyEventInstruction { id="briefing",kind=CompanyInstructionKind.InstantMessage,message=CompanyBusinessEvents.Briefing(circumstance) });
            return new CompanyShiftPlan(id,briefing,events,seeds,choices,opening,compositionSeed,placementSeed,variant,decisions.ToArray());
        }
        // Catalog recurrence is authored with event content; opening order is authored by the circumstance.
        // Short fixture schedules take the opening prefix and stop without drawing continuation events.
        internal static List<CompanyEventSelection> SelectEventTypes(CompanyEventTypeDefinition[] catalog,
            string[] opening,int count,System.Random random)
        {
            if(catalog==null || catalog.Length==0 || opening==null || random==null || count<1)
                throw new ArgumentException("A shift needs a catalog, opening sequence and positive event count.");
            var definitions=new Dictionary<string,CompanyEventTypeDefinition>(StringComparer.Ordinal);
            bool hasRepeatable=false;
            foreach(var entry in catalog)
            {
                if(string.IsNullOrWhiteSpace(entry.Id) || !definitions.TryAdd(entry.Id,entry))
                    throw new ArgumentException("Company event catalog has an empty or duplicate type ID.");
                hasRepeatable|=entry.Repeatable;
            }
            if(!hasRepeatable)throw new ArgumentException("Company event catalog cannot sustain a shift without a repeatable type.");
            var usedOnce=new HashSet<string>(StringComparer.Ordinal);
            for(int n=0;n<opening.Length;n++)
            {
                if(!definitions.TryGetValue(opening[n],out var entry))
                    throw new ArgumentException("Opening event is not in the circumstance catalog: "+opening[n]);
                if(!entry.Repeatable && !usedOnce.Add(entry.Id))
                    throw new ArgumentException("Opening repeats a once-only event: "+entry.Id);
                if(n>0 && opening[n]==opening[n-1] &&
                    catalog.Any(other=>other.Id!=entry.Id && (other.Repeatable || !usedOnce.Contains(other.Id))))
                    throw new ArgumentException("Opening repeats an event consecutively despite eligible alternatives.");
            }
            var choices=new List<CompanyEventSelection>(count);
            for(int n=0;n<Math.Min(count,opening.Length);n++)
            {
                var entry=definitions[opening[n]];
                choices.Add(new CompanyEventSelection(entry.Id,entry.Repeatable,n,"opening"));
            }
            while(choices.Count<count)
            {
                var repeatable=new List<CompanyEventTypeDefinition>();
                var optionalOnce=new List<CompanyEventTypeDefinition>();
                foreach(var entry in catalog)
                    if(entry.Repeatable)repeatable.Add(entry);
                    else if(!usedOnce.Contains(entry.Id))optionalOnce.Add(entry);
                bool chooseOnce=optionalOnce.Count>0 && random.NextDouble()<.25d;
                var candidates=chooseOnce?optionalOnce:repeatable;
                string source=chooseOnce?"optional_once":"repeatable";
                string previous=choices.Count>0?choices[choices.Count-1].TypeId:null;
                if(candidates.Count>1)candidates.RemoveAll(entry=>entry.Id==previous);
                else if(candidates[0].Id==previous && optionalOnce.Count>0 && !chooseOnce)
                { candidates=optionalOnce;source="optional_once_avoid_repeat"; }
                var selected=candidates[random.Next(candidates.Count)];
                if(!selected.Repeatable)usedOnce.Add(selected.Id);
                choices.Add(new CompanyEventSelection(selected.Id,selected.Repeatable,-1,source));
            }
            return choices;
        }
        public static int InstanceArrivalSeed(int seed,string instance)
        {
            unchecked { uint hash=(uint)(seed^0x43E7031);foreach(char c in instance)hash=(hash^c)*16777619u;return (int)hash; }
        }
        private static bool ValidRange(float min,float max)=>float.IsFinite(min)&&float.IsFinite(max)&&min>=0&&max>=min;
        private static float Between(System.Random random,float min,float max)=>min+(max-min)*(float)random.NextDouble();
    }
}
