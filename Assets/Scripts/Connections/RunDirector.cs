using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Uptime.Connections
{
    public enum RunTopology { Small, Advanced }
    public enum RunTopologyPolicy { ExpandAtShiftThree, FixedSmall, FixedAdvanced }
    public enum EmploymentMode { ActiveShift, Finalizing, Preparation, EmploymentEnded }

    [Serializable] public sealed class ShiftSettings
    {
        public int shiftNumber, shiftSeed;
        public RunTopology topology;
        public float creditTarget, legitimateMeanSeconds, hostileMeanSeconds;
        public float eventGapMinSeconds, eventGapMaxSeconds;
        public float legitimateMultiplier, hostileMultiplier, eventMultiplier, creditMultiplier;
    }

    [Serializable] public sealed class EmploymentShiftSummary
    {
        public int shiftNumber;
        public ShiftSnapshot result;
        public ShiftDiagnostics diagnostics;
        public double totalUptimeSeconds;
        public string topologyStateId, topologySelectedOfferId;
        public string[] topologyAvailableOffers;
    }

    [Serializable] public sealed class ShiftDiagnostics
    {
        public int ordinaryArrivals, ordinaryAdmissions, eventRequests;
        public int hostileOpportunities, hostileActivities;
        public int peakActiveConnections;
        public float peakRequestedLoad, peakLoadShortfall;
    }

    [Serializable] public sealed class RunState
    {
        public string runId;
        public int runSeed, currentShift;
        public bool developerLaterStart;
        public double totalUptimeSeconds;
        public RunTopology topology;
        public string topologyTreeSeed, topologyStateId, topologySelectedOfferId;
        public string[] topologyAvailableOffers;
        public List<EmploymentShiftSummary> completed = new();
    }

    [Serializable] public sealed class RunConfiguration
    {
        public int startingShiftNumber = 1, fixedRunSeed = 1701;
        public bool randomizeRunSeed = true;
        public float legitimateGrowth = .10f, hostileGrowth = .25f, eventGrowth = 0f, creditGrowth = .25f;
        public RunTopologyPolicy topologyPolicy;
    }

    // Scene-owned coordinator. Only the small run state travels between authored scenes.
    [DefaultExecutionOrder(-1100)]
    public sealed class RunDirector : MonoBehaviour
    {
        [SerializeField] private bool runEnabled;
        [SerializeField] private bool topologyProgressionEnabled;
        [SerializeField] private TopologyTreeChoice topologyTreeOverride = TopologyTreeChoice.FromRunSeed;
        [SerializeField] private RunConfiguration configuration = new();
        [SerializeField] private Terminal terminal;
        private SimulationHost host;
        private ConnectionTrafficDirector traffic;
        private CompanyOperationsDirector company;
        private ConnectionsRunRecorder recorder;
        private TopologySnapshotHarness snapshotHarness;
        private ShiftSnapshot lastResult;
        private ShiftDiagnostics diagnostics;
        private bool confirmationReleased;
        private bool initialized;
        private string previewStateId;
        private static Transfer pendingTransfer;

        private sealed class Transfer
        {
            public RunState state;
            public RunConfiguration configuration;
            public bool startActive;
            public ShiftSnapshot lastResult;
            public bool topologyProgressionEnabled;
            public TopologyTreeChoice topologyTreeOverride;
            public string previewStateId;
        }

        public RunState State { get; private set; }
        public ShiftSettings CurrentSettings { get; private set; }
        public EmploymentMode Mode { get; private set; }
        public bool RunEnabled => runEnabled;
        public bool TopologyProgressionEnabled => pendingTransfer?.topologyProgressionEnabled ??
            (runEnabled && topologyProgressionEnabled);
        public TopologyTreeChoice TopologyTreeOverride => topologyTreeOverride;
        public string TopologyTreeSeed => State?.topologyTreeSeed;
        public string TopologyBindingStateId => pendingTransfer?.previewStateId ??
            pendingTransfer?.state?.topologyStateId ?? previewStateId ?? State?.topologyStateId ?? "r";
        public bool IsActiveShift => !runEnabled || Mode == EmploymentMode.ActiveShift;
        public double CumulativeUptimeAtShiftStart => State == null ? 0 : State.totalUptimeSeconds;
        public RunConfiguration Configuration => configuration;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearTransfer() => pendingTransfer = null;

        private void Awake()
        {
            host = GetComponent<SimulationHost>();
            traffic = GetComponent<ConnectionTrafficDirector>();
            company = GetComponent<CompanyOperationsDirector>();
            recorder = GetComponent<ConnectionsRunRecorder>();
            snapshotHarness = GetComponent<TopologySnapshotHarness>();
            if (pendingTransfer != null)
            {
                runEnabled = true;
                topologyProgressionEnabled = pendingTransfer.topologyProgressionEnabled;
                topologyTreeOverride = pendingTransfer.topologyTreeOverride;
                State = pendingTransfer.state;
                configuration = pendingTransfer.configuration;
                initialized = pendingTransfer.startActive;
                lastResult = pendingTransfer.lastResult;
                previewStateId = pendingTransfer.previewStateId;
                pendingTransfer = null;
            }
            if (runEnabled && topologyProgressionEnabled)
            {
                if (State == null)
                {
                    ValidateConfiguration(configuration);
                    State = NewRunState();
                    initialized = true;
                }
                if (string.IsNullOrEmpty(State.topologyTreeSeed))
                    State.topologyTreeSeed = TopologyTreeCatalog.Select(State.runSeed, topologyTreeOverride)
                        .ToString(CultureInfo.InvariantCulture);
                if (string.IsNullOrEmpty(State.topologyStateId))
                {
                    State.topologyStateId = "r";
                    State.topologyAvailableOffers = Array.Empty<string>();
                }
            }
            if (runEnabled && host != null) host.RunFinished += OnShiftFinished;
        }

        private void Start()
        {
            if (!runEnabled) return;
            if (topologyProgressionEnabled && (snapshotHarness == null || snapshotHarness.Tree == null))
                throw new InvalidOperationException("Topology progression requires the pinned snapshot tree scene.");
            if (State == null)
            {
                ValidateConfiguration(configuration);
                State = NewRunState();
                initialized = true;
            }
            if (topologyProgressionEnabled && State.topologyTreeSeed != snapshotHarness.Tree.Seed)
                throw new InvalidOperationException("Selected topology tree does not match the employment run.");
            CurrentSettings = Resolve(configuration, State.runSeed, State.currentShift);
            if (!topologyProgressionEnabled && SceneManager.GetActiveScene().name != SceneName(CurrentSettings.topology))
            {
                TransferToScene(true);
                return;
            }
            if (initialized) BeginShift();
            else StartCoroutine(ShowPreparationAfterSceneStart());
        }

        private IEnumerator ShowPreparationAfterSceneStart()
        {
            Mode = EmploymentMode.Preparation;
            ApplySettings();
            host.PrepareSimulation();
            yield return null;
            PresentPreparation();
        }

        private void OnDestroy()
        {
            if (host != null) host.RunFinished -= OnShiftFinished;
        }

        private void Update()
        {
            if (!runEnabled || (Mode != EmploymentMode.Preparation && Mode != EmploymentMode.EmploymentEnded) ||
                topologyProgressionEnabled && Mode == EmploymentMode.Preparation) return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard == null) return;
            if (!AcceptFreshConfirmation(ref confirmationReleased,
                keyboard.enterKey.isPressed || keyboard.numpadEnterKey.isPressed,
                keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame)) return;
            if (Mode == EmploymentMode.Preparation) BeginShift();
            else RestartEmployment();
        }

        public static bool AcceptFreshConfirmation(ref bool released, bool held, bool pressedThisFrame)
        {
            if (!held) released = true;
            if (!released || !held || !pressedThisFrame) return false;
            released = false;
            return true;
        }

        private void ApplySettings()
        {
            host.SetShiftWorkTarget(CurrentSettings.creditTarget);
            traffic.SetRunDemand(CurrentSettings.legitimateMeanSeconds, CurrentSettings.hostileMeanSeconds,
                CurrentSettings.shiftSeed);
            company?.ApplyRunSettings(CurrentSettings);
            if (topologyProgressionEnabled) snapshotHarness?.ConfigureCompanyForSnapshot();
            State.topology = CurrentSettings.topology;
        }

        private void BeginShift()
        {
            Mode = EmploymentMode.ActiveShift;
            ApplySettings();
            diagnostics = new ShiftDiagnostics();
            terminal?.ClearForRunMode(false);
            host.ResetSimulation();
            terminal?.AppendText("SHIFT " + State.currentShift.ToString("D2", CultureInfo.InvariantCulture) + "  /  NETWORK ACTIVE", Color.cyan);
            if (recorder != null && !string.IsNullOrEmpty(recorder.LastError))
                terminal?.AppendText("RECORDING ERROR  /  " + recorder.LastError, Color.yellow);
            terminal?.RestoreKeyboardFocus();
        }

        private void OnShiftFinished()
        {
            if (Mode != EmploymentMode.ActiveShift) return;
            lastResult = host.Shift;
            diagnostics.ordinaryArrivals = traffic.BusinessDemand.arrived;
            diagnostics.ordinaryAdmissions = traffic.BusinessDemand.admitted;
            diagnostics.eventRequests = company?.GeneratedRequestCount ?? 0;
            diagnostics.hostileOpportunities = traffic.HostileOpportunityCount;
            diagnostics.hostileActivities = traffic.HostileActivityCount;
            State.totalUptimeSeconds += lastResult.timeSeconds;
            if (lastResult.shiftSucceeded)
            {
                State.completed.Add(new EmploymentShiftSummary { shiftNumber = State.currentShift,
                    result = lastResult, diagnostics = diagnostics,
                    totalUptimeSeconds = State.totalUptimeSeconds,
                    topologyStateId = State.topologyStateId,
                    topologySelectedOfferId = State.topologySelectedOfferId,
                    topologyAvailableOffers = State.topologyAvailableOffers });
                if (topologyProgressionEnabled)
                {
                    State.topologyAvailableOffers = Array.ConvertAll(snapshotHarness.Tree.Offers(State.topologyStateId), o => o.Id);
                    State.topologySelectedOfferId = null;
                }
                State.currentShift++;
                CurrentSettings = Resolve(configuration, State.runSeed, State.currentShift);
            }
            Mode = EmploymentMode.Finalizing;
            recorder?.SetEmploymentCompletion(State.totalUptimeSeconds, diagnostics);
            terminal?.SuspendKeyboard(true, true);
            StartCoroutine(CompleteFinalization());
        }

        public void ObserveStep()
        {
            if (Mode != EmploymentMode.ActiveShift || diagnostics == null) return;
            int active = 0;
            if (host.RuntimeConnections != null)
                foreach (LogicalConnectionState connection in host.RuntimeConnections)
                    if (connection.IsLive) active++;
            diagnostics.peakActiveConnections = Math.Max(diagnostics.peakActiveConnections, active);
            float requested = 0, shortfall = 0;
            foreach (NodeResources node in host.Nodes)
            {
                requested += node.RequestedLoad;
                shortfall += Math.Max(0f, node.RequestedLoad - node.AllocatedLoad);
            }
            diagnostics.peakRequestedLoad = Math.Max(diagnostics.peakRequestedLoad, requested);
            diagnostics.peakLoadShortfall = Math.Max(diagnostics.peakLoadShortfall, shortfall);
        }

        private IEnumerator CompleteFinalization()
        {
            // RunFinished is raised before the recorder's finally block. Never reset there.
            yield return null;
            while (recorder != null && !recorder.WritesFinished && string.IsNullOrEmpty(recorder.LastError))
                yield return null;
            if (lastResult.shiftSucceeded)
            {
                Mode = EmploymentMode.Preparation;
                if (topologyProgressionEnabled)
                {
                    TransferToScene(false);
                    yield break;
                }
                if (SceneManager.GetActiveScene().name != SceneName(CurrentSettings.topology))
                {
                    TransferToScene(false);
                    yield break;
                }
                ApplySettings();
                host.PrepareSimulation();
                PresentPreparation();
            }
            else
            {
                Mode = EmploymentMode.EmploymentEnded;
                terminal?.ClearForRunMode(true);
                terminal?.AppendText("EMPLOYMENT ENDED  /  " + lastResult.ending.ToUpperInvariant(), Color.cyan);
                PresentResult();
                terminal?.AppendText("[ENTER] Begin a fresh run", Color.cyan);
                if (recorder != null && !string.IsNullOrEmpty(recorder.LastError))
                    terminal?.AppendText("RECORDING ERROR  /  " + recorder.LastError, Color.yellow);
                confirmationReleased = false;
            }
        }

        private void PresentPreparation()
        {
            terminal?.ClearForRunMode(!topologyProgressionEnabled);
            PresentResult();
            terminal?.AppendText("PREPARING SHIFT " + State.currentShift.ToString("D2", CultureInfo.InvariantCulture), Color.cyan);
            terminal?.AppendText("Required CREDIT: " + CurrentSettings.creditTarget.ToString("N0", CultureInfo.InvariantCulture), Color.white);
            terminal?.AppendText("Business demand: +" + ((CurrentSettings.legitimateMultiplier - 1f) * 100f).ToString("N0", CultureInfo.InvariantCulture) + "%", Color.white);
            terminal?.AppendText("Hostile activity: +" + ((CurrentSettings.hostileMultiplier - 1f) * 100f).ToString("N0", CultureInfo.InvariantCulture) + "%", Color.white);
            terminal?.AppendText("Company events: +" + ((CurrentSettings.eventMultiplier - 1f) * 100f).ToString("N0", CultureInfo.InvariantCulture) + "%", Color.white);
            terminal?.AppendText("Network: " + (topologyProgressionEnabled ?
                snapshotHarness.Snapshot.StateId + " / " + snapshotHarness.Snapshot.Depth + " internal nodes" :
                CurrentSettings.topology.ToString().ToUpperInvariant()), Color.white);
            terminal?.AppendText("Ordinary mean: " + CurrentSettings.legitimateMeanSeconds.ToString("0.0", CultureInfo.InvariantCulture) +
                "s    Hostile mean: " + CurrentSettings.hostileMeanSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s", Color.white);
            terminal?.AppendText("Company gaps: " + CurrentSettings.eventGapMinSeconds.ToString("0.0", CultureInfo.InvariantCulture) +
                "–" + CurrentSettings.eventGapMaxSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s", Color.white);
            if (topologyProgressionEnabled) PresentTopologyOffers();
            else terminal?.AppendText("[ENTER] Begin next shift", Color.cyan);
            if (recorder != null && !string.IsNullOrEmpty(recorder.LastError))
                terminal?.AppendText("RECORDING ERROR  /  " + recorder.LastError, Color.yellow);
            confirmationReleased = false;
            if (topologyProgressionEnabled) terminal?.RestoreKeyboardFocus();
        }

        private void PresentTopologyOffers()
        {
            var choices = snapshotHarness.Tree.Offers(State.topologyStateId);
            if (choices.Length == 0)
                terminal?.AppendText("No further expansion offers. Network retained for the next shift.", Color.cyan);
            else
            {
                terminal?.AppendText("INFRASTRUCTURE OFFERS  /  select with offer <number>", Color.cyan);
                for (int i = 0; i < choices.Length; i++)
                {
                    var offer = choices[i];
                    terminal?.AppendText((i + 1) + ". " + offer.Label + "  /  " + offer.Id +
                        (offer.AddedNodes.Length > 1 ? "  /  ingress " + string.Join(", ",
                            Array.FindAll(offer.AddedNodes, id => id.StartsWith("EXT", StringComparison.Ordinal))) : ""), Color.white);
                    var changes = new List<string>();
                    if (offer.Moved.Length > 0) changes.Add("moved " + string.Join(", ",
                        Array.ConvertAll(offer.Moved, m => m.Id + " " + SlotLabel(m.From) + "→" + SlotLabel(m.To))));
                    if (offer.RemovedEdges.Length > 0) changes.Add("removed " + string.Join(", ", offer.RemovedEdges));
                    if (offer.AddedEdges.Length > 0) changes.Add("new links " + string.Join(", ", offer.AddedEdges));
                    if (offer.RedrawnEdges.Length > 0) changes.Add("redrawn " + string.Join(", ", offer.RedrawnEdges));
                    if (changes.Count > 0) terminal?.AppendText("   " + string.Join("; ", changes), Color.white);
                }
            }
            if (!string.IsNullOrEmpty(previewStateId))
                terminal?.AppendText("PREVIEW  " + previewStateId + "  /  inspect the board; acquisition is unconfirmed", Color.cyan);
            terminal?.AppendText(choices.Length == 0 || !string.IsNullOrEmpty(previewStateId) ?
                "Type confirm to begin the next shift, or restart for a new run." :
                "Type offer <number> to preview, then confirm to acquire and begin.", Color.cyan);
        }

        private static string SlotLabel(int slot) => slot >= 9 ? "ingress " + (slot - 8) :
            "ABC"[slot % 3].ToString() + (slot / 3 + 1);

        public bool TryHandlePreparationCommand(string[] tokens)
        {
            if (!topologyProgressionEnabled || Mode != EmploymentMode.Preparation) return false;
            string verb = tokens[0].ToLowerInvariant();
            if (verb == "offer" && tokens.Length == 2 &&
                int.TryParse(tokens[1], NumberStyles.None, CultureInfo.InvariantCulture, out int number))
            {
                var offers = snapshotHarness.Tree.Offers(State.topologyStateId);
                if (number >= 1 && number <= offers.Length)
                {
                    TransferToScene(false, offers[number - 1].Id);
                    return true;
                }
            }
            else if (verb == "confirm" && tokens.Length == 1)
            {
                if (State.topologyAvailableOffers?.Length > 0)
                {
                    if (!snapshotHarness.Tree.IsOffer(State.topologyStateId, previewStateId))
                    {
                        terminal?.AppendText("Select an offer before confirming.", Color.yellow);
                        return true;
                    }
                    State.topologyStateId = previewStateId;
                    State.topologySelectedOfferId = previewStateId;
                }
                previewStateId = null;
                BeginShift();
                return true;
            }
            else if (verb == "restart" && tokens.Length == 1)
            {
                RestartEmployment();
                return true;
            }
            else if (verb == "help" && tokens.Length == 1)
            {
                PresentTopologyOffers();
                return true;
            }
            terminal?.AppendText("PREPARATION  /  offer <number>, confirm, restart or help", Color.yellow);
            return true;
        }

        private void PresentResult()
        {
            if (lastResult == null) return;
            terminal?.AppendText("SHIFT " + (State.currentShift - (lastResult.shiftSucceeded ? 1 : 0)).ToString("D2", CultureInfo.InvariantCulture) +
                "  /  " + lastResult.ending.ToUpperInvariant(), Color.cyan);
            terminal?.AppendText("Completed requests: " + lastResult.completedJobs + "    Failed requests: " + lastResult.failedJobs, Color.white);
            terminal?.AppendText("Shift uptime: " + SimulationHost.FormatUptime(lastResult.timeSeconds) +
                "    Total uptime: " + SimulationHost.FormatUptime((float)State.totalUptimeSeconds), Color.white);
        }

        private void TransferToScene(bool active, string preview = null)
        {
            pendingTransfer = new Transfer { state = State, configuration = configuration,
                startActive = active, lastResult = lastResult,
                topologyProgressionEnabled = topologyProgressionEnabled,
                topologyTreeOverride = topologyTreeOverride, previewStateId = preview };
            SceneManager.LoadScene(topologyProgressionEnabled ? SceneManager.GetActiveScene().name : SceneName(CurrentSettings.topology));
        }

        public void RestartEmployment()
        {
            recorder?.EndRun();
            State = NewRunState();
            lastResult = null;
            CurrentSettings = Resolve(configuration, State.runSeed, State.currentShift);
            if (topologyProgressionEnabled || SceneManager.GetActiveScene().name != SceneName(CurrentSettings.topology)) TransferToScene(true);
            else BeginShift();
        }

        public static string SceneName(RunTopology topology) => topology == RunTopology.Small ? "Connections" : "ConnectionsAdvanced";

        private RunState NewRunState() => new RunState { runId = Guid.NewGuid().ToString("N"),
            runSeed = configuration.randomizeRunSeed ? BitConverter.ToInt32(Guid.NewGuid().ToByteArray(), 0) & int.MaxValue : configuration.fixedRunSeed,
            currentShift = configuration.startingShiftNumber,
            developerLaterStart = configuration.startingShiftNumber > 1 };

        public static ShiftSettings Resolve(RunConfiguration config, int runSeed, int shiftNumber)
        {
            ValidateConfiguration(config);
            if (shiftNumber < 1) throw new ArgumentOutOfRangeException(nameof(shiftNumber));
            float legit = Multiplier(config.legitimateGrowth, shiftNumber);
            float hostile = Multiplier(config.hostileGrowth, shiftNumber);
            float events = Multiplier(config.eventGrowth, shiftNumber);
            float credit = Multiplier(config.creditGrowth, shiftNumber);
            RunTopology topology = config.topologyPolicy == RunTopologyPolicy.FixedSmall ? RunTopology.Small :
                config.topologyPolicy == RunTopologyPolicy.FixedAdvanced || shiftNumber >= 3 ? RunTopology.Advanced : RunTopology.Small;
            var result = new ShiftSettings { shiftNumber = shiftNumber, shiftSeed = ShiftSeed(runSeed, shiftNumber), topology = topology,
                legitimateMultiplier = legit, hostileMultiplier = hostile, eventMultiplier = events, creditMultiplier = credit,
                legitimateMeanSeconds = 23.225807f / legit, hostileMeanSeconds = 45f / hostile,
                eventGapMinSeconds = 65f / events, eventGapMaxSeconds = 85f / events,
                creditTarget = 800f * credit };
            if (!float.IsFinite(result.legitimateMeanSeconds) || result.legitimateMeanSeconds <= 0 ||
                !float.IsFinite(result.hostileMeanSeconds) || result.hostileMeanSeconds <= 0 ||
                !float.IsFinite(result.eventGapMinSeconds) || result.eventGapMinSeconds <= 0 ||
                !float.IsFinite(result.creditTarget) || result.creditTarget <= 0)
                throw new ArgumentOutOfRangeException(nameof(shiftNumber), "Effective shift settings must be finite and positive.");
            return result;
        }

        public static int ShiftSeed(int runSeed, int shiftNumber)
        {
            unchecked { uint value = (uint)runSeed ^ ((uint)shiftNumber * 0x9E3779B9u);
                value ^= value >> 16; value *= 0x7FEB352Du; value ^= value >> 15;
                value *= 0x846CA68Bu; value ^= value >> 16; return (int)value; }
        }

        private static float Multiplier(float growth, int shiftNumber)
        {
            double value = Math.Pow(1d + growth, shiftNumber - 1);
            if (!double.IsFinite(value) || value > float.MaxValue || value <= 0d)
                throw new ArgumentOutOfRangeException(nameof(shiftNumber), "Progression exceeds finite settings.");
            return (float)value;
        }

        private static void ValidateConfiguration(RunConfiguration config)
        {
            if (config == null || config.startingShiftNumber < 1 ||
                !float.IsFinite(config.legitimateGrowth) || config.legitimateGrowth < 0 ||
                !float.IsFinite(config.hostileGrowth) || config.hostileGrowth < 0 ||
                !float.IsFinite(config.eventGrowth) || config.eventGrowth < 0 ||
                !float.IsFinite(config.creditGrowth) || config.creditGrowth < 0 ||
                !Enum.IsDefined(typeof(RunTopologyPolicy), config.topologyPolicy))
                throw new ArgumentException("Run configuration requires positive shift and finite nonnegative growth.");
        }
    }
}
