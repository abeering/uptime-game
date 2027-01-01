using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Uptime.Connections
{
    // Bound to the authored fixed-board prefabs. The instrument only reads the
    // authoritative resource and player-visible diagnostic models.
    public sealed class NodeInstrumentView : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
    {
        [SerializeField] private bool external;
        [SerializeField] private string role;
        [SerializeField] private TMP_Text idLabel;
        [SerializeField] private TMP_Text roleLabel;
        [SerializeField] private TMP_Text criticalLabel;
        [SerializeField] private TMP_Text loadLabel;
        [SerializeField] private Image[] loadSegments;
        [SerializeField] private Image[] integrityPoints;
        [SerializeField] private TMP_Text integrityLabel;
        [SerializeField] private BeveledPanelGraphic rim;
        [SerializeField] private BeveledPanelGraphic face;
        [SerializeField] private TMP_Text[] statusLabels;
        [SerializeField] private Image[] statusRails;
        [SerializeField] private TMP_Text overflowHint;
        [SerializeField] private RectTransform overflowPanel;
        [SerializeField] private TMP_Text[] overflowLabels;
        [SerializeField] private Image[] overflowRails;

        private RectTransform viewport;
        private readonly List<NodeKnownStatus> statuses = new();
        private bool hovering;
        private int previousSibling = -1;
        private float loadFraction;
        private SimulationHost capabilityHost;
        private int previousUsers=-1; private float userChangedAt=-100;

        public string Role => role;
        public string DisplayedId => idLabel != null ? idLabel.text : null;
        public string DisplayedRole => roleLabel != null && roleLabel.gameObject.activeSelf ? roleLabel.text : null;
        public bool External => external;
        public int StatusCount => statuses.Count;
        public float LoadFraction => loadFraction;
        public bool OverflowVisible => overflowPanel != null && overflowPanel.gameObject.activeSelf;

        public void Configure(string id, string configuredRole, bool isExternal)
        {
            external = isExternal;
            role = configuredRole ?? string.Empty;
            if (idLabel != null) idLabel.text = id;
            if (roleLabel != null)
            {
                roleLabel.text = role;
                roleLabel.gameObject.SetActive(!string.IsNullOrWhiteSpace(role));
            }
        }

        public void SetViewport(RectTransform area) => viewport = area;

        public void Render(NodeResources resources, IntegrityNode integrity,
            NodeStatusState state, float realTime)
        {
            if (external) return;
            if (roleLabel != null && resources != null)
            {
                if(capabilityHost==null) capabilityHost=FindFirstObjectByType<SimulationHost>();
                var host=capabilityHost;
                var jobs = host?.JobsFor(resources.View);
                if(jobs!=null) { int active=0; foreach(var t in jobs.Queue) if(t.Execution?.IsLive==true) active++; roleLabel.gameObject.SetActive(true); roleLabel.text=(jobs.Paused?"PAUSED":$"TASKS {active}/{jobs.Slots}"); }
                else if(host!=null && UserIdentity.IsType(resources.View,"AUTH"))
                {
                    int count=host.ActiveNamedUsers; if(count!=previousUsers){previousUsers=count; userChangedAt=realTime;}
                    roleLabel.gameObject.SetActive(true); roleLabel.text=host.AuthNodeUsable(resources.View)?$"{count} NAMED USERS":"USERS UNAVAILABLE";
                    roleLabel.color=Color.Lerp(new Color(.75f,1,.9f),new Color(.5f,.7f,.7f),Mathf.Clamp01((realTime-userChangedAt)/.35f));
                }
            }
            float requested = resources?.RequestedLoad ?? 0f;
            float capacity = resources?.LoadCapacity ?? 0f;
            float ratio = capacity > 0f ? requested / capacity : requested > 0f ?
                float.PositiveInfinity : 0f;
            loadFraction = Mathf.Clamp01(ratio);
            if (loadLabel != null) loadLabel.text = $"{requested:0.#} / {capacity:0.#}";
            Color loadColor = ratio > 1f ? new Color(1f, .40f, .40f) :
                ratio >= .5f ? new Color(1f, .73f, .42f) :
                new Color(.41f, .88f, .76f);
            for (int i = 0; i < loadSegments.Length; i++)
            {
                Image segment = loadSegments[i];
                if (segment == null) continue;
                float filled = Mathf.Clamp01(loadFraction * loadSegments.Length - i);
                RectTransform rect = segment.rectTransform;
                rect.anchorMax = new Vector2(rect.anchorMax.x, filled);
                segment.color = loadColor;
                // Opacity pulse preserves the truthful fill amount.
                segment.canvasRenderer.SetAlpha(ratio > 1f ?
                    .77f + .23f * Mathf.Sin(Time.unscaledTime * 7f) : 1f);
            }

            bool compromised = integrity?.Compromised == true;
            int visibleIntegrity = integrity == null ? 2 : compromised ? 0 :
                integrity.Revealed ? integrity.Value : 2;
            Color good = new Color(.42f, .85f, .75f);
            Color warning = new Color(1f, .67f, .36f);
            Color danger = new Color(1f, .35f, .39f);
            for (int i = 0; i < integrityPoints.Length; i++)
                if (integrityPoints[i] != null)
                    integrityPoints[i].color = visibleIntegrity > i ?
                        visibleIntegrity == 1 ? warning : good : new Color(.23f, .25f, .27f);
            if (integrityLabel != null)
            {
                integrityLabel.text = compromised ? "COMPROMISED" : "INTEGRITY";
                integrityLabel.color = compromised ? danger : new Color(.53f, .69f, .68f);
            }
            if (criticalLabel != null)
                criticalLabel.gameObject.SetActive(integrity?.Critical == true);
            if (rim != null) rim.color = compromised ? danger :
                visibleIntegrity == 1 ? warning : new Color(.42f, .62f, .62f);
            if (face != null) face.color = compromised ?
                new Color(.13f, .055f, .065f) : new Color(.035f, .105f, .125f);

            statuses.Clear();
            statuses.AddRange(NodeKnownStatus.Collect(state, realTime));
            for (int i = 0; i < statusLabels.Length; i++)
            {
                bool show = i < Mathf.Min(3, statuses.Count);
                statusLabels[i].gameObject.SetActive(show);
                if (i < statusRails.Length) statusRails[i].gameObject.SetActive(show);
                if (!show) continue;
                statusLabels[i].text = statuses[i].Display;
                statusLabels[i].color = statuses[i].Color;
                if (i < statusRails.Length) statusRails[i].color = statuses[i].Color;
            }
            int extra = Mathf.Max(0, statuses.Count - 3);
            if (overflowHint != null)
            {
                overflowHint.gameObject.SetActive(extra > 0);
                if (extra > 0) overflowHint.text = "+" + extra + " MORE";
            }
            RenderOverflow(extra);
        }

        private void RenderOverflow(int extra)
        {
            if (overflowPanel == null) return;
            bool show = hovering && extra > 0;
            overflowPanel.gameObject.SetActive(show);
            if (!show) return;
            float height = 32f + 18f * extra;
            overflowPanel.SetSizeWithCurrentAnchors(RectTransform.Axis.Vertical, height);
            TMP_Text title = overflowPanel.Find("Additional title")?.GetComponent<TMP_Text>();
            if (title != null)
                title.rectTransform.anchoredPosition = new Vector2(-8f, height * .5f - 9f);
            bool below = true;
            if (viewport != null)
            {
                var corners = new Vector3[4];
                ((RectTransform)transform).GetWorldCorners(corners);
                float bottom = viewport.InverseTransformPoint(corners[0]).y;
                float top = viewport.InverseTransformPoint(corners[1]).y;
                float visibleBottom = viewport.rect.yMin;
                float visibleTop = viewport.rect.yMax;
                Canvas canvas = GetComponentInParent<Canvas>();
                if (canvas != null && canvas.transform is RectTransform canvasRect)
                {
                    canvasRect.GetWorldCorners(corners);
                    visibleBottom = Mathf.Max(visibleBottom,
                        viewport.InverseTransformPoint(corners[0]).y);
                    visibleTop = Mathf.Min(visibleTop,
                        viewport.InverseTransformPoint(corners[1]).y);
                }
                float belowSpace = bottom - visibleBottom;
                float aboveSpace = visibleTop - top;
                below = belowSpace >= height || belowSpace >= aboveSpace;
            }
            overflowPanel.pivot = new Vector2(.5f, below ? 1f : 0f);
            overflowPanel.anchoredPosition = new Vector2(0f, below ? -96f : 96f);
            for (int i = 0; i < overflowLabels.Length; i++)
            {
                bool visible = i < extra;
                overflowLabels[i].gameObject.SetActive(visible);
                if (i < overflowRails.Length) overflowRails[i].gameObject.SetActive(visible);
                if (!visible) continue;
                NodeKnownStatus status = statuses[i + 3];
                overflowLabels[i].text = status.Display;
                overflowLabels[i].color = status.Color;
                overflowLabels[i].rectTransform.anchoredPosition =
                    new Vector2(-5f, height * .5f - 27f - i * 18f);
                if (i < overflowRails.Length)
                {
                    overflowRails[i].color = status.Color;
                    overflowRails[i].rectTransform.anchoredPosition =
                        new Vector2(-83f, height * .5f - 27f - i * 18f);
                }
            }
        }

        public void OnPointerEnter(PointerEventData eventData)
        {
            if (external) return;
            hovering = true;
            previousSibling = transform.parent.GetSiblingIndex();
            transform.parent.SetAsLastSibling();
            RenderOverflow(Mathf.Max(0, statuses.Count - 3));
        }

        public void OnPointerExit(PointerEventData eventData)
        {
            hovering = false;
            if (previousSibling >= 0 && transform.parent != null)
                transform.parent.SetSiblingIndex(previousSibling);
            previousSibling = -1;
            if (overflowPanel != null) overflowPanel.gameObject.SetActive(false);
        }

        private void OnDisable()
        {
            hovering = false;
            if (overflowPanel != null) overflowPanel.gameObject.SetActive(false);
        }
    }
}
