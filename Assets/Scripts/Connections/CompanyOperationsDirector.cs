using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    [Serializable] public sealed class CompanyOperationRecord
    {
        public string eventId,eventTypeId,instructionId,connectionId,kind,purposeId,capOwner,message,sender,outcome,reason,importance;
        public float plannedAtSeconds,importantChance,importanceRoll,capMeanSeconds,meanBefore,meanAfter;
        public double nextDueBefore,nextDueAfter;
        public int quantity,generated,activeCaps;
        public bool delivered,deliveryOutcomeKnown;
        public CompanyEventInstruction[] instructions;
    }
    [Serializable] public sealed class CompanyOperationsConfiguration
    {
        public bool promotionalEmailEnabled,componentEnabled;
        public CompanyOperationsMode mode;
        public CompanyContentVariant contentVariant;
        public CompanyShiftSettings proceduralShift;
        public int recipeSeed,importanceSeed,arrivalSeed;
        public string companyId;
        public PromotionalEmailSettings settings;
    }

    // Host-clock instruction dispatch only. Simulation, generation and presentation retain their owners.
    public sealed class CompanyOperationsDirector : MonoBehaviour
    {
        [SerializeField] private SimulationHost host;
        [SerializeField] private ConnectionTrafficDirector traffic;
        [SerializeField] private CompanyDefinition company;
        [SerializeField] private TextCommunicationDirector communications;
        [Header("Company Operations V0 (opt in; restart after edits)")]
        [SerializeField] private CompanyOperationsMode mode;
        [SerializeField] private CompanyContentVariant contentVariant;
        [SerializeField] private CompanyShiftSettings proceduralShift = new();
        [SerializeField] private PromotionalEmailSettings promotionalEmail = new();
        private sealed class Scheduled
        { public string EventId, EventTypeId; public float Due; public long Order; public CompanyEventInstruction Instruction; }
        private readonly List<Scheduled> pending=new();
        private readonly HashSet<string> planIds=new(StringComparer.Ordinal),ownedCaps=new(StringComparer.Ordinal);
        private System.Random recipeRandom,importanceRandom;
        private long nextOrder;
        public bool PromotionalEmailEnabled => mode == CompanyOperationsMode.StandalonePromotion;
        public CompanyOperationsMode Mode => mode;
        public CompanyContentVariant ContentVariant => contentVariant;
        public CompanyShiftPlan CurrentShiftPlan { get; private set; }
        public int PendingInstructionCount => pending.Count;
        public int GeneratedRequestCount { get; private set; }
        public bool RequiresFixedSteps => IsRunning && (pending.Count>0 || ownedCaps.Count>0);
        public bool IsRunning => isActiveAndEnabled && host!=null && !host.RunEnded && host.RunMode==ConnectionRunMode.Generated;
        public CompanyOperationsConfiguration Configuration => new() { componentEnabled=isActiveAndEnabled,promotionalEmailEnabled=PromotionalEmailEnabled,mode=mode,contentVariant=contentVariant,
            proceduralShift=JsonUtility.FromJson<CompanyShiftSettings>(JsonUtility.ToJson(proceduralShift)),
            recipeSeed=unchecked((traffic!=null?traffic.Seed:0)^0x43E7011),importanceSeed=unchecked((traffic!=null?traffic.Seed:0)^0x43E7021),
            arrivalSeed=unchecked((traffic!=null?traffic.Seed:0)^0x43E7031),
            companyId=company?.CompanyId,settings=JsonUtility.FromJson<PromotionalEmailSettings>(JsonUtility.ToJson(promotionalEmail)) };

        private float runCapMultiplier = 1f;
        private IReadOnlyCollection<string> snapshotPurposes;
        public void ApplyRunSettings(ShiftSettings settings)
        {
            mode = CompanyOperationsMode.ProceduralShift;
            contentVariant = settings.topology == RunTopology.Advanced ? CompanyContentVariant.Advanced : CompanyContentVariant.Small;
            runCapMultiplier = settings.legitimateMultiplier;
            proceduralShift.eventGapMinSeconds = settings.eventGapMinSeconds;
            proceduralShift.eventGapMaxSeconds = settings.eventGapMaxSeconds;
        }
        public void ConfigureSnapshotEvents(bool smallTopology,IReadOnlyCollection<string> availablePurposes)
        {
            contentVariant=smallTopology?CompanyContentVariant.Small:CompanyContentVariant.Advanced;
            snapshotPurposes=availablePurposes ?? throw new ArgumentNullException(nameof(availablePurposes));
            if(smallTopology)
            {
                var small=SmallCompanyBusinessEvents.PromotionSettings();
                promotionalEmail.ambientCapMeanSeconds=small.ambientCapMeanSeconds;
                promotionalEmail.capDurationSeconds=small.capDurationSeconds;
                promotionalEmail.bursts=small.bursts;
            }
        }
        public void Prepare()
        {
            pending.Clear(); planIds.Clear(); ownedCaps.Clear(); nextOrder = 0;
            GeneratedRequestCount = 0;
            recipeRandom = importanceRandom = null; CurrentShiftPlan = null;
        }

        // Explicitly called after host state, traffic queue and recorder startup are ready.
        public void BeginRun()
        {
            pending.Clear();planIds.Clear();ownedCaps.Clear();nextOrder=0;
            GeneratedRequestCount = 0;
            recipeRandom=new System.Random(unchecked(traffic.Seed^0x43E7011));
            importanceRandom=new System.Random(unchecked(traffic.Seed^0x43E7021));
            CurrentShiftPlan=null;
            if(!IsRunning || mode==CompanyOperationsMode.Disabled)return;
            if(mode==CompanyOperationsMode.StandalonePromotion)
            {
                var plan=CompanyShiftComposer.StandalonePromotion(promotionalEmail,new System.Random(unchecked(traffic.Seed^0x43E7031)),contentVariant);
                traffic.ValidateCompanyEvent(plan);Schedule(plan);
            }
            else if(mode==CompanyOperationsMode.ProceduralShift)
            {
                CurrentShiftPlan=CompanyShiftComposer.Compose(proceduralShift,traffic.Seed,promotionalEmail,contentVariant,snapshotPurposes);
                foreach(var plan in CurrentShiftPlan.Events)traffic.ValidateCompanyEvent(plan);
                host.Recorder?.RecordCompanyShift(CurrentShiftPlan.Record(),host.SimulationTimeSeconds);
                Schedule(CurrentShiftPlan.Briefing);
                foreach(var plan in CurrentShiftPlan.Events)Schedule(plan);
            }
            else throw new ArgumentException("Unknown Company Operations mode.");
            Tick();
        }
        public void Schedule(CompanyEventPlan plan)
        {
            if(!IsRunning || recipeRandom==null)throw new InvalidOperationException("Company Operations needs an initialized active run.");
            if(plan==null || !planIds.Add(plan.Id))throw new ArgumentException("Company plan IDs must be unique per run.");
            var records=new CompanyEventInstruction[plan.Instructions.Count];
            for(int i=0;i<records.Length;i++)
            {
                records[i]=plan.Instructions[i];
                if (records[i].kind == CompanyInstructionKind.AcquireAmbientCap && records[i].capMeanSeconds > 0)
                    records[i].capMeanSeconds /= runCapMultiplier;
                float due=plan.StartsAtSeconds+records[i].afterSeconds;
                if(!float.IsFinite(due))throw new ArgumentException("Company instruction time must be finite.");
                pending.Add(new Scheduled { EventId=plan.Id,EventTypeId=plan.EventTypeId,Due=due,Order=nextOrder++,Instruction=records[i] });
            }
            pending.Sort((a,b)=>{int time=a.Due.CompareTo(b.Due);return time!=0?time:a.Order.CompareTo(b.Order);});
            host.Recorder?.RecordCompanyOperation("company_event_planned",new CompanyOperationRecord { eventId=plan.Id,eventTypeId=plan.EventTypeId,plannedAtSeconds=plan.StartsAtSeconds,instructions=records },host.SimulationTimeSeconds);
        }
        public void Tick()
        {
            while(IsRunning && pending.Count>0 && pending[0].Due<=host.SimulationTimeSeconds)
            {
                var scheduled=pending[0];pending.RemoveAt(0); // Claim before callbacks; never retry a dispatched instruction.
                var i=scheduled.Instruction;var record=new CompanyOperationRecord { eventId=scheduled.EventId,eventTypeId=scheduled.EventTypeId,instructionId=i.id,kind=i.kind.ToString(),
                    plannedAtSeconds=scheduled.Due,purposeId=i.purposeId,quantity=i.quantity,importantChance=i.importantChance,capMeanSeconds=i.capMeanSeconds };
                try
                {
                    switch(i.kind)
                    {
                        case CompanyInstructionKind.InstantMessage:
                            var speaker=company?.Operations;record.message=i.message;record.sender=speaker==null?null:speaker.displayName+" / "+speaker.role;
                            record.delivered=speaker!=null && communications!=null && communications.PushMessage(new TextCommunication {
                                Type=TextCommunicationType.InstantMessage,Sender=record.sender,Body=i.message,Timestamp=SimulationHost.FormatUptime(host.SimulationTimeSeconds) });
                            record.deliveryOutcomeKnown=true;
                            record.outcome=record.delivered?"delivered":"not_delivered";
                            if(!record.delivered)record.reason=speaker==null?"missing_company_speaker":"communication_delivery_unavailable";
                            break;
                        case CompanyInstructionKind.AcquireAmbientCap:
                            record.capOwner=scheduled.EventId+"/"+i.capId;
                            bool acquired=traffic.AcquireLegitimateRateCap(record.capOwner,i.capMeanSeconds);
                            if(acquired)ownedCaps.Add(record.capOwner);
                            record.outcome=acquired?"acquired":"not_acquired";break;
                        case CompanyInstructionKind.ReleaseAmbientCap:
                            record.capOwner=scheduled.EventId+"/"+i.capId;
                            bool released=ownedCaps.Contains(record.capOwner) && traffic.ReleaseLegitimateRateCap(record.capOwner);
                            if(released)ownedCaps.Remove(record.capOwner);
                            record.outcome=released?"released":"not_owned";break;
                        case CompanyInstructionKind.SpawnLegitimate:
                            for(int n=0;n<i.quantity && IsRunning;n++)
                            {
                                var request=new CompanyOperationRecord { eventId=scheduled.EventId,eventTypeId=scheduled.EventTypeId,instructionId=i.id,plannedAtSeconds=scheduled.Due,
                                    purposeId=i.purposeId,importantChance=i.importantChance,quantity=1 };
                                try
                                {
                                    var plan=traffic.GenerateCompanyPlan(i.purposeId,scheduled.Due,i.importantChance,recipeRandom,importanceRandom);
                                    if(plan==null)throw new InvalidOperationException("ids_exhausted");
                                    request.connectionId=plan.ConnectionId;request.importance=plan.Importance.ToString();request.importanceRoll=plan.ImportanceSelectionRoll;
                                    traffic.QueueSpawnPlan(plan,"company_event",scheduled.EventId,i.id,scheduled.EventTypeId);record.generated++;
                                    GeneratedRequestCount++;
                                    request.outcome="queued";
                                }
                                catch(Exception e){request.outcome="generation_or_queue_failed";request.reason=e.Message;}
                                host.Recorder?.RecordCompanyOperation("company_request_generated",request,host.SimulationTimeSeconds);
                            }
                            record.outcome=record.generated==i.quantity?"queued":"partial_or_failed";break;
                    }
                }
                catch(Exception e){record.outcome="failed";record.reason=e.Message;}
                host.Recorder?.RecordCompanyOperation("company_instruction_executed",record,host.SimulationTimeSeconds);
            }
        }
        private void OnDisable()
        {
            if(host!=null && !host.RunEnded && traffic!=null)foreach(string owner in ownedCaps)traffic.ReleaseLegitimateRateCap(owner);
            ownedCaps.Clear();pending.Clear();
        }
    }
}
