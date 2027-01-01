using TMPro;
using UnityEngine;

namespace Uptime.Connections
{
    // Reusable authored instrument. Instances bind actual nodes without moving simulation geometry.
    public sealed class InfrastructureInstrument : MonoBehaviour
    {
        [SerializeField] private TMP_Text heading, load, status, detail;
        private NodeResources node;
        private SimulationHost host;
        private NodeStatusPresenter statuses;
        private bool external;
        private Vector2 expandedSize;
        public NodeView Node => node?.View;
        public void Bind(SimulationHost owner, NodeResources resources, NodeStatusPresenter known)
        {
            host = owner; node = resources; statuses = known; expandedSize = ((RectTransform)transform).sizeDelta;
            external = node.View.NodeId.StartsWith("EXT");
            heading.text = node.View.NodeId;
            detail.gameObject.SetActive(!external); status.gameObject.SetActive(!external); load.gameObject.SetActive(!external);
            if (external) { heading.rectTransform.anchorMin = heading.rectTransform.anchorMax = new Vector2(.5f, .5f); heading.rectTransform.anchoredPosition = Vector2.zero; heading.rectTransform.pivot = new Vector2(.5f, .5f); heading.alignment = TextAlignmentOptions.Center; heading.rectTransform.sizeDelta = new Vector2(78, 35); heading.fontSize = 18; }
        }
        public void Render()
        {
            if (host == null || node == null || external) return;
            load.text = $"LOAD {node.RequestedLoad:0.#} / {node.LoadCapacity:0.#}   GRANTED {node.AllocatedLoad:0.#}";
            load.color = node.RequestedLoad > node.LoadCapacity ? new Color(1, .5f, .4f) : new Color(.4f, .9f, .78f);
            var integrity = host.Integrity?.For(node);
            heading.text = node.View.NodeId + (integrity?.Critical == true ? " · CRITICAL" : "");
            var known = statuses?.StateFor(node.View);
            var rows = NodeKnownStatus.Collect(known, Time.unscaledTime);
            status.text = rows.Count > 0 ? rows[0].Display + (rows.Count > 1 ? " · +" + (rows.Count - 1) : "") : "OPERATING";
            status.color = rows.Count > 0 ? rows[0].Color : new Color(.5f, .7f, .7f);
            if (integrity?.Compromised == true) { status.text = "COMPROMISED"; status.color = new Color(1f, .39f, .4f); }
            else if (rows.Count == 0 && integrity != null) status.text = "INTEGRITY " + (integrity.Revealed ? integrity.Value : 2) + " / 2";
            detail.text = InfrastructureReadout.Summary(host, node.View);
        }
        public void Animate(float t)
        {
            var rect = (RectTransform)transform;
            rect.sizeDelta = external ? new Vector2(Mathf.Lerp(40, 78, t), 192) : Vector2.Lerp(new Vector2(192, 192), expandedSize, t);
            if (!external) heading.rectTransform.anchoredPosition = Vector2.Lerp(new Vector2(15, -12), new Vector2(16, -10), t);
        }
    }
}
