using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public enum BusinessOpeningArrivalPolicy { Exponential, UniformWindow }

    [Serializable]
    public sealed class ConnectionOperationProfile
    {
        public OperationKind operation;
        public string activityDescription;
        [Min(0.01f)] public float minimumLoad = 1f;
        [Min(0.01f)] public float maximumLoad = 3f;
        [Min(0.01f)] public float minimumDuration = 40f;
        [Min(0.01f)] public float maximumDuration = 75f;
        [Min(0f)] public float meanWork;
        public CompletionEffect completionEffect;
        public PayloadLaunchSpec launchSpec;
        public TimedModifierBehaviorDefinition[] behaviors;
        public PlannedOperationLog[] logs;
    }

    [Serializable]
    public sealed class ConnectionTrafficProfile
    {
        public string id;
        public string claimedPurpose;
        public string[] eligibleTargetIds;
        [Min(0f)] public float ambientWeight = 1f;
        public bool purposeTemplate;
        public bool isHostile;
        public TimedModifierBehaviorDefinition[] connectionBehaviors;
        public ConnectionOperationProfile[] operations;
    }

    [Serializable]
    public sealed class AmbientWeightOverride
    {
        public string profileId;
        [Min(0f)] public float weight;
    }

    [Serializable]
    public sealed class AmbientOriginWeight
    {
        public string nodeId;
        [Min(0f)] public float weight = 1f;
    }

    [Serializable]
    public sealed class PurposeTargetOverride
    {
        public string purposeId;
        public string[] eligibleTargetIds;
    }

    [Serializable] public sealed class BusinessDemandSnapshot
    {
        public int arrived, admitted, waiting, unadmitted;
        public double nextArrivalAtSeconds;
        public float effectiveMeanArrivalSeconds;
        public int rateCapCount;
    }

    [Serializable] public sealed class OvertThreatTuningSnapshot
    {
        public float[] highLoadMultiplier, spikeLoad, spikeOnset, spikeQuiet, spikeElevated;
        public float[] overloadLoad, overloadOnset, wavePeak, waveOnset, wavePeriod;
        public float minTemporalExcursionSeconds;
        public float[] carrierExcessLoad, carrierOnset, carrierWavePeriod;
        public float carrierSpikeQuiet, carrierSpikeElevated;
    }

    // Owns only generation and scheduling. SimulationHost owns every live connection.
    public sealed partial class ConnectionTrafficDirector : MonoBehaviour
    {
        [SerializeField] private SimulationHost host;
        [SerializeField] private HostileActivityDirector hostileActivities;
        [SerializeField] private bool autoGenerationEnabled = true;
        [SerializeField] private int seed = 1701;
        [SerializeField] private bool randomizeSeed = true;
        [SerializeField, Min(0f)] private float initialGraceSeconds = 3f;
        [Header("Independent business demand (restart after edits)")]
        [SerializeField, Min(.01f)] private float legitimateMeanArrivalSeconds = 23.225807f;
        [SerializeField] private BusinessOpeningArrivalPolicy openingArrivalPolicy;
        [SerializeField, Min(0f)] private float openingArrivalWindowSeconds = 7f;
        [SerializeField] private string ambientOriginId = "EXT1";
        [Tooltip("Optional weighted ambient origins. Empty preserves the legacy single ambientOriginId with no new random draws.")]
        [SerializeField] private AmbientOriginWeight[] ambientOrigins;
        [Tooltip("Optional PURPOSE destination overrides for this scene. Empty retains each catalog definition.")]
        [SerializeField] private PurposeTargetOverride[] purposeTargetOverrides;
        [SerializeField] private ConnectionTrafficProfile[] profiles;
        [Header("Legitimate generated workload")]
        [Tooltip("Scales non-hostile generated operation LOAD and processing WORK together after sampling/anomalies. Business WORK value stays unscaled. Restart after edits.")]
        [SerializeField, Min(.01f)] private float legitimateWorkloadMultiplier = 1f;
        [Header("Business importance (legitimate generated requests only)")]
        [SerializeField, Range(0f, 1f)] private float importantConnectionChance = .15f;
        public float ImportantConnectionChance => importantConnectionChance;
        private System.Random importanceRandom;
        [Header("Identity behavior")]
        [SerializeField, Min(0.1f)] private float identityHopIntervalSeconds = 2f;
        [Tooltip("Chance of hopping within successfully generated ordinary hostile connections.")]
        [SerializeField, Range(0f, 1f)] private float ambientIdentityHopChance = .1f;
        [Tooltip("Chance of reactive misdirection within successfully generated ordinary hostile connections.")]
        [SerializeField, Range(0f, 1f)] private float ambientIdentityReactiveChance = .1f;
        [Tooltip("Chance of MASKED identity within successfully generated ordinary hostile connections.")]
        [SerializeField, Range(0f, 1f)] private float ambientIdentityMaskedChance = .1f;
        [Tooltip("Optional canonical PURPOSE weights by profile ID. Built-in operations stay intact; zero disables ambient selection but not spawn <profileId>.")]
        [SerializeField] private AmbientWeightOverride[] ambientWeightOverrides;
        [Header("Hostile ambient arrivals")]
        [SerializeField] private bool hostileGenerationEnabled = true;
        [SerializeField, Min(0.01f)] private float hostileMeanIntervalSeconds = 54f;
        [Header("Purpose generation (provisional playtest rates)")]
        [SerializeField, Range(0f, 1f)] private float deliveryChance = 0.5f;
        [SerializeField, Range(0f, 1f)] private float benignOutlierChance = 0.08f;
        [SerializeField, Range(0f, 1f)] private float benignWavingOutlierChance = 0.3f;
        [SerializeField, Range(0f, 1f)] private float secondAnomalyChance = 0.15f;
        [SerializeField, Range(0f, 1f)] private float subtleDeliveryChance = 0.1f;
        [SerializeField, Range(0f, 0.5f)] private float normalWorkSpread = 0.25f;
        [Header("LOADER (provisional)")]
        [SerializeField, Range(0f, 1f)] private float loaderDelayedChance = 0.35f;
        [SerializeField, Min(0f)] private float loaderMinAttackCapacityFraction = 0.8f;
        [SerializeField, Min(0f)] private float loaderMaxAttackCapacityFraction = 1.2f;
        [SerializeField, Min(0f)] private float loaderMinOnsetSeconds = 5f;
        [SerializeField, Min(0f)] private float loaderMaxOnsetSeconds = 15f;
        [SerializeField, Min(0f)] private float loaderSpikeQuietSeconds = 5f;
        [SerializeField, Min(0f)] private float loaderSpikeElevatedSeconds = 2f;
        [SerializeField, Min(0f)] private float loaderMinDurationSeconds = 30f;
        [SerializeField, Min(0f)] private float loaderMaxDurationSeconds = 60f;
        [Header("INFECTOR (provisional)")]
        [SerializeField, Range(0f, 1f)] private float infectorDelayedChance = 0.33f;
        [SerializeField, Min(0f)] private float infectorMinDeliverySeconds = 25f;
        [SerializeField, Min(0f)] private float infectorMinFinalEvidenceSeconds = 18f;
        [SerializeField, Min(0f)] private float infectorHighLoadWeight = 35f;
        [SerializeField, Min(0f)] private float infectorLowLoadWeight = 3f;
        [SerializeField, Min(0f)] private float infectorOperationWeight = 5f;
        [SerializeField, Min(0f)] private float infectorWorkLongWeight = 2f;
        [SerializeField, Min(0f)] private float infectorWavingWeight = 20f;
        [SerializeField, Min(0f)] private float infectorSpikingWeight = 20f;
        [SerializeField, Min(0f)] private float infectorOverloadWeight = 15f;
        [SerializeField, Min(0f)] private float infectorDestinationMismatchWeight = 10f;
        [Header("Overt hostile LOAD patterns (provisional)")]
        [SerializeField, Min(.01f)] private float infectorHighLoadMinMultiplier = 4f;
        [SerializeField, Min(.01f)] private float infectorHighLoadMaxMultiplier = 5f;
        [SerializeField, Min(0f)] private float infectorSpikeMinLoad = 4f, infectorSpikeMaxLoad = 6f;
        [SerializeField, Min(0f)] private float infectorSpikeMinOnset = 2f, infectorSpikeMaxOnset = 5f;
        [SerializeField, Min(.01f)] private float infectorSpikeMinQuiet = 4f, infectorSpikeMaxQuiet = 6f;
        [SerializeField, Min(.01f)] private float infectorSpikeMinElevated = 2f, infectorSpikeMaxElevated = 3f;
        [SerializeField, Min(0f)] private float infectorOverloadMinLoad = 3f, infectorOverloadMaxLoad = 5f;
        [SerializeField, Min(0f)] private float infectorOverloadMinOnset = 3f, infectorOverloadMaxOnset = 8f;
        [SerializeField, Min(0f)] private float infectorWaveMinPeak = 3f, infectorWaveMaxPeak = 5f;
        [SerializeField, Min(0f)] private float infectorWaveMinOnset = 2f, infectorWaveMaxOnset = 5f;
        [SerializeField, Min(.01f)] private float infectorWaveMinPeriod = 12f, infectorWaveMaxPeriod = 20f;
        [SerializeField, Min(0f)] private float infectorMinTemporalExcursionSeconds = 2f;
        [SerializeField, Min(0f)] private float carrierMinExcessLoad = 3f, carrierMaxExcessLoad = 5f;
        [SerializeField, Min(0f)] private float carrierMinOnset = .5f, carrierMaxOnset = 1.5f;
        [SerializeField, Min(.01f)] private float carrierSpikeQuiet = 2f, carrierSpikeElevated = 2f;
        [SerializeField, Min(.01f)] private float carrierMinWavePeriod = 4f, carrierMaxWavePeriod = 6f;
        [Header("Delivery infection weights")]
        [SerializeField, Min(0f)] private float phantomLoadWeight = 1f;
        [SerializeField, Min(0f)] private float blackoutWeight = 1f;
        [SerializeField, Min(0f)] private float spawnerWeight = 1f;
        [SerializeField, Min(0f)] private float payloadSpawnerWeight;
        [SerializeField, Min(0f)] private float backdoorWeight;
        [SerializeField, Min(0f)] private float corruptorWeight; // Opt in; preserves ordinary ambient defaults.
        public float CorruptorWeight { get => corruptorWeight; set => corruptorWeight = Mathf.Max(0, value); }

        private sealed class Queued
        {
            public ConnectionSpawnPlan Plan;
            public long Order;
            public string CompanyEventId, CompanyInstructionId, CompanyEventTypeId;
        }
        private readonly List<Queued> queue = new List<Queued>();
        private readonly HashSet<string> reservedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private const string IdLetters = "abcdefghijklmnopqrstuvwxyz";
        private const string IdDigits = "0123456789";
        private string[] shuffledIds;
        private int nextIdIndex;
        private bool idsExhausted;
        private System.Random random;
        private System.Random spawnerRandom;
        private System.Random businessDemandRandom;
        private double nextBusinessDemandAt;
        private bool businessClockPaused;
        private int demandArrived, demandAdmitted;
        private readonly Dictionary<string, int> pendingBusinessDemand = new Dictionary<string, int>();
        private System.Random benignPlanRandom;
        private System.Random hostileScheduleRandom;
        private System.Random identitySelectionRandom;
        private float nextHostileAt;
        private bool hostileClockPaused;
        private long nextOrder;
        private readonly Dictionary<string, float> effectiveWeights =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private readonly Dictionary<string, string[]> effectivePurposeTargets =
            new Dictionary<string, string[]>(StringComparer.OrdinalIgnoreCase);
        private string snapshotDefaultDatabaseId;
        private HashSet<string> snapshotEligiblePurposes;
        public bool IsPurposeAvailable(string id) => snapshotEligiblePurposes == null || snapshotEligiblePurposes.Contains(id);
        public IReadOnlyCollection<string> SnapshotEligiblePurposes => snapshotEligiblePurposes;

        public bool AutoGenerationEnabled { get => autoGenerationEnabled; set => autoGenerationEnabled = value; }
        // Scene-local instance binding for the opt-in snapshot experiment.
        public string[] ConfigureSnapshotTraffic(int trafficSeed,
            AmbientOriginWeight[] weightedOrigins, IReadOnlyList<TopologySnapshotData.Node> snapshotNodes)
        {
            if (snapshotNodes == null || weightedOrigins == null || weightedOrigins.Length == 0)
                throw new ArgumentException("Snapshot traffic requires nodes and weighted ingress.");
            var byType = new Dictionary<string, List<string>>(StringComparer.Ordinal);
            var available = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var node in snapshotNodes)
            {
                if (!byType.TryGetValue(node.Type, out List<string> ids)) byType.Add(node.Type, ids = new List<string>());
                ids.Add(node.Id); available.Add(node.Id);
            }
            foreach (List<string> ids in byType.Values) ids.Sort(StringComparer.Ordinal);
            var notes = new List<string>();
            var overrides = new List<PurposeTargetOverride>();
            snapshotEligiblePurposes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (ConnectionTrafficProfile profile in profiles)
            {
                if (profile == null) continue;
                string[] preference = SnapshotTargetPreference(profile);
                string chosenType = null;
                foreach (string kind in preference)
                    if (byType.ContainsKey(kind)) { chosenType = kind; break; }
                if (chosenType == null)
                {
                    if (profile.purposeTemplate)
                    {
                        profile.eligibleTargetIds = Array.Empty<string>();
                        notes.Add(profile.id + " excluded: " + string.Join("/", preference) + " is absent");
                        continue;
                    }
                    throw new InvalidOperationException("Snapshot has no compatible target for profile " + profile.id);
                }
                string[] ids = byType[chosenType].ToArray();
                profile.eligibleTargetIds = ids;
                snapshotEligiblePurposes.Add(profile.id);
                if (profile.purposeTemplate)
                {
                    overrides.Add(new PurposeTargetOverride { purposeId = profile.id, eligibleTargetIds = ids });
                }
                if (chosenType != preference[0])
                    notes.Add(profile.id + " uses " + chosenType + " because " + preference[0] + " is absent");
                if (profile.operations == null) continue;
                foreach (ConnectionOperationProfile operation in profile.operations)
                {
                    if (operation?.launchSpec == null || !operation.launchSpec.IsValid) continue;
                    string destination = operation.launchSpec.DestinationNodeId;
                    if (available.Contains(destination)) continue;
                    string target = ids[0];
                    // The authored payload-launcher points to DB; retain that service role on snapshots.
                    if (byType.TryGetValue(destination, out List<string> exact)) target = exact[0];
                    else if (byType.TryGetValue("DB", out List<string> databases)) target = databases[0];
                    operation.launchSpec = new PayloadLaunchSpec(target, operation.launchSpec.MotionProfile);
                    notes.Add(profile.id + " payload destination " + destination + " maps to " + target);
                }
            }
            seed = trafficSeed;
            randomizeSeed = false;
            snapshotDefaultDatabaseId = byType.TryGetValue("DB", out List<string> dbs) ? dbs[0] : null;
            ambientOriginId = weightedOrigins[0].nodeId;
            ambientOrigins = weightedOrigins;
            purposeTargetOverrides = overrides.ToArray();
            return notes.ToArray();
        }

        private static string[] SnapshotTargetPreference(ConnectionTrafficProfile profile)
        {
            switch (profile.id)
            {
                case "inventory-sync": return new[] { "JOBS", "DB" };
                case "sales-export": return new[] { "RPT", "DB" };
                case "storefront-page": return new[] { "WEB" };
                case "queue-dispatch": return new[] { "QUEUE" };
                case "file-archive": return new[] { "FILES" };
            }
            string target = profile.eligibleTargetIds != null && profile.eligibleTargetIds.Length > 0 ?
                profile.eligibleTargetIds[0] : "DB";
            if (target.StartsWith("DB", StringComparison.OrdinalIgnoreCase)) target = "DB";
            else if (target.StartsWith("API", StringComparison.OrdinalIgnoreCase)) target = "API";
            else if (target.StartsWith("AUTH", StringComparison.OrdinalIgnoreCase)) target = "AUTH";
            return new[] { target };
        }
        public int Seed { get => seed; set => seed = value; }
        public bool RandomizeSeed { get => randomizeSeed; set => randomizeSeed = value; }
        public IReadOnlyList<ConnectionTrafficProfile> Profiles => profiles;
        public bool HasQueuedPayloadSource
        {
            get
            {
                foreach (Queued entry in queue)
                    foreach (OperationStage stage in entry.Plan.Operations)
                        if (stage?.EffectOnCompletion == CompletionEffect.PayloadLaunch ||
                            stage?.EffectOnCompletion == CompletionEffect.InfectionDelivery &&
                            stage.InfectionPayload?.Kind == InfectionKind.PayloadSpawner)
                            return true;
                return false;
            }
        }
        public float InitialGraceSeconds => initialGraceSeconds;
        public bool HostileGenerationEnabled { get => hostileGenerationEnabled; set => hostileGenerationEnabled = value; }
        public int HostileOpportunityCount { get; private set; }
        public int HostileActivityCount { get; private set; }
        public bool ConnectionIdsExhausted => idsExhausted;
        public float IdentityHopIntervalSeconds => identityHopIntervalSeconds;
        public float AmbientIdentityHopChance
        {
            get { EffectiveIdentityChances(out float hop, out _, out _); return hop; }
            set => ambientIdentityHopChance = Mathf.Clamp01(value);
        }
        public float AmbientIdentityReactiveChance
        {
            get { EffectiveIdentityChances(out _, out float reactive, out _); return reactive; }
            set => ambientIdentityReactiveChance = Mathf.Clamp01(value);
        }
        public float AmbientIdentityMaskedChance
        {
            get { EffectiveIdentityChances(out _, out _, out float masked); return masked; }
            set => ambientIdentityMaskedChance = Mathf.Clamp01(value);
        }
        public float HostileMeanIntervalSeconds
        {
            get => hostileMeanIntervalSeconds;
            set => hostileMeanIntervalSeconds = Mathf.Max(.01f, value);
        }
        public float LegitimateMeanArrivalSeconds => legitimateMeanArrivalSeconds;
        public void SetRunDemand(float legitimateMean, float hostileMean, int shiftSeed)
        {
            if (!float.IsFinite(legitimateMean) || legitimateMean <= 0f ||
                !float.IsFinite(hostileMean) || hostileMean <= 0f)
                throw new ArgumentOutOfRangeException(nameof(legitimateMean));
            legitimateMeanArrivalSeconds = legitimateMean;
            hostileMeanIntervalSeconds = hostileMean;
            seed = shiftSeed;
            randomizeSeed = false;
        }
        public BusinessOpeningArrivalPolicy OpeningArrivalPolicy => openingArrivalPolicy;
        public float OpeningArrivalWindowSeconds => openingArrivalWindowSeconds;
        public BusinessDemandSnapshot BusinessDemand => new BusinessDemandSnapshot
        { arrived = demandArrived, admitted = demandAdmitted, waiting = pendingBusinessDemand.Count,
            unadmitted = demandArrived - demandAdmitted - pendingBusinessDemand.Count,
            nextArrivalAtSeconds = nextBusinessDemandAt, effectiveMeanArrivalSeconds = EffectiveLegitimateMeanArrivalSeconds, rateCapCount = LegitimateRateCapCount };
        public string AmbientOriginId => ambientOriginId;
        public IReadOnlyList<AmbientOriginWeight> EffectiveAmbientOrigins =>
            ambientOrigins != null && ambientOrigins.Length > 0 ? ambientOrigins :
            new[] { new AmbientOriginWeight { nodeId = ambientOriginId, weight = 1f } };
        public string[] EffectiveTargetIds(ConnectionTrafficProfile profile) =>
            profile != null && profile.id != null &&
            effectivePurposeTargets.TryGetValue(profile.id, out string[] targets) ?
                targets : profile?.eligibleTargetIds;
        public float DeliveryChance => deliveryChance;
        public float BenignOutlierChance => benignOutlierChance;
        public float BenignWavingOutlierChance => benignWavingOutlierChance;
        public float SecondAnomalyChance => secondAnomalyChance;
        public float SubtleDeliveryChance => subtleDeliveryChance;
        public float NormalWorkSpread => normalWorkSpread;
        public float LegitimateWorkloadMultiplier => legitimateWorkloadMultiplier;
        public float LoaderDelayedChance => loaderDelayedChance;
        public float LoaderMinAttackCapacityFraction => loaderMinAttackCapacityFraction;
        public float LoaderMaxAttackCapacityFraction => loaderMaxAttackCapacityFraction;
        public float LoaderMinOnsetSeconds => loaderMinOnsetSeconds;
        public float LoaderMaxOnsetSeconds => loaderMaxOnsetSeconds;
        public float LoaderSpikeQuietSeconds => loaderSpikeQuietSeconds;
        public float LoaderSpikeElevatedSeconds => loaderSpikeElevatedSeconds;
        public float LoaderMinDurationSeconds => loaderMinDurationSeconds;
        public float LoaderMaxDurationSeconds => loaderMaxDurationSeconds;
        public float InfectorDelayedChance => infectorDelayedChance;
        public float InfectorMinDeliverySeconds => infectorMinDeliverySeconds;
        public float InfectorMinFinalEvidenceSeconds => infectorMinFinalEvidenceSeconds;
        public float InfectorHighLoadWeight => infectorHighLoadWeight;
        public float InfectorLowLoadWeight => infectorLowLoadWeight;
        public float InfectorOperationWeight => infectorOperationWeight;
        public float InfectorWorkLongWeight => infectorWorkLongWeight;
        public float InfectorWavingWeight => infectorWavingWeight;
        public float InfectorSpikingWeight => infectorSpikingWeight;
        public float InfectorOverloadWeight => infectorOverloadWeight;
        public float InfectorDestinationMismatchWeight => infectorDestinationMismatchWeight;
        public float InfectorHighLoadMinMultiplier => infectorHighLoadMinMultiplier;
        public float InfectorHighLoadMaxMultiplier => infectorHighLoadMaxMultiplier;
        public OvertThreatTuningSnapshot CaptureOvertThreatTuning() => new OvertThreatTuningSnapshot
        {
            highLoadMultiplier = new[] { infectorHighLoadMinMultiplier, infectorHighLoadMaxMultiplier },
            spikeLoad = new[] { infectorSpikeMinLoad, infectorSpikeMaxLoad },
            spikeOnset = new[] { infectorSpikeMinOnset, infectorSpikeMaxOnset },
            spikeQuiet = new[] { infectorSpikeMinQuiet, infectorSpikeMaxQuiet },
            spikeElevated = new[] { infectorSpikeMinElevated, infectorSpikeMaxElevated },
            overloadLoad = new[] { infectorOverloadMinLoad, infectorOverloadMaxLoad },
            overloadOnset = new[] { infectorOverloadMinOnset, infectorOverloadMaxOnset },
            wavePeak = new[] { infectorWaveMinPeak, infectorWaveMaxPeak },
            waveOnset = new[] { infectorWaveMinOnset, infectorWaveMaxOnset },
            wavePeriod = new[] { infectorWaveMinPeriod, infectorWaveMaxPeriod },
            minTemporalExcursionSeconds = infectorMinTemporalExcursionSeconds,
            carrierExcessLoad = new[] { carrierMinExcessLoad, carrierMaxExcessLoad },
            carrierOnset = new[] { carrierMinOnset, carrierMaxOnset },
            carrierWavePeriod = new[] { carrierMinWavePeriod, carrierMaxWavePeriod },
            carrierSpikeQuiet = carrierSpikeQuiet,
            carrierSpikeElevated = carrierSpikeElevated
        };
        public float PhantomLoadWeight => phantomLoadWeight;
        public float BlackoutWeight => blackoutWeight;
        public float SpawnerWeight => spawnerWeight;
        public float PayloadSpawnerWeight => payloadSpawnerWeight;
        public float BackdoorWeight => backdoorWeight;
        public float EffectiveAmbientWeight(string profileId) =>
            profileId != null && IsPurposeAvailable(profileId) && effectiveWeights.TryGetValue(profileId, out float weight) ? weight : 0f;

        // Called once by the host at Play start, before director reset and recorder startup.
        // A new seed changes the run; later simulation resets replay this same seed.
        public void BeginPlaySession()
        {
            if (!randomizeSeed) return;
            int chosen = BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue;
            seed = chosen == seed ? (chosen == int.MaxValue ? 0 : chosen + 1) : chosen;
        }

        public void ResetDirector()
        {
            HostileOpportunityCount = HostileActivityCount = 0;
            if (!float.IsFinite(legitimateWorkloadMultiplier) || legitimateWorkloadMultiplier <= 0f ||
                !float.IsFinite(legitimateMeanArrivalSeconds) || legitimateMeanArrivalSeconds <= 0f ||
                !float.IsFinite(initialGraceSeconds) || initialGraceSeconds < 0f ||
                !float.IsFinite(openingArrivalWindowSeconds) || openingArrivalWindowSeconds < 0f ||
                !Enum.IsDefined(typeof(BusinessOpeningArrivalPolicy), openingArrivalPolicy))
                throw new InvalidOperationException("Business demand mean/workload must be positive; opening grace/window and policy must be valid.");
            if (!float.IsFinite(importantConnectionChance) || importantConnectionChance < 0 || importantConnectionChance > 1)
                throw new InvalidOperationException("IMPORTANT probability must be between zero and one.");
            legitimateRateCaps.Clear();
            importanceRandom = new System.Random(unchecked(seed ^ (int)0x1B057A1));
            businessDemandRandom = new System.Random(unchecked(seed ^ (int)0x1B3D4A7));
            nextBusinessDemandAt = initialGraceSeconds + (openingArrivalPolicy == BusinessOpeningArrivalPolicy.UniformWindow ?
                businessDemandRandom.NextDouble() * openingArrivalWindowSeconds : BusinessDemandDelay());
            businessClockPaused = false;
            demandArrived = demandAdmitted = 0; pendingBusinessDemand.Clear();
            random = new System.Random(seed);
            spawnerRandom = new System.Random(unchecked(seed ^ (int)0x53A7B10));
            benignPlanRandom = new System.Random(unchecked(seed ^ (int)0xB36E610));
            hostileScheduleRandom = new System.Random(unchecked(seed ^ (int)0x4853541));
            identitySelectionRandom = new System.Random(unchecked(seed ^ (int)0x1D37A11));
            queue.Clear();
            reservedIds.Clear();
            shuffledIds = new string[IdLetters.Length * IdDigits.Length];
            for (int i = 0; i < shuffledIds.Length; i++)
                shuffledIds[i] = new string(new[] { IdLetters[i / IdDigits.Length],
                    IdDigits[i % IdDigits.Length] });
            // A separate stream means ID changes cannot shift traffic/profile draws.
            var idRandom = new System.Random(unchecked(seed ^ (int)0x5EED1D5));
            for (int i = shuffledIds.Length - 1; i > 0; i--)
            {
                int swap = idRandom.Next(i + 1);
                (shuffledIds[i], shuffledIds[swap]) = (shuffledIds[swap], shuffledIds[i]);
            }
            nextIdIndex = 0;
            idsExhausted = false;
            nextOrder = 0;
            nextHostileAt = initialGraceSeconds + HostileDelay();
            hostileClockPaused = false;
            if (profiles == null || profiles.Length == 0)
                profiles = DefaultProfiles();
            RebuildEffectiveWeights();
            RebuildAdvancedRouting();
            if (hostileActivities == null) hostileActivities = GetComponent<HostileActivityDirector>();
            hostileActivities?.ResetActivity(seed);
        }

        private void RebuildEffectiveWeights()
        {
            effectiveWeights.Clear();
            foreach (ConnectionTrafficProfile profile in profiles)
                if (profile != null && !string.IsNullOrWhiteSpace(profile.id))
                {
                    if (effectiveWeights.ContainsKey(profile.id))
                        throw new InvalidOperationException("Duplicate traffic profile ID: " + profile.id);
                    effectiveWeights.Add(profile.id, profile.ambientWeight);
                }
            if (ambientWeightOverrides == null) return;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (AmbientWeightOverride entry in ambientWeightOverrides)
            {
                if (entry == null || string.IsNullOrWhiteSpace(entry.profileId) ||
                    float.IsNaN(entry.weight) || float.IsInfinity(entry.weight) || entry.weight < 0f)
                    throw new InvalidOperationException("Ambient weight overrides require an ID and finite nonnegative weight.");
                if (!seen.Add(entry.profileId))
                    throw new InvalidOperationException("Duplicate ambient weight override: " + entry.profileId);
                if (!effectiveWeights.ContainsKey(entry.profileId))
                    throw new InvalidOperationException("Unknown ambient weight profile: " + entry.profileId);
                effectiveWeights[entry.profileId] = entry.weight;
            }
        }

        // Scene-only overrides do not modify the canonical PURPOSE catalog.
        // Validate once at reset so an invalid multi-ingress combination cannot fail mid-run.
        private void RebuildAdvancedRouting()
        {
            effectivePurposeTargets.Clear();
            bool customOrigins = ambientOrigins != null && ambientOrigins.Length > 0;
            bool customTargets = purposeTargetOverrides != null && purposeTargetOverrides.Length > 0;
            if (!customOrigins && !customTargets) return; // Keep the four-node path untouched.

            if (customOrigins)
            {
                var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                float sum = 0f;
                foreach (AmbientOriginWeight origin in ambientOrigins)
                {
                    if (origin == null || string.IsNullOrWhiteSpace(origin.nodeId) ||
                        float.IsNaN(origin.weight) || float.IsInfinity(origin.weight) ||
                        origin.weight < 0f || !seen.Add(origin.nodeId))
                        throw new InvalidOperationException(
                            "Ambient origins require unique node IDs and finite nonnegative weights.");
                    FindNode(origin.nodeId);
                    sum += origin.weight;
                }
                if (sum <= 0f || float.IsInfinity(sum))
                    throw new InvalidOperationException(
                        "Ambient origins require a finite positive total weight.");
            }

            if (customTargets)
            {
                foreach (PurposeTargetOverride entry in purposeTargetOverrides)
                {
                    if (entry == null || string.IsNullOrWhiteSpace(entry.purposeId) ||
                        entry.eligibleTargetIds == null || entry.eligibleTargetIds.Length == 0 ||
                        effectivePurposeTargets.ContainsKey(entry.purposeId))
                        throw new InvalidOperationException(
                            "Purpose target overrides require unique PURPOSE IDs and at least one destination.");
                    ConnectionTrafficProfile profile = Array.Find(profiles, p =>
                        p != null && p.purposeTemplate && string.Equals(p.id,
                            entry.purposeId, StringComparison.OrdinalIgnoreCase));
                    if (profile == null)
                        throw new InvalidOperationException(
                            "Unknown canonical PURPOSE target override: " + entry.purposeId);
                    var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string targetId in entry.eligibleTargetIds)
                    {
                        if (string.IsNullOrWhiteSpace(targetId) || !seen.Add(targetId))
                            throw new InvalidOperationException(
                                "Purpose destinations must have unique nonempty node IDs: " +
                                entry.purposeId);
                        FindNode(targetId);
                        if (IsAmbientOrigin(targetId))
                            throw new InvalidOperationException(
                                "PURPOSE destinations cannot be external ingress nodes: " + targetId);
                    }
                    effectivePurposeTargets.Add(entry.purposeId,
                        (string[])entry.eligibleTargetIds.Clone());
                }
            }

            foreach (ConnectionTrafficProfile profile in profiles)
            {
                if (profile == null || !profile.purposeTemplate ||
                    EffectiveAmbientWeight(profile.id) <= 0f) continue;
                string[] targets = EffectiveTargetIds(profile);
                if (targets == null || targets.Length == 0)
                    throw new InvalidOperationException("PURPOSE has no destinations: " + profile.id);
                foreach (string targetId in targets)
                {
                    NodeView target = FindNode(targetId);
                    foreach (AmbientOriginWeight origin in EffectiveAmbientOrigins)
                    {
                        if (origin.weight <= 0f) continue;
                        NodeView source = FindNode(origin.nodeId);
                        if (source == target)
                            throw new InvalidOperationException(
                                "PURPOSE destination equals ambient origin: " + profile.id);
                        FindRoute(source, target); // Validate graph reachability ahead of arrivals.
                    }
                }
            }
        }

        private bool IsAmbientOrigin(string nodeId)
        {
            if (ambientOrigins == null || ambientOrigins.Length == 0)
                return string.Equals(nodeId, ambientOriginId, StringComparison.OrdinalIgnoreCase);
            foreach (AmbientOriginWeight origin in ambientOrigins)
                if (origin != null && string.Equals(nodeId, origin.nodeId,
                    StringComparison.OrdinalIgnoreCase)) return true;
            return false;
        }

        public bool IsInternalNode(NodeView node)
        {
            if (node == null || host?.Nodes == null || IsAmbientOrigin(node.NodeId))
                return false;
            foreach (NodeResources resources in host.Nodes)
                if (resources?.View == node) return true;
            return false;
        }

        private NodeView ChooseAmbientOrigin()
        {
            if (ambientOrigins == null || ambientOrigins.Length == 0)
                return FindNode(ambientOriginId); // No random draw in the original four-node mode.
            float total = 0f;
            foreach (AmbientOriginWeight origin in ambientOrigins)
                total += origin.weight;
            double choice = random.NextDouble() * total;
            AmbientOriginWeight lastPositive = null;
            foreach (AmbientOriginWeight origin in ambientOrigins)
            {
                if (origin.weight <= 0f) continue;
                lastPositive = origin;
                choice -= origin.weight;
                if (choice < 0d) return FindNode(origin.nodeId);
            }
            return FindNode(lastPositive.nodeId); // Floating-point boundary fallback.
        }

        public void QueueSpawnPlan(ConnectionSpawnPlan plan, string source = "explicit", string companyEventId = null, string companyInstructionId = null, string companyEventTypeId = null)
        {
            if (host != null && host.RunEnded) throw new InvalidOperationException(host.RunEndedMessage);
            if (plan == null || string.IsNullOrWhiteSpace(plan.ConnectionId) ||
                !reservedIds.Add(plan.ConnectionId))
                throw new InvalidOperationException("Spawn plans require a unique, nonempty connection ID.");
            try { host.ValidatePlan(plan); }
            catch { reservedIds.Remove(plan.ConnectionId); throw; }
            queue.Add(new Queued { Plan = plan, Order = nextOrder++, CompanyEventId = companyEventId, CompanyInstructionId = companyInstructionId, CompanyEventTypeId = companyEventTypeId });
            host.Recorder?.RecordPlanQueued(plan, source, host.SimulationTimeSeconds, companyEventId, companyInstructionId, companyEventTypeId);
        }

        public void Tick(float simulationTime, bool allowAmbient)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.Traffic);
            if (host != null && host.RunEnded) return;
            if (random == null) ResetDirector();
            if (!allowAmbient || !autoGenerationEnabled) businessClockPaused = true;
            else if (businessClockPaused)
            {
                // Explicit disable is not an outage. Resume without inventing missed requests.
                nextBusinessDemandAt = simulationTime + BusinessDemandDelay();
                businessClockPaused = false;
            }
            bool hostileActive = allowAmbient && autoGenerationEnabled && hostileGenerationEnabled;
            if (!hostileActive) hostileClockPaused = true;
            else if (hostileClockPaused)
            {
                // Re-enabling hostile traffic starts a fresh wait; missed opportunities
                // while the clock was disabled never arrive as a catch-up burst.
                nextHostileAt = simulationTime + HostileDelay();
                hostileClockPaused = false;
            }
            if (allowAmbient && autoGenerationEnabled)
            {
                if (hostileGenerationEnabled)
                {
                    while (nextHostileAt <= simulationTime + 0.00001f)
                    {
                        HostileOpportunityCount++;
                        float dueAt = nextHostileAt;
                        AmbientHostileActivityResult result;
                        if (hostileActivities != null)
                            result = hostileActivities.QueueAmbientActivity(dueAt);
                        else
                        {
                            ConnectionSpawnPlan plan = GenerateHostilePlan(dueAt);
                            if (plan != null) QueueSpawnPlan(plan, "ambient_hostile");
                            result = new AmbientHostileActivityResult
                            {
                                Activity = "ordinary", ConnectionPlan = plan,
                                OriginNodeId = plan?.Route[0].NodeId,
                                TargetNodeId = plan?.Target.NodeId,
                                Reason = plan == null ? idsExhausted ? "ids_exhausted" :
                                    "no_weighted_purpose" : null
                            };
                        }
                        float interval = HostileDelay();
                        if (result?.Succeeded == true) HostileActivityCount++;
                        nextHostileAt = dueAt + interval;
                        host.Recorder?.RecordHostileOpportunity(simulationTime, dueAt,
                            hostileMeanIntervalSeconds, interval, nextHostileAt, result);
                    }
                }
                CreateBusinessDemand(simulationTime);
            }
            hostileActivities?.Tick(simulationTime);
            queue.Sort((a, b) =>
            {
                int time = a.Plan.ScheduledSpawnTime.CompareTo(b.Plan.ScheduledSpawnTime);
                return time != 0 ? time : a.Order.CompareTo(b.Order);
            });
            while (queue.Count > 0 && queue[0].Plan.ScheduledSpawnTime <= simulationTime + 0.00001f)
            {
                Queued queued = queue[0]; ConnectionSpawnPlan plan = queued.Plan;
                queue.RemoveAt(0);
                bool business = pendingBusinessDemand.TryGetValue(plan.ConnectionId, out int sequence);
                var beforeRegistration = host.FindConnection(plan.ConnectionId);
                try
                {
                    host.RegisterConnection(LogicalConnectionDefinition.FromPlan(plan));
                    if (queued.CompanyEventId != null) host.Recorder?.RecordCompanyOperation("company_request_admitted",new CompanyOperationRecord {
                        eventId=queued.CompanyEventId,eventTypeId=queued.CompanyEventTypeId,instructionId=queued.CompanyInstructionId,connectionId=plan.ConnectionId,plannedAtSeconds=plan.ScheduledSpawnTime,outcome="registered" },simulationTime);
                    if (business)
                    {
                        pendingBusinessDemand.Remove(plan.ConnectionId); demandAdmitted++;
                        host.Recorder?.RecordBusinessDemand("business_demand_admitted", sequence, simulationTime,
                            plan.ScheduledSpawnTime, EffectiveLegitimateMeanArrivalSeconds, 0, nextBusinessDemandAt, plan.ConnectionId);
                    }
                }
                catch (Exception error)
                {
                    if (queued.CompanyEventId != null)
                    {
                        bool registered = host.FindConnection(plan.ConnectionId) != beforeRegistration;
                        host.Recorder?.RecordCompanyOperation(registered ? "company_request_admitted" : "company_request_unadmitted",new CompanyOperationRecord {
                            eventId=queued.CompanyEventId,eventTypeId=queued.CompanyEventTypeId,instructionId=queued.CompanyInstructionId,connectionId=plan.ConnectionId,
                            plannedAtSeconds=plan.ScheduledSpawnTime,outcome=registered ? "registered_before_callback_error" : "registration_failed",reason=error.Message },simulationTime);
                        if (registered) throw;
                        continue;
                    }
                    if (!business) throw;
                    pendingBusinessDemand.Remove(plan.ConnectionId);
                    if (host.FindConnection(plan.ConnectionId) != beforeRegistration)
                    {
                        demandAdmitted++;
                        host.Recorder?.RecordBusinessDemand("business_demand_admitted", sequence, simulationTime,
                            plan.ScheduledSpawnTime, EffectiveLegitimateMeanArrivalSeconds, 0, nextBusinessDemandAt, plan.ConnectionId,
                            "registered_before_callback_error: " + error.Message);
                        throw; // Preserve the actual registration and surface the observer error.
                    }
                    host.Recorder?.RecordBusinessDemand("business_demand_unadmitted", sequence, simulationTime,
                        plan.ScheduledSpawnTime, EffectiveLegitimateMeanArrivalSeconds, 0, nextBusinessDemandAt, plan.ConnectionId,
                        "registration_failed: " + error.Message);
                }
            }
        }

        // Development command producer. It uses the same profile-to-plan path as ambient
        // generation; queue dispatch remains independent of the ambient toggle.
        public ConnectionSpawnPlan QueueProfile(string profileId,
            ConnectionSpawnOverrides overrides = null, bool idHopping = false,
            bool idReactive = false, bool idMasked = false)
        {
            if (host != null && host.RunEnded) throw new InvalidOperationException(host.RunEndedMessage);
            if (random == null) ResetDirector();
            ConnectionTrafficProfile selected = null;
            foreach (ConnectionTrafficProfile profile in profiles)
                if (profile != null && string.Equals(profile.id, profileId,
                    StringComparison.OrdinalIgnoreCase))
                {
                    selected = profile;
                    break;
                }
            // The manual Duel carrier is available in both scenes without changing
            // their ambient profile catalog or weights.
            if (selected == null && string.Equals(profileId, "duel-auth",
                StringComparison.OrdinalIgnoreCase)) selected = DuelProfile();
            if (selected == null)
                throw new InvalidOperationException("Unknown traffic profile: " + profileId);
            if ((idHopping ? 1 : 0) + (idReactive ? 1 : 0) + (idMasked ? 1 : 0) > 1)
                throw new InvalidOperationException("Identity options cannot be combined.");
            if ((idHopping || idReactive) && (!selected.isHostile || selected.purposeTemplate) ||
                idMasked && !selected.isHostile &&
                    (!selected.purposeTemplate || overrides == null))
                throw new InvalidOperationException(
                    "Identity behavior requires a hostile profile or a purpose objective.");
            if (overrides != null)
            {
                if (!selected.purposeTemplate)
                    throw new InvalidOperationException("Objective overrides require a purpose ID: " + profileId);
                if (!Enum.IsDefined(typeof(ManualObjective), overrides.Objective))
                    throw new InvalidOperationException("Unknown objective override.");
                if (overrides.Objective != ManualObjective.Delivery &&
                    (overrides.InfectionKind.HasValue || overrides.InfectionLoad.HasValue ||
                     overrides.InfectionCadence.HasValue || overrides.ForceDestinationMismatch))
                    throw new InvalidOperationException("Infection and mismatch options require obj:delivery.");
                if (overrides.InfectionKind.HasValue &&
                    !Enum.IsDefined(typeof(InfectionKind), overrides.InfectionKind.Value))
                    throw new InvalidOperationException("Unknown infection type.");
                if (overrides.InfectionKind == InfectionKind.PayloadSpawner)
                    throw new InvalidOperationException(
                        "Payload Spawner is direct-injection only in V0.");
                if (overrides.InfectionLoad.HasValue && overrides.InfectionKind != InfectionKind.PhantomLoad)
                    throw new InvalidOperationException("infp:load requires inf:phantom-load.");
                if (overrides.InfectionCadence.HasValue && overrides.InfectionKind != InfectionKind.Spawner)
                    throw new InvalidOperationException("infp:cadence requires inf:spawner.");
                if (overrides.InfectionLoad.HasValue &&
                    (overrides.InfectionLoad.Value <= 0f ||
                     float.IsNaN(overrides.InfectionLoad.Value) ||
                     float.IsInfinity(overrides.InfectionLoad.Value)))
                    throw new InvalidOperationException("infp:load requires a finite positive number.");
                if (overrides.InfectionCadence.HasValue &&
                    (overrides.InfectionCadence.Value <= 0f ||
                     float.IsNaN(overrides.InfectionCadence.Value) ||
                     float.IsInfinity(overrides.InfectionCadence.Value)))
                    throw new InvalidOperationException("infp:cadence requires a finite positive number.");
            }
            ConnectionSpawnPlan plan = BuildPlan(selected, host.SimulationTimeSeconds, false,
                overrides, manualIdentityHop: idHopping, manualIdentityReactive: idReactive,
                manualIdentityMasked: idMasked);
            if (plan == null)
                throw new InvalidOperationException("All 260 generated connection IDs are reserved for this run.");
            QueueSpawnPlan(plan, "manual");
            return plan;
        }

        // Opt-in mechanical witness. Normal ambient selection excludes profiles with weight zero.
        public ConnectionSpawnPlan QueueHighDemandWitness(string targetId = "DB", bool obvious = true)
        {
            if (host != null && host.RunEnded) throw new InvalidOperationException(host.RunEndedMessage);
            if (random == null) ResetDirector();
            if (targetId == "DB" && snapshotDefaultDatabaseId != null)
                targetId = snapshotDefaultDatabaseId;
            NodeView origin = ChooseAmbientOrigin();
            NodeView target = FindNode(targetId);
            NodeView[] route = FindRoute(origin, target);
            string id = NewId();
            if (id == null)
                throw new InvalidOperationException("All 260 generated connection IDs are reserved for this run.");
            float load = obvious ? Range(10f, 12f) : Range(7f, 9f);
            var plan = new ConnectionSpawnPlan(host.SimulationTimeSeconds, id, route,
                "high-demand-witness", "High Demand Test",
                new[] { new OperationStage(OperationKind.Read, load * 50f, load, "High demand test") });
            QueueSpawnPlan(plan, "high-demand-witness");
            return plan;
        }

        public ConnectionSpawnPlan GenerateHostilePlan(float atTime)
        {
            if (random == null) ResetDirector();
            string objective = random.NextDouble() < deliveryChance ? "DELIVERY" : "LOADER";
            InfectionKind? infection = objective == "DELIVERY" ? ChooseInfection() : null;
            ConnectionSpawnPlan plan = GenerateWeightedPurposePlan(atTime, false, objective,
                selectedInfectionKind: infection);
            if (plan == null) return null;
            // The activity category and complete recipe are already fixed. This stream
            // never advances traffic, hostile scheduling, or recipe random state.
            float roll = (float)identitySelectionRandom.NextDouble();
            EffectiveIdentityChances(out float hop, out float reactive, out float masked);
            ConnectionIdentityMode mode = roll < hop ? ConnectionIdentityMode.ContinuousHopping :
                roll < hop + reactive ? ConnectionIdentityMode.ReactiveMisdirection :
                roll < hop + reactive + masked ? ConnectionIdentityMode.Masked :
                ConnectionIdentityMode.Normal;
            return plan.WithAmbientIdentity(mode,
                mode == ConnectionIdentityMode.ContinuousHopping ? identityHopIntervalSeconds : 0f,
                mode == ConnectionIdentityMode.ContinuousHopping ||
                mode == ConnectionIdentityMode.ReactiveMisdirection ?
                    IdentitySeed(seed, plan.ConnectionId) : 0,
                roll);
        }

        // Retarget a fully sampled hostile recipe without resampling objective, potency, noise or identity.
        // Benign catalog destinations and fixed Payload launch effects remain authoritative.
        public NodeView[] EligibleDirectiveTargets(ConnectionSpawnPlan plan)
        {
            var result = new List<NodeView>();
            if (plan == null || !plan.IsHostile || Array.Exists(plan.Operations,
                op => op.EffectOnCompletion == CompletionEffect.PayloadLaunch)) return result.ToArray();
            foreach (NodeResources node in host.Nodes)
            {
                if (!IsInternalNode(node.View) || node.View == plan.Origin) continue;
                if (plan.GenerationTrace?.mismatchedDestinationId != null &&
                    Array.Exists(plan.GenerationTrace.legitimateDestinationIds, id =>
                        string.Equals(id, node.View.NodeId, StringComparison.OrdinalIgnoreCase))) continue;
                try { FindRoute(plan.Origin, node.View); result.Add(node.View); }
                catch (InvalidOperationException) { }
            }
            return result.ToArray();
        }

        public ConnectionSpawnPlan RetargetHostilePlan(ConnectionSpawnPlan plan, string targetId)
        {
            NodeView target = FindNode(targetId);
            if (!Array.Exists(EligibleDirectiveTargets(plan), n => n == target))
                throw new InvalidOperationException("Directive target is not legal for this hostile recipe.");
            ConnectionSpawnPlan redirected = plan.WithHostileRoute(FindRoute(plan.Origin, target));
            host.ValidatePlan(redirected);
            return redirected;
        }

        // Ambient selection uses the authored launcher profile at the opportunity time.
        // Queueing and recording are owned by HostileActivityDirector.
        public ConnectionSpawnPlan GeneratePayloadLauncherPlan(float atTime, bool overtBehavior = false)
        {
            if (random == null) ResetDirector();
            ConnectionTrafficProfile profile = Array.Find(profiles, p => p != null &&
                string.Equals(p.id, "payload-launcher", StringComparison.OrdinalIgnoreCase));
            if (profile == null)
                throw new InvalidOperationException("Payload Launcher profile unavailable.");
            return BuildPlan(profile, atTime, overtCarrier: overtBehavior);
        }

        private void EffectiveIdentityChances(out float hop, out float reactive, out float masked)
        {
            hop = Mathf.Clamp01(ambientIdentityHopChance);
            reactive = Mathf.Clamp01(ambientIdentityReactiveChance);
            masked = Mathf.Clamp01(ambientIdentityMaskedChance);
            float total = hop + reactive + masked;
            if (total <= 1f) return;
            // When authored values exceed 100% together, preserve their ratio and
            // assign no normal category. Metadata reports these effective chances.
            hop /= total;
            reactive /= total;
            masked /= total;
        }

        public ConnectionSpawnPlan GeneratePortScanPlan(float atTime,
            float requestedLoad, float totalWork, float conditionSeconds,
            string targetNodeId = null, bool overtBehavior = false)
        {
            if (random == null) ResetDirector();
            NodeView origin = ChooseAmbientOrigin();
            var eligible = new List<(NodeView target, NodeView[] route)>();
            foreach (NodeResources node in host.Nodes)
            {
                NodeView target = node?.View;
                if (target == null || target == origin || IsAmbientOrigin(target.NodeId) ||
                    targetNodeId != null && !string.Equals(target.NodeId, targetNodeId,
                        StringComparison.OrdinalIgnoreCase)) continue;
                try { eligible.Add((target, FindRoute(origin, target))); }
                catch (InvalidOperationException) { }
            }
            if (eligible.Count == 0)
                throw new InvalidOperationException(targetNodeId == null ?
                    "No reachable internal Port Scan target." :
                    "Unknown or unreachable internal Port Scan target: " + targetNodeId);
            var selected = eligible[random.Next(eligible.Count)];
            string id = NewId();
            if (id == null) return null;
            var stage = new OperationStage(OperationKind.Read, totalWork, requestedLoad,
                "Retrieving service metadata", CompletionEffect.ConditionApplication,
                condition: new ConditionPayload(ConditionKind.PortScanned, conditionSeconds));
            OperationStage normal = stage;
            GeneratedKeywordSelection keyword = null;
            if (overtBehavior) stage = AttachCarrierBehavior(stage, out keyword);
            return new ConnectionSpawnPlan(atTime, id, selected.route, "port-scan",
                "Service Metadata Retrieval", new[] { stage }, true,
                generationTrace: overtBehavior ? CarrierTrace("port-scan", normal, stage, keyword) : null);
        }

        public ConnectionSpawnPlan GenerateDuelCarrierPlan(float atTime,
            string targetNodeId = null, bool overtBehavior = false)
        {
            if (random == null) ResetDirector();
            NodeView origin = ChooseAmbientOrigin();
            var eligible = new List<(NodeView target, NodeView[] route)>();
            foreach (NodeResources node in host.Nodes)
            {
                NodeView target = node?.View;
                if (target == null || target == origin || IsAmbientOrigin(target.NodeId) ||
                    targetNodeId != null && !string.Equals(target.NodeId, targetNodeId,
                        StringComparison.OrdinalIgnoreCase)) continue;
                try { eligible.Add((target, FindRoute(origin, target))); }
                catch (InvalidOperationException) { }
            }
            if (eligible.Count == 0) throw new InvalidOperationException(
                "No reachable internal Duel carrier target.");
            var selected = eligible[random.Next(eligible.Count)];
            string id = NewId();
            if (id == null) return null;
            var stage = new OperationStage(OperationKind.Read, 40f, 4f,
                "Retrieving authentication controls", CompletionEffect.DuelSchedule);
            OperationStage normal = stage;
            GeneratedKeywordSelection keyword = null;
            if (overtBehavior) stage = AttachCarrierBehavior(stage, out keyword);
            return new ConnectionSpawnPlan(atTime, id, selected.route, "duel-carrier",
                "Authentication Control Review", new[] { stage }, true,
                generationTrace: overtBehavior ? CarrierTrace("duel-carrier", normal, stage, keyword) : null);
        }

        public ConnectionSpawnPlan GenerateTargetedInfectorPlan(float atTime,
            string targetNodeId, InfectorSignature? signature = null)
        {
            if (random == null) ResetDirector();
            NodeView target = FindNode(targetNodeId);
            if (IsAmbientOrigin(target.NodeId))
                throw new InvalidOperationException("INFECTOR target must be internal.");
            // Prefer a canonical PURPOSE that already serves this node. Some reachable
            // transit nodes (WEB in Advanced) have no canonical destination yet.
            bool hasMatchingPurpose = false;
            foreach (ConnectionTrafficProfile profile in profiles)
                if (profile != null && profile.purposeTemplate &&
                    EffectiveAmbientWeight(profile.id) > 0f &&
                    Array.Exists(EffectiveTargetIds(profile), id =>
                        string.Equals(id, targetNodeId, StringComparison.OrdinalIgnoreCase)))
                    hasMatchingPurpose = true;
            float total = 0f;
            foreach (ConnectionTrafficProfile profile in profiles)
                if (profile != null && profile.purposeTemplate &&
                    (!hasMatchingPurpose || Array.Exists(EffectiveTargetIds(profile), id =>
                        string.Equals(id, targetNodeId, StringComparison.OrdinalIgnoreCase))))
                    total += Mathf.Max(0f, EffectiveAmbientWeight(profile.id));
            if (total <= 0f) return null;
            float choice = (float)random.NextDouble() * total;
            ConnectionTrafficProfile selected = null;
            foreach (ConnectionTrafficProfile profile in profiles)
            {
                if (profile == null || !profile.purposeTemplate ||
                    hasMatchingPurpose && !Array.Exists(EffectiveTargetIds(profile), id =>
                        string.Equals(id, targetNodeId, StringComparison.OrdinalIgnoreCase)) ||
                    EffectiveAmbientWeight(profile.id) <= 0f) continue;
                selected = profile;
                choice -= EffectiveAmbientWeight(profile.id);
                if (choice < 0f) break;
            }
            return BuildPlan(selected, atTime, true, targetOverride: target,
                selectedObjective: "DELIVERY", selectedInfectionKind: ChooseInfection(),
                infectorStructure: signature.HasValue ? InfectorStructure.Standard :
                    (InfectorStructure?)null, infectorPrimary: signature,
                infectorSecondary: signature.HasValue ? InfectorSignature.None :
                    (InfectorSignature?)null);
        }

        // Witness seam: objective and optional dimensions are explicit; null dimensions use
        // the same seeded choices as ordinary INFECTOR generation.
        public ConnectionSpawnPlan GenerateInfectorPlanForWitness(float atTime,
            InfectorStructure? structure = null, InfectorSignature? primary = null,
            InfectorSignature? secondary = null, InfectionKind? infection = null)
        {
            if (random == null) ResetDirector();
            if (structure.HasValue && !Enum.IsDefined(typeof(InfectorStructure), structure.Value) ||
                primary.HasValue && !Enum.IsDefined(typeof(InfectorSignature), primary.Value) ||
                secondary.HasValue && !Enum.IsDefined(typeof(InfectorSignature), secondary.Value))
                throw new ArgumentOutOfRangeException(nameof(primary));
            return GenerateWeightedPurposePlan(atTime, false, "DELIVERY",
                infectorStructure: structure, infectorPrimary: primary,
                infectorSecondary: secondary,
                selectedInfectionKind: infection ?? ChooseInfection());
        }

        // Deterministic witness seam; the production clock samples these dimensions itself.
        public ConnectionSpawnPlan GenerateLoaderPlanForWitness(float atTime,
            LoaderStructure structure, LoaderPattern pattern)
        {
            if (random == null) ResetDirector();
            if (!Enum.IsDefined(typeof(LoaderStructure), structure) ||
                !Enum.IsDefined(typeof(LoaderPattern), pattern))
                throw new ArgumentOutOfRangeException(nameof(pattern));
            return GenerateWeightedPurposePlan(atTime, false, "LOADER", structure, pattern);
        }

        private ConnectionSpawnPlan GenerateWeightedPurposePlan(float atTime, bool benign,
            string objective = null, LoaderStructure? structure = null, LoaderPattern? pattern = null,
            InfectorStructure? infectorStructure = null, InfectorSignature? infectorPrimary = null,
            InfectorSignature? infectorSecondary = null, InfectionKind? selectedInfectionKind = null)
        {
            float total = 0f;
            foreach (ConnectionTrafficProfile profile in profiles)
                if (profile != null && profile.purposeTemplate && Compatible(profile, objective))
                    total += Mathf.Max(0f, EffectiveAmbientWeight(profile.id));
            if (total <= 0f) return null;
            float choice = (float)random.NextDouble() * total;
            ConnectionTrafficProfile selected = null;
            foreach (ConnectionTrafficProfile profile in profiles)
            {
                if (profile == null || !profile.purposeTemplate || !Compatible(profile, objective) ||
                    EffectiveAmbientWeight(profile.id) <= 0f) continue;
                selected = profile;
                choice -= EffectiveAmbientWeight(profile.id);
                if (choice < 0f) break;
            }
            return BuildPlan(selected, atTime, true, forceBenign: benign,
                selectedObjective: objective, loaderStructure: structure, loaderPattern: pattern,
                infectorStructure: infectorStructure, infectorPrimary: infectorPrimary,
                infectorSecondary: infectorSecondary,
                selectedInfectionKind: selectedInfectionKind);
        }

        private static bool Compatible(ConnectionTrafficProfile purpose, string objective) =>
            purpose.purposeTemplate && (objective == null || objective == "LOADER" ||
                objective == "DELIVERY"); // The six current PURPOSES support both genera.

        private double BusinessDemandDelay() => Math.Max(.000001d,
            -Math.Log(1d - businessDemandRandom.NextDouble()) * EffectiveLegitimateMeanArrivalSeconds);

        private void CreateBusinessDemand(float now)
        {
            // Advance from ideal due times, never from occupancy, health, failure or outage state.
            while (nextBusinessDemandAt <= now)
            {
                double due = nextBusinessDemandAt, interval = BusinessDemandDelay();
                nextBusinessDemandAt = due + interval;
                int sequence = ++demandArrived;
                ConnectionSpawnPlan plan = null; string reason = null;
                try
                {
                    plan = idsExhausted ? null : GenerateBenignPlan((float)due);
                    if (plan == null) reason = idsExhausted ? "ids_exhausted" : "no_weighted_purpose";
                }
                catch (Exception error) { reason = "generation_failed: " + error.Message; }
                host.Recorder?.RecordBusinessDemand("business_demand_arrived", sequence, now, due,
                    EffectiveLegitimateMeanArrivalSeconds, interval, nextBusinessDemandAt, plan?.ConnectionId, reason);
                if (plan != null)
                {
                    try
                    {
                        if (SubstituteAutonomousTask(plan))
                        { demandAdmitted++; host.Recorder?.RecordBusinessDemand("business_demand_admitted", sequence, now, due, EffectiveLegitimateMeanArrivalSeconds, 0, nextBusinessDemandAt, plan.ConnectionId, "task_obligation_created"); continue; }
                        QueueSpawnPlan(plan, "independent_business");
                        pendingBusinessDemand.Add(plan.ConnectionId, sequence);
                        continue;
                    }
                    catch (Exception error) { reason = "queue_failed: " + error.Message; }
                }
                host.Recorder?.RecordBusinessDemand("business_demand_unadmitted", sequence, now, due,
                    EffectiveLegitimateMeanArrivalSeconds, interval, nextBusinessDemandAt, plan?.ConnectionId, reason);
            }
        }

        private float HostileDelay()
        {
            return Mathf.Max(0.1f, (float)(-Math.Log(1d -
                hostileScheduleRandom.NextDouble()) *
                Mathf.Max(0.01f, hostileMeanIntervalSeconds)));
        }

        public ConnectionSpawnPlan GenerateBenignPlan(float atTime)
        {
            if (random == null) ResetDirector();
            System.Random ambientRandom = random;
            random = benignPlanRandom;
            try
            {
                return GenerateWeightedPurposePlan(atTime, true);
            }
            finally { random = ambientRandom; }
        }

        // Uses the purpose recipe with a separate random stream. The child is queued now and
        // dispatched by Tick on the following simulation step.
        public ConnectionSpawnPlan QueueSpawnerChild(NodeInfection parent, float atTime,
            out string reason)
        {
            if (host != null && host.RunEnded) { reason = host.RunEndedError; return null; }
            if (random == null) ResetDirector();
            NodeView origin = parent.Target.View;
            var choices = new List<(ConnectionTrafficProfile profile, NodeView target)>();
            foreach (ConnectionTrafficProfile profile in profiles)
            {
                if (profile == null || !profile.purposeTemplate) continue;
                string[] targets = EffectiveTargetIds(profile);
                if (targets == null) continue;
                foreach (string targetId in targets)
                {
                    try
                    {
                        NodeView target = FindNode(targetId);
                        if (target == origin || IsAmbientOrigin(target.NodeId)) continue;
                        FindRoute(origin, target);
                        choices.Add((profile, target));
                    }
                    catch (InvalidOperationException) { }
                }
            }
            if (choices.Count == 0)
            { reason = "no_physical_internal_route"; return null; }
            if (nextIdIndex >= shuffledIds.Length)
            { reason = "ids_exhausted"; return null; }
            System.Random ambientRandom = random;
            random = spawnerRandom;
            try
            {
                InfectionKind kind = ChooseInfection(includePayloadSpawner: false);
                var chosen = choices[random.Next(choices.Count)];
                var overrides = new ConnectionSpawnOverrides(ManualObjective.Delivery, kind);
                ConnectionSpawnPlan basePlan = BuildPlan(chosen.profile, atTime, false,
                    overrides, origin, chosen.target);
                if (basePlan == null)
                { reason = "ids_exhausted"; return null; }
                var child = new ConnectionSpawnPlan(basePlan.ScheduledSpawnTime,
                    basePlan.ConnectionId, basePlan.Route, basePlan.ProfileId,
                    basePlan.ClaimedPurpose, basePlan.Operations, basePlan.IsHostile,
                    basePlan.ConnectionBehaviors, basePlan.GenerationTrace,
                    origin.NodeId, parent.SourceConnectionId, parent.AppliedAtSeconds,
                    naturalLoadNoise: basePlan.NaturalLoadNoise,
                    naturalLoadSeed: basePlan.NaturalLoadSeed);
                QueueSpawnPlan(child, "spawner");
                reason = null;
                return child;
            }
            finally { random = ambientRandom; }
        }

        private ConnectionSpawnPlan BuildPlan(ConnectionTrafficProfile selected, float atTime,
            bool ambient = false, ConnectionSpawnOverrides overrides = null,
            NodeView originOverride = null, NodeView targetOverride = null,
            bool forceBenign = false, string selectedObjective = null,
            LoaderStructure? loaderStructure = null, LoaderPattern? loaderPattern = null,
            InfectorStructure? infectorStructure = null,
            InfectorSignature? infectorPrimary = null,
            InfectorSignature? infectorSecondary = null,
            InfectionKind? selectedInfectionKind = null, bool manualIdentityHop = false,
            bool manualIdentityReactive = false, bool manualIdentityMasked = false,
            float? importanceChanceOverride = null, System.Random importanceStream = null,
            bool overtCarrier = false)
        {
            string id = NewId();
            if (id == null) return null;
            NodeView origin = originOverride != null ? originOverride : ChooseAmbientOrigin();
            string[] eligibleTargets = EffectiveTargetIds(selected);
            NodeView target = targetOverride != null ? targetOverride :
                FindNode(eligibleTargets[random.Next(eligibleTargets.Length)]);
            NodeView[] route = FindRoute(origin, target);
            var stages = new OperationStage[selected.operations.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                ConnectionOperationProfile spec = selected.operations[i];
                float load = Range(spec.minimumLoad, spec.maximumLoad);
                float work = selected.purposeTemplate
                    ? spec.meanWork * Range(1f - normalWorkSpread, 1f + normalWorkSpread)
                    : load * Range(spec.minimumDuration, spec.maximumDuration);
                stages[i] = new OperationStage(spec.operation, work, load,
                    spec.activityDescription, spec.completionEffect, spec.behaviors,
                    spec.completionEffect == CompletionEffect.InfectionDelivery ?
                        new InfectionPayload(InfectionKind.PhantomLoad,
                            host.DefaultPhantomLoad) : null,
                    launch: spec.launchSpec, logs: spec.logs);
            }
            OperationStage[] normalCarrier = overtCarrier ? (OperationStage[])stages.Clone() : null;
            GeneratedKeywordSelection carrierKeyword = null;
            if (overtCarrier)
            {
                if (selected.id != "payload-launcher")
                    throw new InvalidOperationException("Overt carrier behavior requires the launcher profile.");
                stages[0] = AttachCarrierBehavior(stages[0], out carrierKeyword);
            }
            ConnectionSpawnPlan plan;
            if (selected.purposeTemplate)
                plan = BuildPurposePlan(selected, atTime, id, route, stages, ambient,
                    overrides, forceBenign, selectedObjective, loaderStructure, loaderPattern,
                    infectorStructure, infectorPrimary, infectorSecondary, selectedInfectionKind,
                    targetOverride == null && (ambient || overrides?.ForceDestinationMismatch == true));
            else plan = new ConnectionSpawnPlan(atTime, id, route, selected.id,
                selected.claimedPurpose, stages, selected.isHostile,
                selected.connectionBehaviors,
                generationTrace: overtCarrier ? CarrierTrace(selected.id, normalCarrier[0], stages[0], carrierKeyword) : null,
                identityHopSeconds: manualIdentityHop ? identityHopIntervalSeconds : 0f,
                identitySeed: manualIdentityHop || manualIdentityReactive ? IdentitySeed(seed, id) : 0,
                identityMode: manualIdentityReactive ? ConnectionIdentityMode.ReactiveMisdirection :
                    manualIdentityHop ? ConnectionIdentityMode.ContinuousHopping :
                    manualIdentityMasked ? ConnectionIdentityMode.Masked :
                    ConnectionIdentityMode.Normal);
            if (selected.purposeTemplate && manualIdentityMasked && plan.IsHostile)
                plan = plan.WithManualIdentity(ConnectionIdentityMode.Masked);
            if (plan.IsHostile)
            {
                for (int i = 0; i < plan.Operations.Length; i++)
                {
                    var stage = plan.Operations[i];
                    // Actual DB eligibility is checked at commitment, including later targeted retargeting.
                    var tuning = host.DatabaseTuning;
                    var dbRandom = new System.Random(DatabaseSchema.Hash(seed + ":db:" + id + ":" + i));
                    var behavior = new DatabaseBehavior(
                        dbRandom.NextDouble() < tuning.acceleratedChance ? tuning.acceleratedWearPerWork : 0,
                        dbRandom.NextDouble() < tuning.completionChance ? tuning.completionDamage : 0,
                        dbRandom.NextDouble() < tuning.unexpectedChance);
                    plan.Operations[i] = new OperationStage(stage.Operation, stage.TotalWork, stage.DesiredLoad,
                        stage.ActivityDescription, stage.EffectOnCompletion, stage.Behaviors, stage.InfectionPayload,
                        stage.ConditionPayload, stage.LaunchSpec, stage.PlannedLogs, stage.IntendedDestination, behavior);
                }
                return ConfigureInfrastructurePlan(plan);
            }
            float importanceRoll = (float)(importanceStream ?? importanceRandom).NextDouble();
            float importanceChance = importanceChanceOverride ?? importantConnectionChance;
            plan = plan.WithBusinessImportance(importanceRoll < importanceChance ?
                BusinessImportance.Important : BusinessImportance.Ordinary, importanceRoll, importanceChance);
            return ConfigureInfrastructurePlan(legitimateWorkloadMultiplier == 1f ? plan : plan.WithLegitimateWorkload(legitimateWorkloadMultiplier));
        }

        private ConnectionSpawnPlan BuildPurposePlan(ConnectionTrafficProfile purpose, float atTime,
            string id, NodeView[] route, OperationStage[] normal, bool ambient,
            ConnectionSpawnOverrides overrides, bool forceBenign, string selectedObjective,
            LoaderStructure? loaderStructure, LoaderPattern? loaderPattern,
            InfectorStructure? infectorStructure, InfectorSignature? infectorPrimary,
            InfectorSignature? infectorSecondary, InfectionKind? selectedInfectionKind,
            bool mismatchAllowed)
        {
            bool hostile = overrides != null || ambient && !forceBenign;
            string objective = overrides != null ? overrides.Objective.ToString().ToUpperInvariant() :
                hostile ? selectedObjective ?? "LOADER" : "NONE";
            var stages = new List<OperationStage>(normal);
            var anomalies = new List<string>();
            string generationDecision = ambient ? "BENIGN_NORMAL" : "MANUAL_BENIGN";
            var selectedKeywords = new List<GeneratedKeywordSelection>();
            LoaderAttackPlan loaderAttack = null;
            InfectorGenerationRecord infector = null;
            NodeView[] finalRoute = route;
            string mismatchedDestinationId = null;
            if (objective == "LOADER")
            {
                generationDecision = "LOADER";
                loaderAttack = ComposeLoader(stages, route[route.Length - 1],
                    loaderStructure, loaderPattern);
                anomalies.Add("loader-capacity-demand");
                if (loaderAttack.pattern != LoaderPattern.Immediate)
                    selectedKeywords.Add(new GeneratedKeywordSelection
                    {
                        operationIndex = loaderAttack.attackOperationIndex,
                        behaviorId = loaderAttack.pattern == LoaderPattern.Overload ?
                            "LOADER_OVERLOAD" : "LOADER_SPIKING",
                        behaviorKind = loaderAttack.pattern.ToString()
                    });
            }
            else if (objective == "DELIVERY")
            {
                if (overrides?.ForceDestinationMismatch == true)
                {
                    infectorStructure = InfectorStructure.Standard;
                    infectorPrimary = InfectorSignature.DestinationMismatch;
                    infectorSecondary = InfectorSignature.None;
                }
                List<NodeView[]> mismatchRoutes = mismatchAllowed ?
                    EligibleMismatchRoutes(purpose, route[0], id, normal, overrides,
                        selectedInfectionKind) : new List<NodeView[]>();
                bool subtle = infectorPrimary == InfectorSignature.None ||
                    !infectorPrimary.HasValue && random.NextDouble() < subtleDeliveryChance;
                generationDecision = subtle ? "DELIVERY_SUBTLE" : "DELIVERY_ANOMALOUS";
                infector = ComposeInfector(stages, anomalies, selectedKeywords, subtle,
                    infectorStructure, infectorPrimary, infectorSecondary,
                    mismatchRoutes.Count > 0);
                if (infector.primarySignature == "destination-mismatch" ||
                    infector.secondarySignature == "destination-mismatch")
                {
                    finalRoute = mismatchRoutes[random.Next(mismatchRoutes.Count)];
                    mismatchedDestinationId = finalRoute[finalRoute.Length - 1].NodeId;
                }
                int last = stages.Count - 1;
                OperationStage stage = stages[last];
                InfectionKind kind = overrides != null ?
                    overrides.InfectionKind ?? InfectionKind.PhantomLoad :
                    selectedInfectionKind ?? ChooseInfection();
                if (kind == InfectionKind.Corruptor && !DatabaseSchema.IsDatabase(finalRoute[finalRoute.Length - 1]))
                    throw new InvalidOperationException("CORRUPTOR requires a compatible DB destination.");
                if (overrides == null && DatabaseSchema.IsDatabase(finalRoute[finalRoute.Length - 1]) && corruptorWeight > 0)
                {
                    float ordinaryWeight = Mathf.Max(0, phantomLoadWeight) + Mathf.Max(0, blackoutWeight) + Mathf.Max(0, spawnerWeight) +
                        Mathf.Max(0, payloadSpawnerWeight) + Mathf.Max(0, backdoorWeight);
                    // Separate concrete-plan draw: disabled CORRUPTOR never consumes existing RNG.
                    if (new System.Random(DatabaseSchema.Hash(seed + ":corruptor:" + id)).NextDouble() < corruptorWeight / (ordinaryWeight + corruptorWeight))
                        kind = InfectionKind.Corruptor;
                }
                stages[last] = Changed(stage, effect: CompletionEffect.InfectionDelivery,
                    payload: Payload(kind, overrides));
            }
            else if (ambient && random.NextDouble() < benignOutlierChance)
            {
                generationDecision = "BENIGN_OUTLIER";
                if (random.NextDouble() < benignWavingOutlierChance)
                    selectedKeywords.Add(AddWaving(stages));
                else if (random.NextDouble() < 0.25) selectedKeywords.Add(AddKeyword(stages));
                else
                {
                    string anomaly = RandomAnomaly();
                    ApplyAnomaly(stages, anomaly, false);
                    anomalies.Add(anomaly);
                }
            }
            if (hostile)
                ComposeHostileLogs(stages, id, purpose.id, objective,
                    stages[stages.Count - 1].InfectionPayload?.Kind);
            var trace = new ConnectionGenerationTrace
            {
                purposeId = purpose.id, objective = objective,
                legitimateDestinationIds = (string[])EffectiveTargetIds(purpose).Clone(),
                originalDestinationId = route[route.Length - 1].NodeId,
                mismatchedDestinationId = mismatchedDestinationId,
                finalDestinationId = finalRoute[finalRoute.Length - 1].NodeId,
                finalRouteNodeIds = Array.ConvertAll(finalRoute, node => node.NodeId),
                generationDecision = generationDecision,
                selectedInfectionKind = stages[stages.Count - 1].InfectionPayload?.Kind.ToString(),
                selectedInfectionLoad = stages[stages.Count - 1].InfectionPayload?.RequestedLoad ?? 0f,
                selectedInfectionCadence = stages[stages.Count - 1].InfectionPayload?.CadenceSeconds ?? 0f,
                selectedKeywords = selectedKeywords.ToArray(),
                anomalies = anomalies.ToArray(),
                normalOperations = ConnectionGenerationTrace.Capture(normal),
                finalOperations = ConnectionGenerationTrace.Capture(stages.ToArray()),
                loaderAttack = loaderAttack?.Copy(),
                hasInfector = infector != null,
                infector = infector?.Copy(),
                forcedOptions = overrides == null ? null : new ForcedGenerationOptions
                {
                    objective = objective,
                    infectionType = overrides.InfectionKind?.ToString(),
                    hasLoadParameter = overrides.InfectionLoad.HasValue,
                    loadParameter = overrides.InfectionLoad ?? 0f,
                    hasCadenceParameter = overrides.InfectionCadence.HasValue,
                    cadenceParameter = overrides.InfectionCadence ?? 0f,
                    forceDestinationMismatch = overrides.ForceDestinationMismatch
                }
            };
            return new ConnectionSpawnPlan(atTime, id, finalRoute, purpose.id, purpose.claimedPurpose,
                stages.ToArray(), hostile, purpose.connectionBehaviors, trace,
                loaderAttack: loaderAttack, naturalLoadNoise: true, naturalLoadSeed: seed);
        }

        private List<NodeView[]> EligibleMismatchRoutes(ConnectionTrafficProfile purpose,
            NodeView origin, string id, OperationStage[] normal,
            ConnectionSpawnOverrides overrides, InfectionKind? selectedKind)
        {
            var routes = new List<NodeView[]>();
            string[] legitimate = EffectiveTargetIds(purpose);
            var candidateStages = (OperationStage[])normal.Clone();
            int last = candidateStages.Length - 1;
            candidateStages[last] = Changed(candidateStages[last],
                effect: CompletionEffect.InfectionDelivery,
                payload: Payload(overrides?.InfectionKind ?? selectedKind ?? InfectionKind.PhantomLoad,
                    overrides));
            foreach (NodeResources node in host.Nodes)
            {
                NodeView target = node?.View;
                if (target == null || target == origin || !IsInternalNode(target) ||
                    Array.Exists(legitimate, targetId => string.Equals(targetId, target.NodeId,
                        StringComparison.OrdinalIgnoreCase))) continue;
                try
                {
                    NodeView[] route = FindRoute(origin, target);
                    host.ValidatePlan(new ConnectionSpawnPlan(0f, id, route, purpose.id,
                        purpose.claimedPurpose, candidateStages, true));
                    routes.Add(route);
                }
                catch (InvalidOperationException) { }
            }
            return routes;
        }

        private LoaderAttackPlan ComposeLoader(List<OperationStage> stages, NodeView target,
            LoaderStructure? forcedStructure, LoaderPattern? forcedPattern)
        {
            LoaderStructure structure = forcedStructure ??
                (random.NextDouble() < loaderDelayedChance ? LoaderStructure.Delayed : LoaderStructure.Single);
            LoaderPattern pattern = forcedPattern ?? (LoaderPattern)random.Next(3);
            int sourceIndex = stages.Count - 1;
            OperationStage source = stages[sourceIndex];
            if (structure == LoaderStructure.Single)
            {
                // The sampled PURPOSE supplies the operation kind and plausible activity.
                sourceIndex = random.Next(stages.Count);
                source = stages[sourceIndex];
                stages.Clear();
                stages.Add(source);
            }
            else stages.Add(source);
            int attackIndex = stages.Count - 1;
            float capacity = 0f;
            foreach (NodeResources node in host.Nodes)
                if (node.View == target) { capacity = node.LoadCapacity; break; }
            if (capacity <= 0f) throw new InvalidOperationException("LOADER target needs positive LOAD capacity.");
            float attackLoad = Mathf.Max(capacity * Range(loaderMinAttackCapacityFraction,
                loaderMaxAttackCapacityFraction), source.DesiredLoad +
                Mathf.Max(0.5f, capacity * 0.2f));
            float onset = pattern == LoaderPattern.Immediate ? 0f :
                Range(loaderMinOnsetSeconds, loaderMaxOnsetSeconds);
            float duration = Range(loaderMinDurationSeconds, loaderMaxDurationSeconds);
            // Preserve sampled productive requirements unless a temporal attack would finish
            // before its first meaningful window. One elevated interval is the bounded window;
            // the extra second covers the host's existing coarse LOADER segment boundary.
            float initialWindow = pattern == LoaderPattern.Immediate ? 0f : loaderSpikeElevatedSeconds;
            float productiveCeiling = source.DesiredLoad * (1f + (host.NaturalLoadNoiseEnabled ? host.NaturalLoadNoiseAmplitude : 0f));
            float work = pattern == LoaderPattern.Immediate ? source.TotalWork : Mathf.Max(source.TotalWork,
                productiveCeiling * (onset + initialWindow + 1f) + 0.01f);
            var behaviors = new List<TimedModifierBehaviorDefinition>(source.Behaviors);
            if (pattern == LoaderPattern.Immediate)
                behaviors.Add(new TimedModifierBehaviorDefinition("LOADER_LOAD", 0, 0, 0,
                    attackLoad - source.DesiredLoad, nonproductiveLoad: true));
            if (pattern == LoaderPattern.Overload)
                behaviors.Add(TimedModifierBehaviorDefinition.Overload("LOADER_OVERLOAD",
                    onset, attackLoad - source.DesiredLoad, nonproductiveLoad: true));
            if (pattern == LoaderPattern.Spiking)
                behaviors.Add(TimedModifierBehaviorDefinition.Spiking("LOADER_SPIKING",
                    loaderSpikeQuietSeconds, loaderSpikeElevatedSeconds,
                    attackLoad - source.DesiredLoad, onset, nonproductiveLoad: true));
            behaviors.Add(new TimedModifierBehaviorDefinition("LOADER_ACTIVE", onset, 0, 0, 0));
            stages[attackIndex] = new OperationStage(source.Operation, work,
                source.DesiredLoad,
                source.ActivityDescription, CompletionEffect.None, behaviors.ToArray(),
                logs: source.PlannedLogs);
            return new LoaderAttackPlan
            {
                structure = structure, pattern = pattern,
                attackOperationIndex = attackIndex, targetCapacity = capacity,
                normalLoad = source.DesiredLoad, attackLoad = attackLoad,
                normalWork = source.TotalWork, attackWork = work, initialActiveWindowSeconds = initialWindow,
                onsetSeconds = onset, spikeQuietSeconds = pattern == LoaderPattern.Spiking ?
                    loaderSpikeQuietSeconds : 0f,
                spikeElevatedSeconds = pattern == LoaderPattern.Spiking ?
                    loaderSpikeElevatedSeconds : 0f,
                durationSeconds = duration
            };
        }

        private InfectorGenerationRecord ComposeInfector(List<OperationStage> stages,
            List<string> anomalies, List<GeneratedKeywordSelection> selectedKeywords,
            bool subtle, InfectorStructure? forcedStructure,
            InfectorSignature? forcedPrimary, InfectorSignature? forcedSecondary,
            bool mismatchAvailable)
        {
            float normalNominal = NominalSeconds(stages);
            var normalSources = new List<int>();
            for (int i = 0; i < stages.Count; i++) normalSources.Add(i);
            InfectorStructure structure = forcedStructure ?? (subtle ? InfectorStructure.Standard :
                random.NextDouble() < infectorDelayedChance ?
                    InfectorStructure.Delayed : InfectorStructure.Standard);
            if (subtle && (structure != InfectorStructure.Standard ||
                forcedSecondary.HasValue && forcedSecondary.Value != InfectorSignature.None))
                throw new ArgumentException("A subtle INFECTOR must retain its normal PURPOSE arc.");
            int earliestChange = int.MaxValue;
            InfectorSignature primary = InfectorSignature.None;
            InfectorSignature secondary = InfectorSignature.None;
            if (!subtle)
            {
                if (structure == InfectorStructure.Delayed)
                {
                    OperationStage last = stages[stages.Count - 1];
                    OperationKind kind = (OperationKind)random.Next(3);
                    stages.Add(Changed(last, kind: kind,
                        description: kind == last.Operation ? last.ActivityDescription : Activity(kind)));
                    normalSources.Add(normalSources[normalSources.Count - 1]);
                    earliestChange = stages.Count - 1;
                }
                primary = forcedPrimary ?? ChooseInfectorSignature(InfectorSignature.None, mismatchAvailable);
                if (primary == InfectorSignature.None)
                    throw new ArgumentException("An anomalous INFECTOR needs a signature.");
                if (primary == InfectorSignature.DestinationMismatch && !mismatchAvailable)
                    throw new InvalidOperationException("No eligible mismatched destination for this PURPOSE.");
                earliestChange = Mathf.Min(earliestChange,
                    ApplyInfectorSignature(stages, normalSources, structure, primary));
                anomalies.Add(SignatureId(primary));
                if (IsTemporal(primary))
                    selectedKeywords.Add(TemporalSelection(primary, earliestChange));
                if (forcedSecondary.HasValue || random.NextDouble() < secondAnomalyChance)
                {
                    secondary = forcedSecondary ?? ChooseInfectorSignature(primary, mismatchAvailable);
                    if (secondary != InfectorSignature.None)
                    {
                        if (!CompatibleSignatures(primary, secondary))
                            throw new ArgumentException("INFECTOR signatures conflict.");
                        if (secondary == InfectorSignature.DestinationMismatch && !mismatchAvailable)
                            throw new InvalidOperationException("No eligible mismatched destination for this PURPOSE.");
                        int generatedTemporalIndex = IsTemporal(primary) ?
                            selectedKeywords[0].operationIndex : -1;
                        int secondaryIndex = ApplyInfectorSignature(stages, normalSources, structure, secondary,
                            generatedTemporalIndex);
                        earliestChange = Mathf.Min(earliestChange, secondaryIndex);
                        anomalies.Add(SignatureId(secondary));
                        if (IsTemporal(secondary))
                            selectedKeywords.Add(TemporalSelection(secondary, secondaryIndex));
                    }
                }
            }
            int deliveryIndex = stages.Count - 1;
            float composedNominal = NominalSeconds(stages);
            float finalNominal = stages[deliveryIndex].TotalWork /
                stages[deliveryIndex].DesiredLoad;
            bool temporal = IsTemporal(primary) || IsTemporal(secondary);
            float conservativeTotal = temporal ? ConservativeProductiveSeconds(stages) : composedNominal;
            float conservativeFinal = temporal ? ConservativeProductiveSeconds(stages[deliveryIndex]) : finalNominal;
            float workAdded = 0f;
            string reason = "none";
            if (!subtle)
            {
                if (temporal)
                {
                    OperationStage last = stages[deliveryIndex];
                    float upperLoad = ProductiveCeiling(last);
                    float neededForTotal = Mathf.Max(0f,
                        infectorMinDeliverySeconds - (conservativeTotal - conservativeFinal)) * upperLoad;
                    float visibleAfter = TemporalVisibleAfter(last);
                    float neededForFinal = earliestChange == deliveryIndex ?
                        (infectorMinFinalEvidenceSeconds + visibleAfter) * upperLoad : 0f;
                    workAdded = Mathf.Max(0f,
                        Mathf.Max(neededForTotal, neededForFinal) - last.TotalWork);
                    if (workAdded > 0f)
                    {
                        stages[deliveryIndex] = Changed(last, work: last.TotalWork + workAdded);
                        reason = "temporal_productive_delivery_window";
                    }
                }
                else
                {
                    float totalShortfall = Mathf.Max(0f, infectorMinDeliverySeconds - composedNominal);
                    float finalShortfall = earliestChange == deliveryIndex ?
                        Mathf.Max(0f, infectorMinFinalEvidenceSeconds - finalNominal) : 0f;
                    float secondsAdded = Mathf.Max(totalShortfall, finalShortfall);
                    if (secondsAdded > 0f)
                    {
                        OperationStage last = stages[deliveryIndex];
                        workAdded = secondsAdded * last.DesiredLoad;
                        stages[deliveryIndex] = Changed(last, work: last.TotalWork + workAdded);
                        reason = totalShortfall > 0f && finalShortfall > 0f ?
                            "minimum_total_and_final_evidence" : totalShortfall > 0f ?
                            "minimum_total" : "minimum_final_evidence";
                    }
                }
            }
            else if (composedNominal < infectorMinDeliverySeconds)
                reason = "subtle_natural_baseline";
            int temporalIndex = -1;
            foreach (GeneratedKeywordSelection keyword in selectedKeywords)
                if (IsGeneratedTemporalId(keyword.behaviorId))
                    temporalIndex = keyword.operationIndex;
            float visibleAt = temporalIndex < 0 ? 0f :
                TemporalVisibleAfter(stages[temporalIndex]);
            float temporalStageSeconds = temporalIndex < 0 ? 0f :
                ConservativeProductiveSeconds(stages[temporalIndex]);
            return new InfectorGenerationRecord
            {
                structure = structure.ToString().ToUpperInvariant(),
                primarySignature = SignatureId(primary),
                secondarySignature = SignatureId(secondary),
                normalSourceOperationIndexes = normalSources.ToArray(),
                temporalOperationIndex = temporalIndex,
                temporalVisibleAtSeconds = visibleAt,
                temporalStageConservativeSeconds = temporalStageSeconds,
                temporalPostExcursionSeconds = temporalIndex < 0 ? 0f :
                    temporalStageSeconds - visibleAt,
                deliveryOperationIndex = deliveryIndex,
                normalNominalDeliverySeconds = normalNominal,
                composedNominalDeliverySeconds = composedNominal,
                finalNominalDeliverySeconds = NominalSeconds(stages),
                finalOperationNominalSeconds = stages[deliveryIndex].TotalWork /
                    stages[deliveryIndex].DesiredLoad,
                composedConservativeDeliverySeconds = conservativeTotal,
                finalConservativeDeliverySeconds = temporal ?
                    ConservativeProductiveSeconds(stages) : NominalSeconds(stages),
                finalOperationConservativeSeconds = temporal ?
                    ConservativeProductiveSeconds(stages[deliveryIndex]) :
                    stages[deliveryIndex].TotalWork / stages[deliveryIndex].DesiredLoad,
                deliveryWindowWorkAdded = workAdded,
                deliveryWindowCorrectionReason = reason
            };
        }

        private InfectorSignature ChooseInfectorSignature(InfectorSignature previous,
            bool mismatchAvailable)
        {
            float high = CompatibleSignatures(previous, InfectorSignature.HighLoad) ?
                Mathf.Max(0f, infectorHighLoadWeight) : 0f;
            float low = CompatibleSignatures(previous, InfectorSignature.LowLoad) ?
                Mathf.Max(0f, infectorLowLoadWeight) : 0f;
            float operation = CompatibleSignatures(previous, InfectorSignature.OperationDeviation) ?
                Mathf.Max(0f, infectorOperationWeight) : 0f;
            float work = CompatibleSignatures(previous, InfectorSignature.WorkLong) ?
                Mathf.Max(0f, infectorWorkLongWeight) : 0f;
            float waving = CompatibleSignatures(previous, InfectorSignature.Waving) ?
                Mathf.Max(0f, infectorWavingWeight) : 0f;
            float spiking = CompatibleSignatures(previous, InfectorSignature.Spiking) ?
                Mathf.Max(0f, infectorSpikingWeight) : 0f;
            float overload = CompatibleSignatures(previous, InfectorSignature.Overload) ?
                Mathf.Max(0f, infectorOverloadWeight) : 0f;
            float mismatch = mismatchAvailable &&
                CompatibleSignatures(previous, InfectorSignature.DestinationMismatch) ?
                    Mathf.Max(0f, infectorDestinationMismatchWeight) : 0f;
            float total = high + low + operation + work + waving + spiking + overload + mismatch;
            if (total <= 0f)
            {
                // An optional secondary signature may have no compatible authored choice (e.g. WAVING-only remainder).
                if (previous != InfectorSignature.None) return InfectorSignature.None;
                throw new InvalidOperationException("INFECTOR signature weights need a compatible positive choice.");
            }
            float draw = (float)random.NextDouble() * total;
            return draw < high ? InfectorSignature.HighLoad :
                draw < high + low ? InfectorSignature.LowLoad :
                draw < high + low + operation ? InfectorSignature.OperationDeviation :
                draw < high + low + operation + work ? InfectorSignature.WorkLong :
                draw < high + low + operation + work + waving ? InfectorSignature.Waving :
                draw < high + low + operation + work + waving + spiking ? InfectorSignature.Spiking :
                draw < high + low + operation + work + waving + spiking + overload || mismatch <= 0f ?
                    InfectorSignature.Overload : InfectorSignature.DestinationMismatch;
        }

        private static bool CompatibleSignatures(InfectorSignature first, InfectorSignature next) =>
            next != InfectorSignature.None &&
            !(IsLoadSignature(first) && IsLoadSignature(next) ||
              first == InfectorSignature.WorkLong &&
                  (next == InfectorSignature.HighLoad || next == InfectorSignature.LowLoad) ||
              next == InfectorSignature.WorkLong &&
                  (first == InfectorSignature.HighLoad || first == InfectorSignature.LowLoad) ||
              first == InfectorSignature.OperationDeviation &&
                  next == InfectorSignature.OperationDeviation ||
              first == InfectorSignature.DestinationMismatch &&
                  next == InfectorSignature.DestinationMismatch);

        private static bool IsLoadSignature(InfectorSignature signature) =>
            signature == InfectorSignature.HighLoad || signature == InfectorSignature.LowLoad ||
            signature == InfectorSignature.Waving || signature == InfectorSignature.Spiking ||
            signature == InfectorSignature.Overload;

        private static bool IsTemporal(InfectorSignature signature) =>
            signature == InfectorSignature.Waving || signature == InfectorSignature.Spiking ||
            signature == InfectorSignature.Overload;

        private int ApplyInfectorSignature(List<OperationStage> stages, List<int> normalSources,
            InfectorStructure structure, InfectorSignature signature,
            int generatedTemporalOperationIndex = -1)
        {
            int index = structure == InfectorStructure.Delayed ? stages.Count - 1 :
                random.Next(stages.Count);
            OperationStage stage = stages[index];
            switch (signature)
            {
                case InfectorSignature.DestinationMismatch:
                    return 0;
                case InfectorSignature.HighLoad:
                    float highLoad = stage.DesiredLoad * Range(infectorHighLoadMinMultiplier,
                        infectorHighLoadMaxMultiplier);
                    stages[index] = Changed(stage, load: highLoad,
                        work: stage.TotalWork * (highLoad / stage.DesiredLoad));
                    break;
                case InfectorSignature.LowLoad:
                    stages[index] = Changed(stage,
                        load: stage.DesiredLoad * Range(0.2f, 0.5f));
                    break;
                case InfectorSignature.WorkLong:
                    stages[index] = Changed(stage, work: stage.TotalWork * Range(2f, 4f));
                    break;
                case InfectorSignature.Waving:
                    stages[index] = AttachInfectorTemporal(stage, signature);
                    break;
                case InfectorSignature.Spiking:
                case InfectorSignature.Overload:
                    stages[index] = AttachInfectorTemporal(stage, signature);
                    break;
                case InfectorSignature.OperationDeviation:
                    OperationKind other = (OperationKind)(((int)stage.Operation +
                        1 + random.Next(2)) % 3);
                    if (structure == InfectorStructure.Standard && random.NextDouble() < 0.5)
                    {
                        // An appended operation copies authored behaviors, but the generated
                        // temporal signature belongs only to its selected stage.
                        TimedModifierBehaviorDefinition[] behaviors =
                            index == generatedTemporalOperationIndex ?
                                WithoutAppendedGeneratedTemporal(stage) : stage.Behaviors;
                        stages.Add(Changed(stage, kind: other,
                            description: Activity(other), behaviors: behaviors));
                        normalSources.Add(normalSources[index]);
                        index = stages.Count - 1;
                    }
                    else stages[index] = Changed(stage, kind: other,
                        description: Activity(other));
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(signature));
            }
            return index;
        }

        private static TimedModifierBehaviorDefinition[] WithoutAppendedGeneratedTemporal(
            OperationStage source)
        {
            TimedModifierBehaviorDefinition[] behaviors = source.Behaviors;
            int generatedIndex = behaviors.Length - 1;
            if (generatedIndex < 0 || behaviors[generatedIndex] == null ||
                !behaviors[generatedIndex].NonproductiveLoad ||
                !IsGeneratedTemporalId(behaviors[generatedIndex].Id))
                throw new InvalidOperationException("Generated temporal behavior must be the last source behavior.");
            var retained = new TimedModifierBehaviorDefinition[generatedIndex];
            Array.Copy(behaviors, retained, generatedIndex);
            return retained;
        }

        private static bool IsGeneratedTemporalId(string id) =>
            id == "WAVING" || id == "SPIKING" || id == "OVERLOAD";

        private static string SignatureId(InfectorSignature signature) =>
            signature == InfectorSignature.HighLoad ? "high-load" :
            signature == InfectorSignature.LowLoad ? "low-load" :
            signature == InfectorSignature.OperationDeviation ? "operation-deviation" :
            signature == InfectorSignature.WorkLong ? "work-deviation" :
            signature == InfectorSignature.Waving ? "waving" :
            signature == InfectorSignature.Spiking ? "spiking" :
            signature == InfectorSignature.Overload ? "overload" :
            signature == InfectorSignature.DestinationMismatch ? "destination-mismatch" : "none";

        private OperationStage AttachInfectorTemporal(OperationStage stage,
            InfectorSignature signature)
        {
            TimedModifierBehaviorDefinition behavior;
            if (signature == InfectorSignature.Spiking)
                behavior = TimedModifierBehaviorDefinition.Spiking("SPIKING",
                    Range(infectorSpikeMinQuiet, infectorSpikeMaxQuiet),
                    Range(infectorSpikeMinElevated, infectorSpikeMaxElevated),
                    Range(infectorSpikeMinLoad, infectorSpikeMaxLoad),
                    Range(infectorSpikeMinOnset, infectorSpikeMaxOnset),
                    nonproductiveLoad: true);
            else if (signature == InfectorSignature.Overload)
                behavior = TimedModifierBehaviorDefinition.Overload("OVERLOAD",
                    Range(infectorOverloadMinOnset, infectorOverloadMaxOnset),
                    Range(infectorOverloadMinLoad, infectorOverloadMaxLoad),
                    nonproductiveLoad: true);
            else if (signature == InfectorSignature.Waving)
                behavior = TimedModifierBehaviorDefinition.Waving("WAVING",
                    Range(infectorWaveMinOnset, infectorWaveMaxOnset), 0f,
                    Range(infectorWaveMinPeak, infectorWaveMaxPeak),
                    Range(infectorWaveMinPeriod, infectorWaveMaxPeriod),
                    nonproductiveLoad: true);
            else throw new ArgumentOutOfRangeException(nameof(signature));
            var behaviors = new List<TimedModifierBehaviorDefinition>(stage.Behaviors) { behavior };
            var changed = Changed(stage, behaviors: behaviors.ToArray());
            float minimumWork = ProductiveCeiling(changed) *
                (TemporalVisibleAfter(changed) + infectorMinTemporalExcursionSeconds) + .01f;
            return changed.TotalWork < minimumWork ?
                Changed(changed, work: minimumWork) : changed;
        }

        private static GeneratedKeywordSelection TemporalSelection(InfectorSignature signature,
            int index) => new GeneratedKeywordSelection
            {
                operationIndex = index,
                behaviorId = signature == InfectorSignature.Spiking ? "SPIKING" :
                    signature == InfectorSignature.Overload ? "OVERLOAD" : "WAVING",
                behaviorKind = signature == InfectorSignature.Spiking ? "Spiking" :
                    signature == InfectorSignature.Overload ? "Overload" : "Waving"
            };

        private OperationStage AttachWaving(OperationStage stage)
        {
            float baseLoad = stage.DesiredLoad;
            float negative = Range(0.4f, 0.75f) * Mathf.Min(baseLoad, 2f);
            float positive = Range(0.4f, Mathf.Max(0.4f,
                Mathf.Min(1.5f, baseLoad * 0.75f)));
            var behaviors = new List<TimedModifierBehaviorDefinition>(stage.Behaviors)
            {
                TimedModifierBehaviorDefinition.Waving("WAVING",
                    Range(2f, 5f), -negative, positive, Range(15f, 30f))
            };
            return Changed(stage, behaviors: behaviors.ToArray());
        }

        private GeneratedKeywordSelection AddWaving(List<OperationStage> stages)
        {
            int index = random.Next(stages.Count);
            stages[index] = AttachWaving(stages[index]);
            return WavingSelection(index);
        }

        private static GeneratedKeywordSelection WavingSelection(int index) =>
            new GeneratedKeywordSelection
            {
                operationIndex = index, behaviorId = "WAVING", behaviorKind = "Waving"
            };

        private OperationStage AttachCarrierBehavior(OperationStage stage,
            out GeneratedKeywordSelection selection)
        {
            float load = Range(carrierMinExcessLoad, carrierMaxExcessLoad);
            float onset = Range(carrierMinOnset, carrierMaxOnset);
            TimedModifierBehaviorDefinition behavior;
            switch (random.Next(3))
            {
                case 0:
                    behavior = TimedModifierBehaviorDefinition.Spiking("SPIKING",
                        carrierSpikeQuiet, carrierSpikeElevated, load, onset,
                        nonproductiveLoad: true);
                    break;
                case 1:
                    behavior = TimedModifierBehaviorDefinition.Overload("OVERLOAD", onset,
                        load, nonproductiveLoad: true);
                    break;
                default:
                    behavior = TimedModifierBehaviorDefinition.Waving("WAVING", onset,
                        0f, load, Range(carrierMinWavePeriod, carrierMaxWavePeriod),
                        nonproductiveLoad: true);
                    break;
            }
            var behaviors = new List<TimedModifierBehaviorDefinition>(stage.Behaviors) { behavior };
            selection = new GeneratedKeywordSelection
            {
                operationIndex = 0, behaviorId = behavior.Id,
                behaviorKind = behavior.Kind.ToString()
            };
            return Changed(stage, behaviors: behaviors.ToArray());
        }

        private static ConnectionGenerationTrace CarrierTrace(string profileId,
            OperationStage normal, OperationStage final, GeneratedKeywordSelection keyword) =>
            new ConnectionGenerationTrace
            {
                purposeId = profileId, objective = "CARRIER",
                generationDecision = "AMBIENT_CARRIER_BEHAVIOR",
                selectedKeywords = new[] { keyword },
                anomalies = new[] { keyword.behaviorKind.ToLowerInvariant() },
                normalOperations = ConnectionGenerationTrace.Capture(new[] { normal }),
                finalOperations = ConnectionGenerationTrace.Capture(new[] { final })
            };

        private float ProductiveCeiling(OperationStage stage)
        {
            float upper = stage.DesiredLoad * (host.NaturalLoadNoiseEnabled ?
                1f + host.NaturalLoadNoiseAmplitude : 1f);
            foreach (TimedModifierBehaviorDefinition behavior in stage.Behaviors)
                if (!behavior.NonproductiveLoad)
                    upper += behavior.Kind == ConnectionBehaviorKind.Waving ?
                        Mathf.Max(0f, behavior.MaximumLoadOffset) :
                        Mathf.Max(0f, behavior.LoadDelta);
            return upper;
        }

        private static float TemporalVisibleAfter(OperationStage stage)
        {
            float latest = 0f;
            foreach (TimedModifierBehaviorDefinition behavior in stage.Behaviors)
                if (behavior.NonproductiveLoad && IsGeneratedTemporalId(behavior.Id))
                {
                    float excursion = behavior.Kind == ConnectionBehaviorKind.Waving ?
                        behavior.WavePeriodSeconds * .5f :
                        behavior.Kind == ConnectionBehaviorKind.Spiking ?
                            behavior.ElevatedIntervalSeconds * .5f : 0f;
                    latest = Mathf.Max(latest, behavior.Kind == ConnectionBehaviorKind.Spiking ?
                        behavior.SpikeInitialDelaySeconds + excursion :
                        behavior.StartAfterSeconds + excursion);
                }
            return latest;
        }

        private float ConservativeProductiveSeconds(OperationStage stage) =>
            stage.TotalWork / ProductiveCeiling(stage);

        private float ConservativeProductiveSeconds(IEnumerable<OperationStage> stages)
        {
            float seconds = 0f;
            foreach (OperationStage stage in stages)
                seconds += ConservativeProductiveSeconds(stage);
            return seconds;
        }

        private static float NominalSeconds(IEnumerable<OperationStage> stages)
        {
            float seconds = 0f;
            foreach (OperationStage stage in stages)
                seconds += stage.TotalWork / stage.DesiredLoad;
            return seconds;
        }

        private InfectionPayload Payload(InfectionKind kind, ConnectionSpawnOverrides overrides) =>
            new InfectionPayload(kind,
                kind == InfectionKind.PhantomLoad ? overrides?.InfectionLoad ?? host.DefaultPhantomLoad : 0f,
                kind == InfectionKind.Spawner ? overrides?.InfectionCadence ?? host.DefaultSpawnerCadence :
                kind == InfectionKind.PayloadSpawner ? host.DefaultPayloadSpawnerCadence : 0f);

        private InfectionKind ChooseInfection(bool includePayloadSpawner = true)
        {
            float phantom = Mathf.Max(0f, phantomLoadWeight);
            float blackout = Mathf.Max(0f, blackoutWeight);
            float spawner = Mathf.Max(0f, spawnerWeight);
            float payloadSpawner = includePayloadSpawner ? Mathf.Max(0f, payloadSpawnerWeight) : 0f;
            float backdoor = Mathf.Max(0f, backdoorWeight);
            float total = phantom + blackout + spawner + payloadSpawner + backdoor;
            if (total <= 0f) throw new InvalidOperationException("Delivery infection weights must include a positive kind.");
            float draw = (float)random.NextDouble() * total;
            return draw < phantom ? InfectionKind.PhantomLoad :
                draw < phantom + blackout ? InfectionKind.Blackout :
                draw < phantom + blackout + spawner ? InfectionKind.Spawner :
                draw < phantom + blackout + spawner + payloadSpawner ?
                    InfectionKind.PayloadSpawner : InfectionKind.Backdoor;
        }

        private string RandomAnomaly()
        {
            switch (random.Next(4))
            {
                case 0: return "operation-deviation";
                case 1: return "high-load";
                case 2: return "low-load";
                default: return "work-deviation";
            }
        }

        private void ApplyAnomaly(List<OperationStage> stages, string anomaly, bool sustainedWork)
        {
            int index = random.Next(stages.Count);
            OperationStage stage = stages[index];
            switch (anomaly)
            {
                case "operation-deviation":
                    OperationKind other = (OperationKind)(((int)stage.Operation + 1 + random.Next(2)) % 3);
                    if (random.NextDouble() < 0.5)
                        stages.Add(Changed(stage, kind: other, description: Activity(other)));
                    else stages[index] = Changed(stage, kind: other, description: Activity(other));
                    break;
                case "high-load":
                    stages[index] = Changed(stage, load: stage.DesiredLoad * Range(2.5f, 4f));
                    break;
                case "low-load":
                    stages[index] = Changed(stage, load: stage.DesiredLoad * Range(0.2f, 0.5f));
                    break;
                case "work-deviation":
                    stages[index] = Changed(stage, work: stage.TotalWork * (sustainedWork ||
                        random.NextDouble() < 0.5 ? Range(2f, 4f) : Range(0.25f, 0.5f)));
                    break;
            }
        }

        private GeneratedKeywordSelection AddKeyword(List<OperationStage> stages)
        {
            int index = random.Next(stages.Count);
            OperationStage stage = stages[index];
            var behaviors = new List<TimedModifierBehaviorDefinition>(stage.Behaviors);
            var keyword = random.NextDouble() < 0.5
                ? TimedModifierBehaviorDefinition.Overload("OVERLOAD", 5f, 5f)
                : TimedModifierBehaviorDefinition.Spiking("SPIKING", 5f, 2f, 5f);
            behaviors.Add(keyword);
            stages[index] = Changed(stage, behaviors: behaviors.ToArray());
            return new GeneratedKeywordSelection
            {
                operationIndex = index, behaviorId = keyword.Id,
                behaviorKind = keyword.Kind.ToString()
            };
        }

        private static OperationStage Changed(OperationStage stage, OperationKind? kind = null,
            float? load = null, float? work = null, string description = null,
            CompletionEffect? effect = null, TimedModifierBehaviorDefinition[] behaviors = null,
            InfectionPayload payload = null) =>
            new OperationStage(kind ?? stage.Operation, work ?? stage.TotalWork,
                load ?? stage.DesiredLoad, description ?? stage.ActivityDescription,
                effect ?? stage.EffectOnCompletion, behaviors ?? stage.Behaviors,
                payload ?? stage.InfectionPayload, stage.ConditionPayload, stage.LaunchSpec,
                stage.PlannedLogs, stage.IntendedDestination, stage.DatabaseBehavior);

        private static string Activity(OperationKind kind) => kind == OperationKind.Read
            ? "Reading records" : kind == OperationKind.Write ? "Writing records" : "Processing request";

        private string NewId()
        {
            while (nextIdIndex < shuffledIds.Length)
            {
                string id = shuffledIds[nextIdIndex++];
                if (!reservedIds.Contains(id) && !host.HasEverUsedId(id) &&
                    !host.IsLiveAlias(id))
                    return id;
            }
            if (!idsExhausted)
                Debug.LogWarning("All 260 generated connection IDs are reserved; connection-plan spawning has stopped.", this);
            idsExhausted = true;
            return null;
        }
        public bool IsIdReserved(string id) => id != null && reservedIds.Contains(id);
        private static int IdentitySeed(int runSeed, string id)
        {
            int hash = unchecked(runSeed ^ (int)0x49D10A5);
            foreach (char character in id.ToLowerInvariant())
                hash = unchecked((hash ^ character) * 16777619);
            return hash;
        }
        private float Range(float min, float max) => min + (float)random.NextDouble() * (max - min);
        private NodeView FindNode(string id)
        {
            foreach (NodeResources node in host.Nodes)
                if (node.View != null && string.Equals(node.View.NodeId, id, StringComparison.OrdinalIgnoreCase))
                    return node.View;
            throw new InvalidOperationException("Unknown traffic node: " + id);
        }
        private NodeView[] FindRoute(NodeView origin, NodeView target)
        {
            if (origin == null || target == null || origin == target)
                throw new InvalidOperationException("Traffic requires distinct configured origin and target nodes.");
            var paths = new Queue<List<NodeView>>();
            paths.Enqueue(new List<NodeView> { origin });
            var visited = new HashSet<NodeView> { origin };
            while (paths.Count > 0)
            {
                List<NodeView> path = paths.Dequeue();
                NodeView tail = path[path.Count - 1];
                foreach (PhysicalLinkReference link in host.PhysicalLinks)
                {
                    NodeView adjacent = link.View.NodeA == tail ? link.View.NodeB :
                        link.View.NodeB == tail ? link.View.NodeA : null;
                    if (adjacent == null || !visited.Add(adjacent)) continue;
                    var extended = new List<NodeView>(path) { adjacent };
                    if (adjacent == target) return extended.ToArray();
                    paths.Enqueue(extended);
                }
            }
            throw new InvalidOperationException("No route to traffic target " + target.NodeId);
        }

        private static ConnectionTrafficProfile[] DefaultProfiles() => new[]
        {
            Purpose("product-lookup", "Product Detail Lookups", "DB", 1.5f,
                PurposeStage(OperationKind.Read, "Retrieving product details", 0.5f, 1.1f, 48f,
                    L(.02f, "product.key.normalize", "OK"),
                    L(.03f, "product.sku.lookup", "HIT"),
                    L(.04f, "product.variant.read", "OK"),
                    L(.12f, "product.price.read", "OK"),
                    L(.13f, "product.availability.read", "OK"),
                    L(.14f, "product.detail.assemble", "OK"),
                    L(.15f, "product.detail.return", "OK"),
                    L(.27f, "product.key.normalize", "OK"),
                    L(.28f, "product.sku.lookup", "MISS"),
                    L(.29f, "product.lookup.retry", "RETRY"),
                    L(.30f, "product.sku.lookup", "HIT"),
                    L(.43f, "product.catalog.scan", "OK"),
                    L(.44f, "product.variant.read", "OK"),
                    L(.45f, "product.price.read", "OK"),
                    L(.57f, "product.availability.read", "OK"),
                    L(.58f, "product.detail.assemble", "OK"),
                    L(.59f, "product.detail.return", "OK"),
                    L(.73f, "product.batch.lookup", "DONE"),
                    L(.74f, "product.sku.lookup", "HIT"),
                    L(.91f, "product.detail.return", "OK"))),
            Purpose("customer-login", "Customer Authentications", "AUTH", 1f,
                PurposeStage(OperationKind.Execute, "Authenticating customer", 0.8f, 1.6f, 48f,
                    L(.02f, "login.attempt", "START"),
                    L(.03f, "login.token.parse", "OK"),
                    L(.04f, "login.token.verify", "OK"),
                    L(.05f, "login.policy.check", "OK"),
                    L(.14f, "login.session.issue", "OK"),
                    L(.15f, "login.session.validate", "OK"),
                    L(.27f, "login.attempt", "START"),
                    L(.28f, "login.token.parse", "OK"),
                    L(.29f, "login.token.verify", "REJECTED"),
                    L(.30f, "login.challenge.request", "START"),
                    L(.44f, "login.challenge.verify", "OK"),
                    L(.45f, "login.session.issue", "OK"),
                    L(.58f, "login.session.refresh", "OK"),
                    L(.59f, "login.session.validate", "OK"),
                    L(.72f, "login.attempt", "RETRY"),
                    L(.73f, "login.token.verify", "OK"),
                    L(.74f, "login.policy.check", "OK"),
                    L(.86f, "login.session.issue", "OK"),
                    L(.87f, "login.session.expire", "OK"),
                    L(.96f, "login.session.validate", "OK"))),
            Purpose("cart-pricing", "Cart Price Calculations", "API", 1f,
                PurposeStage(OperationKind.Execute, "Calculating cart price", 1f, 2f, 70f,
                    L(.02f, "pricing.cart.open", "OK"),
                    L(.03f, "pricing.item.normalize", "OK"),
                    L(.04f, "pricing.promo.evaluate", "NONE"),
                    L(.12f, "pricing.tax.estimate", "OK"),
                    L(.13f, "pricing.shipping.estimate", "OK"),
                    L(.14f, "pricing.cart.total", "OK"),
                    L(.15f, "pricing.total.commit", "OK"),
                    L(.27f, "pricing.cart.open", "OK"),
                    L(.28f, "pricing.item.normalize", "OK"),
                    L(.29f, "pricing.promo.evaluate", "APPLIED"),
                    L(.30f, "pricing.discount.reconcile", "OK"),
                    L(.43f, "pricing.tax.estimate", "OK"),
                    L(.44f, "pricing.cart.reprice", "START"),
                    L(.45f, "pricing.cart.total", "OK"),
                    L(.58f, "pricing.calculation.retry", "RETRY"),
                    L(.59f, "pricing.shipping.estimate", "OK"),
                    L(.73f, "pricing.promo.evaluate", "NONE"),
                    L(.74f, "pricing.cart.total", "OK"),
                    L(.87f, "pricing.total.commit", "OK"),
                    L(.95f, "pricing.cart.reprice", "START"))),
            Purpose("order-submit", "Customer Checkouts", "API", 0.9f,
                PurposeStage(OperationKind.Write, "Submitting order", 1.5f, 3f, 120f,
                    CheckoutWriteLogs()),
                PurposeStage(OperationKind.Read, "Reading order confirmation", 0.6f, 1.3f, 36f,
                    CheckoutReadLogs())),
            Purpose("inventory-sync", "Inventory Reconciliations", "DB", 0.6f,
                PurposeStage(OperationKind.Read, "Reading inventory", 1f, 1.8f, 80f,
                    L(.02f, "inventory.snapshot.open", "OK"),
                    L(.03f, "inventory.segment.read", "OK"),
                    L(.04f, "inventory.batch.compare", "OK"),
                    L(.13f, "inventory.discrepancy.count", "3"),
                    L(.14f, "inventory.stock.check", "OK"),
                    L(.28f, "inventory.segment.read", "OK"),
                    L(.29f, "inventory.batch.compare", "OK"),
                    L(.43f, "inventory.discrepancy.count", "0"),
                    L(.44f, "inventory.snapshot.verify", "OK"),
                    L(.72f, "inventory.segment.read", "OK"),
                    L(.91f, "inventory.snapshot.verify", "OK")),
                PurposeStage(OperationKind.Write, "Updating inventory", 1.7f, 3.2f, 130f,
                    L(.03f, "inventory.delta.prepare", "OK"),
                    L(.04f, "inventory.delta.apply", "OK"),
                    L(.05f, "inventory.ledger.update", "OK"),
                    L(.19f, "inventory.batch.conflict", "RETRY"),
                    L(.20f, "inventory.delta.prepare", "OK"),
                    L(.21f, "inventory.delta.apply", "OK"),
                    L(.53f, "inventory.ledger.update", "OK"),
                    L(.54f, "inventory.commit.verify", "OK"),
                    L(.83f, "inventory.reconciliation.commit", "OK"),
                    L(.94f, "inventory.commit.verify", "OK"))),
            Purpose("sales-export", "Sales Report Export", "DB", 0.25f,
                PurposeStage(OperationKind.Read, "Exporting sales report", 2.5f, 4.5f, 290f,
                    L(.02f, "export.job.open", "OK"),
                    L(.03f, "report.query.prepare", "OK"),
                    L(.04f, "report.partition.read", "OK"),
                    L(.12f, "report.segment.read", "OK"),
                    L(.13f, "report.aggregate.partial", "OK"),
                    L(.22f, "report.segment.read", "OK"),
                    L(.23f, "report.segment.read", "OK"),
                    L(.24f, "report.aggregate.partial", "OK"),
                    L(.40f, "report.chunk.emit", "OK"),
                    L(.41f, "report.segment.read", "OK"),
                    L(.42f, "report.aggregate.partial", "OK"),
                    L(.55f, "report.segment.read", "OK"),
                    L(.56f, "report.index.seek", "OK"),
                    L(.57f, "report.segment.read", "OK"),
                    L(.58f, "report.aggregate.partial", "OK"),
                    L(.72f, "report.chunk.emit", "OK"),
                    L(.86f, "report.footer.prepare", "OK"),
                    L(.94f, "report.finalize", "OK"),
                    L(.98f, "export.job.complete", "OK"))),
            new ConnectionTrafficProfile
            {
                id = "logs-checkout-evidence", claimedPurpose = "Customer Checkouts",
                eligibleTargetIds = new[] { "API" }, ambientWeight = 0f, isHostile = true,
                operations = new[]
                {
                    LogStage(OperationKind.Write, "Submitting order", 2f, 50f,
                        CheckoutEvidenceWriteLogs()),
                    new ConnectionOperationProfile
                    {
                        operation = OperationKind.Read,
                        activityDescription = "Reading order confirmation",
                        minimumLoad = 1f, maximumLoad = 1f,
                        minimumDuration = 35f, maximumDuration = 35f,
                        completionEffect = CompletionEffect.InfectionDelivery,
                        logs = CheckoutReadLogs()
                    }
                }
            },
            Profile("logs-demo", "Diagnostic Transfer", "DB", 0f,
                LogStage(OperationKind.Read, "Reading diagnostic sample", 2f, 60f,
                    new PlannedOperationLog(.03f, "sample.open", "OK"),
                    new PlannedOperationLog(.05f, "sample.header.read", "OK"),
                    new PlannedOperationLog(.07f, "sample.index.read", "OK"),
                    new PlannedOperationLog(.45f, "sample.rows.read", "OK"),
                    new PlannedOperationLog(.82f, "sample.verify", "OK")),
                LogStage(OperationKind.Write, "Writing diagnostic summary", 2f, 60f,
                    new PlannedOperationLog(.04f, "summary.open", "OK"),
                    new PlannedOperationLog(.06f, "summary.header.write", "OK"),
                    new PlannedOperationLog(.08f, "summary.body.write", "OK"),
                    new PlannedOperationLog(.52f, "summary.flush", "OK"),
                    new PlannedOperationLog(.9f, "summary.close", "OK"))),
            Profile("retrieval", "Record Retrieval", "DB", 0f,
                Stage(OperationKind.Read, "Reading records", 1f, 2.5f, 40f, 70f)),
            Profile("indexing", "Record Indexing", "DB", 0f,
                Stage(OperationKind.Write, "Updating the DB index", 1.5f, 3f, 20f, 35f),
                Stage(OperationKind.Read, "Reading the updated index", 1f, 2.5f, 20f, 35f)),
            Profile("auth", "Customer Authentications", "AUTH", 0f,
                Stage(OperationKind.Execute, "Processing authentications", 1f, 2.5f, 40f, 70f)),
            Profile("updates", "Application Updates", "API", 0f,
                Stage(OperationKind.Write, "Applying updates", 1.5f, 3f, 20f, 35f),
                Stage(OperationKind.Read, "Verifying updates", 1f, 2.5f, 20f, 35f)),
            Profile("quick-lookup", "Quick Record Lookup", "DB", 0f,
                Stage(OperationKind.Read, "Looking up a record", 0.5f, 1.5f, 4f, 8f)),
            new ConnectionTrafficProfile
            {
                id = "payload-launcher", claimedPurpose = "Application Updates",
                eligibleTargetIds = new[] { "API" }, ambientWeight = 0f, isHostile = true,
                operations = new[] { new ConnectionOperationProfile
                {
                    operation = OperationKind.Execute,
                    activityDescription = "Applying service update",
                    minimumLoad = 3f, maximumLoad = 3f,
                    minimumDuration = 20f, maximumDuration = 20f,
                    completionEffect = CompletionEffect.PayloadLaunch,
                    launchSpec = new PayloadLaunchSpec("DB", PayloadMotionProfile.Steady)
                } }
            },
            new ConnectionTrafficProfile
            {
                id = "basic-threat", claimedPurpose = "Database Maintenance",
                eligibleTargetIds = new[] { "DB" }, ambientWeight = 0f, isHostile = true,
                operations = new[] { ThreatWriteStage() }
            },
            new ConnectionTrafficProfile
            {
                id = "delayed-threat", claimedPurpose = "Database Maintenance",
                eligibleTargetIds = new[] { "DB" }, ambientWeight = 0f, isHostile = true,
                operations = new[]
                {
                    Stage(OperationKind.Read, "Reading records", 2f, 2f, 8f, 8f),
                    ThreatWriteStage()
                }
            },
            new ConnectionTrafficProfile
            {
                id = "spiking-threat", claimedPurpose = "Database Maintenance",
                eligibleTargetIds = new[] { "DB" }, ambientWeight = 0f, isHostile = true,
                operations = new[] { SpikingWriteStage(CompletionEffect.InfectionDelivery) }
            },
            new ConnectionTrafficProfile
            {
                id = "spiking-benign", claimedPurpose = "Database Maintenance",
                eligibleTargetIds = new[] { "DB" }, ambientWeight = 0f,
                operations = new[] { SpikingWriteStage(CompletionEffect.None) }
            },
            new ConnectionTrafficProfile
            {
                id = "overload-demo", claimedPurpose = "Database Maintenance",
                eligibleTargetIds = new[] { "DB" }, ambientWeight = 0f,
                operations = new[] { new ConnectionOperationProfile
                {
                    operation = OperationKind.Write, activityDescription = "Writing records",
                    minimumLoad = 2f, maximumLoad = 2f,
                    minimumDuration = 120f, maximumDuration = 120f,
                    behaviors = new[] { TimedModifierBehaviorDefinition.Overload(
                        "OVERLOAD", 5f, 10f) }
                } }
            },
            Profile("waving-moderate", "Database Maintenance", "DB", 0f,
                WavingWriteStage("WAVING_MODERATE", -1f, 1f, 20f, 180f)),
            Profile("waving-strong", "Database Maintenance", "DB", 0f,
                WavingWriteStage("WAVING_STRONG", 0f, 8f, 30f, 360f))
        };
        private static ConnectionOperationProfile WavingWriteStage(string behaviorId,
            float minimumOffset, float maximumOffset, float period, float duration) =>
            new ConnectionOperationProfile
            {
                operation = OperationKind.Write, activityDescription = "Writing records",
                minimumLoad = 2f, maximumLoad = 2f,
                minimumDuration = duration, maximumDuration = duration,
                behaviors = new[] { TimedModifierBehaviorDefinition.Waving(
                    behaviorId, 3f, minimumOffset, maximumOffset, period) }
            };
        private static ConnectionOperationProfile SpikingWriteStage(CompletionEffect effect) =>
            new ConnectionOperationProfile
            {
                operation = OperationKind.Write, activityDescription = "Writing records",
                minimumLoad = 2f, maximumLoad = 2f,
                minimumDuration = 120f, maximumDuration = 120f,
                completionEffect = effect,
                behaviors = new[] { TimedModifierBehaviorDefinition.Spiking(
                    "SPIKING", 5f, 2f, 10f) }
            };
        private static ConnectionOperationProfile ThreatWriteStage() => new ConnectionOperationProfile
        {
            operation = OperationKind.Write, activityDescription = "Writing records",
            minimumLoad = 12f, maximumLoad = 12f,
            minimumDuration = 20f, maximumDuration = 20f,
            completionEffect = CompletionEffect.InfectionDelivery
        };
        private static ConnectionTrafficProfile Profile(string id, string purpose, string target,
            float weight, params ConnectionOperationProfile[] stages) => new ConnectionTrafficProfile
            { id = id, claimedPurpose = purpose, eligibleTargetIds = new[] { target },
                ambientWeight = weight, operations = stages };
        private static ConnectionTrafficProfile DuelProfile() => new ConnectionTrafficProfile
        {
            id = "duel-auth", claimedPurpose = "Auth intrusion probe",
            eligibleTargetIds = new[] { "AUTH" }, ambientWeight = 0f,
            isHostile = true,
            operations = new[]
            {
                new ConnectionOperationProfile
                {
                    operation = OperationKind.Execute,
                    activityDescription = "Probing authentication controls",
                    minimumLoad = 2f, maximumLoad = 2f,
                    minimumDuration = 8f, maximumDuration = 8f,
                    completionEffect = CompletionEffect.DuelSchedule
                }
            }
        };
        private static ConnectionTrafficProfile Purpose(string id, string purpose, string target,
            float weight, params ConnectionOperationProfile[] stages) => new ConnectionTrafficProfile
            { id = id, claimedPurpose = purpose, eligibleTargetIds = new[] { target },
                ambientWeight = weight, purposeTemplate = true, operations = stages };
        private static ConnectionOperationProfile PurposeStage(OperationKind kind, string description,
            float lowLoad, float highLoad, float meanWork,
            params PlannedOperationLog[] logs) => new ConnectionOperationProfile
            { operation = kind, activityDescription = description, minimumLoad = lowLoad,
                maximumLoad = highLoad, meanWork = meanWork, logs = logs };
        private static PlannedOperationLog L(float fraction, string activity, string result) =>
            new PlannedOperationLog(fraction, activity, result);
        private static PlannedOperationLog[] CheckoutWriteLogs() => new[]
        {
            L(.03f, "checkout.received", "OK"),
            L(.04f, "checkout.validate", "OK"),
            L(.05f, "payment.authorize", "OK"),
            L(.14f, "checkout.commit", "OK"),
            L(.17f, "checkout.received", "OK"),
            L(.18f, "payment.authorize", "RETRY"),
            L(.19f, "payment.authorize", "OK"),
            L(.21f, "checkout.commit", "OK"),
            L(.51f, "checkout.received", "OK"),
            L(.53f, "checkout.validate", "OK"),
            L(.55f, "payment.authorize", "OK"),
            L(.56f, "checkout.commit", "OK"),
            L(.85f, "checkout.batch.flush", "OK"),
            L(.92f, "checkout.receipt.queue", "QUEUED")
        };
        private static PlannedOperationLog[] CheckoutEvidenceWriteLogs() => new[]
        {
            L(.03f, "checkout.received", "OK"),
            L(.04f, "checkout.validate", "OK"),
            L(.05f, "payment.authorize", "OK"),
            L(.14f, "checkout.commit", "OK"),
            L(.17f, "checkout.received", "OK"),
            L(.18f, "payment.authorize", "RETRY"),
            L(.19f, "payment.authorize", "OK"),
            L(.21f, "checkout.commit", "OK"),
            L(.51f, "checkout.received", "OK"),
            L(.53f, "checkout.validate", "OK"),
            L(.54f, "checkout.session.export", "START"),
            L(.55f, "payment.authorize", "OK"),
            L(.56f, "checkout.commit", "OK"),
            L(.85f, "checkout.batch.flush", "OK"),
            L(.92f, "checkout.receipt.queue", "QUEUED")
        };
        private static PlannedOperationLog[] CheckoutReadLogs() => new[]
        {
            L(.04f, "receipt.fetch", "OK"),
            L(.05f, "checkout.status.read", "OK"),
            L(.06f, "receipt.fetch", "OK"),
            L(.18f, "receipt.fetch", "RETRY"),
            L(.19f, "receipt.fetch", "OK"),
            L(.40f, "checkout.confirmation.read", "OK"),
            L(.71f, "receipt.fetch", "OK"),
            L(.72f, "checkout.status.read", "OK"),
            L(.93f, "checkout.confirmation.read", "OK")
        };
        private static ConnectionOperationProfile Stage(OperationKind kind, string description,
            float lowLoad, float highLoad, float lowSeconds, float highSeconds) => new ConnectionOperationProfile
            { operation = kind, activityDescription = description, minimumLoad = lowLoad,
                maximumLoad = highLoad, minimumDuration = lowSeconds, maximumDuration = highSeconds };
        private static ConnectionOperationProfile LogStage(OperationKind kind, string description,
            float load, float seconds, params PlannedOperationLog[] logs) =>
            new ConnectionOperationProfile
            { operation = kind, activityDescription = description,
                minimumLoad = load, maximumLoad = load,
                minimumDuration = seconds, maximumDuration = seconds, logs = logs };
    }
}
