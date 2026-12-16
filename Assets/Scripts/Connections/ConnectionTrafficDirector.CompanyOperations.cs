using System;
using System.Collections.Generic;

namespace Uptime.Connections
{
    public sealed partial class ConnectionTrafficDirector
    {
        private readonly Dictionary<string,float> legitimateRateCaps = new(StringComparer.Ordinal);
        public int LegitimateRateCapCount => legitimateRateCaps.Count;
        public float EffectiveLegitimateMeanArrivalSeconds
        {
            get { float mean=legitimateMeanArrivalSeconds; foreach(var cap in legitimateRateCaps.Values) mean=Math.Max(mean,cap); return mean; }
        }

        public bool AcquireLegitimateRateCap(string owner,float meanSeconds)
        {
            if(host==null || host.RunEnded || string.IsNullOrWhiteSpace(owner) || !float.IsFinite(meanSeconds) || meanSeconds<=0 || legitimateRateCaps.ContainsKey(owner)) return false;
            float before=EffectiveLegitimateMeanArrivalSeconds; double due=nextBusinessDemandAt;
            legitimateRateCaps.Add(owner,meanSeconds); RescaleBusinessWait(before);
            RecordRateCap("ambient_rate_cap_acquired",owner,meanSeconds,before,due); return true;
        }
        public bool ReleaseLegitimateRateCap(string owner)
        {
            if(host==null || host.RunEnded || string.IsNullOrWhiteSpace(owner) || !legitimateRateCaps.TryGetValue(owner,out float cap))return false;
            float before=EffectiveLegitimateMeanArrivalSeconds; double due=nextBusinessDemandAt;
            legitimateRateCaps.Remove(owner); RescaleBusinessWait(before);
            RecordRateCap("ambient_rate_cap_released",owner,cap,before,due);return true;
        }
        private void RescaleBusinessWait(float before)
        {
            float after=EffectiveLegitimateMeanArrivalSeconds;
            if(after!=before) { double now=host.SimulationTimeSeconds; nextBusinessDemandAt=now+Math.Max(0,nextBusinessDemandAt-now)*((double)after/before); }
        }
        private void RecordRateCap(string type,string owner,float cap,float before,double due)
            => host.Recorder?.RecordCompanyOperation(type,new CompanyOperationRecord { capOwner=owner, capMeanSeconds=cap,
                meanBefore=before,meanAfter=EffectiveLegitimateMeanArrivalSeconds,nextDueBefore=due,nextDueAfter=nextBusinessDemandAt,
                activeCaps=legitimateRateCaps.Count },host.SimulationTimeSeconds);

        // Validate automatic event instructions against this authored network, without sampling or reserving IDs.
        // This checks physical routes only: outages still admit legitimate demand through the usual lifecycle.
        public void ValidateCompanyEvent(CompanyEventPlan plan)
        {
            foreach(var instruction in plan.Instructions)
            {
                if(instruction.kind!=CompanyInstructionKind.SpawnLegitimate)continue;
                ConnectionTrafficProfile profile=Array.Find(profiles,p=>p!=null&&string.Equals(p.id,instruction.purposeId,StringComparison.OrdinalIgnoreCase));
                if(profile==null||!profile.purposeTemplate||profile.isHostile||!IsPurposeAvailable(profile.id))throw new ArgumentException("Unavailable legitimate event PURPOSE: "+instruction.purposeId);
                var targets=EffectiveTargetIds(profile);
                if(targets==null||targets.Length==0)throw new ArgumentException("Event PURPOSE has no eligible destinations: "+instruction.purposeId);
                foreach(var origin in EffectiveAmbientOrigins)if(origin.weight>0)
                    foreach(string target in targets)FindRoute(FindNode(origin.nodeId),FindNode(target));
            }
        }

        // Same recipe/anomaly/workload pipeline; event draws never consume ambient/hostile/importance RNG.
        public ConnectionSpawnPlan GenerateCompanyPlan(string purposeId,float atTime,float importantChance,
            Random recipeRandom,Random requestImportanceRandom)
        {
            if(host.RunEnded)throw new InvalidOperationException(host.RunEndedMessage);
            if(random==null)ResetDirector();
            if(recipeRandom==null || requestImportanceRandom==null || !float.IsFinite(importantChance) || importantChance<0 || importantChance>1)
                throw new ArgumentException("Invalid company generation context.");
            ConnectionTrafficProfile selected=null;
            foreach(var profile in profiles)if(profile!=null && string.Equals(profile.id,purposeId,StringComparison.OrdinalIgnoreCase)){selected=profile;break;}
            if(selected==null || !selected.purposeTemplate || selected.isHostile || !IsPurposeAvailable(selected.id))throw new ArgumentException("Company requests require an available legitimate PURPOSE recipe.");
            Random previous=random;random=recipeRandom;
            try { return BuildPlan(selected,atTime,true,forceBenign:true,importanceChanceOverride:importantChance,importanceStream:requestImportanceRandom); }
            finally { random=previous; }
        }
    }
}
