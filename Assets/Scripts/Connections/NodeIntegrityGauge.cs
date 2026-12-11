using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections
{
    // The visible reading follows Integrity's knowledge contract. A covert one-point
    // loss retains the healthy reading until revealed; zero is always compromised.
    public sealed class NodeIntegrityGauge : MonoBehaviour
    {
        [SerializeField] private Image first;
        [SerializeField] private Image second;
        [SerializeField] private TMP_Text label;

        public void Render(IntegrityNode state)
        {
            if (state == null || state.External) return;
            bool compromised = state.Compromised;
            int visible = compromised ? 0 : state.Revealed ? state.Value : 2;
            Color good = new Color(.35f, .78f, .66f);
            Color warning = new Color(1f, .63f, .25f);
            Color lost = new Color(.32f, .23f, .27f);
            first.color = visible >= 1 ? (visible == 1 ? warning : good) : lost;
            second.color = visible >= 2 ? good : lost;
            label.text = compromised ? "COMPROMISED" : visible == 1 ? "INTEGRITY 1/2" : "INTEGRITY 2/2";
            label.color = compromised ? new Color(1f, .25f, .30f) : visible == 1 ? warning : good;
        }
    }
}
