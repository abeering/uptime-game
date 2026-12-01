using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;
#if UNITY_EDITOR
using UnityEditor;
#endif

namespace Uptime.Connections
{
    [Serializable] public sealed class ConnectionsRunLog
    {
        public int schemaVersion = 4;
        public RunMetadata run;
        public List<RunEvent> events = new List<RunEvent>();
        public List<NetworkSnapshot> snapshots = new List<NetworkSnapshot>();
    }

    [Serializable] public sealed class RunMetadata
    {
        public CompanyOperationsConfiguration companyOperations;
        public CompanyShiftRecord companyShift;
        public string cacheConfigurationNodeId;
        public float cachedWorkMultiplier, cachedLoadMultiplier;
        public string apiConfigurationNodeId;
        public float apiAllocationWeight;
        public float legitimateWorkloadMultiplier;
        public float importantConnectionChance;
        public int importantFailureMultiplier;
        public bool shiftEnabled;
        public float shiftWorkTarget;
        public int businessFailureLimit;
        public string businessWorkPolicy;
        public ShiftSnapshot finalShift;
        public string runId;
        public string startedUtc;
        public string endedUtc;
        public string lastSavedUtc;
        public string hackerDirective;
        public float hackerCommitmentSeconds, hackerPreferenceProbability;
        public string unityVersion;
        public string sceneName;
        public string mode;
        public int seed;
        public float fixedStepSeconds;
        public bool serviceTimeoutsEnabled;
        public float serviceTimeoutTolerance;
        public float defaultPhantomLoad;
        public float defaultSpawnerCadence;
        public float defaultPayloadSpawnerCadence;
        public float backdoorWorkMultiplier;
        public float connectionTravelSecondsPerLink;
        public float scanDurationSeconds;
        public float payloadInterceptWindowSeconds;
        public float payloadInterceptCooldownSeconds;
        public float payloadInterceptRequestedLoad;
        public bool naturalLoadNoiseEnabled;
        public float naturalLoadNoiseAmplitude;
        public float naturalLoadNoiseMinPeriodSeconds;
        public float naturalLoadNoiseMaxPeriodSeconds;
        public NodeConfiguration[] nodes;
        public TrafficConfiguration traffic;
        public bool integrityEnabled;
        public int maximumIntegrity;
        public float integritySevereLoadRatio, integrityWarningSeconds;
    }

    [Serializable] public sealed class NodeConfiguration
    {
        public string id;
        public float loadCapacity;
        public float baselineLoad;
    }

    [Serializable] public sealed class TrafficConfiguration
    {
        public string legitimateArrivalPolicy;
        public float legitimateMeanArrivalSeconds;
        public bool autoGenerationEnabled;
        public string ambientOriginId;
        public AmbientOriginRecord[] ambientOrigins;
        public float openingGraceSeconds;
        public bool hostileGenerationEnabled;
        public float hostileMeanIntervalSeconds;
        public float ambientIdentityHopChance;
        public float ambientIdentityReactiveChance;
        public float ordinaryActivityWeight;
        public float reconnaissanceActivityWeight;
        public float payloadActivityWeight;
        public float wormActivityWeight;
        public float payloadLauncherActivityWeight;
        public float variablePayloadChance;
        public float scanJammedWormChance;
        public float backdoorWormChance;
        public float reconnaissanceFollowupChance;
        public float reconnaissanceFollowupDelaySeconds;
        public float portScanLoad;
        public float portScanWork;
        public float portScannedSeconds;
        public float benignPopulationGoal;
        public float coverageStartupGoal;
        public float coverageRampSeconds;
        public float coverageMeanIntervalSeconds;
        public float coverageResponse;
        public float coverageCancellationMemorySeconds;
        public float coverageAtGoalChance;
        public float coverageOutageRetryMaxSeconds;
        public float coverageImminentPlanSeconds;
        public int coverageCanceledAttemptWeight;
        public float deliveryChance;
        public float benignOutlierChance;
        public float benignWavingOutlierChance;
        public float secondAnomalyChance;
        public float subtleDeliveryChance;
        public float normalWorkSpread;
        public float loaderDelayedChance;
        public float loaderMinAttackCapacityFraction;
        public float loaderMaxAttackCapacityFraction;
        public float loaderMinOnsetSeconds;
        public float loaderMaxOnsetSeconds;
        public float loaderSpikeQuietSeconds;
        public float loaderSpikeElevatedSeconds;
        public float loaderMinDurationSeconds;
        public float loaderMaxDurationSeconds;
        public float infectorDelayedChance;
        public float infectorMinDeliverySeconds;
        public float infectorMinFinalEvidenceSeconds;
        public float infectorHighLoadWeight;
        public float infectorLowLoadWeight;
        public float infectorOperationWeight;
        public float infectorWorkLongWeight;
        public float infectorWavingWeight;
        public float phantomLoadWeight;
        public float blackoutWeight;
        public float spawnerWeight;
        public float payloadSpawnerWeight;
        public float backdoorWeight;
        public ProfileConfiguration[] profiles;
    }

    [Serializable] public sealed class AmbientOriginRecord
    {
        public string nodeId;
        public float weight;
    }

    [Serializable] public sealed class ProfileConfiguration
    {
        public string id;
        public bool isHostile;
        public bool purposeTemplate;
        public string claimedPurpose;
        public string[] eligibleTargetIds;
        public string[] authoredEligibleTargetIds;
        public float ambientWeight;
        public BehaviorRecord[] connectionBehaviors;
        public OperationRange[] operations;
    }

    [Serializable] public sealed class OperationRange
    {
        public string kind;
        public string completionEffect;
        public string launchDestinationNodeId;
        public string launchMotionProfile;
        public string activityDescription;
        public BehaviorRecord[] behaviors;
        public float minimumLoad;
        public float maximumLoad;
        public float minimumDurationSeconds;
        public float maximumDurationSeconds;
        public float meanWork;
    }

    [Serializable] public sealed class BehaviorRecord
    {
        public string id;
        public string kind;
        public float startAfterSeconds;
        public float stopAfterSeconds;
        public float normalIntervalSeconds;
        public float elevatedIntervalSeconds;
        public float spikeInitialDelaySeconds;
        public float minimumLoadOffset;
        public float maximumLoadOffset;
        public float wavePeriodSeconds;
        public float workDelta;
        public float loadDelta;
        public float workRateMultiplier;
    }

    [Serializable] public sealed class RunEvent
    {
        public CompanyOperationRecord companyOperation;
        public string companyEventId, companyInstructionId, companyEventTypeId;
        public CompanyShiftRecord companyShift;
        public string importance;
        public int businessFailureCost;
        public OperationRoutingRecord operationRouting;
        public ReroutingRecord rerouting;
        public CacheReconfigurationRecord cacheReconfiguration;
        public string policyNodeId, previousPurposeId, favoredPurposeId;
        public float priorityWeight;
        public int demandSequence;
        public double demandDueAtSeconds, demandIntervalSeconds, demandNextAtSeconds;
        public float demandMeanSeconds;
        public ShiftSnapshot shift;
        public double businessWork, creditedWork;
        public float serviceNominalDurationSeconds, serviceBudgetSeconds, serviceDeadlineSeconds;
        public float terminationRequiredWork;
        public int completedOperationCount, legitimateFailureTotal, businessFailureUnits, businessFailureTotalUnits;
        public IntegrityEvent integrity;
        public HackerOffensive hackerOffensive;
        public HackerTargetDecision hackerTarget;
        public int sequence;
        public float timeSeconds;
        public string type;
        public int duelId;
        public string duelVariant;
        public string duelLifecycle;
        public string duelSource;
        public float duelWarningSeconds;
        public float duelElapsedSeconds;
        public float duelPlayerProgress;
        public float duelHackerProgress;
        public float duelPlayerSeconds;
        public float duelHackerSeconds;
        public bool duelPlayerCompleted;
        public bool duelHackerCompleted;
        public int duelPlayerMistakes;
        public int duelPlayerCorrections;
        public int duelHackerMistakes;
        public int duelHackerCorrections;
        public string duelOutcome;
        public bool duelInfectionApplied;
        public bool duelIntegrityDamaged;
        public string consequencePlanId;
        public string consequenceMode;
        public int consequenceSeed;
        public float consequenceRoll;
        public string consequenceSelected;
        public float consequenceScheduledAtSeconds;
        public ConsequenceCandidateRecord[] consequenceCandidates;
        public ConsequenceEffectRecord[] consequenceEffects;
        public int consequenceEffectIndex;
        public string consequenceEffectResult;
        public string connectionId;
        public string advertisedIdentity;
        public string previousIdentity;
        public string attemptedIdentity;
        public int identityHopIndex;
        public string source;
        public float scheduledSpawnTime;
        public string profileId;
        public ConnectionGenerationTrace generation;
        public ConnectionDefinitionRecord definition;
        public int operationIndex;
        public string operationKind;
        public int logSequence;
        public int logAuthoredIndex;
        public float logWorkThreshold;
        public string logActivity;
        public string logResult;
        public string effectType;
        public string conditionKind;
        public float conditionAppliedAtSeconds;
        public float conditionExpiresAtSeconds;
        public float conditionDurationSeconds;
        public string hostileActivity;
        public string hostileEventId;
        public bool followupSelected;
        public float followupDelaySeconds;
        public float followupAtSeconds;
        public string scanConnectionId;
        public string followupConnectionId;
        public float ordinaryActivityWeight;
        public float reconnaissanceActivityWeight;
        public float payloadActivityWeight;
        public float wormActivityWeight;
        public float payloadLauncherActivityWeight;
        public float directDuelActivityWeight;
        public float connectionDuelActivityWeight;
        public float hostileActivityRoll;
        public string activityOriginNodeId;
        public string targetNodeId;
        public string launchOriginNodeId;
        public string launchDestinationNodeId;
        public string infectionKind;
        public float infectionLoad;
        public float infectionCadence;
        public float infectionAppliedAtSeconds;
        public float parentInfectionAppliedAtSeconds;
        public string parentNodeId;
        public string parentConnectionId;
        public string sourceConnectionId;
        public int sourceOperationIndex = -1;
        public string reason;
        public string modifierId;
        public string behaviorId;
        public string modifierScope;
        public float workDelta;
        public float loadDelta;
        public float workRateMultiplier;
        public float completedWork;
        public float requiredWork;
        public float actualDurationSeconds;
        public float desiredLoad;
        public string resolutionReason;
        public string resolutionCause;
        public string terminationPhase;
        public string failureNodeId;
        public float attemptTimeSeconds;
        public bool established;
        public float establishedAtSeconds;
        public float resolvedAtSeconds;
        public float elapsedLifetimeSeconds;
        public float loaderActivatedAtSeconds;
        public float loaderWithdrawAtSeconds;
        public string command;
        public bool success;
        public string probeLinkId;
        public float probeExpiresAtSeconds;
        public float probeCooldownUntilSeconds;
        public int actionSequence;
        public int cleanSessionId;
        public int scanSessionId;
        public float scanStartedAtSeconds;
        public float scanScheduledCompletionAtSeconds;
        public float scanCompletedAtSeconds;
        public string scanResult;
        public int selectedPid;
        public bool healthyAtStart;
        public int capturedInfectionCount;
        public int removedInfectionCount;
        public float healthPenaltyAmount;
        public float healthAfter;
        public string note;
        public int snapshotIndex = -1;
        public int establishedBenign;
        public int anticipatedBenign;
        public int recentCanceledBenign;
        public float effectiveCoverageGoal;
        public float coverageSpawnChance;
        public float coverageRoll;
        public int nextCoveragePressure;
        public float nextCoverageMeanSeconds;
        public float nextCoverageIntervalSeconds;
        public float nextCoverageAtSeconds;
        public float hostileMeanIntervalSeconds;
        public float nextHostileIntervalSeconds;
        public float nextHostileAtSeconds;
        public string payloadId;
        public string payloadProfile;
        public string payloadPhase;
        public int payloadHop;
        public string[] payloadRoute;
        public float[] payloadHopTravelSeconds;
        public float payloadEstablishSeconds;
        public float interceptActivatedAtSeconds;
        public float interceptExpiresAtSeconds;
        public float interceptCooldownUntilSeconds;
        public bool interceptAllPayloads;
        public int interceptCaughtCount;
        public float defensiveRequestedLoad;
        public float defensiveAllocatedLoad;
        public string wormOutbreakId;
        public string wormBranchId;
        public string wormParentBranchId;
        public string wormEffect;
        public string wormPhase;
        public string wormOriginNodeId;
        public string wormNextNodeId;
        public string wormLinkId;
        public int wormSeed;
        public int wormClaimedNodes;
        public int wormMaximumNodes;
        public float wormPropagationProbability;
        public float wormPropagationRoll;
        public bool wormPropagationSelected;
        public float wormEstablishSeconds;
        public float wormTravelSeconds;
        public float wormActionSeconds;
        public float wormConditionSeconds;
        public float wormBackdoorConditionSeconds;
        public string sourceWormBranchId;
        public float isolationActivatedAtSeconds;
        public float isolationExpiresAtSeconds;
        public float isolationCooldownUntilSeconds;
        public int wormsKilled;
        public int connectionsCanceled;
    }

    [Serializable] public sealed class ConsequenceCandidateRecord
    {
        public string id;
        public float weight;
        public bool eligible;
        public string ineligibilityReason;
    }

    [Serializable] public sealed class ConsequenceEffectRecord
    {
        public string kind;
        public string targetNodeId;
        public string originNodeId;
        public string infectionKind;
        public float parameter;
        public string conditionKind;
        public float durationSeconds;
        public string wormEffect;
        public string payloadProfile;
        public int wormMaximumNodes;
        public float wormPropagationProbability;
        public float wormEstablishSeconds;
        public float wormTravelSeconds;
        public float wormActionSeconds;
        public float wormConditionSeconds;
        public float wormBackdoorConditionSeconds;
    }

    [Serializable] public sealed class ConnectionDefinitionRecord
    {
        public string importance;
        public float importanceSelectionRoll, importanceSelectionChance;
        public double businessWorkValue;
        public string profileId;
        public bool isHostile;
        public string claimedPurpose;
        public string origin;
        public string target;
        public string[] route;
        public BehaviorRecord[] connectionBehaviors;
        public OperationRecord[] operations;
        public LoaderAttackPlan loaderAttack;
        public bool naturalLoadNoise;
        public int naturalLoadSeed;
        public float identityHopSeconds;
        public int identitySeed;
        public string identityMode;
    }

    [Serializable] public sealed class OperationRecord
    {
        public string intendedDestinationNodeId;
        public string kind;
        public string completionEffect;
        public string launchDestinationNodeId;
        public string launchMotionProfile;
        public string conditionKind;
        public float conditionDurationSeconds;
        public string infectionKind;
        public float infectionLoad;
        public float infectionCadence;
        public string activityDescription;
        public PlannedLogRecord[] plannedLogs;
        public BehaviorRecord[] behaviors;
        public float desiredLoad;
        public float totalWork;
        public float nominalDurationSeconds;
    }

    [Serializable] public sealed class PlannedLogRecord
    {
        public int authoredIndex;
        public float workFraction;
        public string activity;
        public string result;
    }

    [Serializable] public sealed class NetworkSnapshot
    {
        public string cachePurposeId;
        public string apiFavoredPurposeId;
        public float apiAllocationWeight;
        public BusinessDemandSnapshot businessDemand;
        public ShiftSnapshot shift;
        public IntegritySnapshot integrity;
        public HackerDirectiveSnapshot hackerDirective;
        public float timeSeconds;
        public int activeConnections;
        public int legitimateFailureTotal;
        public int businessFailureTotalUnits;
        public int establishedBenign;
        public int establishedHostile;
        public int anticipatedBenign;
        public HealthSnapshotRecord health;
        public NodeSnapshot[] nodes;
        public InfectionSnapshot[] infections;
        public ConditionSnapshot[] conditions;
        public ConnectionSnapshot[] connections;
        public PayloadSnapshot[] payloads;
        public InterceptionSnapshot[] interceptors;
        public WormSnapshot[] worms;
        public IsolationSnapshot[] isolations;
    }

    [Serializable] public sealed class PayloadSnapshot
    {
        public string id;
        public string phase;
        public string currentNode;
        public string nextNode;
        public int hop;
        public float progress;
    }

    [Serializable] public sealed class InterceptionSnapshot
    {
        public string payloadId;
        public bool allPayloads;
        public int caughtCount;
        public string nodeId;
        public float activatedAtSeconds;
        public float expiresAtSeconds;
        public float cooldownUntilSeconds;
        public bool succeeded;
    }

    [Serializable] public sealed class WormSnapshot
    {
        public string outbreakId;
        public string branchId;
        public string parentBranchId;
        public string effect;
        public string phase;
        public string currentNode;
        public string nextNode;
        public float progress;
    }

    [Serializable] public sealed class IsolationSnapshot
    {
        public string nodeId;
        public float activatedAtSeconds;
        public float expiresAtSeconds;
        public float cooldownUntilSeconds;
    }

    [Serializable] public sealed class InfectionSnapshot
    {
        public string targetNodeId;
        public string kind;
        public float requestedLoad;
        public float cadenceSeconds;
        public float nextSpawnAtSeconds;
        public float appliedAtSeconds;
        public string sourceConnectionId;
        public int sourceOperationIndex;
    }

    [Serializable] public sealed class ConditionSnapshot
    {
        public string targetNodeId;
        public string kind;
        public float appliedAtSeconds;
        public float expiresAtSeconds;
        public string sourceConnectionId;
        public string sourceWormBranchId;
        public int sourceOperationIndex;
    }

    [Serializable] public sealed class HealthSnapshotRecord
    {
        public float value;
        public float netRate;
        public float recoveryRate;
        public float degradationRate;
        public int slowedCount;
        public int overdueCount;
        public bool failed;
    }

    [Serializable] public sealed class NodeSnapshot
    {
        public string id;
        public float loadCapacity;
        public float baselineLoad;
        public float infectionRequestedLoad;
        public float infectionAllocatedLoad;
        public float defensiveRequestedLoad;
        public float defensiveAllocatedLoad;
        public float connectionRequestedLoad;
        public float connectionAllocatedLoad;
        public float requestedLoad;
        public float allocatedLoad;
    }

    [Serializable] public sealed class ConnectionSnapshot
    {
        public string importance;
        public int businessFailureCost;
        public OperationRoutingRecord operationRouting;
        public ReroutingRecord rerouting;
        public float allocationWeight;
        public string allocationPolicyNodeId;
        public double businessWorkValue;
        public string id;
        public string lifecycle;
        // Active can also be a held stage boundary; only demanding operations enter allocation.
        public bool isDemanding;
        public int operationIndex;
        public string operationKind;
        public string target;
        public float desiredLoad;
        public float baseLoad;
        public float naturalLoadDelta;
        public float allocatedLoad;
        public float completedWork;
        public float totalWork;
        public float baseWork;
        public float effectiveWorkRateMultiplier;
        public float actualWorkRate;
        public float loaderActivatedAtSeconds;
        public float loaderWithdrawAtSeconds;
        public string performance;
        public float serviceDeadlineSeconds, serviceRemainingSeconds, projectedServiceSeconds;
        public bool serviceAtRisk;
    }

    [Serializable] public sealed class ReroutingRecord
    {
        public string[] previousRoute;
        public int sharedNodeCount, newLinkCount, reachedNodeIndex;
        public float startedAtSeconds, travelSeconds, linkElapsedSeconds;
        public float finishedAtSeconds = -1;
    }

    [Serializable] public sealed class CacheReconfigurationRecord
    {
        public OperationRoutingRecord previous, decision;
        public bool destinationChanged;
        public float completedWorkBefore, discardedWork, requiredWorkBefore, requiredWorkAfter, requestedLoadBefore, requestedLoadAfter;
    }

    [Serializable] public sealed class OperationRoutingRecord
    {
        public int operationIndex;
        public string intendedDestination, actualDestination, reason, selectedCachePurpose;
        public string[] route;
        public bool cached;
        public float committedAtSeconds, workMultiplier, loadMultiplier, originalWork, originalLoad, processingWork, processingLoad;
    }

    // Observes authoritative state and writes one replaceable JSON file per Play Mode run.
    public sealed class ConnectionsRunRecorder : MonoBehaviour
    {
        [SerializeField] private SimulationHost host;
        [SerializeField] private ConnectionTrafficDirector trafficDirector;
        [SerializeField] private bool recordingEnabled = true;
        [SerializeField, Min(0.1f)] private float snapshotIntervalSeconds = 1f;
        [SerializeField, Min(1f)] private float autosaveIntervalSeconds = 30f;

        private ConnectionsRunLog log;
        private readonly Dictionary<string, float> operationStartedAt =
            new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
        private string outputPath;
        private float nextSnapshotAt;
        private double nextAutosaveAt;
        private bool ended;

        public bool RecordingEnabled
        {
            get => recordingEnabled;
            set { if (!value && IsRecording) EndRun(); recordingEnabled = value; }
        }
        public bool IsRecording => recordingEnabled && log != null && !ended;
        public ConnectionsRunLog CurrentLog => log;
        public string OutputPath => outputPath;
        public string LastError { get; private set; }
        public float SnapshotIntervalSeconds => snapshotIntervalSeconds;
        public float AutosaveIntervalSeconds => autosaveIntervalSeconds;
        public static string LogDirectory => Path.GetFullPath(Path.Combine(
#if UNITY_EDITOR
            Application.dataPath, "..", "Logs", "UptimeRuns"));
#else
            Application.persistentDataPath, "UptimeRuns"));
#endif

        public void BeginRun()
        {
            if (IsRecording) EndRun();
            log = null;
            outputPath = null;
            operationStartedAt.Clear();
            ended = false;
            LastError = null;
            if (!recordingEnabled || host == null) return;

            DateTime started = DateTime.UtcNow;
            string runId = Guid.NewGuid().ToString("N").Substring(0, 8);
            int seed = trafficDirector != null ? trafficDirector.Seed : 0;
            outputPath = Path.Combine(LogDirectory, "uptime_" +
                started.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture) +
                "_seed-" + seed.ToString("00000", CultureInfo.InvariantCulture) + "_" + runId + ".json");
            log = new ConnectionsRunLog { run = BuildMetadata(runId, started, seed) };
            var directives = host.GetComponent<HackerDirectives>();
            if (directives != null && directives.isActiveAndEnabled && host.IntegrityEnabled)
            {
                log.run.hackerDirective = directives.Directive.ToString();
                log.run.hackerCommitmentSeconds = directives.CommitmentSeconds;
                log.run.hackerPreferenceProbability = directives.PreferenceProbability;
            }
            log.run.cacheConfigurationNodeId = host.CacheConfigurationNode?.NodeId;
            log.run.cachedWorkMultiplier = host.CachedWorkMultiplier; log.run.cachedLoadMultiplier = host.CachedLoadMultiplier;
            log.run.companyOperations = host.GetComponent<CompanyOperationsDirector>()?.Configuration;
            log.run.apiConfigurationNodeId = host.ApiConfigurationNode?.NodeId;
            log.run.apiAllocationWeight = host.ApiAllocationWeight;
            log.run.shiftEnabled = host.ShiftEnabled;
            log.run.importantConnectionChance = trafficDirector != null ? trafficDirector.ImportantConnectionChance : 0;
            log.run.importantFailureMultiplier = host.ImportantFailureMultiplier;
            log.run.legitimateWorkloadMultiplier = trafficDirector != null ? trafficDirector.LegitimateWorkloadMultiplier : 1f;
            log.run.shiftWorkTarget = host.ShiftWorkTarget;
            log.run.businessFailureLimit = host.BusinessFailureLimit;
            log.run.businessWorkPolicy = "completed_legitimate_connection_authored_work";
            log.run.integrityEnabled = host.IntegrityEnabled;
            if (host.Integrity != null)
            {
                log.run.maximumIntegrity = IntegrityState.Maximum;
                log.run.integritySevereLoadRatio = host.Integrity.SevereLoadRatio;
                log.run.integrityWarningSeconds = host.Integrity.WarningSeconds;
            }
            nextSnapshotAt = Mathf.Max(0.1f, snapshotIntervalSeconds);
            nextAutosaveAt = Time.realtimeSinceStartupAsDouble + Mathf.Max(1f, autosaveIntervalSeconds);
            Save(false); // Establish the file immediately, even before the first connection arrives.
        }

        public void EndRun()
        {
            if (!IsRecording) return;
            log.run.endedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
            ended = true;
            Save(false);
        }

        private void OnApplicationQuit() => EndRun();
#if UNITY_EDITOR
        private void OnEnable() => EditorApplication.playModeStateChanged += OnPlayModeStateChanged;
        private void OnPlayModeStateChanged(PlayModeStateChange change)
        {
            if (change == PlayModeStateChange.ExitingPlayMode) EndRun();
        }
        private void OnDisable()
        {
            EditorApplication.playModeStateChanged -= OnPlayModeStateChanged;
            EndRun();
        }
#else
        private void OnDisable() => EndRun();
#endif

        private void Update() => SaveIfDue(Time.realtimeSinceStartupAsDouble);

        // Real elapsed time remains independent of the simulation clock and Time.timeScale.
        public void SaveIfDue(double realtime)
        {
            if (IsRecording && realtime >= nextAutosaveAt)
            {
                Save(false);
                nextAutosaveAt = realtime +
                    Mathf.Max(1f, autosaveIntervalSeconds);
            }
        }

        public bool Save(bool explicitRequest)
        {
            if (log == null || string.IsNullOrEmpty(outputPath))
            {
                LastError = "No run recording is active.";
                return false;
            }
            string temporary = outputPath + ".tmp";
            try
            {
                Directory.CreateDirectory(LogDirectory);
                log.run.lastSavedUtc = DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture);
                string json = JsonUtility.ToJson(log, true);
                File.WriteAllText(temporary, json, new UTF8Encoding(false));
                if (File.Exists(outputPath))
                {
                    try { File.Replace(temporary, outputPath, null); }
                    catch (IOException)
                    {
                        // Some Windows Editor sessions refuse Replace on the existing log.
                        // Preserve the current run by updating that file from the complete temp JSON.
                        File.Copy(temporary, outputPath, true);
                        File.Delete(temporary);
                    }
                }
                else File.Move(temporary, outputPath);
                LastError = null;
                if (explicitRequest) Debug.Log("[ConnectionsRunRecorder] Saved " + outputPath);
                return true;
            }
            catch (Exception exception)
            {
                LastError = exception.Message;
                Debug.LogError("[ConnectionsRunRecorder] Save failed at " + outputPath + ": " + exception);
                return false;
            }
        }

        public bool Mark(string note)
        {
            if (!IsRecording || string.IsNullOrWhiteSpace(note))
            {
                LastError = "A running recording and a note are required.";
                return false;
            }
            int snapshotIndex = CaptureSnapshot(host.SimulationTimeSeconds);
            RunEvent marker = NewEvent("marker", host.SimulationTimeSeconds);
            marker.note = note;
            marker.snapshotIndex = snapshotIndex;
            return Save(true);
        }

        public static bool RevealDirectory(out string error)
        {
            try
            {
                Directory.CreateDirectory(LogDirectory);
#if UNITY_EDITOR
                EditorUtility.RevealInFinder(LogDirectory);
                error = null;
                return true;
#else
                error = "log folder is available in the Unity Editor only";
                return false;
#endif
            }
            catch (Exception exception)
            {
                error = exception.Message;
                return false;
            }
        }

        public void RecordCompanyShift(CompanyShiftRecord plan, float time)
        {
            if (!IsRecording) return;
            log.run.companyShift = plan;
            var entry = NewEvent("company_shift_planned", time); entry.companyShift = plan;
        }

        public void RecordCompanyOperation(string type, CompanyOperationRecord record, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent(type,time); entry.companyOperation = record;
            entry.companyEventTypeId = record.eventTypeId; entry.companyEventId = record.eventId; entry.companyInstructionId = record.instructionId; entry.connectionId = record.connectionId;
        }

        public void RecordPlanQueued(ConnectionSpawnPlan plan, string source, float time, string companyEventId = null, string companyInstructionId = null, string companyEventTypeId = null)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("plan_queued", time);
            entry.companyEventId = companyEventId; entry.companyInstructionId = companyInstructionId; entry.companyEventTypeId = companyEventTypeId;
            entry.connectionId = plan.ConnectionId;
            entry.source = source;
            entry.scheduledSpawnTime = plan.ScheduledSpawnTime;
            entry.profileId = plan.ProfileId;
            entry.hostileEventId = plan.HostileEventId;
            entry.generation = plan.GenerationTrace?.Copy();
            entry.parentNodeId = plan.ParentNodeId;
            entry.parentConnectionId = plan.ParentConnectionId;
            entry.parentInfectionAppliedAtSeconds = plan.ParentInfectionAppliedAtSeconds;
            // A queued plan is complete evidence even if the connection never spawns.
            entry.definition = Definition(LogicalConnectionDefinition.FromPlan(plan));
        }

        public void RecordCachePolicyChange(string nodeId, string previous, string selected, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent("cache_policy_changed", time); entry.policyNodeId = nodeId;
            entry.previousPurposeId = previous; entry.favoredPurposeId = selected;
        }
        private OperationRoutingRecord Routing(LogicalConnectionState state, OperationRouteResolution resolution = null)
        {
            var r = resolution ?? state.Routing; if (r == null) return null;
            int index = r.OperationIndex;
            return new OperationRoutingRecord { operationIndex = index, intendedDestination = r.IntendedDestination.NodeId,
                actualDestination = r.Target.View.NodeId, reason = r.Reason, selectedCachePurpose = r.SelectedCachePurpose,
                route = Array.ConvertAll(r.Route, n => n.Node.NodeId), cached = r.Cached, committedAtSeconds = r.CommittedAtSeconds,
                workMultiplier = r.WorkMultiplier, loadMultiplier = r.LoadMultiplier,
                originalWork = state.Definition.WorkAt(index), originalLoad = state.Definition.LoadAt(index),
                processingWork = state.Definition.WorkAt(index) * r.WorkMultiplier, processingLoad = state.Definition.LoadAt(index) * r.LoadMultiplier };
        }
        private ReroutingRecord Rerouting(LogicalConnectionState state)
        {
            var r = state.RouteTransition; if (r == null || r.RouteRevision != state.RouteRevision) return null;
            return new ReroutingRecord { previousRoute = Array.ConvertAll(r.PreviousRoute, n => n.Node.NodeId),
                sharedNodeCount = r.SharedNodeCount, newLinkCount = r.NewLinkCount, reachedNodeIndex = state.ReachedRouteNodeIndex,
                startedAtSeconds = r.StartedAtSeconds, travelSeconds = r.TravelSeconds, linkElapsedSeconds = state.LinkTravelElapsedSeconds,
                finishedAtSeconds = r.FinishedAtSeconds ?? -1 };
        }
        public void RecordRerouting(string type, LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent(type, time); entry.connectionId = state.ConnectionId; entry.operationIndex = state.CurrentOperationIndex;
            entry.operationRouting = Routing(state); entry.rerouting = Rerouting(state); entry.targetNodeId = state.TargetNode.NodeId;
        }

        public void RecordOperationRoute(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent("operation_route_committed", time); entry.connectionId = state.ConnectionId;
            entry.operationIndex = state.CurrentOperationIndex; entry.targetNodeId = state.TargetNode.NodeId; entry.operationRouting = Routing(state);
        }

        public void RecordCacheDeferred(LogicalConnectionState state, string selected, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent("cache_reconfiguration_deferred", time);
            entry.connectionId = state.ConnectionId; entry.operationIndex = state.CurrentOperationIndex;
            entry.favoredPurposeId = selected; entry.reason = "awaiting_traversal_boundary";
        }
        public void RecordCacheReconfiguration(LogicalConnectionState state, OperationRouteResolution previous,
            OperationRouteResolution decision, bool changed, float completed, float required, float load, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent("cache_operation_reconfigured", time);
            entry.connectionId = state.ConnectionId; entry.operationIndex = state.CurrentOperationIndex;
            entry.operationRouting = Routing(state); entry.rerouting = Rerouting(state);
            entry.cacheReconfiguration = new CacheReconfigurationRecord { previous = Routing(state, previous), decision = Routing(state, decision),
                destinationChanged = changed, completedWorkBefore = completed, discardedWork = changed ? completed : 0,
                requiredWorkBefore = required, requiredWorkAfter = state.CurrentTotalWork,
                requestedLoadBefore = load, requestedLoadAfter = state.DesiredLoad };
        }

        public void RecordApiPolicyChange(string nodeId, string previous, string selected, float weight, float time)
        {
            if (!IsRecording) return;
            var entry = NewEvent("api_policy_changed", time); entry.policyNodeId = nodeId;
            entry.previousPurposeId = previous; entry.favoredPurposeId = selected; entry.priorityWeight = weight;
            CaptureSnapshot(time);
        }

        public void RecordBusinessDemand(string type, int sequence, float observedAt, double dueAt,
            float mean, double interval, double nextAt, string connectionId, string reason = null)
        {
            if (!IsRecording) return;
            var entry = NewEvent(type, observedAt); entry.demandSequence = sequence;
            entry.demandDueAtSeconds = dueAt; entry.demandMeanSeconds = mean;
            entry.demandIntervalSeconds = interval; entry.demandNextAtSeconds = nextAt;
            entry.connectionId = connectionId; entry.reason = reason;
        }

        public void RecordCoverageOpportunity(float time, int establishedBenign,
            int anticipatedBenign, int recentCanceledBenign, float effectiveGoal,
            float spawnChance, float roll, int nextCoveragePressure,
            float nextMean, float nextInterval,
            float nextAt, string connectionId, string reason)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("coverage_opportunity", time);
            entry.connectionId = connectionId;
            entry.establishedBenign = establishedBenign;
            entry.anticipatedBenign = anticipatedBenign;
            entry.recentCanceledBenign = recentCanceledBenign;
            entry.effectiveCoverageGoal = effectiveGoal;
            entry.coverageSpawnChance = spawnChance;
            entry.coverageRoll = roll;
            entry.nextCoveragePressure = nextCoveragePressure;
            entry.nextCoverageMeanSeconds = nextMean;
            entry.nextCoverageIntervalSeconds = nextInterval;
            entry.nextCoverageAtSeconds = nextAt;
            entry.reason = reason;
        }

        public void RecordHostileOpportunity(float time, float dueAt, float mean,
            float nextInterval, float nextAt, AmbientHostileActivityResult result)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("hostile_opportunity", time);
            entry.scheduledSpawnTime = dueAt;
            entry.hostileMeanIntervalSeconds = mean;
            entry.nextHostileIntervalSeconds = nextInterval;
            entry.nextHostileAtSeconds = nextAt;
            CopyHostileResult(entry, result);
        }

        public void RecordHostileActivity(float time, float dueAt,
            AmbientHostileActivityResult result, HostileActivityDirector director)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("hostile_activity_selected", time);
            entry.scheduledSpawnTime = dueAt;
            entry.ordinaryActivityWeight = director.OrdinaryWeight;
            entry.reconnaissanceActivityWeight = director.ReconnaissanceWeight;
            entry.payloadActivityWeight = director.PayloadWeight;
            entry.wormActivityWeight = director.WormWeight;
            entry.payloadLauncherActivityWeight = director.PayloadLauncherWeight;
            entry.directDuelActivityWeight = director.DirectDuelWeight;
            entry.connectionDuelActivityWeight = director.ConnectionDuelWeight;
            entry.hostileActivityRoll = result.SelectionRoll;
            entry.source = "ambient";
            CopyHostileResult(entry, result);
        }

        private static void CopyHostileResult(RunEvent entry,
            AmbientHostileActivityResult result)
        {
            if (result == null) return;
            entry.hostileActivity = result.Activity;
            entry.success = result.Succeeded;
            entry.connectionId = result.ConnectionId;
            if (result.Activity == "payload_launcher" && result.ConnectionPlan != null)
            {
                entry.profileId = result.ConnectionPlan.ProfileId;
                entry.operationIndex = 0;
                entry.operationKind = result.ConnectionPlan.Operations[0].Operation.ToString();
                entry.effectType = result.ConnectionPlan.Operations[0].EffectOnCompletion.ToString();
            }
            entry.hostileEventId = result.EventId;
            entry.payloadId = result.PayloadId;
            entry.wormOutbreakId = result.WormOutbreakId;
            entry.duelId = result.DuelId;
            entry.activityOriginNodeId = result.OriginNodeId;
            entry.targetNodeId = result.TargetNodeId;
            entry.payloadProfile = result.PayloadProfile;
            entry.wormEffect = result.WormEffect;
            entry.reason = result.Reason;
        }

        public void RecordReconnaissance(string type, float time, string eventId,
            string targetNodeId, string scanId, bool followupSelected,
            float followupDelay, string followupId, string reason,
            float followupAt = 0f)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.hostileEventId = eventId;
            entry.targetNodeId = targetNodeId;
            entry.scanConnectionId = scanId;
            entry.followupConnectionId = followupId;
            entry.followupSelected = followupSelected;
            entry.followupDelaySeconds = followupDelay;
            entry.followupAtSeconds = followupAt;
            entry.reason = reason;
        }

        public void RecordCondition(string type, NodeCondition condition, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.targetNodeId = condition.Target.View.NodeId;
            entry.conditionKind = condition.Kind.ToString();
            entry.conditionAppliedAtSeconds = condition.AppliedAtSeconds;
            entry.conditionExpiresAtSeconds = condition.ExpiresAtSeconds;
            entry.conditionDurationSeconds = condition.ExpiresAtSeconds -
                condition.AppliedAtSeconds;
            entry.sourceConnectionId = condition.SourceConnectionId;
            entry.sourceOperationIndex = condition.SourceOperationIndex;
            entry.sourceWormBranchId = condition.SourceWormBranchId;
        }

        public void RecordWormOutbreak(string type, WormOutbreak outbreak, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.wormOutbreakId = outbreak.Id;
            entry.wormOriginNodeId = outbreak.Origin.NodeId;
            entry.wormEffect = outbreak.Effect.ToString();
            entry.wormSeed = outbreak.Seed;
            entry.wormClaimedNodes = outbreak.ClaimedNodes.Count;
            entry.wormMaximumNodes = outbreak.Tuning.maximumNodes;
            entry.wormPropagationProbability = outbreak.Tuning.propagationProbability;
            entry.wormEstablishSeconds = outbreak.Tuning.establishSeconds;
            entry.wormTravelSeconds = outbreak.Tuning.travelSeconds;
            entry.wormActionSeconds = outbreak.Tuning.actionSeconds;
            entry.wormConditionSeconds = outbreak.Tuning.conditionSeconds;
            entry.wormBackdoorConditionSeconds = outbreak.Tuning.backdoorConditionSeconds;
        }

        public void RecordWormBranch(string type, WormBranch branch, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.wormOutbreakId = branch.Outbreak.Id;
            entry.wormBranchId = branch.Id;
            entry.wormParentBranchId = branch.ParentId;
            entry.wormEffect = branch.Outbreak.Effect.ToString();
            entry.wormPhase = branch.Phase.ToString();
            entry.wormOriginNodeId = branch.CurrentNode?.NodeId;
            entry.wormNextNodeId = branch.NextNode?.NodeId;
            entry.wormLinkId = branch.Link?.LinkId;
            entry.wormTravelSeconds = branch.Outbreak.Tuning.travelSeconds;
            entry.wormActionSeconds = branch.Outbreak.Tuning.actionSeconds;
            entry.reason = branch.TerminationReason;
        }

        public void RecordWormDecision(WormOutbreak outbreak, WormBranch branch,
            PhysicalLinkView link, NodeView target, bool selected, float roll,
            string reason, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("worm_propagation_decision", time);
            entry.wormOutbreakId = outbreak.Id;
            entry.wormBranchId = branch.Id;
            entry.wormOriginNodeId = branch.CurrentNode.NodeId;
            entry.wormNextNodeId = target.NodeId;
            entry.wormLinkId = link.LinkId;
            entry.wormPropagationProbability = outbreak.Tuning.propagationProbability;
            entry.wormPropagationRoll = roll;
            entry.wormPropagationSelected = selected;
            entry.wormClaimedNodes = outbreak.ClaimedNodes.Count;
            entry.reason = reason;
        }

        public void RecordIsolation(string type, IsolationState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.targetNodeId = state.Node.View.NodeId;
            entry.isolationActivatedAtSeconds = state.ActivatedAt;
            entry.isolationExpiresAtSeconds = state.ExpiresAt;
            entry.isolationCooldownUntilSeconds = state.CooldownUntil;
            entry.wormsKilled = state.WormsKilled;
            entry.connectionsCanceled = state.ConnectionsCanceled;
            entry.actionSequence = state.ActionSequence;
        }

        public void RecordPayload(string type, PayloadState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.payloadId = state.Id;
            entry.payloadProfile = state.Profile.ToString();
            entry.payloadPhase = state.Phase.ToString();
            entry.payloadHop = state.Hop;
            entry.targetNodeId = state.Phase == PayloadPhase.Resolved ?
                state.FinalNode.NodeId : state.NextNode.NodeId;
            entry.success = state.Intercepted || state.EffectApplied;
            if (type == "payload_created")
            {
                entry.payloadRoute = new string[state.Route.Length];
                for (int i = 0; i < state.Route.Length; i++)
                    entry.payloadRoute[i] = state.Route[i].NodeId;
                entry.payloadHopTravelSeconds = (float[])state.TravelSeconds.Clone();
                entry.payloadEstablishSeconds = state.EstablishSeconds;
                entry.infectionKind = InfectionKind.PhantomLoad.ToString();
            }
        }

        public void RecordIntercept(string type, InterceptionState state, float time,
            float requested, float allocated, string interceptedPayloadId = null)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.payloadId = interceptedPayloadId ?? state.PayloadId;
            entry.interceptAllPayloads = state.AllPayloads;
            entry.interceptCaughtCount = state.CaughtCount;
            entry.targetNodeId = state.Node.View.NodeId;
            entry.interceptActivatedAtSeconds = state.ActivatedAt;
            entry.interceptExpiresAtSeconds = state.ExpiresAt;
            entry.interceptCooldownUntilSeconds = state.CooldownUntil;
            entry.defensiveRequestedLoad = requested;
            entry.defensiveAllocatedLoad = allocated;
            entry.success = state.Succeeded;
            entry.actionSequence = state.ActionSequence;
        }

        public void RecordConnectionSpawned(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("connection_spawned", time);
            entry.importance = state.Importance.ToString(); entry.businessFailureCost = state.BusinessFailureCost;
            entry.connectionId = state.ConnectionId;
            entry.profileId = state.Definition.ProfileId;
            entry.definition = Definition(state.Definition);
        }

        public void RecordIdentityAlias(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("identity_alias_changed", time);
            entry.connectionId = state.ConnectionId;
            entry.advertisedIdentity = state.Identity.AliasIdentity;
            entry.identityHopIndex = state.Identity.HopCount;
        }

        public void RecordReactiveIdentityChange(LogicalConnectionState state,
            string previousAlias, string attemptedId, string triggeringCommand,
            float time, int actionSequence)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("identity_alias_changed", time);
            entry.connectionId = state.ConnectionId;
            entry.previousIdentity = previousAlias;
            entry.advertisedIdentity = state.Identity.AliasIdentity;
            entry.attemptedIdentity = attemptedId;
            entry.command = triggeringCommand;
            entry.actionSequence = actionSequence;
            entry.identityHopIndex = state.Identity.HopCount;
        }

        public void RecordOperationStarted(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            int index = state.CurrentOperationIndex;
            operationStartedAt[OperationKey(state.ConnectionId, index)] = time;
            RunEvent entry = NewEvent("operation_started", time);
            entry.connectionId = state.ConnectionId;
            entry.operationIndex = index;
            entry.operationKind = state.CurrentOperation.ToString();
            entry.targetNodeId = state.TargetNode.NodeId; entry.operationRouting = Routing(state);
            entry.completedWork = state.CompletedWork;
            entry.desiredLoad = state.DesiredLoad;
        }

        public void RecordOperationCompleted(LogicalConnectionState state, int completedIndex,
            float completedWork, float requiredWork, float desiredLoad, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("operation_completed", time);
            entry.connectionId = state.ConnectionId;
            entry.operationIndex = completedIndex;
            entry.operationKind = state.Definition.OperationAt(completedIndex).ToString();
            entry.completedWork = completedWork;
            entry.requiredWork = requiredWork;
            entry.desiredLoad = desiredLoad;
            if (operationStartedAt.TryGetValue(OperationKey(state.ConnectionId, completedIndex), out float started))
                entry.actualDurationSeconds = Mathf.Max(0f, time - started);
        }

        public void RecordConnectionLog(EmittedConnectionLog emitted)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("connection_log_emitted", emitted.TimeSeconds);
            entry.connectionId = emitted.ConnectionId;
            entry.operationIndex = emitted.OperationIndex;
            entry.operationKind = emitted.Operation.ToString();
            entry.logSequence = emitted.Sequence;
            entry.logAuthoredIndex = emitted.AuthoredIndex;
            entry.logWorkThreshold = emitted.WorkThreshold;
            entry.logActivity = emitted.Activity;
            entry.logResult = emitted.Result;
        }

        public void RecordEffect(ConnectionEffectOccurrence occurrence)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("effect", occurrence.TimeSeconds);
            entry.connectionId = occurrence.ConnectionId;
            entry.operationIndex = occurrence.OperationIndex;
            entry.effectType = occurrence.Type.ToString();
            entry.targetNodeId = occurrence.TargetNodeId;
            entry.infectionKind = occurrence.Payload?.Kind.ToString();
            entry.infectionLoad = occurrence.Payload?.RequestedLoad ?? 0f;
            entry.infectionCadence = occurrence.Payload?.CadenceSeconds ?? 0f;
            entry.conditionKind = occurrence.ConditionPayload?.Kind.ToString();
            entry.conditionDurationSeconds = occurrence.ConditionPayload?.DurationSeconds ?? 0f;
            entry.launchOriginNodeId = occurrence.Type == CompletionEffect.PayloadLaunch ?
                occurrence.TargetNodeId : null;
            entry.launchDestinationNodeId = occurrence.LaunchSpec?.DestinationNodeId;
        }

        public void RecordPayloadLaunch(ConnectionEffectOccurrence occurrence, PayloadState payload)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("payload_launched", occurrence.TimeSeconds);
            entry.connectionId = occurrence.ConnectionId;
            entry.operationIndex = occurrence.OperationIndex;
            entry.effectType = occurrence.Type.ToString();
            entry.payloadId = payload.Id;
            entry.payloadProfile = payload.Profile.ToString();
            entry.launchOriginNodeId = occurrence.TargetNodeId;
            entry.launchDestinationNodeId = occurrence.LaunchSpec.DestinationNodeId;
            entry.targetNodeId = occurrence.LaunchSpec.DestinationNodeId;
        }

        public void RecordInfection(string type, NodeInfection infection, float time,
            string reason, int actionSequence = 0)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.connectionId = infection.SourceConnectionId;
            entry.operationIndex = infection.SourceOperationIndex;
            entry.targetNodeId = infection.Target.View.NodeId;
            entry.infectionKind = infection.Payload.Kind.ToString();
            entry.infectionLoad = infection.Payload.RequestedLoad;
            entry.infectionCadence = infection.Payload.CadenceSeconds;
            entry.infectionAppliedAtSeconds = infection.AppliedAtSeconds;
            entry.sourceConnectionId = infection.SourceConnectionId;
            entry.sourceOperationIndex = infection.SourceOperationIndex;
            entry.source = reason == "player_clean" ? "player_clean" :
                (reason.StartsWith("debug_", StringComparison.Ordinal) ||
                infection.SourceConnectionId == null ? "debug" : "delivery");
            entry.reason = reason;
            entry.actionSequence = actionSequence;
        }

        public void RecordSpawnerAttempt(NodeInfection parent, ConnectionSpawnPlan child,
            string reason, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("spawner_attempt", time);
            entry.targetNodeId = parent.Target.View.NodeId;
            entry.sourceConnectionId = parent.SourceConnectionId;
            entry.infectionAppliedAtSeconds = parent.AppliedAtSeconds;
            entry.infectionCadence = parent.Payload.CadenceSeconds;
            entry.connectionId = child?.ConnectionId;
            entry.reason = child == null ? reason : "queued";
            if (child != null)
            {
                entry.definition = Definition(LogicalConnectionDefinition.FromPlan(child));
                entry.generation = child.GenerationTrace?.Copy();
                entry.infectionKind = child.Operations[child.Operations.Length - 1].InfectionPayload?.Kind.ToString();
            }
        }

        public void RecordPayloadSpawnerAttempt(NodeInfection source, string destinationNodeId,
            PayloadState payload, string reason, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("payload_spawner_attempt", time);
            entry.launchOriginNodeId = source.Target.View.NodeId;
            entry.launchDestinationNodeId = destinationNodeId;
            entry.targetNodeId = source.Target.View.NodeId;
            entry.sourceConnectionId = source.SourceConnectionId;
            entry.sourceOperationIndex = source.SourceOperationIndex;
            entry.infectionKind = source.Payload.Kind.ToString();
            entry.infectionAppliedAtSeconds = source.AppliedAtSeconds;
            entry.infectionCadence = source.Payload.CadenceSeconds;
            entry.payloadId = payload?.Id;
            entry.payloadProfile = payload?.Profile.ToString();
            entry.reason = reason;
        }

        public void RecordModifierChange(LogicalConnectionState state, ModifierHistoryEntry change)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("modifier_" + change.Action.ToString().ToLowerInvariant(),
                change.TimeSeconds);
            entry.connectionId = state.ConnectionId;
            entry.operationIndex = change.OperationIndex;
            entry.modifierId = change.ModifierId;
            entry.behaviorId = change.SourceId;
            entry.modifierScope = change.Scope.ToString();
            entry.workDelta = change.WorkDelta;
            entry.loadDelta = change.LoadDelta;
            entry.workRateMultiplier = change.WorkRateMultiplier;
        }

        public void RecordResolution(LogicalConnectionState state, ConnectionResolution reason, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("connection_resolved", time);
            entry.connectionId = state.ConnectionId;
            entry.resolutionReason = reason.ToString();
            entry.serviceNominalDurationSeconds = state.ServiceNominalDurationSeconds;
            entry.serviceBudgetSeconds = state.ServiceBudgetSeconds;
            entry.serviceDeadlineSeconds = state.ServiceDeadlineSeconds;
            entry.terminationRequiredWork = state.TerminationRequiredWork;
            entry.completedOperationCount = state.CompletedOperationCount;
            entry.legitimateFailureTotal = host.LegitimateFailureCount;
            entry.businessFailureTotalUnits = host.BusinessFailureUnits;
            entry.importance = state.Importance.ToString(); entry.businessFailureCost = state.BusinessFailureCost;
            entry.resolutionCause = state.TerminationCause.ToString();
            entry.terminationPhase = state.TerminationPhase.ToString();
            entry.failureNodeId = state.FailureNodeId;
            entry.definition = Definition(state.Definition);
            entry.attemptTimeSeconds = state.SpawnedAtSeconds;
            entry.established = state.HasEstablished;
            entry.establishedAtSeconds = state.EstablishedAtSeconds;
            entry.resolvedAtSeconds = time;
            entry.healthPenaltyAmount = state.HealthPenaltyAmount;
            entry.healthAfter = host.Health?.Value ?? 0f;
            entry.operationIndex = state.CurrentOperationIndex;
            entry.operationKind = state.CurrentOperation.ToString();
            entry.completedWork = state.CompletedWork;
            entry.elapsedLifetimeSeconds = Mathf.Max(0f, time - state.SpawnedAtSeconds);
            entry.loaderActivatedAtSeconds = state.LoaderActivatedAtSeconds;
            entry.loaderWithdrawAtSeconds = state.LoaderWithdrawAtSeconds;
        }

        public void RecordBusinessFailure(BusinessFailure failure)
        {
            if (!IsRecording) return;
            var entry = NewEvent("business_failure", failure.TimeSeconds);
            entry.connectionId = failure.ConnectionId;
            entry.resolutionReason = failure.Resolution.ToString();
            entry.resolutionCause = failure.Cause.ToString();
            entry.importance = failure.Importance.ToString(); entry.businessFailureCost = failure.Units;
            entry.businessFailureTotalUnits = failure.CumulativeUnits;
            entry.businessFailureUnits = failure.Units;
            entry.legitimateFailureTotal = failure.CumulativeTotal;
            entry.operationIndex = failure.OperationIndex;
            entry.completedWork = failure.CompletedWork;
            entry.terminationRequiredWork = failure.RequiredWork;
        }

        public void RecordLoaderActivated(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("loader_activated", time);
            entry.connectionId = state.ConnectionId;
            entry.operationIndex = state.CurrentOperationIndex;
            entry.targetNodeId = state.TargetNode.NodeId;
            entry.loaderActivatedAtSeconds = time;
            entry.loaderWithdrawAtSeconds = state.LoaderWithdrawAtSeconds;
        }

        public void RecordLoaderWithdrawal(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("loader_withdrawal", time);
            entry.connectionId = state.ConnectionId;
            entry.operationIndex = state.CurrentOperationIndex;
            entry.targetNodeId = state.TargetNode.NodeId;
            entry.loaderActivatedAtSeconds = state.LoaderActivatedAtSeconds;
            entry.loaderWithdrawAtSeconds = time;
        }

        public void RecordNodeArrival(LogicalConnectionState state, string nodeId, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("connection_node_arrived", time);
            entry.connectionId = state.ConnectionId;
            entry.targetNodeId = nodeId;
        }

        public void RecordConnectionEstablished(LogicalConnectionState state, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("connection_established", time);
            entry.connectionId = state.ConnectionId;
            entry.establishedAtSeconds = time;
            entry.serviceNominalDurationSeconds = state.ServiceNominalDurationSeconds;
            entry.serviceBudgetSeconds = state.ServiceBudgetSeconds;
            entry.serviceDeadlineSeconds = state.ServiceDeadlineSeconds;
        }

        public int RecordPlayerAction(string command, string connectionId, bool success,
            string targetNodeId = null, string reason = null, string probeLinkId = null)
        {
            if (!IsRecording) return 0;
            RunEvent entry = NewEvent("player_action", host.SimulationTimeSeconds);
            entry.command = command;
            entry.connectionId = connectionId;
            entry.targetNodeId = targetNodeId;
            entry.success = success;
            entry.reason = reason;
            entry.probeLinkId = probeLinkId;
            return entry.sequence;
        }

        public void RecordDuel(string type, DuelEncounter encounter, float time,
            string attemptedSource = null, string attemptedTarget = null,
            string reason = null, CommandRaceSession race = null)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.duelId = encounter?.Id ?? 0;
            entry.duelVariant = encounter?.Variant.ToString();
            entry.duelLifecycle = encounter?.Lifecycle.ToString();
            entry.duelSource = attemptedSource ?? encounter?.Source;
            entry.targetNodeId = attemptedTarget ?? encounter?.Target?.View?.NodeId;
            entry.duelWarningSeconds = encounter?.WarningSeconds ?? 0f;
            entry.reason = reason;
            entry.duelOutcome = encounter?.Outcome?.ToString().ToLowerInvariant();
            entry.duelInfectionApplied = encounter?.InfectionApplied == true;
            entry.duelIntegrityDamaged = encounter?.IntegrityDamaged == true;
            entry.consequencePlanId = encounter?.LossPlan?.Id;
            entry.consequenceSelected = encounter?.LossPlan?.SelectedCandidateId;
            if (race == null) return;
            entry.duelElapsedSeconds = race.ElapsedSeconds;
            entry.duelPlayerProgress = race.Player.Progress;
            entry.duelHackerProgress = race.Hacker.Progress;
            entry.duelPlayerCompleted = race.PlayerCompletedAt.HasValue;
            entry.duelHackerCompleted = race.HackerCompletedAt.HasValue;
            entry.duelPlayerSeconds = race.PlayerCompletedAt ?? -1f;
            entry.duelHackerSeconds = race.HackerCompletedAt ?? -1f;
            entry.duelPlayerMistakes = race.Player.Mistakes;
            entry.duelPlayerCorrections = race.Player.Corrections;
            entry.duelHackerMistakes = race.Hacker.Mistakes;
            entry.duelHackerCorrections = race.Hacker.Corrections;
        }

        public void RecordConsequencePlan(ConsequencePlan plan)
        {
            if (!IsRecording || plan == null) return;
            RunEvent entry = NewEvent("consequence_planned", plan.ScheduledAtSeconds);
            entry.consequencePlanId = plan.Id;
            entry.source = plan.Source;
            entry.targetNodeId = plan.TargetNodeId;
            entry.consequenceMode = plan.Mode.ToString();
            entry.consequenceSeed = plan.Seed;
            entry.consequenceRoll = plan.SelectionRoll;
            entry.consequenceSelected = plan.SelectedCandidateId;
            entry.consequenceScheduledAtSeconds = plan.ScheduledAtSeconds;
            entry.consequenceCandidates = new ConsequenceCandidateRecord[plan.Candidates.Count];
            for (int i = 0; i < entry.consequenceCandidates.Length; i++)
                entry.consequenceCandidates[i] = new ConsequenceCandidateRecord
                { id = plan.Candidates[i].id, weight = plan.Candidates[i].weight,
                    eligible = plan.CandidateReasons[i] == null,
                    ineligibilityReason = plan.CandidateReasons[i] };
            entry.consequenceEffects = new ConsequenceEffectRecord[plan.Effects.Count];
            for (int i = 0; i < entry.consequenceEffects.Length; i++)
            {
                ConsequenceEffect effect = plan.Effects[i];
                WormTuning tuning = effect.WormTuning;
                entry.consequenceEffects[i] = new ConsequenceEffectRecord
                {
                    kind = effect.Kind.ToString(), targetNodeId = effect.TargetNodeId,
                    originNodeId = effect.OriginNodeId,
                    infectionKind = effect.Kind == ConsequenceKind.Infection ?
                        effect.InfectionKind.ToString() : null,
                    parameter = effect.Parameter,
                    conditionKind = effect.Kind == ConsequenceKind.Condition ?
                        effect.ConditionKind.ToString() : null,
                    durationSeconds = effect.DurationSeconds,
                    wormEffect = effect.Kind == ConsequenceKind.WormOutbreak ?
                        effect.WormEffect.ToString() : null,
                    payloadProfile = effect.Kind == ConsequenceKind.Payload ?
                        effect.PayloadProfile.ToString() : null,
                    wormMaximumNodes = tuning?.maximumNodes ?? 0,
                    wormPropagationProbability = tuning?.propagationProbability ?? 0f,
                    wormEstablishSeconds = tuning?.establishSeconds ?? 0f,
                    wormTravelSeconds = tuning?.travelSeconds ?? 0f,
                    wormActionSeconds = tuning?.actionSeconds ?? 0f,
                    wormConditionSeconds = tuning?.conditionSeconds ?? 0f,
                    wormBackdoorConditionSeconds = tuning?.backdoorConditionSeconds ?? 0f
                };
            }
        }

        public void RecordConsequenceComponent(ConsequencePlan plan,
            ConsequenceComponentResult result, float time)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("consequence_component_result", time);
            entry.consequencePlanId = plan.Id;
            entry.consequenceEffectIndex = result.Index;
            entry.effectType = result.Effect.Kind.ToString();
            entry.targetNodeId = result.Effect.TargetNodeId;
            entry.activityOriginNodeId = result.Effect.OriginNodeId;
            entry.success = result.Succeeded;
            entry.reason = result.Reason;
            entry.consequenceEffectResult = result.CreatedId;
            if (result.Effect.Kind == ConsequenceKind.WormOutbreak)
                entry.wormOutbreakId = result.CreatedId;
            if (result.Effect.Kind == ConsequenceKind.Payload)
                entry.payloadId = result.CreatedId;
        }

        public void RecordConsequenceExecution(ConsequencePlan plan,
            ConsequenceExecution execution)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("consequence_executed", execution.ExecutedAtSeconds);
            entry.consequencePlanId = plan.Id;
            entry.consequenceSelected = plan.SelectedCandidateId;
            entry.targetNodeId = plan.TargetNodeId;
            entry.source = plan.Source;
            entry.success = execution.AnySucceeded;
            entry.consequenceScheduledAtSeconds = plan.ScheduledAtSeconds;
        }

        public void RecordConsequencePrevented(ConsequencePlan plan, float time)
        {
            if (!IsRecording || plan == null) return;
            RunEvent entry = NewEvent("consequence_prevented", time);
            entry.consequencePlanId = plan.Id;
            entry.consequenceSelected = plan.SelectedCandidateId;
            entry.targetNodeId = plan.TargetNodeId;
            entry.source = plan.Source;
            entry.consequenceScheduledAtSeconds = plan.ScheduledAtSeconds;
        }

        public void RecordProbe(string type, string linkId, float time,
            float expiresAtSeconds, float cooldownUntilSeconds)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(type, time);
            entry.probeLinkId = linkId;
            entry.success = true;
            entry.probeExpiresAtSeconds = expiresAtSeconds;
            entry.probeCooldownUntilSeconds = cooldownUntilSeconds;
        }

        public void RecordScanStarted(NodeScanSession session)
        {
            if (!IsRecording || session == null) return;
            RunEvent entry = NewEvent("scan_started", session.StartedAtSeconds);
            entry.scanSessionId = session.Id;
            entry.targetNodeId = session.NodeId;
            entry.scanStartedAtSeconds = session.StartedAtSeconds;
            entry.scanScheduledCompletionAtSeconds = session.ScheduledCompletionAtSeconds;
            entry.actionSequence = session.ActionSequence;
        }

        public void RecordScanCompleted(NodeScanSession session)
        {
            if (!IsRecording || session == null) return;
            RunEvent entry = NewEvent("scan_completed", session.CompletedAtSeconds);
            entry.scanSessionId = session.Id;
            entry.targetNodeId = session.NodeId;
            entry.scanStartedAtSeconds = session.StartedAtSeconds;
            entry.scanScheduledCompletionAtSeconds = session.ScheduledCompletionAtSeconds;
            entry.scanCompletedAtSeconds = session.CompletedAtSeconds;
            entry.scanResult = session.Result == NodeScanResult.Infected ? "INFECTED" : "CLEAN";
            entry.actionSequence = session.ActionSequence;
        }

        public void RecordClean(string type, CleanSession session, float time,
            int selectedPid = 0, int removedCount = 0)
        {
            if (!IsRecording || session == null) return;
            RunEvent entry = NewEvent(type, time);
            entry.cleanSessionId = session.Id;
            entry.targetNodeId = session.NodeId;
            entry.selectedPid = selectedPid;
            entry.healthyAtStart = session.WasHealthy;
            entry.capturedInfectionCount = session.StartingInfections.Length;
            entry.removedInfectionCount = removedCount;
            entry.actionSequence = session.ActionSequence;
            entry.success = type == "clean_succeeded";
        }

        public void RecordHealthPenalty(NetworkHealthEvent penalty, float resultingHealth)
        {
            if (!IsRecording || penalty == null) return;
            RunEvent entry = NewEvent("health_penalty", penalty.TimeSeconds);
            entry.connectionId = penalty.ConnectionId;
            entry.targetNodeId = penalty.TargetNodeId;
            entry.reason = penalty.Reason;
            entry.healthPenaltyAmount = penalty.Amount;
            entry.healthAfter = resultingHealth;
        }

        public void RecordHackerOffensive(HackerOffensive offensive)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("hacker_offensive_selected", offensive.selectedAt);
            entry.hackerOffensive = offensive;
        }
        public void RecordHackerTarget(HackerTargetDecision decision)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent("hacker_target_decision", decision.time);
            entry.hackerTarget = decision;
            entry.connectionId = decision.connectionId;
            entry.targetNodeId = decision.finalTarget;
            entry.reason = decision.reason;
        }

        public void RecordWorkCredit(BusinessWorkCredit receipt)
        {
            if (!IsRecording) return;
            var entry = NewEvent("business_work_credit", receipt.TimeSeconds);
            entry.connectionId = receipt.ConnectionId;
            entry.operationIndex = -1; // Whole job, never an operation-credit key.
            entry.businessWork = receipt.Work; entry.creditedWork = receipt.CumulativeWork;
        }

        public void RecordShiftEnded(ShiftSnapshot state)
        {
            if (!IsRecording) return;
            var entry = NewEvent("shift_ended", state.timeSeconds);
            entry.shift = state; entry.reason = state.ending;
            log.run.finalShift = state;
        }

        public void RecordIntegrity(IntegrityEvent occurrence)
        {
            if (!IsRecording) return;
            RunEvent entry = NewEvent(occurrence.type, occurrence.time);
            entry.targetNodeId = occurrence.target;
            entry.source = occurrence.source;
            entry.reason = occurrence.cause;
            entry.integrity = occurrence;
        }

        public void CaptureDueSnapshot(float simulationTime)
        {
            if (!IsRecording || simulationTime + 0.00001f < nextSnapshotAt) return;
            CaptureSnapshot(simulationTime);
            float interval = Mathf.Max(0.1f, snapshotIntervalSeconds);
            do nextSnapshotAt += interval;
            while (nextSnapshotAt <= simulationTime + 0.00001f);
        }

        public int CaptureSnapshot(float simulationTime)
        {
            if (!IsRecording || host.RuntimeConnections == null) return -1;
            var snapshot = new NetworkSnapshot { timeSeconds = simulationTime,
                legitimateFailureTotal = host.LegitimateFailureCount, businessFailureTotalUnits = host.BusinessFailureUnits,
                nodes = new NodeSnapshot[host.Nodes.Length] };
            snapshot.shift = host.Shift;
            snapshot.cachePurposeId = host.CachePurposeId;
            snapshot.apiFavoredPurposeId = host.ApiFavoredPurposeId;
            snapshot.apiAllocationWeight = host.ApiAllocationWeight;
            snapshot.businessDemand = trafficDirector?.BusinessDemand;
            snapshot.integrity = host.Integrity?.Snapshot();
            var directives = host.GetComponent<HackerDirectives>();
            if (directives != null && directives.isActiveAndEnabled && host.IntegrityEnabled)
                snapshot.hackerDirective = directives.Snapshot;
            NetworkHealthSnapshot health = host.Health;
            if (health != null)
                snapshot.health = new HealthSnapshotRecord { value = health.Value,
                    netRate = health.NetRate, recoveryRate = health.RecoveryRate,
                    degradationRate = health.DegradationRate,
                    slowedCount = health.SlowedCount, overdueCount = health.OverdueCount,
                    failed = health.Failed };
            for (int i = 0; i < host.Nodes.Length; i++)
            {
                NodeResources node = host.Nodes[i];
                snapshot.nodes[i] = new NodeSnapshot { id = node.View.NodeId,
                    loadCapacity = node.LoadCapacity, baselineLoad = node.BaselineLoad,
                    infectionRequestedLoad = node.InfectionRequestedLoad,
                    infectionAllocatedLoad = node.InfectionAllocatedLoad,
                    defensiveRequestedLoad = node.DefensiveRequestedLoad,
                    defensiveAllocatedLoad = node.DefensiveAllocatedLoad,
                    connectionRequestedLoad = node.ConnectionRequestedLoad,
                    connectionAllocatedLoad = node.ConnectionAllocatedLoad,
                    requestedLoad = node.RequestedLoad, allocatedLoad = node.AllocatedLoad };
            }
            snapshot.infections = new InfectionSnapshot[host.Infections.Count];
            for (int i = 0; i < snapshot.infections.Length; i++)
            {
                NodeInfection infection = host.Infections[i];
                snapshot.infections[i] = new InfectionSnapshot
                {
                    targetNodeId = infection.Target.View.NodeId,
                    kind = infection.Payload.Kind.ToString(),
                    requestedLoad = infection.Payload.RequestedLoad,
                    cadenceSeconds = infection.Payload.CadenceSeconds,
                    nextSpawnAtSeconds = infection.NextSpawnAtSeconds,
                    appliedAtSeconds = infection.AppliedAtSeconds,
                    sourceConnectionId = infection.SourceConnectionId,
                    sourceOperationIndex = infection.SourceOperationIndex
                };
            }
            snapshot.conditions = new ConditionSnapshot[host.Conditions.Count];
            for (int i = 0; i < snapshot.conditions.Length; i++)
            {
                NodeCondition condition = host.Conditions[i];
                snapshot.conditions[i] = new ConditionSnapshot
                {
                    targetNodeId = condition.Target.View.NodeId,
                    kind = condition.Kind.ToString(),
                    appliedAtSeconds = condition.AppliedAtSeconds,
                    expiresAtSeconds = condition.ExpiresAtSeconds,
                    sourceConnectionId = condition.SourceConnectionId,
                    sourceWormBranchId = condition.SourceWormBranchId,
                    sourceOperationIndex = condition.SourceOperationIndex
                };
            }
            if (host.Payloads != null)
            {
                var moving = new List<PayloadSnapshot>();
                foreach (PayloadState payload in host.Payloads.Payloads)
                    if (payload.Phase != PayloadPhase.Resolved)
                        moving.Add(new PayloadSnapshot { id = payload.Id,
                            phase = payload.Phase.ToString(), hop = payload.Hop,
                            currentNode = payload.CurrentNode.NodeId,
                            nextNode = payload.NextNode.NodeId, progress = payload.Progress });
                snapshot.payloads = moving.ToArray();
                var armed = new List<InterceptionSnapshot>();
                foreach (InterceptionState interceptor in host.Payloads.Interceptors)
                    armed.Add(new InterceptionSnapshot { payloadId = interceptor.PayloadId,
                        allPayloads = interceptor.AllPayloads, caughtCount = interceptor.CaughtCount,
                        nodeId = interceptor.Node.View.NodeId,
                        activatedAtSeconds = interceptor.ActivatedAt,
                        expiresAtSeconds = interceptor.ExpiresAt,
                        cooldownUntilSeconds = interceptor.CooldownUntil,
                        succeeded = interceptor.Succeeded });
                snapshot.interceptors = armed.ToArray();
            }
            if (host.Worms != null)
            {
                var moving = new List<WormSnapshot>();
                foreach (WormOutbreak outbreak in host.Worms.Outbreaks)
                    foreach (WormBranch branch in outbreak.Branches)
                        if (branch.Phase != WormPhase.Resolved)
                            moving.Add(new WormSnapshot { outbreakId = outbreak.Id,
                                branchId = branch.Id, parentBranchId = branch.ParentId,
                                effect = outbreak.Effect.ToString(), phase = branch.Phase.ToString(),
                                currentNode = branch.CurrentNode?.NodeId,
                                nextNode = branch.NextNode?.NodeId, progress = branch.Progress });
                snapshot.worms = moving.ToArray();
                var isolated = new List<IsolationSnapshot>();
                foreach (IsolationState state in host.Worms.Isolations)
                    isolated.Add(new IsolationSnapshot { nodeId = state.Node.View.NodeId,
                        activatedAtSeconds = state.ActivatedAt,
                        expiresAtSeconds = state.ExpiresAt,
                        cooldownUntilSeconds = state.CooldownUntil });
                snapshot.isolations = isolated.ToArray();
            }
            var active = new List<ConnectionSnapshot>();
            foreach (LogicalConnectionState state in host.RuntimeConnections)
            {
                if (!state.IsPending && !state.IsLive) continue;
                if (state.IsActive || state.IsRerouting)
                {
                    snapshot.activeConnections++;
                    if (state.IsHostile) snapshot.establishedHostile++;
                    else snapshot.establishedBenign++;
                }
                else if (!state.IsHostile) snapshot.anticipatedBenign++;
                active.Add(new ConnectionSnapshot { id = state.ConnectionId, operationRouting = Routing(state), rerouting = Rerouting(state),
                    allocationWeight = state.AllocationWeight, allocationPolicyNodeId = state.AllocationPolicyNodeId,
                    businessWorkValue = state.BusinessWorkValue, importance = state.Importance.ToString(), businessFailureCost = state.BusinessFailureCost,
                    serviceDeadlineSeconds = state.ServiceDeadlineSeconds,
                    serviceRemainingSeconds = state.ServiceRemainingSeconds,
                    projectedServiceSeconds = float.IsPositiveInfinity(state.ProjectedServiceSeconds) ? -1f : state.ProjectedServiceSeconds,
                    serviceAtRisk = state.AtRisk,
                    lifecycle = state.Lifecycle.ToString(), isDemanding = state.IsDemanding, operationIndex = state.CurrentOperationIndex,
                    operationKind = state.CurrentOperation.ToString(), target = state.TargetNode.NodeId,
                    desiredLoad = state.DesiredLoad, baseLoad = state.BaseLoad,
                    naturalLoadDelta = state.NaturalLoadDelta,
                    allocatedLoad = state.AllocatedLoad,
                    completedWork = state.CompletedWork, totalWork = state.CurrentTotalWork,
                    baseWork = state.BaseWork,
                    effectiveWorkRateMultiplier = state.EffectiveWorkRateMultiplier,
                    actualWorkRate = state.ActualWorkRate,
                    loaderActivatedAtSeconds = state.LoaderActivatedAtSeconds,
                    loaderWithdrawAtSeconds = state.LoaderWithdrawAtSeconds,
                    performance = state.IsActive ? state.Performance.ToString() : null });
            }
            snapshot.connections = active.ToArray();
            log.snapshots.Add(snapshot);
            return log.snapshots.Count - 1;
        }

        private RunEvent NewEvent(string type, float time)
        {
            var entry = new RunEvent { sequence = log.events.Count + 1, timeSeconds = time, type = type };
            log.events.Add(entry);
            return entry;
        }

        private RunMetadata BuildMetadata(string runId, DateTime started, int seed)
        {
            var metadata = new RunMetadata { runId = runId,
                startedUtc = started.ToString("O", CultureInfo.InvariantCulture),
                unityVersion = Application.unityVersion,
                sceneName = SceneManager.GetActiveScene().name,
                mode = host.RunMode.ToString(), seed = seed,
                fixedStepSeconds = Time.fixedDeltaTime,
                serviceTimeoutsEnabled = host.ServiceTimeoutsEnabled,
                serviceTimeoutTolerance = host.ServiceTimeoutTolerance,
                defaultPhantomLoad = host.DefaultPhantomLoad,
                defaultSpawnerCadence = host.DefaultSpawnerCadence,
                defaultPayloadSpawnerCadence = host.DefaultPayloadSpawnerCadence,
                backdoorWorkMultiplier = host.BackdoorWorkMultiplier,
                connectionTravelSecondsPerLink = host.ConnectionTravelSecondsPerLink,
                scanDurationSeconds = host.ScanDurationSeconds,
                payloadInterceptWindowSeconds = host.Payloads != null ?
                    host.Payloads.InterceptWindowSeconds : 0f,
                payloadInterceptCooldownSeconds = host.Payloads != null ?
                    host.Payloads.InterceptCooldownSeconds : 0f,
                payloadInterceptRequestedLoad = host.Payloads != null ?
                    host.Payloads.InterceptRequestedLoad : 0f,
                naturalLoadNoiseEnabled = host.NaturalLoadNoiseEnabled,
                naturalLoadNoiseAmplitude = host.NaturalLoadNoiseAmplitude,
                naturalLoadNoiseMinPeriodSeconds = host.NaturalLoadNoiseMinPeriodSeconds,
                naturalLoadNoiseMaxPeriodSeconds = host.NaturalLoadNoiseMaxPeriodSeconds,
                nodes = new NodeConfiguration[host.Nodes.Length] };
            for (int i = 0; i < host.Nodes.Length; i++)
            {
                NodeResources node = host.Nodes[i];
                metadata.nodes[i] = new NodeConfiguration { id = node.View.NodeId,
                    loadCapacity = node.BaseLoadCapacity, baselineLoad = node.BaselineLoad };
            }
            if (trafficDirector == null) return metadata;
            IReadOnlyList<ConnectionTrafficProfile> configuredProfiles = trafficDirector.Profiles;
            var traffic = new TrafficConfiguration { autoGenerationEnabled = trafficDirector.AutoGenerationEnabled,
                ambientOriginId = trafficDirector.AmbientOriginId,
                openingGraceSeconds = trafficDirector.InitialGraceSeconds,
                hostileGenerationEnabled = trafficDirector.HostileGenerationEnabled,
                hostileMeanIntervalSeconds = trafficDirector.HostileMeanIntervalSeconds,
                ambientIdentityHopChance = trafficDirector.AmbientIdentityHopChance,
                ambientIdentityReactiveChance = trafficDirector.AmbientIdentityReactiveChance,
                legitimateArrivalPolicy = "IndependentBusinessDemand",
                legitimateMeanArrivalSeconds = trafficDirector.LegitimateMeanArrivalSeconds,
                deliveryChance = trafficDirector.DeliveryChance,
                benignOutlierChance = trafficDirector.BenignOutlierChance,
                benignWavingOutlierChance = trafficDirector.BenignWavingOutlierChance,
                secondAnomalyChance = trafficDirector.SecondAnomalyChance,
                subtleDeliveryChance = trafficDirector.SubtleDeliveryChance,
                normalWorkSpread = trafficDirector.NormalWorkSpread,
                loaderDelayedChance = trafficDirector.LoaderDelayedChance,
                loaderMinAttackCapacityFraction = trafficDirector.LoaderMinAttackCapacityFraction,
                loaderMaxAttackCapacityFraction = trafficDirector.LoaderMaxAttackCapacityFraction,
                loaderMinOnsetSeconds = trafficDirector.LoaderMinOnsetSeconds,
                loaderMaxOnsetSeconds = trafficDirector.LoaderMaxOnsetSeconds,
                loaderSpikeQuietSeconds = trafficDirector.LoaderSpikeQuietSeconds,
                loaderSpikeElevatedSeconds = trafficDirector.LoaderSpikeElevatedSeconds,
                loaderMinDurationSeconds = trafficDirector.LoaderMinDurationSeconds,
                loaderMaxDurationSeconds = trafficDirector.LoaderMaxDurationSeconds,
                infectorDelayedChance = trafficDirector.InfectorDelayedChance,
                infectorMinDeliverySeconds = trafficDirector.InfectorMinDeliverySeconds,
                infectorMinFinalEvidenceSeconds = trafficDirector.InfectorMinFinalEvidenceSeconds,
                infectorHighLoadWeight = trafficDirector.InfectorHighLoadWeight,
                infectorLowLoadWeight = trafficDirector.InfectorLowLoadWeight,
                infectorOperationWeight = trafficDirector.InfectorOperationWeight,
                infectorWorkLongWeight = trafficDirector.InfectorWorkLongWeight,
                infectorWavingWeight = trafficDirector.InfectorWavingWeight,
                phantomLoadWeight = trafficDirector.PhantomLoadWeight,
                blackoutWeight = trafficDirector.BlackoutWeight,
                spawnerWeight = trafficDirector.SpawnerWeight,
                payloadSpawnerWeight = trafficDirector.PayloadSpawnerWeight,
                backdoorWeight = trafficDirector.BackdoorWeight,
                profiles = new ProfileConfiguration[configuredProfiles != null ? configuredProfiles.Count : 0] };
            HostileActivityDirector activities = trafficDirector.GetComponent<HostileActivityDirector>();
            if (activities != null)
            {
                traffic.ordinaryActivityWeight = activities.OrdinaryWeight;
                traffic.reconnaissanceActivityWeight = activities.ReconnaissanceWeight;
                traffic.payloadActivityWeight = activities.PayloadWeight;
                traffic.wormActivityWeight = activities.WormWeight;
                traffic.payloadLauncherActivityWeight = activities.PayloadLauncherWeight;
                traffic.variablePayloadChance = activities.VariablePayloadChance;
                traffic.scanJammedWormChance = activities.ScanJammedWormChance;
                traffic.backdoorWormChance = activities.BackdoorWormChance;
                traffic.reconnaissanceFollowupChance = activities.FollowupChance;
                traffic.reconnaissanceFollowupDelaySeconds = activities.FollowupDelaySeconds;
                traffic.portScanLoad = activities.PortScanLoad;
                traffic.portScanWork = activities.PortScanWork;
                traffic.portScannedSeconds = activities.PortScannedSeconds;
            }
            IReadOnlyList<AmbientOriginWeight> origins = trafficDirector.EffectiveAmbientOrigins;
            traffic.ambientOrigins = new AmbientOriginRecord[origins.Count];
            for (int i = 0; i < origins.Count; i++)
                traffic.ambientOrigins[i] = new AmbientOriginRecord
                {
                    nodeId = origins[i].nodeId, weight = origins[i].weight
                };
            for (int i = 0; i < traffic.profiles.Length; i++)
            {
                ConnectionTrafficProfile source = configuredProfiles[i];
                var profile = new ProfileConfiguration { id = source.id,
                    isHostile = source.isHostile,
                    purposeTemplate = source.purposeTemplate,
                    claimedPurpose = source.claimedPurpose,
                    ambientWeight = trafficDirector.EffectiveAmbientWeight(source.id),
                    eligibleTargetIds = (string[])trafficDirector.EffectiveTargetIds(source).Clone(),
                    authoredEligibleTargetIds = (string[])source.eligibleTargetIds.Clone(),
                    connectionBehaviors = Behaviors(source.connectionBehaviors),
                    operations = new OperationRange[source.operations.Length] };
                for (int j = 0; j < profile.operations.Length; j++)
                {
                    ConnectionOperationProfile operation = source.operations[j];
                    profile.operations[j] = new OperationRange { kind = operation.operation.ToString(),
                        completionEffect = operation.completionEffect.ToString(),
                        launchDestinationNodeId = operation.launchSpec?.DestinationNodeId,
                        launchMotionProfile = operation.launchSpec?.MotionProfile.ToString(),
                        activityDescription = operation.activityDescription,
                        behaviors = Behaviors(operation.behaviors),
                        minimumLoad = operation.minimumLoad, maximumLoad = operation.maximumLoad,
                        minimumDurationSeconds = operation.minimumDuration,
                        maximumDurationSeconds = operation.maximumDuration,
                        meanWork = operation.meanWork };
                }
                traffic.profiles[i] = profile;
            }
            metadata.traffic = traffic;
            return metadata;
        }

        private static ConnectionDefinitionRecord Definition(LogicalConnectionDefinition definition)
        {
            var result = new ConnectionDefinitionRecord { profileId = definition.ProfileId,
                businessWorkValue = definition.BusinessWorkValue ?? 0,
                importance = definition.Importance.ToString(), importanceSelectionRoll = definition.ImportanceSelectionRoll,
                importanceSelectionChance = definition.ImportanceSelectionChance,
                isHostile = definition.IsHostile,
                claimedPurpose = definition.ClaimedPurpose,
                route = new string[definition.Route.Length],
                connectionBehaviors = Behaviors(definition.ConnectionBehaviors),
                loaderAttack = definition.LoaderAttack?.Copy(),
                naturalLoadNoise = definition.NaturalLoadNoise,
                naturalLoadSeed = definition.NaturalLoadSeed,
                identityHopSeconds = definition.IdentityHopSeconds,
                identitySeed = definition.IdentitySeed,
                identityMode = definition.IdentityMode.ToString(),
                operations = new OperationRecord[definition.OperationCount] };
            for (int i = 0; i < result.route.Length; i++)
                result.route[i] = definition.Route[i].Node.NodeId;
            result.origin = result.route[0];
            result.target = result.route[result.route.Length - 1];
            for (int i = 0; i < result.operations.Length; i++)
            {
                if (!definition.BusinessWorkValue.HasValue) result.businessWorkValue += definition.WorkAt(i);
                float load = definition.LoadAt(i);
                result.operations[i] = new OperationRecord { intendedDestinationNodeId = definition.DestinationAt(i)?.NodeId, kind = definition.OperationAt(i).ToString(),
                    completionEffect = definition.EffectAt(i).ToString(),
                    launchDestinationNodeId = definition.LaunchAt(i)?.DestinationNodeId,
                    launchMotionProfile = definition.LaunchAt(i)?.MotionProfile.ToString(),
                    infectionKind = definition.PayloadAt(i)?.Kind.ToString(),
                    infectionLoad = definition.PayloadAt(i)?.RequestedLoad ?? 0f,
                    infectionCadence = definition.PayloadAt(i)?.CadenceSeconds ?? 0f,
                    conditionKind = definition.ConditionAt(i)?.Kind.ToString(),
                    conditionDurationSeconds = definition.ConditionAt(i)?.DurationSeconds ?? 0f,
                    activityDescription = definition.ActivityAt(i), desiredLoad = load,
                    plannedLogs = PlannedLogs(definition.PlannedLogsAt(i)),
                    behaviors = Behaviors(definition.BehaviorsAt(i)),
                    totalWork = definition.WorkAt(i),
                    nominalDurationSeconds = load > 0f ? definition.WorkAt(i) / load : 0f };
            }
            return result;
        }

        private static PlannedLogRecord[] PlannedLogs(PlannedOperationLog[] source)
        {
            var result = new PlannedLogRecord[source.Length];
            for (int i = 0; i < source.Length; i++)
                result[i] = source[i] == null ? null : new PlannedLogRecord
                {
                    authoredIndex = i, workFraction = source[i].WorkFraction,
                    activity = source[i].Activity, result = source[i].Result
                };
            return result;
        }

        private static BehaviorRecord[] Behaviors(TimedModifierBehaviorDefinition[] source)
        {
            if (source == null) return Array.Empty<BehaviorRecord>();
            var result = new BehaviorRecord[source.Length];
            for (int i = 0; i < source.Length; i++)
                result[i] = new BehaviorRecord { id = source[i].Id,
                    kind = source[i].Kind.ToString(),
                    startAfterSeconds = source[i].StartAfterSeconds,
                    stopAfterSeconds = source[i].StopAfterSeconds,
                    normalIntervalSeconds = source[i].NormalIntervalSeconds,
                    elevatedIntervalSeconds = source[i].ElevatedIntervalSeconds,
                    spikeInitialDelaySeconds = source[i].SpikeInitialDelaySeconds,
                    minimumLoadOffset = source[i].MinimumLoadOffset,
                    maximumLoadOffset = source[i].MaximumLoadOffset,
                    wavePeriodSeconds = source[i].WavePeriodSeconds,
                    workDelta = source[i].WorkDelta, loadDelta = source[i].LoadDelta,
                    workRateMultiplier = source[i].WorkRateMultiplier };
            return result;
        }

        private static string OperationKey(string id, int index) => id + ":" + index;
    }
}
