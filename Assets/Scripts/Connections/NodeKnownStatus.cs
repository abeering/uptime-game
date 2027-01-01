using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    // One knowledge-safe, stable priority list shared by the fixed-board instrument
    // and keyboard inspection. Never reads the host's hidden infection collection.
    public readonly struct NodeKnownStatus
    {
        public readonly string Label;
        public readonly float? RemainingSeconds;
        public readonly Color Color;

        public NodeKnownStatus(string label, float? remainingSeconds, Color color)
        {
            Label = label;
            RemainingSeconds = remainingSeconds;
            Color = color;
        }

        public string Display => Label + (RemainingSeconds.HasValue ?
            "  " + Mathf.CeilToInt(Mathf.Max(0f, RemainingSeconds.Value)) + "s" : "");

        private static readonly Color Danger = new Color(1f, .39f, .4f);
        private static readonly Color Awareness = new Color(.7f, .58f, 1f);
        private static readonly Color Benefit = new Color(.4f, .91f, .76f);

        public static List<NodeKnownStatus> Collect(NodeStatusState state, float realTime)
        {
            var rows = new List<NodeKnownStatus>();
            if (state == null) return rows;
            if (state.Offline) rows.Add(new NodeKnownStatus("OFFLINE", null, Danger));
            if (state.Disrupted) rows.Add(new NodeKnownStatus("DISRUPTED", state.DisruptedRemaining, Danger));
            if (state.Overloaded) rows.Add(new NodeKnownStatus("OVERLOADED", state.OverloadRemainingSeconds, Danger));
            if (state.IntrusionPending) rows.Add(new NodeKnownStatus("INTRUSION", state.IntrusionRemainingSeconds, Danger));
            if (state.CleanLocked) rows.Add(new NodeKnownStatus("CLEAN LOCKED", state.CleanLockRemainingSeconds, Danger));
            if (state.DatabaseStopped) rows.Add(new NodeKnownStatus("TABLE 0%", null, Danger));
            else if (state.DatabaseMaintenanceNeeded) rows.Add(new NodeKnownStatus("MAINTENANCE", null, Awareness));
            if (state.VacuumActive) rows.Add(new NodeKnownStatus("VACUUM", null, Benefit));
            if (state.KnownInfected) rows.Add(new NodeKnownStatus("INFECTED", null, Danger));
            if (state.ScanJammed) rows.Add(new NodeKnownStatus("SCAN JAMMED", state.ScanJamRemainingSeconds, Danger));
            if (state.Backdoor) rows.Add(new NodeKnownStatus("BACKDOOR", state.BackdoorRemainingSeconds, Danger));
            if (state.PortScanned) rows.Add(new NodeKnownStatus("PORT SCANNED", state.PortScanRemainingSeconds, Awareness));
            else if (state.AwarenessPreview) rows.Add(new NodeKnownStatus("PORT SCAN", null, Awareness));
            if (state.Isolated) rows.Add(new NodeKnownStatus("ISOLATED", state.IsolationRemainingSeconds, Benefit));
            if (state.InterceptActive) rows.Add(new NodeKnownStatus(
                state.InterceptAllPayloads ? "INTERCEPT ALL" :
                (state.InterceptSucceeded ? "CAUGHT " : "INTERCEPT ") + state.InterceptPayloadId,
                state.InterceptRemainingSeconds, Benefit));
            if (state.Overclocked) rows.Add(new NodeKnownStatus("OVERCLOCKED", state.OverclockRemainingSeconds, Benefit));
            if (state.CleanVisible(realTime)) rows.Add(new NodeKnownStatus("CLEAN", null, Benefit));
            return rows;
        }
    }
}
