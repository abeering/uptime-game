using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections
{
    // Binds authored card elements; ordinary UI is authored in the experimental scene/prefab.
    public sealed class IntegrityPresenter : MonoBehaviour
    {
        [Serializable] public sealed class NodeBinding
        {
            public NodeView node;
            public Image background, accent;
            public Outline border;
            public TMP_Text marker;
            [NonSerialized] public Color originalBackground, originalAccent, originalBorder;
        }
        [Serializable] public sealed class LinkBinding
        {
            public PhysicalLinkView link;
            public Graphic line;
            public TMP_Text label;
            [NonSerialized] public Color originalLine, originalLabel;
        }
        [SerializeField] private SimulationHost host;
        [SerializeField] private Terminal terminal;
        [SerializeField] private ConnectionsDuelOverlay duelOverlay;
        [SerializeField] private ConnectionsCleanOverlay cleanOverlay;
        [SerializeField] private NodeBinding[] nodes;
        [SerializeField] private LinkBinding[] links;
        [SerializeField] private GameObject breachPanel;
        [SerializeField] private TMP_Text breachPath;
        [SerializeField] private TMP_Text resultTitle;
        private bool ended;
        private static readonly Color Orange = new Color(1f, .63f, .25f);
        private static readonly Color Red = new Color(1f, .25f, .30f);

        public void ConfigureSnapshotBindings(
            IReadOnlyDictionary<NodeView, NodeView> nodeTemplates,
            IReadOnlyDictionary<PhysicalLinkView, PhysicalLinkView> linkTemplates)
        {
            var sourceNodes = nodes;
            var sourceLinks = links;
            var newNodes = new NodeBinding[nodeTemplates.Count];
            int index = 0;
            foreach (var pair in nodeTemplates)
            {
                NodeBinding source = Array.Find(sourceNodes, b => b.node == pair.Value);
                if (source == null) throw new InvalidOperationException("No integrity card binding for " + pair.Value.NodeId);
                var target = new NodeBinding
                {
                    node = pair.Key,
                    background = Counterpart(source.background, pair.Value.transform, pair.Key.transform),
                    accent = Counterpart(source.accent, pair.Value.transform, pair.Key.transform),
                    border = Counterpart(source.border, pair.Value.transform, pair.Key.transform),
                    marker = Counterpart(source.marker, pair.Value.transform, pair.Key.transform)
                };
                target.originalBackground = target.background.color;
                target.originalAccent = target.accent.color;
                target.originalBorder = target.border.effectColor;
                newNodes[index++] = target;
            }
            var newLinks = new LinkBinding[linkTemplates.Count];
            index = 0;
            foreach (var pair in linkTemplates)
            {
                LinkBinding source = Array.Find(sourceLinks, b => b.link == pair.Value);
                if (source == null) throw new InvalidOperationException("No integrity link binding for " + pair.Value.LinkId);
                var target = new LinkBinding
                {
                    link = pair.Key,
                    line = Counterpart(source.line, pair.Value.transform, pair.Key.transform),
                    label = pair.Key.ResourceLabel.GetComponentInChildren<TMP_Text>(true)
                };
                target.originalLine = target.line.color;
                target.originalLabel = target.label.color;
                newLinks[index++] = target;
            }
            nodes = newNodes;
            links = newLinks;
        }

        private static T Counterpart<T>(T source, Transform originalRoot, Transform copyRoot)
            where T : Component
        {
            if (source == null) throw new InvalidOperationException("Missing authored integrity visual.");
            var indices = new System.Collections.Generic.Stack<int>();
            Transform cursor = source.transform;
            while (cursor != originalRoot)
            {
                if (cursor == null) throw new InvalidOperationException("Integrity visual is outside its authored card or link.");
                indices.Push(cursor.GetSiblingIndex());
                cursor = cursor.parent;
            }
            while (indices.Count > 0) copyRoot = copyRoot.GetChild(indices.Pop());
            T result = copyRoot.GetComponent<T>();
            if (result == null) throw new InvalidOperationException("Snapshot copy lost an integrity visual.");
            return result;
        }

        private void OnEnable()
        {
            foreach (var binding in nodes)
            {
                binding.originalBackground = binding.background.color;
                binding.originalAccent = binding.accent.color;
                binding.originalBorder = binding.border.effectColor;
            }
            foreach (var binding in links)
            { binding.originalLine = binding.line.color; binding.originalLabel = binding.label.color; }
            if (host != null) { host.IntegrityOccurred += OnIntegrity; host.RunFinished += RenderNow; }
        }
        private void OnDisable() { if (host != null) { host.IntegrityOccurred -= OnIntegrity; host.RunFinished -= RenderNow; } }
        private void OnIntegrity(IntegrityEvent entry)
        {
            if (entry.type != "integrity_damage" || !entry.visible) return;
            terminal?.AppendText(entry.after == 0 ? "COMPROMISED  " + entry.target :
                "−1 INTEGRITY  " + entry.target + (entry.revealed ? "  /  " + entry.after + "/2" : ""), Red);
        }
        private void LateUpdate() => RenderNow();
        public void RenderNow()
        {
            if (host == null) return;
            if (host.Integrity != null)
            {
                foreach (var binding in nodes)
                {
                    IntegrityNode state = host.Integrity.For(host.FindNodeResources(binding.node.NodeId));
                    bool compromised = state.Compromised;
                    bool damaged = state.Revealed && state.Value == 1;
                    binding.background.color = compromised ? new Color(.23f, .075f, .095f) : binding.originalBackground;
                    binding.accent.color = compromised ? Red : damaged ? Orange : binding.originalAccent;
                    binding.border.effectColor = compromised ? Red : damaged ? Orange : binding.originalBorder;
                    binding.marker.text = state.External ? "UNTRUSTED" : state.Critical ? "CRITICAL" : "";
                    binding.marker.color = state.External ? new Color(.72f, .63f, .82f) :
                        compromised ? Red : new Color(.91f, .83f, .55f);
                    binding.node.GetComponentInChildren<NodeIntegrityGauge>(true)?.Render(state);
                }
                foreach (var binding in links)
                {
                    bool connected = host.Integrity.IsConnectedLink(binding.link.LinkId);
                    bool winning = host.Integrity.Breach?.links.Contains(binding.link.LinkId) == true;
                    binding.line.color = connected ? winning ? new Color(1f, .52f, .54f) : Red : binding.originalLine;
                    binding.label.color = connected ? Red : binding.originalLabel;
                    binding.link.SetVisualWidth(winning ? 8f : connected ? 5f : 2f);
                }
            }
            if (breachPanel == null) return;
            // Employment runs report results inside the persistent terminal workspace.
            // The standalone single-shift result card keeps its original behavior.
            if (host.GetComponent<RunDirector>()?.RunEnabled == true)
            {
                breachPanel.SetActive(false);
                if (host.RunEnded && !ended)
                {
                    duelOverlay?.Abort();
                    cleanOverlay?.AbortForRun();
                    terminal?.SuspendKeyboard(true, true);
                }
                ended = host.RunEnded;
                return;
            }
            breachPanel.SetActive(host.RunEnded);
            if (host.RunEnded)
            {
                breachPanel.transform.SetAsLastSibling();
                if (resultTitle != null)
                {
                    bool success = host.Ending == RunEnding.ShiftComplete;
                    resultTitle.text = host.EndingTitle;
                    resultTitle.color = success ? new Color(.52f, .84f, .72f) : Red;
                    breachPanel.GetComponent<Image>().color = success ? new Color(.025f, .10f, .075f, .97f) : new Color(.10f, .025f, .04f, .97f);
                    breachPanel.GetComponent<Outline>().effectColor = resultTitle.color;
                }
                string cause = host.Ending == RunEnding.CoreBreached ?
                    string.Join(" → ", host.Integrity.Breach.path) : host.Ending == RunEnding.ShiftComplete ?
                    "REQUIRED SHIFT CREDIT CONFIRMED" : "LEGITIMATE CONNECTION FAILURE LIMIT REACHED";
                string totals = host.ShiftEnabled ? "UPTIME " + SimulationHost.FormatUptime(host.SimulationTimeSeconds) +
                    $"   /   CREDIT {System.Math.Floor(host.CreditedWork):0} / {host.ShiftWorkTarget:0.##}\nFAILURES {host.BusinessFailureUnits} / {host.BusinessFailureLimit}\n\n" : "";
                breachPath.text = totals + cause + "\n\nSIMULATION FROZEN  /  TYPE restart";
                if (!ended)
                {
                    duelOverlay?.Abort();
                    cleanOverlay?.AbortForBreach();
                    terminal?.SuspendKeyboard(false, true);
                    Color resultColor = host.Ending == RunEnding.ShiftComplete ? new Color(.52f, .84f, .72f) : Red;
                    terminal?.AppendText(host.EndingTitle, resultColor);
                    if (host.ShiftEnabled) terminal?.AppendText(totals.Trim(), resultColor);
                    if (host.Ending == RunEnding.CoreBreached) terminal?.AppendText("PATH  " + cause, Red);
                    terminal?.AppendText("SIMULATION FROZEN  /  type restart", resultColor);
                    terminal?.RestoreKeyboardFocus();
                }
            }
            ended = host.RunEnded;
        }
    }
}
