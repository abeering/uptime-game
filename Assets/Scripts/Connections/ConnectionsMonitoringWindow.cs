using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Uptime.Connections
{
    // Two perspectives on the same permanent board. Neither tab rebinds simulation or input.
    [DefaultExecutionOrder(100)]
    public sealed class ConnectionsMonitoringWindow : MonoBehaviour
    {
        [SerializeField] private SimulationHost host;
        [SerializeField] private Terminal terminal;
        [SerializeField] private ConnectionsSshOverlay ssh;
        [SerializeField] private ConnectionsCleanOverlay clean;
        [SerializeField] private ConnectionsDuelOverlay intrusion;
        [SerializeField] private NodeStatusPresenter statuses;
        [SerializeField] private RectTransform topologyArea, infrastructureArea;
        [SerializeField] private CanvasGroup networkGroup, infrastructureGroup;
        [SerializeField] private InfrastructureInstrument instrumentPrefab;
        [SerializeField] private TMP_Text tabs;
        [SerializeField, Min(.01f)] private float transitionSeconds = .28f;
        private readonly List<InfrastructureInstrument> instruments = new();
        private NodeResources[] boundNodes;
        private float blend, nextTelemetry;
        private bool visibilityInitialized;
        public bool InfrastructureSelected { get; private set; }
        public float Transition => blend;
        public IReadOnlyList<InfrastructureInstrument> Instruments => instruments;
        public bool OwnsTab => terminal != null && terminal.OwnsMonitoringInput &&
            !(ssh != null && ssh.IsOpen) && !(clean != null && clean.WantsKeyboardFocus) && !(intrusion != null && intrusion.IsOpen);
        public void ToggleView()
        { if (OwnsTab) InfrastructureSelected = !InfrastructureSelected; }
        private void LateUpdate()
        {
            if (host == null || host.Nodes == null) return;
            if (!ReferenceEquals(boundNodes, host.Nodes)) Bind();
            if (OwnsTab && Keyboard.current?.tabKey.wasPressedThisFrame == true) ToggleView();
            float previous = blend;
            blend = Mathf.MoveTowards(blend, InfrastructureSelected ? 1 : 0, Time.unscaledDeltaTime / transitionSeconds);
            float t = blend * blend * (3 - 2 * blend);
            if (!visibilityInitialized || previous != blend)
            {
                networkGroup.alpha = 1 - t; networkGroup.blocksRaycasts = blend < .5f;
                infrastructureGroup.alpha = t; infrastructureGroup.blocksRaycasts = blend >= .5f;
                infrastructureGroup.gameObject.SetActive(blend > 0); visibilityInitialized = true;
            }
            if (blend > 0 && (previous != blend || Time.unscaledTime >= nextTelemetry))
            {
                bool telemetryDue = previous == 0 || Time.unscaledTime >= nextTelemetry;
                if (telemetryDue) nextTelemetry = Time.unscaledTime + .2f;
                foreach (var view in instruments)
                {
                    // Transform coordinates retain coarse board anchors across snapshot bindings.
                    view.transform.position = view.Node.transform.position;
                    view.Animate(t); if (telemetryDue) view.Render();
                }
            }
            string title = InfrastructureSelected ? "NETWORK    [INFRASTRUCTURE]" : "[NETWORK]    INFRASTRUCTURE";
            tabs.text = title + (OwnsTab ? "    TAB / SWITCH VIEW" : ssh != null && ssh.OwnsInput ? "    TAB → SSH PANELS" : "    INPUT → ACTIVE WORKFLOW");
        }
        private void Bind()
        {
            foreach (var old in instruments) if (old != null) Destroy(old.gameObject);
            instruments.Clear(); boundNodes = host.Nodes; visibilityInitialized = false;
            foreach (var node in boundNodes)
            {
                var view = Instantiate(instrumentPrefab, infrastructureArea, false);
                view.name = "Infrastructure " + node.View.NodeId;
                view.Bind(host, node, statuses); view.transform.position = node.View.transform.position;
                view.Animate(0); instruments.Add(view);
            }
        }
    }
}
