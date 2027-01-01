using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

namespace Uptime.Connections
{
    public enum ConnectionRunMode { AuthoredWitness, Generated }

    // The only clock and owner of resource state for the Connections game.
    [ExecuteAlways]
    public sealed partial class SimulationHost : MonoBehaviour
    {
        [SerializeField] private NodeResources[] nodes;
        [SerializeField] private PhysicalLinkReference[] physicalLinks;
        [SerializeField] private LogicalConnectionDefinition[] connections;
        [SerializeField] private TMP_Text connectionDebugReadout;
        [SerializeField] private LogicalPathPresenter pathPresenter;
        [SerializeField] private ConnectionRunMode runMode;
        [SerializeField] private ConnectionTrafficDirector trafficDirector;
        [SerializeField] private ConnectionsRunRecorder recorder;
        [SerializeField] private PayloadDirector payloadDirector;
        [SerializeField] private WormDirector wormDirector;
        [SerializeField] private NetworkHealthTuning healthTuning = new NetworkHealthTuning();
        [SerializeField, Min(0.01f)] private float defaultPhantomLoad = 8f;
        [SerializeField, Min(0.01f)] private float defaultSpawnerCadence = 20f;
        [SerializeField, Min(0.01f)] private float defaultPayloadSpawnerCadence = 20f;
        [SerializeField, Min(1f)] private float backdoorWorkMultiplier = 2f;
        [SerializeField, Min(0.01f)] private float connectionTravelSecondsPerLink = 0.6f;
        [SerializeField] private bool naturalLoadNoiseEnabled = true;
        [SerializeField, Range(0f, 0.2f)] private float naturalLoadNoiseAmplitude = 0.1f;
        [SerializeField, Min(0.1f)] private float naturalLoadNoiseMinPeriodSeconds = 3f;
        [SerializeField, Min(0.1f)] private float naturalLoadNoiseMaxPeriodSeconds = 6f;
        [SerializeField, Min(0.1f)] private float scanDurationSeconds = 8f;
        [Header("Probe")]
        [SerializeField, Min(0.1f)] private float probeActiveSeconds = 10f;
        [SerializeField, Min(0.1f)] private float probeCooldownSeconds = 35f;
        [Header("Overclock")]
        [SerializeField, Min(0.1f)] private float overclockActiveSeconds = 15f;
        [SerializeField, Min(0.1f)] private float overclockCooldownSeconds = 60f;

        private CompanyOperationsDirector companyOperations;
        private LogicalConnectionState[] runtimeConnections;
        private readonly Dictionary<string, LogicalConnectionState> history =
            new Dictionary<string, LogicalConnectionState>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> usedIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly List<ConnectionEffectOccurrence> occurrences =
            new List<ConnectionEffectOccurrence>();
        private readonly List<NodeInfection> infections = new List<NodeInfection>();
        private readonly List<NodeCondition> conditions = new List<NodeCondition>();
        private System.Random payloadSpawnerRandom;
        private float simulationTimeSeconds;
        private int simulationGeneration;
        private NetworkHealth health;
        private CleanSession activeClean;
        private int nextCleanSessionId;
        private NodeScanSession activeScan;
        private int nextScanId;
        private PhysicalLinkReference probedLink;
        private float probeExpiresAtSeconds;
        private float probeReadyAtSeconds;
        private NodeResources overclockedNode;
        private float overclockExpiresAtSeconds;
        private float overclockReadyAtSeconds;
        private ConnectionsDuelDirector duelDirector;

        public NodeResources[] Nodes => nodes;
        public PhysicalLinkReference[] PhysicalLinks => physicalLinks;
        public LogicalConnectionDefinition[] Definitions => connections;
        public IReadOnlyList<LogicalConnectionState> RuntimeConnections => runtimeConnections;
        public float SimulationTimeSeconds => simulationTimeSeconds;
        public int SimulationGeneration => simulationGeneration;
        public NetworkHealthSnapshot Health => health?.Snapshot;
        public ConnectionRunMode RunMode => runMode;
        public ConnectionsRunRecorder Recorder => recorder;
        public PayloadDirector Payloads => payloadDirector;
        public WormDirector Worms => wormDirector;
        public IReadOnlyList<ConnectionEffectOccurrence> Occurrences => occurrences;
        public IReadOnlyList<NodeInfection> Infections => infections;
        public IReadOnlyList<NodeCondition> Conditions => conditions.AsReadOnly();
        public NodeCondition ConditionFor(NodeView view, ConditionKind kind)
        {
            foreach (NodeCondition condition in conditions)
                if (condition.Target.View == view && condition.Kind == kind) return condition;
            return null;
        }
        public CleanSession ActiveClean => activeClean;
        public NodeScanSession ActiveScan => activeScan;
        public float ScanDurationSeconds => scanDurationSeconds;
        public PhysicalLinkReference ProbedLink => probedLink;
        public float ProbeActiveSeconds => probeActiveSeconds;
        public float ProbeCooldownSeconds => probeCooldownSeconds;
        public float ProbeActiveRemaining => probedLink != null ?
            Mathf.Max(0f, probeExpiresAtSeconds - simulationTimeSeconds) : 0f;
        public float ProbeCooldownRemaining => Mathf.Max(0f, probeReadyAtSeconds - simulationTimeSeconds);
        public NodeResources OverclockedNode => overclockedNode;
        public float OverclockActiveRemaining => overclockedNode != null ?
            Mathf.Max(0f, overclockExpiresAtSeconds - simulationTimeSeconds) : 0f;
        public float OverclockCooldownRemaining =>
            Mathf.Max(0f, overclockReadyAtSeconds - simulationTimeSeconds);
        public float OverclockActiveSeconds => overclockActiveSeconds;
        public float OverclockCooldownSeconds => overclockCooldownSeconds;
        public float DefaultPhantomLoad => defaultPhantomLoad;
        public float DefaultSpawnerCadence => defaultSpawnerCadence;
        public float DefaultPayloadSpawnerCadence => defaultPayloadSpawnerCadence;
        public float BackdoorWorkMultiplier => backdoorWorkMultiplier;
        public float ConnectionTravelSecondsPerLink => connectionTravelSecondsPerLink;
        public bool NaturalLoadNoiseEnabled => naturalLoadNoiseEnabled;
        public float NaturalLoadNoiseAmplitude => naturalLoadNoiseAmplitude;
        public float NaturalLoadNoiseMinPeriodSeconds => naturalLoadNoiseMinPeriodSeconds;
        public float NaturalLoadNoiseMaxPeriodSeconds => naturalLoadNoiseMaxPeriodSeconds;
        public ConnectionIdentityPalette PresentationPalette => pathPresenter != null ?
            pathPresenter.IdentityPalette : null;
        public event Action<LogicalConnectionState, ConnectionResolution> ConnectionResolved;
        public event Action<LogicalConnectionState> ConnectionRegistered;
        public event Action<ConnectionEffectOccurrence> EffectOccurred;
        public event Action<NodeScanSession> ScanCompleted;
        public event Action<CleanSession, int> CleanSucceeded;
        public event Action<NodeInfection> BlackoutApplied;
        // Raised once for each successful application or refresh, not each render frame.
        public event Action<NodeCondition> ConditionApplied;
        public event Action SimulationReset;
        public event Action<string> ProbeExpired;
        public bool HasEverUsedId(string id) => usedIds.Contains(id) ||
            payloadDirector != null && payloadDirector.HasEverUsedId(id) ||
            wormDirector != null && wormDirector.HasEverUsedId(id);
        public bool IsTrafficIdReserved(string id) => trafficDirector != null &&
            trafficDirector.IsIdReserved(id);
        public bool IsLiveAlias(string id)
        {
            if (string.IsNullOrEmpty(id) || runtimeConnections == null) return false;
            foreach (LogicalConnectionState state in runtimeConnections)
                if (state.IsLive && state.Identity.IsDisguised &&
                    string.Equals(state.Identity.AliasIdentity, id,
                        StringComparison.OrdinalIgnoreCase) &&
                    !string.Equals(state.ConnectionId, id, StringComparison.OrdinalIgnoreCase))
                    return true;
            return false;
        }
        public LogicalConnectionState FindConnection(string id) =>
            id != null && history.TryGetValue(id, out LogicalConnectionState state) ? state : null;

        // Called only after canonical command resolution has failed. An alias is never a target.
        public void NotifyFailedIdentityAddress(string attemptedId, string command,
            int actionSequence = 0)
        {
            if (RunEnded) return;
            if (runtimeConnections == null || string.IsNullOrEmpty(attemptedId)) return;
            foreach (LogicalConnectionState state in runtimeConnections)
            {
                if (!state.IsLive ||
                    state.Identity.Mode != ConnectionIdentityMode.ReactiveMisdirection) continue;
                string previous = state.Identity.AliasIdentity;
                if (!state.Identity.ReactToFailedAddress(attemptedId,
                    candidate => AliasAvailable(state, candidate))) continue;
                recorder?.RecordReactiveIdentityChange(state, previous, attemptedId,
                    command, simulationTimeSeconds, actionSequence);
                RefreshDisplays();
                return;
            }
        }

        // Awake-time configuration for the separate generated-topology stress scene.
        public void ConfigureStressTopology(NodeResources[] generatedNodes,
            PhysicalLinkReference[] generatedLinks)
        {
            if (runtimeConnections != null)
                throw new InvalidOperationException("Configure stress topology before the simulation starts.");
            nodes = generatedNodes ?? throw new ArgumentNullException(nameof(generatedNodes));
            physicalLinks = generatedLinks ?? throw new ArgumentNullException(nameof(generatedLinks));
            runMode = ConnectionRunMode.Generated;
        }

        public void ConfigureSnapshotTopology(NodeResources[] snapshotNodes,
            PhysicalLinkReference[] snapshotLinks, NodeView api, NodeView cache,
            string[] criticalIds)
        {
            ConfigureStressTopology(snapshotNodes, snapshotLinks);
            apiConfigurationNode = api;
            cacheConfigurationNode = cache;
            if (integrityTuning != null) integrityTuning.criticalNodeIds = criticalIds;
        }

        public void SetRunMode(ConnectionRunMode mode)
        {
            runMode = mode;
            ResetSimulation();
        }

        private void OnEnable() => RefreshDisplays();

        private void Start()
        {
            if (Application.isPlaying)
            {
                if (GetComponent<RunDirector>()?.RunEnabled == true) return;
                trafficDirector?.BeginPlaySession();
                ResetSimulation();
            }
        }

        private void FixedUpdate()
        {
            if (Application.isPlaying && (duelDirector == null || !duelDirector.PausesSimulation) &&
                (GetComponent<RunDirector>()?.IsActiveShift != false))
                StepSimulation(Time.fixedDeltaTime);
        }

        private void OnDisable()
        {
            ClearProbe();
            ClearOverclock();
            activeClean = null;
            activeScan?.Reset(simulationTimeSeconds);
            activeScan = null;
            ClearAllocatedUsage();
            infections.Clear();
            payloadDirector?.ResetDirector(trafficDirector != null ? trafficDirector.Seed : 1701);
            wormDirector?.ResetDirector(trafficDirector != null ? trafficDirector.Seed : 1701);
            RefreshDisplays();
            runtimeConnections = null;
        }

        private void OnValidate()
        {
            if (float.IsNaN(defaultPhantomLoad) || float.IsInfinity(defaultPhantomLoad) ||
                defaultPhantomLoad <= 0f) defaultPhantomLoad = 8f;
            if (float.IsNaN(defaultSpawnerCadence) || float.IsInfinity(defaultSpawnerCadence) ||
                defaultSpawnerCadence <= 0f) defaultSpawnerCadence = 20f;
            if (float.IsNaN(defaultPayloadSpawnerCadence) ||
                float.IsInfinity(defaultPayloadSpawnerCadence) ||
                defaultPayloadSpawnerCadence <= 0f) defaultPayloadSpawnerCadence = 20f;
            if (float.IsNaN(backdoorWorkMultiplier) || float.IsInfinity(backdoorWorkMultiplier) ||
                backdoorWorkMultiplier < 1f) backdoorWorkMultiplier = 2f;
            if (float.IsNaN(connectionTravelSecondsPerLink) ||
                float.IsInfinity(connectionTravelSecondsPerLink) ||
                connectionTravelSecondsPerLink <= 0f) connectionTravelSecondsPerLink = 0.6f;
            if (float.IsNaN(naturalLoadNoiseAmplitude) || float.IsInfinity(naturalLoadNoiseAmplitude))
                naturalLoadNoiseAmplitude = 0.1f;
            naturalLoadNoiseAmplitude = Mathf.Clamp(naturalLoadNoiseAmplitude, 0f, 0.2f);
            if (float.IsNaN(naturalLoadNoiseMinPeriodSeconds) ||
                float.IsInfinity(naturalLoadNoiseMinPeriodSeconds) ||
                naturalLoadNoiseMinPeriodSeconds <= 0f) naturalLoadNoiseMinPeriodSeconds = 3f;
            if (float.IsNaN(naturalLoadNoiseMaxPeriodSeconds) ||
                float.IsInfinity(naturalLoadNoiseMaxPeriodSeconds) ||
                naturalLoadNoiseMaxPeriodSeconds < naturalLoadNoiseMinPeriodSeconds)
                naturalLoadNoiseMaxPeriodSeconds = naturalLoadNoiseMinPeriodSeconds;
            if (float.IsNaN(scanDurationSeconds) || float.IsInfinity(scanDurationSeconds) ||
                scanDurationSeconds <= 0f) scanDurationSeconds = 8f;
            if (float.IsNaN(probeActiveSeconds) || float.IsInfinity(probeActiveSeconds) ||
                probeActiveSeconds <= 0f) probeActiveSeconds = 10f;
            if (float.IsNaN(probeCooldownSeconds) || float.IsInfinity(probeCooldownSeconds) ||
                probeCooldownSeconds <= 0f) probeCooldownSeconds = 35f;
            if (nodes != null)
            {
                foreach (NodeResources node in nodes)
                    node?.ClampToCapacity();
            }

            if (connections != null)
            {
                foreach (LogicalConnectionDefinition connection in connections)
                    connection?.ClampNonnegative();
            }
        }

        private void Update() => RefreshDisplays();

        // Explicit step seam for deterministic Editor witnesses. Play mode calls it only from FixedUpdate.
        public void StepSimulation(float deltaSeconds)
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.Simulation);
            if (GetComponent<RunDirector>()?.IsActiveShift == false) return;
            if (RunEnded) return;
            if (deltaSeconds <= 0f || float.IsNaN(deltaSeconds) || float.IsInfinity(deltaSeconds))
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            // A Payload launch or Payload Spawner installation must take effect at
            // its fixed-step completion, even in a coarse witness interval.
            float fixedStep = Mathf.Max(.000001f, Time.fixedDeltaTime);
            if (deltaSeconds > fixedStep + .000001f && (shiftEnabled || IntegrityEnabled || HasPendingPayloadSource() || companyOperations != null && companyOperations.RequiresFixedSteps))
            {
                float remainingLaunch = deltaSeconds;
                while (remainingLaunch > .000001f && !RunEnded)
                {
                    float piece = Mathf.Min(fixedStep, remainingLaunch);
                    StepSimulation(piece);
                    remainingLaunch -= piece;
                }
                return;
            }
            // Ambient opportunities are scheduled on the simulation clock. A coarse
            // witness step must visit that clock, so new Payloads and Worms move from
            // their actual opportunity time rather than all appearing at the end.
            if (deltaSeconds > 1f && runMode == ConnectionRunMode.Generated &&
                trafficDirector != null && trafficDirector.AutoGenerationEnabled &&
                trafficDirector.HostileGenerationEnabled)
            {
                float remainingCoarse = deltaSeconds;
                while (remainingCoarse > 0.000001f && !RunEnded)
                {
                    float piece = Mathf.Min(1f, remainingCoarse);
                    StepSimulation(piece);
                    remainingCoarse -= piece;
                }
                return;
            }
            if (runtimeConnections == null)
                ResetSimulation();
            if (duelDirector == null) duelDirector = GetComponent<ConnectionsDuelDirector>();

            steppingIntegrity = true;
            if (companyOperations != null) companyOperations.Tick();
            if (RunEnded) { steppingIntegrity = false; return; }
            trafficDirector?.Tick(simulationTimeSeconds, runMode == ConnectionRunMode.Generated);
            HostileActivityDirector attackEvents = GetComponent<HostileActivityDirector>();
            float remaining = deltaSeconds;
            var completedThisStep = new HashSet<LogicalConnectionState>();
            while (remaining > 0.000001f)
            {
                UpdateAuthCapability();
                UpdateJobs();
                BeginDueConnections();
                WithdrawDueLoaders();
                ResolveDueTimeouts();
                SettleTerminalBoundary();
                if (RunEnded) { steppingIntegrity = false; RefreshDisplays(); return; }
                // Resolve before choosing the next boundary so even coarse steps charge only new links.
                foreach (var connection in runtimeConnections)
                    if (!connection.IsSuspended && connection.IsTransitioning && !completedThisStep.Contains(connection))
                    {
                        CommitOperationRoute(connection);
                        if (connection.IsTransitioning)
                        { StartOperation(connection); recorder?.RecordOperationStarted(connection, simulationTimeSeconds); }
                    }
                float segment = Mathf.Min(remaining, NextTaskBoundary());
                foreach (LogicalConnectionState connection in runtimeConnections)
                {
                    if (connection.IsLive && connection.Identity.IsHopping && connection.Identity.Started)
                        segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                            (float)(connection.Identity.NextHopAtSeconds - simulationTimeSeconds)));
                    if (connection.IsLive && connection.HasEstablished && connection.Definition.LoaderAttack != null)
                    {
                        // A coarse witness step must still observe timed attack activation
                        // and withdrawal rather than run through the entire attack at once.
                        segment = Mathf.Min(segment, 1f);
                        if (connection.LoaderWithdrawAtSeconds >= 0f)
                            segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                                connection.LoaderWithdrawAtSeconds - simulationTimeSeconds));
                    }
                    if (serviceTimeoutsEnabled && connection.HasEstablished && !connection.IsComplete && !connection.IsHostile &&
                        connection.HasServiceTarget)
                        segment = Mathf.Min(segment, Mathf.Max(.000001f,
                            connection.ServiceDeadlineSeconds - simulationTimeSeconds));
                    if (connection.IsTraversing)
                        segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                            connection.TravelSecondsPerLink - connection.LinkTravelElapsedSeconds));
                    if (connection.IsPending)
                        segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                            connection.Definition.StartDelaySeconds - simulationTimeSeconds));
                }
                if (activeScan != null)
                    segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                        activeScan.ScheduledCompletionAtSeconds - simulationTimeSeconds));
                if (probedLink != null)
                    segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                        probeExpiresAtSeconds - simulationTimeSeconds));
                if (overclockedNode != null)
                    segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                        overclockExpiresAtSeconds - simulationTimeSeconds));
                foreach (NodeCondition condition in conditions)
                    segment = Mathf.Min(segment, Mathf.Max(0.000001f,
                        condition.ExpiresAtSeconds - simulationTimeSeconds));
                if (duelDirector != null)
                    segment = Mathf.Min(segment, duelDirector.TimeToBoundary(simulationTimeSeconds));
                if (payloadDirector != null)
                    segment = Mathf.Min(segment,
                        payloadDirector.TimeToNextBoundary(simulationTimeSeconds));
                if (wormDirector != null)
                    segment = Mathf.Min(segment,
                        wormDirector.TimeToNextBoundary(simulationTimeSeconds));
                if (attackEvents != null)
                    segment = Mathf.Min(segment,
                        attackEvents.TimeToNextAttackBoundary(simulationTimeSeconds));
                segment = Mathf.Min(segment, TimeToNextPayloadSpawnerBoundary());
                // Late in a shift, near-due boundaries can fall below the clock's
                // useful float precision. Bound those segments to 1 ms so both
                // the clock and remaining interval keep advancing.
                if (simulationTimeSeconds >= 100f && segment < 0.001f)
                    segment = Mathf.Min(remaining, 0.001f);
                int payloadsBeforeSegment = payloadDirector?.Payloads.Count ?? 0;
                StepSegment(segment, completedThisStep);
                ResolveDueTimeouts();
                AdvanceRouteTraversal(segment);
                payloadDirector?.Advance(segment, simulationTimeSeconds, payloadsBeforeSegment);
                wormDirector?.Advance(segment, simulationTimeSeconds);
                if (attackEvents != null &&
                    (attackEvents.CoordinatedEventsEnabled ||
                     attackEvents.ActiveAttackEventCount > 0))
                    attackEvents.Tick(simulationTimeSeconds);
                CompleteDueScan();
                StepPayloadSpawners();
                if (probedLink != null && simulationTimeSeconds + 0.00001f >= probeExpiresAtSeconds)
                    ExpireProbe();
                if (overclockedNode != null && simulationTimeSeconds + 0.00001f >=
                    overclockExpiresAtSeconds)
                    ExpireOverclock();
                AdvanceIdentities();
                ExpireConditions();
                duelDirector?.Advance(simulationTimeSeconds);
                SettleTerminalBoundary();
                if (RunEnded) { steppingIntegrity = false; RefreshDisplays(); return; }
                remaining -= segment;
            }
            WithdrawDueLoaders();
            BeginDueConnections();
            StepSpawners();
            steppingIntegrity = false;
            SettleTerminalBoundary();
            RefreshServiceDanger();
            recorder?.CaptureDueSnapshot(simulationTimeSeconds);
            RefreshDisplays();
        }

        private void BeginDueConnections()
        {
            foreach (LogicalConnectionState connection in runtimeConnections)
                if (connection.IsPending && simulationTimeSeconds + 0.00001f >=
                    connection.Definition.StartDelaySeconds)
                {
                    CommitOperationRoute(connection);
                    connection.Lifecycle = Lifecycle.Connecting;
                    StartIdentity(connection);
                    if (AccountPermitted(connection.UserId) && Account(connection.UserId) is UserAccount account) account.LastActivity = simulationTimeSeconds;
                    if (!AccountPermitted(connection.UserId)) RefuseAccount(connection);
                    else if (IsNodeOffline(connection.Route[0].Node))
                        CancelConnection(connection, connection.Route[0].Node.NodeId,
                            UnavailabilityCause(connection.Route[0].Node));
                }
        }

        private void StepSegment(float deltaSeconds,
            HashSet<LogicalConnectionState> completedThisStep)
        {
            foreach (LogicalConnectionState connection in runtimeConnections)
            {
                if (connection.IsActive && !completedThisStep.Contains(connection))
                {
                    UpdateNaturalLoad(connection);
                    connection.Behaviors.Advance(deltaSeconds, simulationTimeSeconds);
                }
            }
            foreach (var connection in runtimeConnections)
                if (connection.IsRerouting)
                {
                    if (connection.CurrentOperationStarted)
                    {
                        UpdateNaturalLoad(connection);
                        connection.Behaviors.Advance(deltaSeconds, simulationTimeSeconds);
                    }
                    else connection.Behaviors.AdvanceConnection(deltaSeconds, simulationTimeSeconds);
                }
            RefreshBackdoorRates();
            RefreshApiAllocationWeights();
            RefreshDatabaseAccess();
            List<ResourceAllocator.OperationCompletion> completed =
                ResourceAllocator.Step(nodes, runtimeConnections, infections, deltaSeconds,
                    allocated => health.Step(allocated, simulationTimeSeconds, deltaSeconds),
                    connection => !completedThisStep.Contains(connection),
                    payloadDirector != null ? payloadDirector.DemandAt : null,
                    simulationTimeSeconds + deltaSeconds,
                    emitted => recorder?.RecordConnectionLog(emitted),
                    integrity == null ? null : () => integrity.AdvanceOverload(deltaSeconds,
                        simulationTimeSeconds + deltaSeconds),
                    ApplyDatabaseWork, c => ApplyDatabaseCompletion(c, simulationTimeSeconds + deltaSeconds));
            simulationTimeSeconds += deltaSeconds;
            StepVacuums(deltaSeconds);
            GetComponent<RunDirector>()?.ObserveStep();
            var newlyBlackout = new List<NodeResources>();
            foreach (ResourceAllocator.OperationCompletion completion in completed)
            {
                JobsCompleted(completion.State, completion.Index);
                if (completion.State.Definition.AuthDisruption && completion.Index == completion.State.OperationCount - 1)
                {
                    if(UserIdentity.IsType(completion.State.TargetNode,"AUTH")) ApplyCondition(completion.State.TargetResources,new ConditionPayload(ConditionKind.Disrupted,authDisruptionSeconds),completion.State.ConnectionId,completion.Index);
                    else recorder?.RecordAccount("auth_disruption_prevented",completion.State.UserId,simulationTimeSeconds,"actual_auth_required");
                }
                recorder?.RecordOperationCompleted(completion.State, completion.Index,
                    completion.CompletedWork, completion.RequiredWork,
                    completion.DesiredLoad, simulationTimeSeconds);
                ConnectionEffectOccurrence occurrence = completion.State.OnWorkCompleted(
                    completion.Index, simulationTimeSeconds);
                if (occurrence != null)
                {
                    occurrences.Add(occurrence);
                    recorder?.RecordEffect(occurrence);
                    if (occurrence.Type == CompletionEffect.InfectionDelivery)
                    {
                        NodeResources target = FindNodeResources(occurrence.TargetNodeId);
                        bool applied = ApplyInfection(target,
                            occurrence.Payload, occurrence.ConnectionId,
                            occurrence.OperationIndex, tableId: completion.State.Routing?.DatabaseAccess?.Table.Id);
                        occurrence.InfectionApplied = applied;
                        if (applied && occurrence.Payload.Kind == InfectionKind.Blackout)
                            newlyBlackout.Add(target);
                    }
                    else if (occurrence.Type == CompletionEffect.ConditionApplication)
                    {
                        var actual=FindNodeResources(occurrence.TargetNodeId);
                        if(occurrence.ConditionPayload.Kind!=ConditionKind.Disrupted || UserIdentity.IsType(actual.View,"AUTH"))
                            ApplyCondition(actual,occurrence.ConditionPayload,occurrence.ConnectionId,occurrence.OperationIndex);
                        else recorder?.RecordAccount("auth_disruption_prevented",completion.State.UserId,simulationTimeSeconds,"actual_auth_required");
                    }
                    else if (occurrence.Type == CompletionEffect.PayloadLaunch)
                    {
                        PayloadState launched = payloadDirector.Spawn(
                            occurrence.LaunchSpec.DestinationNodeId,
                            occurrence.LaunchSpec.MotionProfile, occurrence.TargetNodeId);
                        occurrence.LaunchedPayloadId = launched.Id;
                        recorder?.RecordPayloadLaunch(occurrence, launched);
                    }
                    EffectOccurred?.Invoke(occurrence);
                }
                completion.State.Behaviors.EndOperation(simulationTimeSeconds);
                completion.State.NaturalLoadDelta = 0f;
                if (completion.State.IsTransitioning)
                    completedThisStep.Add(completion.State);
                if (completion.State.IsComplete)
                {
                    completion.State.TerminationPhase = Lifecycle.Active;
                    completion.State.Behaviors.EndConnection(simulationTimeSeconds);
                    Resolve(completion.State, ConnectionResolution.Completed);
                }
            }
            foreach (NodeResources offline in newlyBlackout)
                InterruptRoutesThrough(offline);
            if (runMode == ConnectionRunMode.Generated)
            {
                var remaining = new List<LogicalConnectionState>(runtimeConnections.Length);
                foreach (LogicalConnectionState state in runtimeConnections)
                {
                    if (state.IsComplete)
                    {
                        pathPresenter?.Retire(state);
                    }
                    else remaining.Add(state);
                }
                runtimeConnections = remaining.ToArray();
            }
            RefreshServiceDanger();
        }

        private bool HasPendingPayloadSource()
        {
            if (trafficDirector != null && trafficDirector.HasQueuedPayloadSource) return true;
            if (runtimeConnections == null) return false;
            foreach (LogicalConnectionState state in runtimeConnections)
                if (!state.IsComplete)
                    for (int i = 0; i < state.Definition.OperationCount; i++)
                        if (state.Definition.EffectAt(i) == CompletionEffect.PayloadLaunch ||
                            state.Definition.EffectAt(i) == CompletionEffect.InfectionDelivery &&
                            state.Definition.PayloadAt(i)?.Kind == InfectionKind.PayloadSpawner)
                            return true;
            return false;
        }

        private void AdvanceRouteTraversal(float deltaSeconds)
        {
            var ordered = new List<LogicalConnectionState>(runtimeConnections);
            ordered.Sort((a, b) => string.CompareOrdinal(a.ConnectionId, b.ConnectionId));
            bool establishedAny = false;
            foreach (LogicalConnectionState state in ordered)
            {
                if (!state.IsTraversing) continue;
                state.LinkTravelElapsedSeconds += deltaSeconds;
                if (state.LinkTravelElapsedSeconds + 0.00001f < state.TravelSecondsPerLink)
                    continue;
                state.LinkTravelElapsedSeconds = 0f;
                state.ReachedRouteNodeIndex++;
                NodeView arrived = state.Route[state.ReachedRouteNodeIndex].Node;
                recorder?.RecordNodeArrival(state, arrived.NodeId, simulationTimeSeconds);
                if (IsNodeOffline(arrived))
                {
                    CancelConnection(state, arrived.NodeId, UnavailabilityCause(arrived));
                    continue;
                }
                if (state.ReachedRouteNodeIndex != state.RouteLinks.Length) continue;
                EstablishOperationRoute(state);
                establishedAny = true;
            }
            // Arrival can end the outer step. Publish the first real allocation now so
            // presentation never interprets an unallocated Active state as stalled.
            if (establishedAny)
                RefreshPayloadAllocations();
        }

        private void EstablishOperationRoute(LogicalConnectionState state)
        {
            bool rerouted = state.IsRerouting; state.Lifecycle = Lifecycle.Active;
            if (!state.HasEstablished)
            {
                state.HasEstablished = true; state.EstablishedAtSeconds = simulationTimeSeconds;
                health.Activate(state, simulationTimeSeconds);
                if (TaskFor(state) is JobsTask task) state.HealthDeadlineSeconds = task.Deadline;
                EstablishService(state); state.Behaviors.StartConnection();
                recorder?.RecordConnectionEstablished(state, simulationTimeSeconds);
            }
            if (rerouted)
            {
                state.RouteTransition.FinishedAtSeconds = simulationTimeSeconds;
                recorder?.RecordRerouting("connection_rerouting_finished", state, simulationTimeSeconds);
            }
            // Coalesce policy edits during a traversal. Finish that traversal before starting another.
            if (state.CacheReevaluationPending)
            {
                ReevaluateCacheRoute(state);
                if (state.IsRerouting) return;
            }
            if (!state.CurrentOperationStarted)
            { StartOperation(state); recorder?.RecordOperationStarted(state, simulationTimeSeconds); }
        }

        private void StartOperation(LogicalConnectionState state)
        {
            state.Behaviors.StartOperation(state.CurrentOperationIndex);
            state.CurrentOperationStarted = true;
            state.OperationStartedAtSeconds = simulationTimeSeconds;
            state.NaturalLoadDelta = 0f;
        }

        private void UpdateNaturalLoad(LogicalConnectionState state)
        {
            float delta = naturalLoadNoiseEnabled && state.Definition.NaturalLoadNoise ?
                NaturalLoadVariation.Delta(state.Definition.NaturalLoadSeed,
                    state.ConnectionId, state.CurrentOperationIndex,
                    simulationTimeSeconds - state.OperationStartedAtSeconds,
                    state.Definition.LoadAt(state.CurrentOperationIndex), naturalLoadNoiseAmplitude,
                    naturalLoadNoiseMinPeriodSeconds, naturalLoadNoiseMaxPeriodSeconds) : 0f;
            state.NaturalLoadDelta = delta * state.LoadMultiplier;
            state.Behaviors.SetDynamicLoadDelta("natural", delta);
        }

        public LogicalConnectionState RegisterConnection(LogicalConnectionDefinition definition)
        {
            if (RunEnded) throw new InvalidOperationException(RunEndedMessage);
            if (runtimeConnections == null) ResetSimulation();
            LogicalConnectionState state = BuildState(definition);
            if (HasEverUsedId(state.ConnectionId) || IsLiveAlias(state.ConnectionId) ||
                !usedIds.Add(state.ConnectionId))
                throw new InvalidOperationException("Connection ID has already been used: " + state.ConnectionId);
            state.SpawnedAtSeconds = simulationTimeSeconds;
            state.TravelSecondsPerLink = connectionTravelSecondsPerLink;
            var next = new List<LogicalConnectionState>(runtimeConnections) { state };
            runtimeConnections = next.ToArray();
            history.Add(state.ConnectionId, state);
            pendingJobSchedulers.Remove(state.ConnectionId);
            var task = TaskFor(state);
            if (task != null) { task.Execution = state; state.AccountsBusiness = false; }
            if (state.IsLive && AccountPermitted(state.UserId) && Account(state.UserId) is UserAccount account) account.LastActivity = simulationTimeSeconds;
            recorder?.RecordConnectionSpawned(state, simulationTimeSeconds);
            if (state.IsConnecting) { CommitOperationRoute(state); StartIdentity(state); }
            ConnectionRegistered?.Invoke(state);
            if (Application.isPlaying) pathPresenter?.Add(state);
            if (state.IsLive && !AccountPermitted(state.UserId)) RefuseAccount(state);
            else if (state.IsConnecting && IsNodeOffline(state.Route[0].Node))
                CancelConnection(state, state.Route[0].Node.NodeId,
                    UnavailabilityCause(state.Route[0].Node));
            return state;
        }

        public void ValidatePlan(ConnectionSpawnPlan plan)
        {
            if (plan == null || plan.Operations.Length == 0 ||
                string.IsNullOrWhiteSpace(plan.ProfileId) || HasEverUsedId(plan.ConnectionId) ||
                IsLiveAlias(plan.ConnectionId))
                throw new InvalidOperationException("Spawn plan needs operations, profile ID, and an unused ID.");
            BuildState(LogicalConnectionDefinition.FromPlan(plan));
        }

        public NodeCondition ApplyCondition(NodeResources target, ConditionPayload payload,
            string sourceConnectionId = null, int sourceOperationIndex = -1,
            string sourceWormBranchId = null)
        {
            if (RunEnded) throw new InvalidOperationException(RunEndedMessage);
            if (payload?.Kind==ConditionKind.Disrupted && !UserIdentity.IsType(target?.View,"AUTH")) throw new InvalidOperationException("DISRUPTED V1 requires AUTH");
            if (target == null || payload == null || !payload.IsValid ||
                Array.IndexOf(nodes, target) < 0)
                throw new InvalidOperationException("Condition needs a configured target and valid payload.");
            foreach (NodeCondition existing in conditions)
                if (existing.Target == target && existing.Kind == payload.Kind)
                {
                    existing.Refresh(payload, simulationTimeSeconds, sourceConnectionId,
                        sourceOperationIndex, sourceWormBranchId);
                    recorder?.RecordCondition("condition_refreshed", existing,
                        simulationTimeSeconds);
                    RefreshBackdoorRates(); UpdateAuthCapability();
                    ConditionApplied?.Invoke(existing);
                    return existing;
                }
            var condition = new NodeCondition(target, payload, simulationTimeSeconds,
                sourceConnectionId, sourceOperationIndex, sourceWormBranchId);
            conditions.Add(condition);
            recorder?.RecordCondition("condition_applied", condition,
                simulationTimeSeconds);
            RefreshBackdoorRates(); UpdateAuthCapability();
            ConditionApplied?.Invoke(condition);
            return condition;
        }

        private void ExpireConditions()
        {
            for (int i = conditions.Count - 1; i >= 0; i--)
                if (conditions[i].ExpiresAtSeconds <= simulationTimeSeconds + 0.00001f)
                {
                    recorder?.RecordCondition("condition_expired", conditions[i],
                        conditions[i].ExpiresAtSeconds);
                    conditions.RemoveAt(i);
                }
            RefreshBackdoorRates(); UpdateAuthCapability();
        }

        public bool KillConnection(string id)
        {
            if (RunEnded) return false;
            if (runtimeConnections == null || id == null) return false;
            foreach (LogicalConnectionState state in runtimeConnections)
                if (string.Equals(state.ConnectionId, id, StringComparison.OrdinalIgnoreCase) &&
                    state.IsLive)
                {
                    bool previousBoundary = BeginBoundaryMutation();
                    try
                    {
                        bool wasActive = state.IsActive;
                        state.TerminationRequiredWork = state.CurrentTotalWork;
                        state.TerminationPhase = state.Lifecycle;
                        state.TerminationCause = ConnectionTerminationCause.Player;
                        state.Lifecycle = Lifecycle.Complete;
                        state.AllocatedLoad = 0f;
                        if (wasActive || state.HasEstablished) state.Behaviors.EndConnection(simulationTimeSeconds);
                        state.NaturalLoadDelta = 0f;
                        Resolve(state, ConnectionResolution.Killed);
                        var next = new List<LogicalConnectionState>(runtimeConnections);
                        next.Remove(state);
                        runtimeConnections = next.ToArray();
                        pathPresenter?.Retire(state);
                        // Publish released LOAD immediately; peers receive new allocations next step.
                        foreach (NodeResources node in nodes) node.ClearConnectionUsage();
                        foreach (LogicalConnectionState live in runtimeConnections)
                            if (live.IsDemanding)
                                live.TargetResources.AddUsage(live.DesiredLoad, live.AllocatedLoad);
                        RefreshServiceDanger();
                        recorder?.CaptureSnapshot(simulationTimeSeconds);
                        RefreshDisplays();
                        return true;
                    }
                    finally { EndBoundaryMutation(previousBoundary); }
                }
            return false;
        }

        private void Resolve(LogicalConnectionState state, ConnectionResolution reason)
        {
            if (RunEnded || state.Resolution.HasValue) return;
            state.Resolution = reason;
            state.ResolvedAtSeconds = simulationTimeSeconds;
            state.AtRisk = false;
            var task = TaskFor(state);
            if (task != null) { state.AccountsBusiness = false; FinishTask(task, reason); }
            AccountBusinessFailure(state);
            NetworkHealthEvent penalty = health.Resolve(state, reason, simulationTimeSeconds);
            state.HealthPenaltyAmount = penalty?.Amount ?? 0f;
            if (penalty != null) recorder?.RecordHealthPenalty(penalty, health.Snapshot.Value);
            recorder?.RecordResolution(state, reason, simulationTimeSeconds);
            CreditSuccessfulConnection(state);
            ConnectionResolved?.Invoke(state, reason);
        }

        public bool TryInjectPhantomLoad(string nodeId, float load, out string error)
            => TryInjectInfection(nodeId, InfectionKind.PhantomLoad, load, out error);

        public bool TryInjectInfection(string nodeId, InfectionKind kind, float parameter,
            out string error)
        {
            if (RunEnded) { error = RunEndedError; return false; }
            NodeResources target = FindNodeResources(nodeId);
            if (target == null)
            {
                error = "Unknown node: " + nodeId;
                return false;
            }
            if (kind == InfectionKind.Corruptor) { error = "Use dbtest <db> corruptor for actual table delivery."; return false; }
            if (!Enum.IsDefined(typeof(InfectionKind), kind) ||
                (kind != InfectionKind.Blackout && kind != InfectionKind.Backdoor &&
                 (parameter <= 0f || float.IsNaN(parameter) || float.IsInfinity(parameter))) ||
                 (kind == InfectionKind.Blackout || kind == InfectionKind.Backdoor) && parameter != 0f)
            {
                error = "Infection parameter must be finite and positive except for Blackout and Backdoor, which take none.";
                return false;
            }
            if (runtimeConnections == null) ResetSimulation();
            var payload = new InfectionPayload(kind,
                kind == InfectionKind.PhantomLoad ? parameter : 0f,
                kind == InfectionKind.Spawner || kind == InfectionKind.PayloadSpawner ?
                    parameter : 0f);
            bool previousBoundary = BeginBoundaryMutation();
            try
            {
                bool applied = ApplyInfection(target, payload, null, -1);
                if (applied && kind == InfectionKind.Blackout) InterruptRoutesThrough(target);
                error = applied ? null : kind + " is already active on " + target.View.NodeId;
                return applied;
            }
            finally { EndBoundaryMutation(previousBoundary); }
        }

        public bool TryApplyDuelInfection(NodeResources target, InfectionKind kind,
            float parameter, int duelId, out string error)
            => TryApplyConsequenceInfection(target?.View?.NodeId, kind, parameter,
                "duel:" + duelId, out error);

        public bool TryApplyConsequenceInfection(string targetNodeId, InfectionKind kind,
            float parameter, string source, out string error, bool suppressIntegrityDamage = false)
        {
            if (RunEnded) { error = RunEndedError; return false; }
            NodeResources target = FindNodeResources(targetNodeId);
            if (target == null || Array.IndexOf(nodes, target) < 0)
            { error = "unknown_node"; return false; }
            bool usesParameter = kind == InfectionKind.PhantomLoad ||
                kind == InfectionKind.Spawner || kind == InfectionKind.PayloadSpawner;
            if (!Enum.IsDefined(typeof(InfectionKind), kind) ||
                float.IsNaN(parameter) || float.IsInfinity(parameter) ||
                usesParameter && parameter <= 0f || !usesParameter && parameter != 0f)
            { error = "invalid_consequence_infection"; return false; }
            bool applied = ApplyInfection(target,
                new InfectionPayload(kind,
                    kind == InfectionKind.PhantomLoad ? parameter : 0f,
                    kind == InfectionKind.Spawner || kind == InfectionKind.PayloadSpawner ?
                        parameter : 0f), source, -1, suppressIntegrityDamage);
            if (applied && kind == InfectionKind.Blackout) InterruptRoutesThrough(target);
            error = applied ? null : "infection_already_active";
            return applied;
        }

        public bool TryRemovePhantomLoad(string nodeId, out string error)
            => TryRemoveInfection(nodeId, InfectionKind.PhantomLoad, out error);

        public CleanStartResult StartClean(string nodeId, string command,
            out CleanSession session)
        {
            if (RunEnded) { session = null; return CleanStartResult.UnknownNode; }
            session = null;
            NodeResources target = FindNodeResources(nodeId);
            if (target == null)
            {
                recorder?.RecordPlayerAction(command, null, false, nodeId, "unknown_node");
                return CleanStartResult.UnknownNode;
            }
            if (runtimeConnections == null) ResetSimulation();
            if (activeClean != null)
            {
                recorder?.RecordPlayerAction(command, null, false, target.View.NodeId,
                    "clean_already_active");
                return CleanStartResult.AlreadyActive;
            }
            if (ConditionFor(target.View, ConditionKind.CleanLocked) != null)
            {
                recorder?.RecordPlayerAction(command, null, false, target.View.NodeId,
                    "clean_locked");
                return CleanStartResult.Locked;
            }
            var captured = infections.FindAll(infection => infection.Target == target).ToArray();
            int actionSequence = recorder != null ? recorder.RecordPlayerAction(command,
                null, true, target.View.NodeId, "clean_started") : 0;
            int id = ++nextCleanSessionId;
            CleanProcess[] processes = BuildCleanProcesses(target.View.NodeId, id,
                captured.Length > 0, out int maliciousPid);
            activeClean = new CleanSession(id, target, captured, processes,
                maliciousPid, actionSequence);
            recorder?.RecordClean("clean_started", activeClean, simulationTimeSeconds);
            session = activeClean;
            return CleanStartResult.Started;
        }

        public ScanStartResult StartScan(string nodeId, string command,
            out NodeScanSession session)
        {
            if (RunEnded) { session = null; return ScanStartResult.UnknownNode; }
            session = null;
            NodeResources target = FindNodeResources(nodeId);
            if (target == null)
            {
                recorder?.RecordPlayerAction(command, null, false, nodeId, "unknown_node");
                return ScanStartResult.UnknownNode;
            }
            if (runtimeConnections == null) ResetSimulation();
            if (ConditionFor(target.View, ConditionKind.ScanJammed) != null)
            {
                recorder?.RecordPlayerAction(command, null, false, target.View.NodeId,
                    "scan_jammed");
                return ScanStartResult.Jammed;
            }
            if (activeScan != null)
            {
                bool sameNode = activeScan.Target == target;
                recorder?.RecordPlayerAction(command, null, false, target.View.NodeId,
                    sameNode ? "already_scanning" : "scan_busy");
                return sameNode ? ScanStartResult.AlreadyScanning : ScanStartResult.Busy;
            }
            int action = recorder != null ? recorder.RecordPlayerAction(command, null,
                true, target.View.NodeId, "scan_started") : 0;
            activeScan = new NodeScanSession(++nextScanId, target,
                simulationTimeSeconds, scanDurationSeconds, action);
            recorder?.RecordScanStarted(activeScan);
            session = activeScan;
            return ScanStartResult.Started;
        }

        private void CompleteDueScan()
        {
            NodeScanSession session = activeScan;
            if (session == null || simulationTimeSeconds + 0.000001f <
                session.ScheduledCompletionAtSeconds) return;
            bool infected = infections.Exists(infection => infection.Target == session.Target);
            session.Complete(infected ? NodeScanResult.Infected : NodeScanResult.Clean,
                session.ScheduledCompletionAtSeconds);
            activeScan = null;
            integrity?.Reveal(session.Target, "scan:" + session.Id, simulationTimeSeconds);
            recorder?.RecordScanCompleted(session);
            ScanCompleted?.Invoke(session);
        }

        public CleanSelectionResult SelectCleanPid(int pid, out int removedCount)
        {
            if (RunEnded) { removedCount = 0; return CleanSelectionResult.NoSession; }
            removedCount = 0;
            CleanSession session = activeClean;
            if (session == null) return CleanSelectionResult.NoSession;
            bool listed = false;
            foreach (CleanProcess process in session.Processes)
                if (process.Pid == pid) { listed = true; break; }
            if (!listed)
            {
                recorder?.RecordClean("clean_invalid_pid", session, simulationTimeSeconds, pid);
                return CleanSelectionResult.InvalidPid;
            }
            if (pid != session.MaliciousPid)
            {
                NetworkHealthEvent penalty = health.PenalizeInnocentProcess(session.NodeId,
                    simulationTimeSeconds);
                recorder?.RecordHealthPenalty(penalty, health.Snapshot.Value);
                recorder?.RecordClean("clean_failed", session, simulationTimeSeconds, pid);
                recorder?.CaptureSnapshot(simulationTimeSeconds);
                activeClean = null;
                return CleanSelectionResult.InnocentProcess;
            }
            foreach (NodeInfection infection in session.StartingInfections)
            {
                if (!infections.Remove(infection)) continue;
                removedCount++;
                recorder?.RecordInfection("infection_removed", infection, simulationTimeSeconds,
                    "player_clean", session.ActionSequence);
            }
            RefreshPayloadAllocations();
            RefreshDisplays();
            integrity?.Reveal(session.Target, "clean:" + session.Id, simulationTimeSeconds);
            recorder?.RecordClean("clean_succeeded", session, simulationTimeSeconds, pid,
                removedCount);
            recorder?.CaptureSnapshot(simulationTimeSeconds);
            activeClean = null;
            CleanSucceeded?.Invoke(session, removedCount);
            return CleanSelectionResult.Success;
        }

        public bool CancelClean()
        {
            if (RunEnded) return false;
            if (activeClean == null) return false;
            recorder?.RecordClean("clean_canceled", activeClean, simulationTimeSeconds);
            activeClean = null;
            return true;
        }

        private CleanProcess[] BuildCleanProcesses(string nodeId, int sessionId,
            bool infected, out int maliciousPid)
        {
            unchecked
            {
                int seed = trafficDirector != null ? trafficDirector.Seed : 1701;
                foreach (char character in nodeId.ToUpperInvariant())
                    seed = seed * 31 + character;
                seed = seed * 31 + sessionId;
                var random = new System.Random(seed);
                int suspiciousIndex = infected ? random.Next(5) : -1;
                string[] names = { "systemd", "node-agent", "cache-sync", "log-rotate", "db-worker" };
                var processes = new CleanProcess[5];
                maliciousPid = 0;
                int basePid = 1100 + random.Next(7000);
                for (int i = 0; i < processes.Length; i++)
                {
                    int pid = basePid + i * 37 + random.Next(10);
                    bool suspicious = i == suspiciousIndex;
                    processes[i] = new CleanProcess(pid,
                        suspicious ? random.Next(82, 95) : random.Next(8, 45),
                        suspicious ? "sys-update-helper" : names[i]);
                    if (suspicious) maliciousPid = pid;
                }
                return processes;
            }
        }

        public bool TryRemoveInfection(string nodeId, InfectionKind kind, out string error)
        {
            if (RunEnded) { error = RunEndedError; return false; }
            NodeResources target = FindNodeResources(nodeId);
            if (target == null)
            {
                error = "Unknown node: " + nodeId;
                return false;
            }
            NodeInfection existing = infections.Find(infection =>
                infection.Target == target && infection.Payload.Kind == kind);
            if (existing == null)
            {
                error = "No " + kind + " on " + target.View.NodeId;
                return false;
            }
            infections.Remove(existing);
            recorder?.RecordInfection("infection_removed", existing, simulationTimeSeconds,
                "debug_removal");
            RefreshPayloadAllocations();
            RefreshDisplays();
            error = null;
            return true;
        }

        private bool ApplyInfection(NodeResources target, InfectionPayload payload,
            string sourceConnectionId, int sourceOperationIndex, bool suppressIntegrityDamage = false, string tableId = null)
        {
            if (RunEnded) return false;
            if (target == null || payload == null)
                throw new InvalidOperationException("Infection delivery needs a target and typed payload.");
            var infection = new NodeInfection(target, payload, simulationTimeSeconds,
                sourceConnectionId, sourceOperationIndex, tableId);
            if (payload.Kind == InfectionKind.Corruptor && DatabaseFor(target.View)?.FindTable(tableId) == null)
            {
                recorder?.RecordInfection("infection_rejected", infection, simulationTimeSeconds, "actual_db_table_required");
                return false;
            }
            if (infections.Exists(existing => existing.Target == target &&
                existing.Payload.Kind == payload.Kind))
            {
                recorder?.RecordInfection("infection_rejected", infection,
                    simulationTimeSeconds, "already_active");
                return false;
            }
            infections.Add(infection);
            recorder?.RecordInfection("infection_applied", infection,
                simulationTimeSeconds, sourceConnectionId == null ? "debug_injection" : "delivery");
            if (payload.Kind == InfectionKind.Corruptor) InterruptCorruptedVacuum(infection);
            if (!suppressIntegrityDamage && payload.Kind != InfectionKind.Corruptor)
                integrity?.Damage(target, "infection", (sourceConnectionId ?? "debug") +
                    "/op:" + sourceOperationIndex + "/" + payload.Kind, simulationTimeSeconds, false);
            if (payload.Kind == InfectionKind.Blackout)
                BlackoutApplied?.Invoke(infection);
            RefreshPayloadAllocations();
            RefreshDisplays();
            return true;
        }

        internal bool ApplyPayloadEffect(NodeView targetNode, string payloadId)
        {
            NodeResources target = FindNodeResources(targetNode.NodeId);
            return ApplyInfection(target,
                new InfectionPayload(InfectionKind.PhantomLoad, defaultPhantomLoad),
                payloadId, -1);
        }

        public void RefreshPayloadAllocations()
        {
            if (RunEnded || runtimeConnections == null || nodes == null) return;
            UpdateAuthCapability();
            RefreshBackdoorRates();
            RefreshApiAllocationWeights();
            RefreshDatabaseAccess();
            ResourceAllocator.RefreshAllocations(nodes, runtimeConnections, infections,
                payloadDirector != null ? payloadDirector.DemandAt : null);
            RefreshServiceDanger();
            RefreshDisplays();
        }

        private void RefreshBackdoorRates()
        {
            if (runtimeConnections == null) return;
            foreach (LogicalConnectionState connection in runtimeConnections)
            {
                NodeResources target = connection.TargetResources;
                bool active = conditions.Exists(condition => condition.Target == target &&
                    condition.Kind == ConditionKind.Backdoor) ||
                    infections.Exists(infection => infection.Target == target &&
                        infection.Payload.Kind == InfectionKind.Backdoor);
                connection.BackdoorWorkFactor = connection.IsInfector && active ?
                    backdoorWorkMultiplier : 1f;
            }
        }

        public bool IsNodeOffline(NodeView view) => view != null &&
            (infections.Exists(infection => infection.Target.View == view &&
                infection.Payload.Kind == InfectionKind.Blackout) ||
             wormDirector != null && wormDirector.IsNodeIsolated(view));

        private ConnectionTerminationCause UnavailabilityCause(NodeView view) =>
            wormDirector != null && wormDirector.IsNodeIsolated(view) ?
                ConnectionTerminationCause.Isolation : ConnectionTerminationCause.Blackout;

        public int InterruptForIsolation(NodeResources node) =>
            RunEnded ? 0 : InterruptRoutesThrough(node, ConnectionTerminationCause.Isolation);

        private int InterruptRoutesThrough(NodeResources offline,
            ConnectionTerminationCause cause = ConnectionTerminationCause.Blackout)
        {
            var interrupted = new List<LogicalConnectionState>();
            foreach (LogicalConnectionState state in runtimeConnections)
            {
                if (state.IsActive) {
                    foreach (RouteNode routeNode in state.Route)
                        if (routeNode.Node == offline.View)
                        { interrupted.Add(state); break; }
                }
                else if (state.IsTraversing)
                    for (int i = 0; i <= state.ReachedRouteNodeIndex; i++)
                        if (state.Route[i].Node == offline.View)
                        { interrupted.Add(state); break; }
            }
            interrupted.Sort((a, b) => string.CompareOrdinal(a.ConnectionId, b.ConnectionId));
            foreach (LogicalConnectionState state in interrupted)
            {
                CancelConnection(state, offline.View.NodeId, cause);
            }
            RefreshDisplays();
            return interrupted.Count;
        }

        private void CancelConnection(LogicalConnectionState state, string failureNodeId,
            ConnectionTerminationCause cause)
        {
            if (state.Resolution.HasValue) return;
            bool wasActive = state.IsActive;
            state.TerminationRequiredWork = state.CurrentTotalWork;
            state.TerminationPhase = state.Lifecycle;
            state.TerminationCause = cause;
            state.FailureNodeId = failureNodeId;
            state.Lifecycle = Lifecycle.Complete;
            state.AllocatedLoad = 0f;
            if (wasActive || state.HasEstablished) state.Behaviors.EndConnection(simulationTimeSeconds);
            state.NaturalLoadDelta = 0f;
            Resolve(state, ConnectionResolution.Canceled);
            var next = new List<LogicalConnectionState>(runtimeConnections);
            next.Remove(state);
            runtimeConnections = next.ToArray();
            pathPresenter?.Retire(state);
            RefreshPayloadAllocations();
        }

        private void StepSpawners()
        {
            if (trafficDirector == null) return;
            // Copy avoids effects from subsequently queued or delivered children changing iteration.
            NodeInfection[] current = infections.ToArray();
            foreach (NodeInfection infection in current)
            {
                if (infection.Payload.Kind != InfectionKind.Spawner || !infections.Contains(infection))
                    continue;
                int attempts = 0;
                while (simulationTimeSeconds + 0.00001f >= infection.NextSpawnAtSeconds &&
                    attempts++ < 128)
                {
                    float attemptAt = infection.NextSpawnAtSeconds;
                    infection.NextSpawnAtSeconds += infection.Payload.CadenceSeconds;
                    ConnectionSpawnPlan child = trafficDirector.QueueSpawnerChild(infection,
                        simulationTimeSeconds, out string reason);
                    recorder?.RecordSpawnerAttempt(infection, child, reason, attemptAt);
                }
                if (simulationTimeSeconds + 0.00001f >= infection.NextSpawnAtSeconds)
                {
                    recorder?.RecordSpawnerAttempt(infection, null,
                        "step_attempt_limit", simulationTimeSeconds);
                    infection.NextSpawnAtSeconds = simulationTimeSeconds +
                        Mathf.Max(Time.fixedDeltaTime, infection.Payload.CadenceSeconds);
                }
            }
        }

        private float TimeToNextPayloadSpawnerBoundary()
        {
            float next = float.PositiveInfinity;
            foreach (NodeInfection infection in infections)
                if (infection.Payload.Kind == InfectionKind.PayloadSpawner)
                    next = Mathf.Min(next, Mathf.Max(.000001f,
                        infection.NextSpawnAtSeconds - simulationTimeSeconds));
            return next;
        }

        private void StepPayloadSpawners()
        {
            foreach (NodeInfection infection in infections.ToArray())
            {
                if (infection.Payload.Kind != InfectionKind.PayloadSpawner ||
                    !infections.Contains(infection)) continue;
                int attempts = 0;
                while (simulationTimeSeconds + .00001f >= infection.NextSpawnAtSeconds &&
                    attempts++ < 128)
                {
                    float attemptAt = infection.NextSpawnAtSeconds;
                    infection.NextSpawnAtSeconds += infection.Payload.CadenceSeconds;
                    var destinations = new List<NodeView>();
                    NodeView source = infection.Target.View;
                    if (trafficDirector != null)
                        foreach (PhysicalLinkReference link in physicalLinks)
                        {
                            NodeView adjacent = link?.View == null ? null :
                                link.View.NodeA == source ? link.View.NodeB :
                                link.View.NodeB == source ? link.View.NodeA : null;
                            if (trafficDirector.IsInternalNode(adjacent) &&
                                !destinations.Contains(adjacent)) destinations.Add(adjacent);
                        }
                    destinations.Sort((a, b) => string.CompareOrdinal(a.NodeId, b.NodeId));
                    PayloadState launched = null;
                    NodeView destination = null;
                    string reason = trafficDirector == null ? "no_traffic_director" :
                        payloadDirector == null ? "no_payload_director" :
                        destinations.Count == 0 ? "no_adjacent_internal_node" : null;
                    if (reason == null)
                    {
                        destination = destinations[payloadSpawnerRandom.Next(destinations.Count)];
                        launched = payloadDirector.Spawn(destination.NodeId,
                            PayloadMotionProfile.Steady, source.NodeId);
                        reason = "launched";
                    }
                    recorder?.RecordPayloadSpawnerAttempt(infection,
                        destination?.NodeId, launched, reason, attemptAt);
                }
                if (simulationTimeSeconds + .00001f >= infection.NextSpawnAtSeconds)
                {
                    recorder?.RecordPayloadSpawnerAttempt(infection, null, null,
                        "step_attempt_limit", simulationTimeSeconds);
                    infection.NextSpawnAtSeconds = simulationTimeSeconds +
                        Mathf.Max(Time.fixedDeltaTime, infection.Payload.CadenceSeconds);
                }
            }
        }

        public NodeResources FindNodeResources(string id)
        {
            if (id == null || nodes == null) return null;
            foreach (NodeResources node in nodes)
                if (node?.View != null && string.Equals(node.View.NodeId, id,
                    StringComparison.OrdinalIgnoreCase)) return node;
            return null;
        }

        public void ResetSimulation() => ResetSimulation(true);

        public void PrepareSimulation() => ResetSimulation(false);

        private void ResetSimulation(bool startOperationalSystems)
        {
            GetComponent<HostileActivityDirector>()?.RetireAttackForReset(simulationTimeSeconds);
            steppingIntegrity = false;
            simulationGeneration++;
            ResetShiftAccounting();
            ResetApiConfiguration();
            ResetOperationRouting();
            ResetDatabases();
            ResetJobs();
            ClearProbe();
            ClearOverclock();
            activeClean = null;
            activeScan?.Reset(simulationTimeSeconds);
            activeScan = null;
            nextScanId = 0;
            nextCleanSessionId = 0;
            ClearAllocatedUsage();
            simulationTimeSeconds = 0f;
            health = new NetworkHealth(healthTuning ?? new NetworkHealthTuning());
            history.Clear();
            if (float.IsNaN(serviceTimeoutTolerance) || float.IsInfinity(serviceTimeoutTolerance) ||
                serviceTimeoutTolerance <= 0f)
                throw new InvalidOperationException("Service timeout tolerance must be finite and positive.");
            usedIds.Clear();
            occurrences.Clear();
            infections.Clear();
            conditions.Clear();
            ResetAuth();
            if (payloadDirector == null) payloadDirector = GetComponent<PayloadDirector>();
            payloadDirector?.ResetDirector(trafficDirector != null ? trafficDirector.Seed : 1701);
            payloadSpawnerRandom = new System.Random(unchecked(
                (trafficDirector != null ? trafficDirector.Seed : 1701) ^ 0x50A7D102));
            if (wormDirector == null) wormDirector = GetComponent<WormDirector>();
            wormDirector?.ResetDirector(trafficDirector != null ? trafficDirector.Seed : 1701);
            ResetIntegrity();
            SimulationReset?.Invoke();
            var states = new List<LogicalConnectionState>();
            if (runMode == ConnectionRunMode.AuthoredWitness && connections != null)
            {
                foreach (LogicalConnectionDefinition definition in connections)
                {
                    LogicalConnectionState state = BuildState(definition);
                    if (!usedIds.Add(state.ConnectionId))
                        throw new InvalidOperationException("Logical connections require unique IDs.");
                    states.Add(state);
                    history.Add(state.ConnectionId, state);
                    state.SpawnedAtSeconds = simulationTimeSeconds;
                    state.TravelSecondsPerLink = connectionTravelSecondsPerLink;
                }
            }

            states.Sort((a, b) => string.CompareOrdinal(a.ConnectionId, b.ConnectionId));
            runtimeConnections = states.ToArray();
            trafficDirector?.ResetDirector();
            foreach (LogicalConnectionState state in runtimeConnections)
                if (state.IsConnecting) { CommitOperationRoute(state, false); StartIdentity(state); }
            if (Application.isPlaying && startOperationalSystems)
            {
                recorder?.BeginRun();
                foreach (LogicalConnectionState state in runtimeConnections)
                {
                    recorder?.RecordConnectionSpawned(state, simulationTimeSeconds);
                    if (state.Routing != null) recorder?.RecordOperationRoute(state, simulationTimeSeconds);
                }
                recorder?.CaptureSnapshot(simulationTimeSeconds);
                recorder?.Save(false);
            }
            if (Application.isPlaying && pathPresenter != null)
                pathPresenter.Bind(runtimeConnections);
            RefreshDisplays();
            companyOperations = GetComponent<CompanyOperationsDirector>();
            if (startOperationalSystems) companyOperations?.BeginRun();
            else companyOperations?.Prepare();
        }

        public bool TryActivateProbe(string linkId, string command, out string result)
        {
            if (RunEnded) { result = RunEndedMessage; return false; }
            PhysicalLinkReference selected = null;
            if (!string.IsNullOrWhiteSpace(linkId) && physicalLinks != null)
                foreach (PhysicalLinkReference link in physicalLinks)
                    if (link?.View != null && string.Equals(link.View.LinkId, linkId,
                        StringComparison.OrdinalIgnoreCase))
                    { selected = link; break; }
            string reason = null;
            if (selected == null) reason = "unknown_edge";
            else if (probedLink != null) reason = "busy";
            else if (ProbeCooldownRemaining > 0.00001f) reason = "cooldown";
            if (reason != null)
            {
                recorder?.RecordPlayerAction(command, null, false, null, reason, linkId);
                result = reason == "unknown_edge" ? "UNKNOWN EDGE  " + linkId :
                    reason == "busy" ? "PROBE BUSY  " + probedLink.View.LinkId :
                    "PROBE COOLING  " + ProbeCooldownRemaining.ToString("0.0") + "s remaining";
                return false;
            }
            if (runtimeConnections == null) ResetSimulation();
            probedLink = selected;
            probeExpiresAtSeconds = simulationTimeSeconds + probeActiveSeconds;
            probeReadyAtSeconds = simulationTimeSeconds + probeCooldownSeconds;
            pathPresenter?.SetProbe(selected.View);
            UpdateIdentityRevelation();
            recorder?.RecordPlayerAction(command, null, true, null, "activated", selected.View.LinkId);
            recorder?.RecordProbe("probe_activated", selected.View.LinkId,
                simulationTimeSeconds, probeExpiresAtSeconds, probeReadyAtSeconds);
            result = "PROBE ACTIVE  " + selected.View.LinkId + "  " + probeActiveSeconds.ToString("0.#") + "s";
            return true;
        }

#if UNITY_EDITOR || DEVELOPMENT_BUILD
        public void ResetProbeCooldown(string command)
        {
            if (RunEnded) return;
            probeReadyAtSeconds = simulationTimeSeconds;
            recorder?.RecordPlayerAction(command, null, true, null,
                "probe_cooldown_reset", probedLink?.View?.LinkId);
        }
#endif

        private void ExpireProbe()
        {
            string linkId = probedLink.View.LinkId;
            float expiresAtSeconds = probeExpiresAtSeconds;
            probedLink = null;
            probeExpiresAtSeconds = 0f;
            pathPresenter?.SetProbe(null, fadeOut: true);
            UpdateIdentityRevelation();
            recorder?.RecordProbe("probe_expired", linkId, simulationTimeSeconds,
                expiresAtSeconds, probeReadyAtSeconds);
            ProbeExpired?.Invoke(linkId);
        }

        private void ClearProbe()
        {
            probedLink = null;
            probeExpiresAtSeconds = 0f;
            probeReadyAtSeconds = 0f;
            pathPresenter?.SetProbe(null);
            UpdateIdentityRevelation();
        }

        public bool TryActivateOverclock(string nodeId, string command, out string result)
        {
            if (RunEnded) { result = RunEndedMessage; return false; }
            NodeResources target = FindNodeResources(nodeId);
            string reason = target == null ? "unknown_node" :
                overclockedNode != null ? "busy" :
                OverclockCooldownRemaining > 0.00001f ? "cooldown" : null;
            if (reason != null)
            {
                recorder?.RecordPlayerAction(command, null, false, nodeId, reason);
                result = reason == "unknown_node" ? "UNKNOWN NODE  " + nodeId :
                    reason == "busy" ? "OVERCLOCK ACTIVE  " + overclockedNode.View.NodeId +
                        "  " + Mathf.CeilToInt(OverclockActiveRemaining) + "s remaining" :
                    "OVERCLOCK COOLING  " + Mathf.CeilToInt(OverclockCooldownRemaining) +
                        "s remaining";
                return false;
            }
            if (runtimeConnections == null) ResetSimulation();
            overclockedNode = target;
            overclockExpiresAtSeconds = simulationTimeSeconds + overclockActiveSeconds;
            overclockReadyAtSeconds = simulationTimeSeconds + overclockCooldownSeconds;
            target.SetCapacityMultiplier(1.5f);
            RefreshPayloadAllocations();
            recorder?.RecordPlayerAction(command, null, true, nodeId, "activated");
            result = "OVERCLOCK ACTIVE  " + target.View.NodeId + "  " +
                overclockActiveSeconds.ToString("0.#") + "s  LOAD " +
                target.LoadCapacity.ToString("0.#");
            return true;
        }

        private void ExpireOverclock()
        {
            overclockedNode.SetCapacityMultiplier(1f);
            overclockedNode = null;
            overclockExpiresAtSeconds = 0f;
            RefreshPayloadAllocations();
        }

        private void ClearOverclock()
        {
            if (overclockedNode != null) overclockedNode.SetCapacityMultiplier(1f);
            overclockedNode = null;
            overclockExpiresAtSeconds = 0f;
            overclockReadyAtSeconds = 0f;
        }

        private bool AliasAvailable(LogicalConnectionState owner, string candidate)
        {
            if (HasEverUsedId(candidate) || IsTrafficIdReserved(candidate)) return false;
            if (runtimeConnections == null) return true;
            foreach (LogicalConnectionState other in runtimeConnections)
                if (other != owner && other.IsLive &&
                    other.Identity.IsDisguised &&
                    string.Equals(other.Identity.AliasIdentity, candidate,
                        StringComparison.OrdinalIgnoreCase)) return false;
            return true;
        }

        private void StartIdentity(LogicalConnectionState state)
        {
            if (!state.Identity.IsDisguised) return;
            if (state.Identity.Start(simulationTimeSeconds,
                candidate => AliasAvailable(state, candidate)))
                recorder?.RecordIdentityAlias(state, simulationTimeSeconds);
            else if (state.Identity.Started && state.Identity.AliasIdentity == state.ConnectionId)
                Debug.LogWarning("Identity alias pool exhausted; showing true ID for " +
                    state.ConnectionId, this);
        }

        private void AdvanceIdentities()
        {
            if (runtimeConnections == null) return;
            foreach (LogicalConnectionState state in runtimeConnections)
                if (state.IsLive)
                    state.Identity.Advance(simulationTimeSeconds,
                        candidate => AliasAvailable(state, candidate),
                        (at, alias) => recorder?.RecordIdentityAlias(state, (float)at));
            UpdateIdentityRevelation();
        }

        private void UpdateIdentityRevelation()
        {
            if (runtimeConnections == null) return;
            foreach (LogicalConnectionState state in runtimeConnections)
            {
                bool visibleOnEdge = false;
                if (probedLink != null && state.IsLive)
                    for (int i = 0; i < state.RouteLinks.Length; i++)
                        if (state.RouteLinks[i] == probedLink &&
                            (state.IsActive || i < state.ReachedRouteNodeIndex ||
                             i == state.ReachedRouteNodeIndex &&
                             state.LinkTravelElapsedSeconds > 0f))
                        { visibleOnEdge = true; break; }
                state.Identity.SetRevealed(visibleOnEdge);
            }
        }

        private LogicalConnectionState BuildState(LogicalConnectionDefinition definition)
        {
            if (definition == null || string.IsNullOrWhiteSpace(definition.ConnectionId) ||
                definition.Route == null || definition.Route.Length < 2)
                throw new InvalidOperationException("Connection needs an ID and route of at least two nodes.");
            var nodeByView = new Dictionary<NodeView, NodeResources>();
            foreach (NodeResources node in nodes)
            {
                if (node?.View == null || nodeByView.ContainsKey(node.View))
                    throw new InvalidOperationException("Nodes require unique, assigned views.");
                nodeByView.Add(node.View, node);
            }
            var visited = new HashSet<NodeView>();
            foreach (RouteNode requirement in definition.Route)
                if (requirement?.Node == null || !nodeByView.ContainsKey(requirement.Node) ||
                    !visited.Add(requirement.Node))
                    throw new InvalidOperationException("Connection has an invalid or repeated route node.");
            for (int i = 0; i < definition.OperationCount; i++)
            {
                if (!nodeByView.ContainsKey(definition.DestinationAt(i)) || FindOperationRoute(definition.Route[0].Node, definition.DestinationAt(i), false) == null)
                    throw new InvalidOperationException("Operation needs a reachable, configured ordinary destination.");
                if (definition.WorkAt(i) <= 0f || definition.LoadAt(i) <= 0f ||
                    float.IsNaN(definition.WorkAt(i)) || float.IsInfinity(definition.WorkAt(i)) ||
                    float.IsNaN(definition.LoadAt(i)) || float.IsInfinity(definition.LoadAt(i)) ||
                    !Enum.IsDefined(typeof(OperationKind), definition.OperationAt(i)) ||
                    !Enum.IsDefined(typeof(CompletionEffect), definition.EffectAt(i)))
                    throw new InvalidOperationException("Connection operation needs finite positive WORK/LOAD and valid kinds/effects.");
                if (definition.DatabaseBehaviorAt(i) is DatabaseBehavior dbBehavior && !dbBehavior.IsValid)
                    throw new InvalidOperationException("DB behavior needs finite nonnegative wear and completion damage in 0–1.");
                InfectionPayload payload = definition.PayloadAt(i);
                if (definition.EffectAt(i) == CompletionEffect.InfectionDelivery &&
                    (payload == null || !payload.IsValid))
                    throw new InvalidOperationException("Delivery needs a valid typed infection payload.");
                if (definition.EffectAt(i) == CompletionEffect.DuelSchedule &&
                    !definition.IsHostile)
                    throw new InvalidOperationException("Duel scheduling needs a hostile connection.");
                if (definition.EffectAt(i) == CompletionEffect.ConditionApplication &&
                    (definition.ConditionAt(i) == null || !definition.ConditionAt(i).IsValid))
                    throw new InvalidOperationException("Condition application needs a valid typed payload.");
                if (definition.EffectAt(i) == CompletionEffect.PayloadLaunch)
                {
                    PayloadLaunchSpec launch = definition.LaunchAt(i);
                    NodeView destination = launch == null ? null :
                        FindNodeResources(launch.DestinationNodeId)?.View;
                    bool adjacent = false;
                    foreach (PhysicalLinkReference link in physicalLinks)
                        if (link?.View != null &&
                            (link.View.NodeA == definition.DestinationAt(i) &&
                                link.View.NodeB == destination ||
                             link.View.NodeB == definition.DestinationAt(i) &&
                                link.View.NodeA == destination))
                        { adjacent = true; break; }
                    if (!definition.IsHostile || payloadDirector == null ||
                        launch == null || !launch.IsValid || destination == null || !adjacent)
                        throw new InvalidOperationException(
                            "Payload launch needs a hostile connection and an adjacent destination.");
                }
                ValidateBehaviors(definition.BehaviorsAt(i), BehaviorScope.Operation);
            }
            ValidateBehaviors(definition.ConnectionBehaviors, BehaviorScope.Connection);
            if (!Enum.IsDefined(typeof(ConnectionIdentityMode), definition.IdentityMode) ||
                !FiniteNonnegative(definition.IdentityHopSeconds) ||
                definition.IdentityMode != ConnectionIdentityMode.Normal && !definition.IsHostile ||
                definition.IdentityMode == ConnectionIdentityMode.ContinuousHopping &&
                    definition.IdentityHopSeconds <= 0f ||
                (definition.IdentityMode == ConnectionIdentityMode.ReactiveMisdirection ||
                 definition.IdentityMode == ConnectionIdentityMode.Masked) &&
                    definition.IdentityHopSeconds > 0f)
                throw new InvalidOperationException(
                    "Identity behavior requires a hostile connection and a valid mode/interval.");
            LoaderAttackPlan attack = definition.LoaderAttack;
            if (attack != null && (!definition.IsHostile ||
                !Enum.IsDefined(typeof(LoaderStructure), attack.structure) ||
                !Enum.IsDefined(typeof(LoaderPattern), attack.pattern) ||
                attack.attackOperationIndex < 0 ||
                attack.attackOperationIndex >= definition.OperationCount ||
                attack.attackOperationIndex != definition.OperationCount - 1 ||
                !FinitePositive(attack.targetCapacity) ||
                !FinitePositive(attack.normalLoad) ||
                !FinitePositive(attack.attackLoad) ||
                attack.attackLoad <= attack.normalLoad ||
                !FiniteNonnegative(attack.onsetSeconds) ||
                !FinitePositive(attack.durationSeconds) ||
                !FiniteNonnegative(attack.spikeQuietSeconds) ||
                !FiniteNonnegative(attack.spikeElevatedSeconds) ||
                !Array.Exists(definition.BehaviorsAt(attack.attackOperationIndex),
                    behavior => behavior.Id == "LOADER_ACTIVE" &&
                        behavior.StartAfterSeconds == attack.onsetSeconds)))
                throw new InvalidOperationException("Generated LOADER needs a valid attack plan and activation behavior.");
            var routeLinks = new PhysicalLinkReference[definition.Route.Length - 1];
            for (int i = 0; i < routeLinks.Length; i++)
            {
                NodeView a = definition.Route[i].Node;
                NodeView b = definition.Route[i + 1].Node;
                foreach (PhysicalLinkReference link in physicalLinks)
                {
                    if (link?.View == null) throw new InvalidOperationException("Physical link lacks a view.");
                    if (!((link.View.NodeA == a && link.View.NodeB == b) ||
                        (link.View.NodeA == b && link.View.NodeB == a))) continue;
                    if (routeLinks[i] != null) throw new InvalidOperationException("Ambiguous route link.");
                    routeLinks[i] = link;
                }
                if (routeLinks[i] == null) throw new InvalidOperationException("Route has no physical link.");
            }
            if(Array.IndexOf(UserIdentity.Accounts,definition.UserId)<0) throw new InvalidOperationException("Unknown account identity");
            var state = new LogicalConnectionState(definition, routeLinks,
                nodeByView[definition.TargetNode], importantFailureMultiplier);
            state.OwnerHost = this;
            state.Behaviors.ModifierChanged += change =>
            {
                recorder?.RecordModifierChange(state, change);
                if (definition.LoaderAttack == null ||
                    change.Action != ModifierChangeKind.Added ||
                    change.SourceId != "LOADER_ACTIVE" ||
                    change.OperationIndex != definition.LoaderAttack.attackOperationIndex ||
                    state.LoaderActivatedAtSeconds >= 0f) return;
                state.LoaderActivatedAtSeconds = change.TimeSeconds;
                state.LoaderWithdrawAtSeconds = change.TimeSeconds +
                    definition.LoaderAttack.durationSeconds;
                recorder?.RecordLoaderActivated(state, change.TimeSeconds);
            };
            return state;
        }

        private void WithdrawDueLoaders()
        {
            if (runtimeConnections == null) return;
            var due = new List<LogicalConnectionState>();
            foreach (LogicalConnectionState state in runtimeConnections)
                if (state.IsLive && state.HasEstablished && state.Definition.LoaderAttack != null &&
                    state.LoaderWithdrawAtSeconds >= 0f &&
                    state.LoaderWithdrawAtSeconds <= simulationTimeSeconds + 0.00001f)
                    due.Add(state);
            due.Sort((a, b) => string.CompareOrdinal(a.ConnectionId, b.ConnectionId));
            foreach (LogicalConnectionState state in due)
            {
                if (state.Resolution.HasValue) continue;
                state.TerminationPhase = state.Lifecycle;
                state.TerminationCause = ConnectionTerminationCause.AttackerWithdrawal;
                state.Lifecycle = Lifecycle.Complete;
                state.AllocatedLoad = 0f;
                state.Behaviors.EndConnection(simulationTimeSeconds);
                state.NaturalLoadDelta = 0f;
                recorder?.RecordLoaderWithdrawal(state, simulationTimeSeconds);
                Resolve(state, ConnectionResolution.Withdrawn);
                var next = new List<LogicalConnectionState>(runtimeConnections);
                next.Remove(state);
                runtimeConnections = next.ToArray();
                pathPresenter?.Retire(state);
            }
            if (due.Count > 0)
                RefreshPayloadAllocations();
        }

        private static void ValidateBehaviors(TimedModifierBehaviorDefinition[] definitions,
            BehaviorScope scope)
        {
            var ids = new HashSet<string>(StringComparer.Ordinal);
            foreach (TimedModifierBehaviorDefinition behavior in definitions)
                if (behavior == null || string.IsNullOrWhiteSpace(behavior.Id) ||
                    !ids.Add(behavior.Id) ||
                    !Enum.IsDefined(typeof(ConnectionBehaviorKind), behavior.Kind) ||
                    float.IsNaN(behavior.StartAfterSeconds) ||
                    float.IsInfinity(behavior.StartAfterSeconds) ||
                    behavior.StartAfterSeconds < 0f ||
                    float.IsNaN(behavior.StopAfterSeconds) ||
                    float.IsInfinity(behavior.StopAfterSeconds) ||
                    behavior.StopAfterSeconds < 0f ||
                    (behavior.StopAfterSeconds > 0f &&
                        behavior.StopAfterSeconds <= behavior.StartAfterSeconds) ||
                    float.IsNaN(behavior.WorkDelta) || float.IsInfinity(behavior.WorkDelta) ||
                    (scope == BehaviorScope.Connection && behavior.WorkDelta != 0f) ||
                    float.IsNaN(behavior.LoadDelta) || float.IsInfinity(behavior.LoadDelta) ||
                    (behavior.NonproductiveLoad && (behavior.LoadDelta < 0f ||
                        behavior.Kind == ConnectionBehaviorKind.Waving && behavior.MinimumLoadOffset < 0f)) ||
                    float.IsNaN(behavior.WorkRateMultiplier) ||
                    float.IsInfinity(behavior.WorkRateMultiplier) ||
                    behavior.WorkRateMultiplier < 0f ||
                    ((behavior.Kind == ConnectionBehaviorKind.Overload ||
                        behavior.Kind == ConnectionBehaviorKind.Spiking) &&
                        (behavior.WorkDelta != 0f || behavior.LoadDelta <= 0f)) ||
                    (behavior.Kind == ConnectionBehaviorKind.Waving &&
                        (behavior.WorkDelta != 0f || behavior.LoadDelta != 0f ||
                         behavior.WorkRateMultiplier != 1f ||
                         behavior.StopAfterSeconds != 0f ||
                         !FinitePositive(behavior.WavePeriodSeconds) ||
                         float.IsNaN(behavior.MinimumLoadOffset) ||
                         float.IsInfinity(behavior.MinimumLoadOffset) ||
                         float.IsNaN(behavior.MaximumLoadOffset) ||
                         float.IsInfinity(behavior.MaximumLoadOffset) ||
                         behavior.MinimumLoadOffset > 0f ||
                         behavior.MaximumLoadOffset < 0f ||
                         behavior.MinimumLoadOffset > behavior.MaximumLoadOffset)) ||
                    (behavior.Kind == ConnectionBehaviorKind.Overload &&
                        behavior.StopAfterSeconds != 0f) ||
                    (behavior.Kind == ConnectionBehaviorKind.Spiking &&
                        (float.IsNaN(behavior.NormalIntervalSeconds) ||
                         float.IsInfinity(behavior.NormalIntervalSeconds) ||
                         float.IsNaN(behavior.ElevatedIntervalSeconds) ||
                         float.IsInfinity(behavior.ElevatedIntervalSeconds) ||
                         float.IsNaN(behavior.SpikeInitialDelayOverrideSeconds) ||
                         float.IsInfinity(behavior.SpikeInitialDelayOverrideSeconds) ||
                         behavior.SpikeInitialDelayOverrideSeconds < 0f ||
                         behavior.NormalIntervalSeconds <= 0f ||
                         behavior.ElevatedIntervalSeconds <= 0f)))
                    throw new InvalidOperationException("Behavior needs a unique ID, finite deltas, " +
                        "valid timing and keyword LOAD bounds, and connection-scope WORK delta zero.");
        }

        private static bool FinitePositive(float value) =>
            value > 0f && !float.IsNaN(value) && !float.IsInfinity(value);
        private static bool FiniteNonnegative(float value) =>
            value >= 0f && !float.IsNaN(value) && !float.IsInfinity(value);

        private void ClearAllocatedUsage()
        {
            if (nodes != null)
                foreach (NodeResources node in nodes)
                {
                    node?.ClearConnectionUsage();
                    node?.SetInfectionUsage(0f, 0f);
                    node?.SetDefensiveUsage(0f, 0f);
                    node?.SetMaintenanceUsage(0f, 0f);
                }
        }

        public void RefreshDisplays()
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.Displays);
            if (nodes != null)
            {
                foreach (NodeResources node in nodes)
                {
                    if (node?.View != null)
                    {
                        node.View.RenderResources(node);
                    }
                }
            }

            if (physicalLinks != null)
            {
                foreach (PhysicalLinkReference link in physicalLinks)
                {
                    if (link?.View != null)
                        link.View.RenderLink();
                }
            }

            if (connectionDebugReadout != null)
            {
                string value = BuildDebugText();
                if (connectionDebugReadout.text != value)
                    connectionDebugReadout.text = value;
            }
        }

        private string BuildDebugText()
        {
            if (runtimeConnections == null)
                return "CONNECTIONS  •  Play to run operations";

            var output = new StringBuilder("CONNECTIONS  •  allocated / desired LOAD; 1 LOAD = 1 WORK/s");
            foreach (LogicalConnectionState connection in runtimeConnections)
            {
                output.Append('\n').Append(connection.KnownIdentity.ToLowerInvariant()).Append(' ')
                    .Append(connection.CurrentOperation.ToString().ToUpperInvariant())
                    .Append(' ').Append(connection.CurrentOperationIndex + 1)
                    .Append('/').Append(connection.OperationCount).Append(' ');
                if (connection.IsComplete)
                {
                    output.Append("DONE  ").Append(connection.CompletedWork.ToString("0.#"))
                        .Append('/').Append(connection.CurrentTotalWork.ToString("0.#")).Append(" work units");
                    continue;
                }

                if (connection.IsPending)
                {
                    output.Append("PENDING  starts ")
                        .Append(connection.Definition.StartDelaySeconds.ToString("0.#")).Append(" s");
                    continue;
                }

                if (connection.IsTraversing)
                {
                    output.Append(connection.IsRerouting ? "REROUTING  " : "CONNECTING  ")
                        .Append(Mathf.RoundToInt(connection.RouteReveal * 100f))
                        .Append("% route");
                    continue;
                }

                if (connection.IsTransitioning)
                    output.Append("NEXT OP  ");
                output.Append(connection.CompletedWork.ToString("0.#")).Append('/')
                    .Append(connection.CurrentTotalWork.ToString("0.#")).Append(" WORK  ")
                    .Append(connection.AllocatedLoad.ToString("0.#")).Append('/')
                    .Append(connection.DesiredLoad.ToString("0.#")).Append(" LOAD  ")
                    .Append(Mathf.RoundToInt(connection.Satisfaction * 100f)).Append('%')
                    .Append("  [").Append(connection.TargetNode.NodeId).Append(']');
            }
            return output.ToString();
        }
    }
}
