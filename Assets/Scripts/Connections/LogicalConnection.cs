using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace Uptime.Connections
{
    [Serializable]
    public sealed class RouteNode
    {
        [SerializeField] private NodeView node;
        public NodeView Node => node;
        public RouteNode(NodeView value) { node = value; }
    }

    public enum OperationKind
    {
        Read,
        Write,
        Execute
    }

    public enum CompletionEffect { None, InfectionDelivery, ConditionApplication, PayloadLaunch,
        DuelSchedule }

    [Serializable]
    public sealed class PayloadLaunchSpec
    {
        [SerializeField] private string destinationNodeId;
        [SerializeField] private PayloadMotionProfile motionProfile;

        public string DestinationNodeId => destinationNodeId;
        public PayloadMotionProfile MotionProfile => motionProfile;
        public bool IsValid => !string.IsNullOrWhiteSpace(destinationNodeId) &&
            Enum.IsDefined(typeof(PayloadMotionProfile), motionProfile);

        public PayloadLaunchSpec(string destinationNodeId, PayloadMotionProfile motionProfile)
        {
            this.destinationNodeId = destinationNodeId;
            this.motionProfile = motionProfile;
        }

        public PayloadLaunchSpec Copy() => new PayloadLaunchSpec(destinationNodeId, motionProfile);
    }

    public enum InfectionKind { PhantomLoad, Blackout, Spawner, PayloadSpawner, Backdoor, Corruptor }

    [Serializable]
    public sealed class InfectionPayload
    {
        [SerializeField] private InfectionKind kind;
        [SerializeField] private float requestedLoad;
        [SerializeField] private float cadenceSeconds;

        public InfectionKind Kind => kind;
        public float RequestedLoad => requestedLoad;
        public float CadenceSeconds => cadenceSeconds;
        public bool IsValid => kind == InfectionKind.PhantomLoad ?
            requestedLoad > 0f && !float.IsNaN(requestedLoad) &&
            !float.IsInfinity(requestedLoad) && cadenceSeconds == 0f :
            kind == InfectionKind.Blackout || kind == InfectionKind.Backdoor || kind == InfectionKind.Corruptor ?
                requestedLoad == 0f && cadenceSeconds == 0f :
            (kind == InfectionKind.Spawner || kind == InfectionKind.PayloadSpawner) &&
            requestedLoad == 0f &&
            cadenceSeconds > 0f && !float.IsNaN(cadenceSeconds) &&
            !float.IsInfinity(cadenceSeconds);

        public InfectionPayload(InfectionKind kind, float requestedLoad)
        {
            if (kind != InfectionKind.PhantomLoad)
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (requestedLoad <= 0f || float.IsNaN(requestedLoad) ||
                float.IsInfinity(requestedLoad))
                throw new ArgumentOutOfRangeException(nameof(requestedLoad),
                    "Phantom LOAD requires a finite positive LOAD amount.");
            this.kind = kind;
            this.requestedLoad = requestedLoad;
        }

        public InfectionPayload(InfectionKind kind, float requestedLoad, float cadenceSeconds)
        {
            if (!Enum.IsDefined(typeof(InfectionKind), kind))
                throw new ArgumentOutOfRangeException(nameof(kind));
            if (kind == InfectionKind.PhantomLoad &&
                (requestedLoad <= 0f || float.IsNaN(requestedLoad) || float.IsInfinity(requestedLoad)))
                throw new ArgumentOutOfRangeException(nameof(requestedLoad));
            if ((kind == InfectionKind.Spawner || kind == InfectionKind.PayloadSpawner) &&
                (cadenceSeconds <= 0f || float.IsNaN(cadenceSeconds) || float.IsInfinity(cadenceSeconds)))
                throw new ArgumentOutOfRangeException(nameof(cadenceSeconds));
            if (kind != InfectionKind.PhantomLoad && requestedLoad != 0f ||
                kind != InfectionKind.Spawner && kind != InfectionKind.PayloadSpawner &&
                    cadenceSeconds != 0f)
                throw new ArgumentException("Infection parameters do not match the kind.");
            this.kind = kind;
            this.requestedLoad = requestedLoad;
            this.cadenceSeconds = cadenceSeconds;
        }

        public InfectionPayload Copy() => new InfectionPayload(kind, requestedLoad, cadenceSeconds);
    }

    public sealed class NodeInfection
    {
        public NodeInfection(NodeResources target, InfectionPayload payload, float appliedAtSeconds,
            string sourceConnectionId, int sourceOperationIndex, string tableId = null)
        {
            TableId = payload.Kind == InfectionKind.Corruptor ? tableId : null;
            Target = target;
            Payload = payload.Copy();
            AppliedAtSeconds = appliedAtSeconds;
            SourceConnectionId = sourceConnectionId;
            SourceOperationIndex = sourceOperationIndex;
            NextSpawnAtSeconds = payload.Kind == InfectionKind.Spawner ||
                payload.Kind == InfectionKind.PayloadSpawner ?
                appliedAtSeconds + payload.CadenceSeconds : 0f;
        }

        public NodeResources Target { get; }
        public InfectionPayload Payload { get; }
        public float AppliedAtSeconds { get; }
        public string SourceConnectionId { get; }
        public int SourceOperationIndex { get; }
        public float NextSpawnAtSeconds { get; internal set; }
        public string TableId { get; }
        public float CorruptorProductiveWork { get; internal set; }
        public float CorruptorWear { get; internal set; }
    }

    public sealed class ConnectionEffectOccurrence
    {
        public ConnectionEffectOccurrence(CompletionEffect type, string connectionId,
            int operationIndex, string targetNodeId, float timeSeconds,
            InfectionPayload payload = null, ConditionPayload conditionPayload = null,
            PayloadLaunchSpec launchSpec = null)
        {
            Type = type;
            ConnectionId = connectionId;
            OperationIndex = operationIndex;
            TargetNodeId = targetNodeId;
            TimeSeconds = timeSeconds;
            Payload = payload?.Copy();
            ConditionPayload = conditionPayload?.Copy();
            LaunchSpec = launchSpec?.Copy();
        }

        public CompletionEffect Type { get; }
        public string ConnectionId { get; }
        public int OperationIndex { get; }
        public string TargetNodeId { get; }
        public float TimeSeconds { get; }
        public InfectionPayload Payload { get; }
        public ConditionPayload ConditionPayload { get; }
        public PayloadLaunchSpec LaunchSpec { get; }
        public string LaunchedPayloadId { get; internal set; }
        // Filled by the host before publishing the existing completion occurrence.
        public bool? InfectionApplied { get; internal set; }
    }

    [Serializable]
    public sealed class PlannedOperationLog
    {
        [SerializeField, Range(0f, 1f)] private float workFraction;
        [SerializeField] private string activity;
        [SerializeField] private string result;

        public float WorkFraction => workFraction;
        public string Activity => activity;
        public string Result => result;

        public PlannedOperationLog(float workFraction, string activity, string result = null)
        {
            if (float.IsNaN(workFraction) || float.IsInfinity(workFraction) ||
                workFraction < 0f || workFraction > 1f)
                throw new ArgumentOutOfRangeException(nameof(workFraction));
            this.workFraction = workFraction;
            this.activity = activity;
            this.result = result;
        }

        public PlannedOperationLog Copy() => new PlannedOperationLog(workFraction, activity, result);
    }

    // Only this earned observation is exposed to future terminal presentation.
    public sealed class EmittedConnectionLog
    {
        public EmittedConnectionLog(string connectionId, int sequence, int operationIndex,
            OperationKind operation, int authoredIndex, float timeSeconds,
            float workThreshold, string activity, string result)
        {
            ConnectionId = connectionId; Sequence = sequence;
            OperationIndex = operationIndex; Operation = operation;
            AuthoredIndex = authoredIndex; TimeSeconds = timeSeconds;
            WorkThreshold = workThreshold; Activity = activity; Result = result;
        }

        public string ConnectionId { get; }
        public int Sequence { get; }
        public int OperationIndex { get; }
        public OperationKind Operation { get; }
        public int AuthoredIndex { get; }
        public float TimeSeconds { get; }
        public float WorkThreshold { get; }
        public string Activity { get; }
        public string Result { get; }
    }

    [Serializable]
    public sealed class OperationStage
    {
        [SerializeField] private OperationKind operation;
        [SerializeField] private NodeView intendedDestination;
        [SerializeField, Min(0f)] private float totalWork;
        [SerializeField, Min(0f)] private float desiredLoad = 5f;
        [SerializeField] private string activityDescription;
        [SerializeField] private CompletionEffect completionEffect;
        [SerializeField] private InfectionPayload infectionPayload;
        [SerializeField] private ConditionPayload conditionPayload;
        [SerializeField] private PayloadLaunchSpec launchSpec;
        [SerializeField] private TimedModifierBehaviorDefinition[] behaviors;
        [SerializeField] private PlannedOperationLog[] plannedLogs;
        [SerializeField] private DatabaseBehavior databaseBehavior;
        public DatabaseBehavior DatabaseBehavior => databaseBehavior;

        public OperationKind Operation => operation;
        public NodeView IntendedDestination => intendedDestination;
        public float TotalWork => Mathf.Max(0f, totalWork);
        public float DesiredLoad => Mathf.Max(0f, desiredLoad);
        public string ActivityDescription => activityDescription;
        public CompletionEffect EffectOnCompletion => completionEffect;
        public InfectionPayload InfectionPayload => infectionPayload;
        public ConditionPayload ConditionPayload => conditionPayload;
        public PayloadLaunchSpec LaunchSpec => launchSpec;
        public TimedModifierBehaviorDefinition[] Behaviors => behaviors ?? Array.Empty<TimedModifierBehaviorDefinition>();
        public PlannedOperationLog[] PlannedLogs => plannedLogs ?? Array.Empty<PlannedOperationLog>();
        public OperationStage() { }
        public OperationStage(OperationKind kind, float work, float load, string description,
            CompletionEffect effect = CompletionEffect.None,
            TimedModifierBehaviorDefinition[] behaviors = null,
            InfectionPayload payload = null, ConditionPayload condition = null,
            PayloadLaunchSpec launch = null,
            PlannedOperationLog[] logs = null, NodeView intendedDestination = null, DatabaseBehavior databaseBehavior = null)
        { this.intendedDestination = intendedDestination; operation = kind; totalWork = work; desiredLoad = load; activityDescription = description;
            completionEffect = effect; this.behaviors = CopyBehaviors(behaviors);
            infectionPayload = effect == CompletionEffect.InfectionDelivery ?
                (payload ?? new InfectionPayload(InfectionKind.PhantomLoad, 8f)).Copy() : null;
            conditionPayload = effect == CompletionEffect.ConditionApplication ? condition?.Copy() : null;
            launchSpec = effect == CompletionEffect.PayloadLaunch ? launch?.Copy() : null;
            plannedLogs = CopyLogs(logs); this.databaseBehavior = databaseBehavior?.Copy(); }

        internal static PlannedOperationLog[] CopyLogs(PlannedOperationLog[] source)
        {
            if (source == null || source.Length == 0) return Array.Empty<PlannedOperationLog>();
            var result = new PlannedOperationLog[source.Length];
            for (int i = 0; i < result.Length; i++) result[i] = source[i]?.Copy();
            return result;
        }

        internal static TimedModifierBehaviorDefinition[] CopyBehaviors(
            TimedModifierBehaviorDefinition[] source)
        {
            if (source == null || source.Length == 0) return Array.Empty<TimedModifierBehaviorDefinition>();
            var result = new TimedModifierBehaviorDefinition[source.Length];
            for (int i = 0; i < result.Length; i++) result[i] = source[i]?.Copy();
            return result;
        }
    }

    public enum BusinessImportance { Ordinary, Important }

    [Serializable]
    public sealed class LogicalConnectionDefinition
    {
        [SerializeField] private string connectionId;
        [SerializeField] private string profileId;
        [SerializeField] private bool isHostile;
        [SerializeField] private BusinessImportance importance;
        public float ImportanceSelectionRoll { get; private set; } = -1f;
        public float ImportanceSelectionChance { get; private set; }
        public BusinessImportance Importance => importance;
        [SerializeField] private string claimedPurpose;
        [SerializeField] private string activityDescription;
        [SerializeField] private OperationKind currentOperation;
        [SerializeField] private RouteNode[] route;
        [SerializeField, Min(0f)] private float totalWork;
        [FormerlySerializedAs("desiredWorkRate")]
        [SerializeField, Min(0f), Tooltip("Requested LOAD; productive WORK also depends on the effective WORK rate multiplier.")]
        private float desiredLoad = 5f;
        [SerializeField, Min(0f), Tooltip("Seconds after simulation start before this connection is established.")]
        private float startDelaySeconds;
        [SerializeField, Tooltip("Ordered operation arc. Empty preserves the legacy single-operation fields above.")]
        private OperationStage[] operations;
        [SerializeField] private TimedModifierBehaviorDefinition[] connectionBehaviors;
        [SerializeReference] private LoaderAttackPlan loaderAttack;
        [SerializeField] private bool naturalLoadNoise;
        [SerializeField] private int naturalLoadSeed;
        [SerializeField, Min(0f)] private float identityHopSeconds;
        [SerializeField] private int identitySeed;
        [SerializeField] private ConnectionIdentityMode identityMode;

        public string ConnectionId => connectionId;
        public JobsConnectionSpec Jobs { get; private set; }
        public bool AuthDisruption { get; private set; }
        public string UserId => Jobs?.User ?? UserIdentity.Assign(ProfileId, ConnectionId, NaturalLoadSeed, IsHostile);
        public string ProfileId => profileId;
        // Generated plans carry pre-workload-scaling credit; authored definitions calculate it from their operations.
        public double? BusinessWorkValue { get; private set; }
        public bool IsHostile => isHostile;
        public string ClaimedPurpose => claimedPurpose;
        public string ActivityDescription => activityDescription;
        public OperationKind CurrentOperation => currentOperation;
        public RouteNode[] Route => route;
        public NodeView TargetNode => route != null && route.Length > 0 ? route[route.Length - 1]?.Node : null;
        public float TotalWork => Mathf.Max(0f, totalWork);
        public float DesiredLoad => Mathf.Max(0f, desiredLoad);
        public float StartDelaySeconds => Mathf.Max(0f, startDelaySeconds);
        public int OperationCount => operations != null && operations.Length > 0 ? operations.Length : 1;
        public OperationKind OperationAt(int index) => HasArc ? StageAt(index).Operation : currentOperation;
        public DatabaseBehavior DatabaseBehaviorAt(int index) => HasArc ? StageAt(index).DatabaseBehavior : null;
        public NodeView DestinationAt(int index) => HasArc ? StageAt(index).IntendedDestination ?? TargetNode : TargetNode;
        public float WorkAt(int index) => HasArc ? StageAt(index).TotalWork : TotalWork;
        public float LoadAt(int index) => HasArc ? StageAt(index).DesiredLoad : DesiredLoad;
        public string ActivityAt(int index) => HasArc ? StageAt(index).ActivityDescription : activityDescription;
        public CompletionEffect EffectAt(int index) => HasArc ? StageAt(index).EffectOnCompletion :
            CompletionEffect.None;
        public InfectionPayload PayloadAt(int index) => HasArc ? StageAt(index).InfectionPayload : null;
        public ConditionPayload ConditionAt(int index) => HasArc ? StageAt(index).ConditionPayload : null;
        public PayloadLaunchSpec LaunchAt(int index) => HasArc ? StageAt(index).LaunchSpec : null;
        public TimedModifierBehaviorDefinition[] ConnectionBehaviors =>
            connectionBehaviors ?? Array.Empty<TimedModifierBehaviorDefinition>();
        public LoaderAttackPlan LoaderAttack => loaderAttack;
        public bool NaturalLoadNoise => naturalLoadNoise;
        public int NaturalLoadSeed => naturalLoadSeed;
        public float IdentityHopSeconds => identityHopSeconds;
        public int IdentitySeed => identitySeed;
        public ConnectionIdentityMode IdentityMode => identityMode == ConnectionIdentityMode.Normal &&
            identityHopSeconds > 0f ? ConnectionIdentityMode.ContinuousHopping : identityMode;
        public TimedModifierBehaviorDefinition[] BehaviorsAt(int index) => HasArc ?
            StageAt(index).Behaviors : Array.Empty<TimedModifierBehaviorDefinition>();
        public PlannedOperationLog[] PlannedLogsAt(int index) => HasArc ?
            StageAt(index).PlannedLogs : Array.Empty<PlannedOperationLog>();
        private bool HasArc => operations != null && operations.Length > 0;
        private OperationStage StageAt(int index) => operations[index] ??
            throw new InvalidOperationException($"Connection {connectionId} has an empty operation stage.");

        public static LogicalConnectionDefinition FromPlan(ConnectionSpawnPlan plan)
        {
            var result = new LogicalConnectionDefinition
            {
                Jobs = plan.Jobs, AuthDisruption = plan.AuthDisruption,
                connectionId = plan.ConnectionId,
                profileId = plan.ProfileId,
                BusinessWorkValue = plan.BusinessWorkValue,
                isHostile = plan.IsHostile, importance = plan.Importance,
                ImportanceSelectionRoll = plan.ImportanceSelectionRoll,
                ImportanceSelectionChance = plan.ImportanceSelectionChance,
                claimedPurpose = plan.ClaimedPurpose,
                activityDescription = plan.Operations[0].ActivityDescription,
                currentOperation = plan.Operations[0].Operation,
                route = new RouteNode[plan.Route.Length],
                operations = new OperationStage[plan.Operations.Length],
                connectionBehaviors = OperationStage.CopyBehaviors(plan.ConnectionBehaviors),
                loaderAttack = plan.LoaderAttack?.Copy(),
                naturalLoadNoise = plan.NaturalLoadNoise,
                naturalLoadSeed = plan.NaturalLoadSeed,
                identityHopSeconds = plan.IdentityHopSeconds,
                identitySeed = plan.IdentitySeed,
                identityMode = plan.IdentityMode
            };
            for (int i = 0; i < result.route.Length; i++) result.route[i] = new RouteNode(plan.Route[i]);
            for (int i = 0; i < result.operations.Length; i++)
            {
                OperationStage stage = plan.Operations[i];
                result.operations[i] = new OperationStage(stage.Operation, stage.TotalWork,
                    stage.DesiredLoad, stage.ActivityDescription, stage.EffectOnCompletion,
                    stage.Behaviors, stage.InfectionPayload, stage.ConditionPayload, stage.LaunchSpec,
                    stage.PlannedLogs, stage.IntendedDestination, stage.DatabaseBehavior);
            }
            return result;
        }

        internal void ClampNonnegative()
        {
            totalWork = TotalWork;
            desiredLoad = DesiredLoad;
            startDelaySeconds = StartDelaySeconds;
        }
    }

    public enum Lifecycle
    {
        Pending,
        Connecting,
        Active,
        Complete,
        Rerouting,
        Suspended
    }

    public enum ConnectionResolution { Completed, Killed, Canceled, Withdrawn, TimedOut }
    public enum ConnectionTerminationCause { None, Player, Blackout, Isolation, AttackerWithdrawal, ServiceTimeout, AccountDisabled, TaskDeadline }

    public enum LoadPerformance
    {
        AtSpeed,
        Slowed,
        Stalled
    }

    // Runtime state belongs to the fixed-step simulation, never to a view.
    public sealed class LogicalConnectionState
    {
        internal LogicalConnectionState(LogicalConnectionDefinition definition,
            PhysicalLinkReference[] routeLinks, NodeResources targetResources, int importantFailureUnits = 3)
        {
            Definition = definition;
            UserId = definition.UserId;
            if (definition.IsHostile && definition.Importance != BusinessImportance.Ordinary)
                throw new ArgumentException("Hostile connections cannot be IMPORTANT.");
            if (importantFailureUnits < 1) throw new ArgumentOutOfRangeException(nameof(importantFailureUnits));
            if (!Enum.IsDefined(typeof(BusinessImportance), definition.Importance)) throw new ArgumentException("Invalid business importance.");
            Importance = definition.Importance;
            BusinessFailureCost = definition.IsHostile ? 0 : Importance == BusinessImportance.Important ? importantFailureUnits : 1;
            if (definition.BusinessWorkValue.HasValue) BusinessWorkValue = definition.BusinessWorkValue.Value;
            else for (int i = 0; i < definition.OperationCount; i++)
                BusinessWorkValue += ConnectionSpawnPlan.CreditFor(definition.WorkAt(i), definition.LoadAt(i));
            if (double.IsNaN(BusinessWorkValue) || double.IsInfinity(BusinessWorkValue) || BusinessWorkValue <= 0)
                throw new InvalidOperationException("Shift credit must be finite and positive.");
            RouteLinks = routeLinks;
            Route = definition.Route;
            TargetResources = targetResources;
            operationRoutes = new OperationRouteResolution[definition.OperationCount];
            deliveredEffects = new bool[definition.OperationCount];
            logMilestones = new LogMilestone[definition.OperationCount][];
            nextLogMilestone = new int[definition.OperationCount];
            for (int operationIndex = 0; operationIndex < definition.OperationCount; operationIndex++)
            {
                PlannedOperationLog[] source = definition.PlannedLogsAt(operationIndex);
                var milestones = new List<LogMilestone>(source.Length);
                for (int authoredIndex = 0; authoredIndex < source.Length; authoredIndex++)
                    if (source[authoredIndex] != null)
                        milestones.Add(new LogMilestone(source[authoredIndex].Copy(),
                            authoredIndex, definition.WorkAt(operationIndex)));
                milestones.Sort((a, b) =>
                {
                    int byWork = a.Threshold.CompareTo(b.Threshold);
                    return byWork != 0 ? byWork : a.AuthoredIndex.CompareTo(b.AuthoredIndex);
                });
                logMilestones[operationIndex] = milestones.ToArray();
            }
            Behaviors = new ConnectionBehaviorRuntime(definition);
            for (int index = 0; index < definition.OperationCount; index++)
                if (definition.IsHostile &&
                    definition.EffectAt(index) == CompletionEffect.InfectionDelivery)
                { IsInfector = true; break; }
            Identity = new ConnectionIdentityRuntime(definition.ConnectionId,
                definition.IdentityHopSeconds, definition.IdentitySeed, definition.IdentityMode);
            Lifecycle = definition.StartDelaySeconds > 0f ? Lifecycle.Pending : Lifecycle.Connecting;
        }

        public BusinessImportance Importance { get; }
        public bool IsImportant => Importance == BusinessImportance.Important;
        public int BusinessFailureCost { get; }

        // Fixed sum of base operation WORK / LOAD, including sampled anomalies, before workload scaling/runtime modifiers.
        public double BusinessWorkValue { get; }

        private readonly bool[] deliveredEffects;
        private readonly LogMilestone[][] logMilestones;
        private readonly int[] nextLogMilestone;
        private readonly List<EmittedConnectionLog> emittedLogs = new List<EmittedConnectionLog>();
        public IReadOnlyList<EmittedConnectionLog> EmittedLogs => emittedLogs;

        private readonly struct LogMilestone
        {
            public LogMilestone(PlannedOperationLog entry, int authoredIndex, float baseWork)
            { Entry = entry; AuthoredIndex = authoredIndex; Threshold = baseWork * entry.WorkFraction; }
            public PlannedOperationLog Entry { get; }
            public int AuthoredIndex { get; }
            public float Threshold { get; }
        }

        internal void EmitReachedLogs(float previousWork, float reachedWork, float timeSeconds,
            Action<EmittedConnectionLog> onEmitted)
        {
            if (!IsActive || CompletedWork <= previousWork) return;
            int operationIndex = CurrentOperationIndex;
            LogMilestone[] milestones = logMilestones[operationIndex];
            while (nextLogMilestone[operationIndex] < milestones.Length &&
                milestones[nextLogMilestone[operationIndex]].Threshold * WorkMultiplier <= reachedWork)
            {
                LogMilestone milestone = milestones[nextLogMilestone[operationIndex]++];
                var emitted = new EmittedConnectionLog(ConnectionId, emittedLogs.Count + 1,
                    operationIndex, Definition.OperationAt(operationIndex), milestone.AuthoredIndex,
                    timeSeconds, milestone.Threshold * WorkMultiplier, milestone.Entry.Activity,
                    milestone.Entry.Result);
                emittedLogs.Add(emitted);
                onEmitted?.Invoke(emitted);
            }
        }

        public LogicalConnectionDefinition Definition { get; }
        public NodeResources TargetResources { get; private set; }
        public RouteNode[] Route { get; private set; }
        private readonly OperationRouteResolution[] operationRoutes;
        public OperationRouteResolution Routing => operationRoutes[CurrentOperationIndex];
        public int RouteRevision { get; private set; }
        public NodeView OperationDestinationAt(int index) => operationRoutes[index]?.Target.View ?? Definition.DestinationAt(index);
        public float WorkMultiplier => Routing?.WorkMultiplier ?? 1f;
        public float LoadMultiplier => Routing?.LoadMultiplier ?? 1f;
        public bool IsCached => Routing?.Cached ?? false;
        private readonly List<DatabaseAccess> databaseAccesses = new();
        public IReadOnlyList<DatabaseAccess> DatabaseAccesses => databaseAccesses;
        internal DatabaseAccess DatabaseAccessAt(int index, NodeView target) => databaseAccesses.Find(a => a.OperationIndex == index && a.Database.Resources.View == target);
        internal void CommitRoute(OperationRouteResolution resolved, bool replace = false)
        {
            if (!replace && operationRoutes[CurrentOperationIndex] != null) throw new InvalidOperationException("Operation route is already committed.");
            operationRoutes[CurrentOperationIndex] = resolved;
            Route = resolved.Route; RouteLinks = resolved.Links; TargetResources = resolved.Target;
            if (resolved.DatabaseAccess != null && !databaseAccesses.Contains(resolved.DatabaseAccess)) databaseAccesses.Add(resolved.DatabaseAccess);
            RouteRevision++;
        }
        public ConnectionBehaviorRuntime Behaviors { get; }
        public ConnectionIdentityRuntime Identity { get; }
        internal PhysicalLinkReference[] RouteLinks { get; private set; }
        public IReadOnlyList<PhysicalLinkReference> CurrentRouteLinks => RouteLinks;
        public string ConnectionId => Definition.ConnectionId;
        public string KnownIdentity => Identity.KnownIdentity;
        public bool IsHostile => Definition.IsHostile;
        public int CurrentOperationIndex { get; internal set; }
        public int OperationCount => Definition.OperationCount;
        public OperationKind CurrentOperation => Definition.OperationAt(CurrentOperationIndex);
        public float BaseWork => Definition.WorkAt(CurrentOperationIndex) * WorkMultiplier;
        public float BaseLoad => Definition.LoadAt(CurrentOperationIndex) * LoadMultiplier;
        public float NaturalLoadDelta { get; internal set; }
        public float OperationStartedAtSeconds { get; internal set; }
        internal bool CurrentOperationStarted { get; set; }
        internal bool CacheReevaluationPending { get; set; }
        public float CurrentTotalWork => Behaviors.EffectiveWork(CurrentOperationIndex) * WorkMultiplier;
        public float TableEfficiency => Routing?.DatabaseAccess?.Table.Efficiency ?? 1f;
        public float DesiredLoad => TableEfficiency == 0 ? 0 : Behaviors.EffectiveLoad(CurrentOperationIndex) * LoadMultiplier;
        public float ProductiveRequestedLoad => TableEfficiency == 0 ? 0 : Behaviors.EffectiveProductiveLoad(CurrentOperationIndex) * LoadMultiplier;
        public float NonproductiveRequestedLoad => TableEfficiency == 0 ? 0 : Behaviors.EffectiveNonproductiveLoad(CurrentOperationIndex) * LoadMultiplier;
        public float ProductiveAllocatedLoad
        {
            get
            {
                float total = DesiredLoad;
                if (total <= 0f) return 0f;
                // Keep the legacy numerical path exact when all demand is productive.
                return NonproductiveRequestedLoad == 0f ? AllocatedLoad :
                    ProductiveRequestedLoad * (AllocatedLoad / total);
            }
        }
        public string ActivityDescription => Definition.ActivityAt(CurrentOperationIndex);
        public NodeView TargetNode => TargetResources.View;
        public float CompletedWork { get; internal set; }
        public float RemainingWork => Mathf.Max(0f, CurrentTotalWork - CompletedWork);
        public float AllocatedLoad { get; internal set; }
        internal float BackdoorWorkFactor { get; set; } = 1f;
        // Scope is a plan property: every operation of a hostile delivery carrier qualifies.
        internal bool IsInfector { get; }
        public float EffectiveWorkRateMultiplier =>
            Behaviors.EffectiveWorkRateMultiplier(CurrentOperationIndex) * BackdoorWorkFactor * TableEfficiency;
        public float AllocationWeight { get; internal set; } = 1f;
        public string AllocationPolicyNodeId { get; internal set; }
        internal float SegmentWorkRate { get; set; }
        internal float SegmentDesiredLoad { get; set; }
        public float ActualWorkRate
        {
            get
            {
                float rate = ProductiveAllocatedLoad * EffectiveWorkRateMultiplier;
                if (float.IsNaN(rate) || float.IsInfinity(rate))
                    throw new InvalidOperationException("Actual WORK rate must be finite.");
                return rate;
            }
        }
        public float Satisfaction => IsComplete ? 1f : !IsActive || IsTransitioning ? 0f : DesiredLoad > 0f ?
            AllocatedLoad / DesiredLoad : 0f;
        public bool IsTransitioning { get; internal set; }
        internal SimulationHost OwnerHost;
        public bool UserVisible => OwnerHost?.UserLookupAvailable == true;
        public bool AccountsBusiness { get; internal set; } = true;
        public string UserId { get; }
        public bool SchedulerControlled => Definition.Jobs?.Kind == "execution";
        public bool IsSuspended => Lifecycle == Lifecycle.Suspended;
        public bool IsDemanding => IsActive && !IsTransitioning;
        public LoadPerformance Performance => IsComplete || IsTransitioning ? LoadPerformance.AtSpeed :
            AllocatedLoad <= 0.0001f ? LoadPerformance.Stalled :
            Satisfaction >= 0.98f ? LoadPerformance.AtSpeed : LoadPerformance.Slowed;
        public Lifecycle Lifecycle { get; internal set; }
        public bool IsPending => Lifecycle == Lifecycle.Pending;
        public bool IsConnecting => Lifecycle == Lifecycle.Connecting;
        public bool IsRerouting => Lifecycle == Lifecycle.Rerouting;
        public bool IsTraversing => IsConnecting || IsRerouting;
        public bool IsLive => IsActive || IsTraversing;
        public OperationRouteTransition RouteTransition { get; internal set; }
        public bool IsComplete => Lifecycle == Lifecycle.Complete;
        public bool IsNormalDeparture => Resolution == ConnectionResolution.Completed ||
            Resolution == ConnectionResolution.Withdrawn;
        public bool IsActive => Lifecycle == Lifecycle.Active;
        public float EstablishedAtSeconds { get; internal set; }
        public bool HasEstablished { get; internal set; }
        public float SpawnedAtSeconds { get; internal set; }
        public float LinkTravelElapsedSeconds { get; internal set; }
        public int ReachedRouteNodeIndex { get; internal set; }
        public float RouteReveal => IsActive ? 1f :
            Mathf.Clamp01((ReachedRouteNodeIndex +
                (RouteLinks.Length > ReachedRouteNodeIndex ? LinkTravelElapsedSeconds /
                    Mathf.Max(0.001f, TravelSecondsPerLink) : 0f)) /
                Mathf.Max(1, RouteLinks.Length));
        public float TravelSecondsPerLink { get; internal set; } = 0.6f;
        public float ResolvedAtSeconds { get; internal set; }
        public ConnectionResolution? Resolution { get; internal set; }
        public ConnectionTerminationCause TerminationCause { get; internal set; }
        public Lifecycle TerminationPhase { get; internal set; }
        public string FailureNodeId { get; internal set; }
        public float HealthPenaltyAmount { get; internal set; }
        public float LoaderActivatedAtSeconds { get; internal set; } = -1f;
        public float LoaderWithdrawAtSeconds { get; internal set; } = -1f;
        // Service evidence is retained with the resolved connection for later evaluation systems.
        public float HealthNominalDurationSeconds { get; internal set; }
        public float HealthDeadlineSeconds { get; internal set; }
        public bool HealthWasSubstantiallySlowed { get; internal set; }
        public bool HealthBecameLate { get; internal set; }

        public bool HasServiceTarget { get; internal set; }
        public float ServiceNominalDurationSeconds { get; internal set; }
        public float ServiceBudgetSeconds { get; internal set; }
        public float ServiceDeadlineSeconds { get; internal set; }
        public float ServiceRemainingSeconds { get; private set; }
        public float ProjectedServiceSeconds { get; private set; }
        public bool AtRisk { get; internal set; }
        public int CompletedOperationCount { get; private set; }
        public float TerminationRequiredWork { get; internal set; }
        public string ServiceExplanation => !HasEstablished ? "SERVICE starts on establishment" :
            $"SERVICE {ServiceRemainingSeconds:0.0}s left / {ServiceBudgetSeconds:0.0}s budget\n" +
            (float.IsPositiveInfinity(ProjectedServiceSeconds) ? "Projection: no productive rate" :
                $"Est. {ProjectedServiceSeconds:0.0}s (rate + nominal future)");

        internal void UpdateServiceDanger(float time)
        {
            if (!HasServiceTarget || !HasEstablished || IsComplete) { AtRisk = false; return; }
            ServiceRemainingSeconds = Mathf.Max(0f, ServiceDeadlineSeconds - time);
            // A held transition has not started the next operation: estimate it nominally.
            float projected = IsTraversing ?
                Mathf.Max(0f, (RouteLinks.Length - ReachedRouteNodeIndex) * TravelSecondsPerLink - LinkTravelElapsedSeconds) + NominalOperationSeconds(CurrentOperationIndex) : IsTransitioning ?
                NominalOperationSeconds(CurrentOperationIndex) : RemainingWork <= .0001f ? 0f :
                ActualWorkRate > 0f ? RemainingWork / ActualWorkRate : float.PositiveInfinity;
            for (int i = CurrentOperationIndex + 1; i < OperationCount; i++)
                projected += NominalOperationSeconds(i);
            ProjectedServiceSeconds = projected;
            AtRisk = projected > ServiceRemainingSeconds + .0001f;
        }

        private float NominalOperationSeconds(int index) => Definition.LoadAt(index) > 0f ?
            Definition.WorkAt(index) * (operationRoutes[index]?.WorkMultiplier ?? 1f) / (Definition.LoadAt(index) * (operationRoutes[index]?.LoadMultiplier ?? 1f)) :
            Definition.WorkAt(index) > 0f ? float.PositiveInfinity : 0f;

        internal ConnectionEffectOccurrence OnWorkCompleted(int operationIndex, float timeSeconds)
        {
            CompletionEffect effect = Definition.EffectAt(operationIndex);
            if (effect == CompletionEffect.None || deliveredEffects[operationIndex]) return null;
            deliveredEffects[operationIndex] = true;
            return new ConnectionEffectOccurrence(effect, ConnectionId, operationIndex,
                TargetNode.NodeId, timeSeconds, Definition.PayloadAt(operationIndex),
                Definition.ConditionAt(operationIndex), Definition.LaunchAt(operationIndex));
        }

        internal void FinishOperation()
        {
            CompletedOperationCount++;
            CurrentOperationStarted = false;
            CacheReevaluationPending = false;
            CompletedWork = Mathf.Max(CompletedWork, CurrentTotalWork);
            AllocatedLoad = 0f;
            if (CurrentOperationIndex + 1 == OperationCount)
                Lifecycle = Lifecycle.Complete;
            else
            {
                CurrentOperationIndex++;
                CompletedWork = 0f;
                IsTransitioning = true;
            }
        }

        internal bool Uses(PhysicalLinkReference link)
        {
            foreach (PhysicalLinkReference routeLink in RouteLinks)
                if (routeLink == link)
                    return true;
            return false;
        }
    }
}
