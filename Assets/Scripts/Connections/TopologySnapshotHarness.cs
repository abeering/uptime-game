using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections
{
    [Serializable]
    public sealed class SnapshotIngressWeight
    {
        public string nodeId = "EXT1";
        [Min(0f)] public float weight = 1f;
    }

    // Opt-in standalone scene. All clones come from Endgame's authored instruments and links.
    [DefaultExecutionOrder(-1000)]
    public sealed class TopologySnapshotHarness : MonoBehaviour
    {
        [Header("Path export and exact state")]
        [SerializeField] private TextAsset pathExport;
        [SerializeField] private string stateId = "r.3.2";
        [SerializeField] private int trafficSeed = 1701;
        [SerializeField, Min(1)] private int referenceShiftNumber = 3;
        [SerializeField] private SnapshotIngressWeight[] ingressWeights =
            { new SnapshotIngressWeight { nodeId = "EXT1", weight = 1f },
              new SnapshotIngressWeight { nodeId = "EXT2", weight = 1f },
              new SnapshotIngressWeight { nodeId = "EXT3", weight = 1f } };
        [Header("Authored Endgame scene references")]
        [SerializeField] private RectTransform topologyArea;
        [SerializeField] private TMP_Text diagnosticLabel;

        private SimulationHost host;
        private ConnectionTrafficDirector traffic;
        private TopologySnapshotData snapshot;
        private TopologySnapshotTree tree;
        private static TextAsset cachedTreeAsset;
        private static TopologySnapshotTree cachedTree;
        private static int cachedTreeSeed;
        private NodeView[] generatedNodes;
        private PhysicalLinkView[] generatedLinks;
        public TopologySnapshotData Snapshot => snapshot;
        public TopologySnapshotTree Tree => tree;
        public IReadOnlyList<NodeView> GeneratedNodes => generatedNodes;
        public IReadOnlyList<PhysicalLinkView> GeneratedLinks => generatedLinks;
        public string StateId => stateId;
        public int TrafficSeed => trafficSeed;
        public int ReferenceShiftNumber => referenceShiftNumber;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ClearTreeCache()
        {
            cachedTreeAsset = null;
            cachedTree = null;
            cachedTreeSeed = 0;
        }

        private void Awake()
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.TopologyLoad);
            if (!Application.isPlaying) return;
            host = GetComponent<SimulationHost>();
            traffic = GetComponent<ConnectionTrafficDirector>();
            try
            {
                var run = GetComponent<RunDirector>();
                bool progression = run != null && run.TopologyProgressionEnabled;
                if ((!progression && pathExport == null) ||
                    topologyArea == null || host == null || traffic == null)
                    throw new InvalidOperationException("Snapshot scene needs its selected TextAsset, topology area, host and traffic director.");
                if (progression)
                {
                    int selectedSeed = int.Parse(run.TopologyTreeSeed, System.Globalization.CultureInfo.InvariantCulture);
                    if (cachedTree == null || cachedTreeSeed != selectedSeed)
                    {
                        TextAsset selectedAsset = Resources.Load<TextAsset>(TopologyTreeCatalog.ResourcePath(selectedSeed));
                        if (selectedAsset == null)
                            throw new InvalidOperationException("Missing pinned topology tree for seed " + selectedSeed);
                        TopologySnapshotTree selectedTree = TopologySnapshotTree.Read(selectedAsset.text);
                        if (selectedTree.Seed != run.TopologyTreeSeed)
                            throw new InvalidOperationException("Pinned topology tree seed does not match selection " + selectedSeed);
                        if (cachedTreeAsset != null) Resources.UnloadAsset(cachedTreeAsset);
                        cachedTree = selectedTree;
                        cachedTreeAsset = selectedAsset;
                        cachedTreeSeed = selectedSeed;
                    }
                    tree = cachedTree;
                    snapshot = tree.Snapshot(run.TopologyBindingStateId);
                }
                else snapshot = TopologySnapshotData.Read(pathExport.text, stateId);
                Canvas.ForceUpdateCanvases();
                Bind();
            }
            catch (Exception ex)
            {
                DisableAuthoredTopology();
                if (host != null) host.enabled = false;
                if (traffic != null) traffic.enabled = false;
                var run = GetComponent<RunDirector>();
                if (run != null) run.enabled = false;
                if (diagnosticLabel != null) diagnosticLabel.text = "SNAPSHOT ERROR  " + ex.Message;
                Debug.LogError("Topology snapshot stopped: " + ex.Message, this);
            }
        }

        private void Bind()
        {
            using var performanceScope = PerformanceProbe.Measure(PerformanceArea.TopologyBind);
            NodeResources[] originals = host.Nodes;
            PhysicalLinkReference[] oldLinks = host.PhysicalLinks;
            if (originals == null || oldLinks == null)
                throw new InvalidOperationException("Endgame scene has no authored topology templates.");
            var templates = new Dictionary<string, NodeResources>(StringComparer.OrdinalIgnoreCase);
            foreach (NodeResources original in originals)
            {
                if (original?.View == null) continue;
                string kind = original.View.NodeId.StartsWith("EXT", StringComparison.OrdinalIgnoreCase) ?
                    "EXT" : original.View.NodeId;
                if (!templates.ContainsKey(kind)) templates.Add(kind, original);
            }
            PhysicalLinkView straight = null, bent = null;
            foreach (PhysicalLinkReference original in oldLinks)
            {
                PhysicalLinkView view = original?.View;
                if (view == null) continue;
                if (view.GetComponent<PathGraphic>() != null && bent == null) bent = view;
                if (view.GetComponent<PathGraphic>() == null && straight == null) straight = view;
            }
            if (straight == null || bent == null)
                throw new InvalidOperationException("Endgame needs straight and bent authored link templates.");

            var byId = new Dictionary<string, NodeView>(StringComparer.Ordinal);
            var nodeCopies = new Dictionary<NodeView, NodeView>();
            var resources = new NodeResources[snapshot.Nodes.Count];
            generatedNodes = new NodeView[resources.Length];
            for (int i = 0; i < snapshot.Nodes.Count; i++)
            {
                var node = snapshot.Nodes[i];
                if (!templates.TryGetValue(node.Type, out NodeResources source))
                    throw new InvalidOperationException("No authored instrument for " + node.Type + " at " + node.Id);
                NodeView view = Instantiate(source.View, source.View.transform.parent, false);
                view.gameObject.name = "Snapshot " + node.Id;
                view.ConfigureSnapshotNode(node.Id, node.Type);
                RectTransform card = (RectTransform)view.transform;
                card.anchorMin = card.anchorMax = new Vector2(.5f, .5f);
                card.anchoredPosition = TopologySnapshotData.ToLocal(node.Center);
                card.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal, node.Size.x);
                card.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, node.Size.y);
                view.gameObject.SetActive(true);
                byId.Add(node.Id, view);
                nodeCopies.Add(view, source.View);
                resources[i] = new NodeResources(view, source.BaseLoadCapacity, source.BaselineLoad);
                generatedNodes[i] = view;
            }

            var references = new PhysicalLinkReference[snapshot.Edges.Count];
            generatedLinks = new PhysicalLinkView[references.Length];
            var linkCopies = new Dictionary<PhysicalLinkView, PhysicalLinkView>();
            for (int i = 0; i < snapshot.Edges.Count; i++)
            {
                var edge = snapshot.Edges[i];
                PhysicalLinkView template = edge.Path.Length > 2 ? bent : straight;
                PhysicalLinkView view = Instantiate(template, template.transform.parent, false);
                RectTransform label = Instantiate(template.ResourceLabel,
                    template.ResourceLabel.parent, false);
                view.gameObject.name = "Snapshot " + edge.CommandId + " " + edge.Key;
                label.gameObject.name = "Snapshot label " + edge.CommandId;
                view.gameObject.SetActive(true); label.gameObject.SetActive(true);
                view.transform.SetAsFirstSibling();
                Vector2[] points = Array.ConvertAll(edge.Path, TopologySnapshotData.ToLocal);
                view.ConfigureSnapshotLink(edge.CommandId, byId[edge.A], byId[edge.B],
                    topologyArea, label, label.GetComponentInChildren<TMP_Text>(true), points);
                generatedLinks[i] = view;
                linkCopies.Add(view, template);
                references[i] = new PhysicalLinkReference(view);
            }
            var integrityPresenter = FindFirstObjectByType<IntegrityPresenter>();
            if (integrityPresenter == null)
                throw new InvalidOperationException("Snapshot scene needs its authored integrity presenter.");
            integrityPresenter.ConfigureSnapshotBindings(nodeCopies, linkCopies);
            DisableAuthoredTopology();
            string[] critical = snapshot.Nodes.Where(n => n.Type == "DB" || n.Type == "AUTH")
                .Select(n => n.Id).ToArray();
            byId.TryGetValue("API1", out NodeView api);
            byId.TryGetValue("CACHE1", out NodeView cache);
            host.ConfigureSnapshotTopology(resources, references, api, cache, critical);
            var origins = BuildOrigins();
            string[] fallbacks = traffic.ConfigureSnapshotTraffic(trafficSeed, origins, snapshot.Nodes);
            var run=GetComponent<RunDirector>();
            var company=GetComponent<CompanyOperationsDirector>();
            if(run==null || company==null || referenceShiftNumber<1)
                throw new InvalidOperationException("Snapshot needs a Run Director, Company Operations and positive reference shift.");
            ShiftSettings settings=RunDirector.Resolve(run.Configuration,run.Configuration.fixedRunSeed,referenceShiftNumber);
            host.SetShiftWorkTarget(settings.creditTarget);
            traffic.SetRunDemand(settings.legitimateMeanSeconds,settings.hostileMeanSeconds,trafficSeed);
            company.ApplyRunSettings(settings);
            ConfigureCompanyForSnapshot();
            if (diagnosticLabel != null)
                diagnosticLabel.text = "SNAPSHOT  " + snapshot.Seed + " / " + snapshot.StateId +
                    "  //  " + snapshot.Nodes.Count + " NODES  " + snapshot.Edges.Count + " LINKS";
            Debug.Log("Topology snapshot " + snapshot.Seed + "/" + snapshot.StateId +
                " type " + snapshot.StateType + " parent " + (snapshot.ParentId ?? "none") +
                " traffic seed " + trafficSeed + " reference shift " + referenceShiftNumber +
                " legitimate mean " + settings.legitimateMeanSeconds + " hostile mean " + settings.hostileMeanSeconds +
                " CREDIT " + settings.creditTarget + " origins " +
                string.Join(", ", origins.Select(o => o.nodeId + "=" + o.weight)) + "\n" +
                string.Join("\n", snapshot.Edges.Select(e => e.CommandId + " = " + e.Key)) +
                (fallbacks.Length == 0 ? "" : "\n" + string.Join("\n", fallbacks)), this);
        }

        public void ConfigureCompanyForSnapshot()
        {
            var company = GetComponent<CompanyOperationsDirector>();
            if (company != null && snapshot != null)
                company.ConfigureSnapshotEvents(snapshot.Depth <= 5, traffic.SnapshotEligiblePurposes);
        }

        private AmbientOriginWeight[] BuildOrigins()
        {
            var entries = new List<AmbientOriginWeight>();
            var configured = new Dictionary<string, float>(StringComparer.OrdinalIgnoreCase);
            if (ingressWeights != null) foreach (SnapshotIngressWeight item in ingressWeights)
            {
                if (item == null || string.IsNullOrWhiteSpace(item.nodeId) ||
                    !float.IsFinite(item.weight) || item.weight < 0f ||
                    !configured.TryAdd(item.nodeId, item.weight))
                    throw new InvalidOperationException("Ingress weights require unique EXT IDs and finite nonnegative values.");
            }
            foreach (var node in snapshot.Nodes.Where(n => n.Type == "EXT").OrderBy(n => n.Id, StringComparer.Ordinal))
            {
                if (!configured.TryGetValue(node.Id, out float weight)) weight = 1f;
                entries.Add(new AmbientOriginWeight { nodeId = node.Id, weight = weight });
            }
            if (entries.Sum(e => e.weight) <= 0f)
                throw new InvalidOperationException("At least one ingress must have positive weight.");
            return entries.ToArray();
        }

        private void DisableAuthoredTopology()
        {
            if (host == null) return;
            if (host.Nodes != null) foreach (NodeResources node in host.Nodes)
                if (node?.View != null && (generatedNodes == null || !Array.Exists(generatedNodes, n => n == node.View)))
                    node.View.gameObject.SetActive(false);
            if (host.PhysicalLinks != null) foreach (PhysicalLinkReference link in host.PhysicalLinks)
            {
                if (link?.View == null || generatedLinks != null && Array.Exists(generatedLinks, v => v == link.View)) continue;
                if (link.View.ResourceLabel != null) link.View.ResourceLabel.gameObject.SetActive(false);
                link.View.gameObject.SetActive(false);
            }
        }
    }
}
