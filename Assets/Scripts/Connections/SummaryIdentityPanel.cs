using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections
{
    // Authored panel. IdentityPresenter owns the one-per-edge instance and its pills.
    public sealed class SummaryIdentityPanel : MonoBehaviour
    {
        [SerializeField] private RectTransform content;
        [SerializeField] private Image background;
        [SerializeField] private Outline border;
        [SerializeField] private TMP_Text heading;
        [SerializeField] private TMP_Text overflow;
        [SerializeField] private Color ordinaryBorder = new(.32f, .56f, .59f);
        [SerializeField] private Color probeBorder = new(.45f, .85f, .82f);

        public RectTransform Content => content;
        public RectTransform Rect => (RectTransform)transform;

        public void SetLayout(Vector2 center, Vector2 size)
        {
            Rect.anchorMin = Rect.anchorMax = new Vector2(.5f, .5f);
            Rect.pivot = new Vector2(.5f, .5f);
            Rect.anchoredPosition = center;
            Rect.sizeDelta = size;
            content.anchorMin = content.anchorMax = new Vector2(.5f, .5f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(size.x - 12f, size.y - 38f);
        }

        public void Bind(string edgeId, bool probed, int visible, int total)
        {
            bool compact = Rect.rect.width < 100f;
            heading.SetText(compact ?
                (probed ? edgeId + " SCAN" : edgeId) :
                (probed ? edgeId + " / PROBE" : edgeId + " / SUMMARY"));
            overflow.SetText(visible < total ? "+" + (total - visible) + " MORE  ~" : "");
            if (border != null) border.effectColor = probed ? probeBorder : ordinaryBorder;
            if (background != null)
                background.color = probed ? new Color(.06f, .14f, .17f, .96f) :
                    new Color(.045f, .09f, .115f, .96f);
        }
    }
}
