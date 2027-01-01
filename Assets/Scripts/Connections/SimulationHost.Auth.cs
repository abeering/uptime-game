using System;
using System.Collections.Generic;
using UnityEngine;

namespace Uptime.Connections
{
    public sealed partial class SimulationHost
    {
        [Header("AUTH network-wide accounts")]
        [SerializeField] private bool showUserInInspect = true;
        [SerializeField, Range(0,1)] private float authDisruptionChance = .05f;
        [SerializeField, Min(.1f)] private float authDisruptionSeconds = 25;
        private readonly List<UserAccount> accounts = new();
        private readonly Dictionary<string, UserAccount> accountById = new(StringComparer.Ordinal);
        private bool authWasUsable;
        private float nextAuthTelemetry;
        public IReadOnlyList<UserAccount> Accounts => accounts;
        public float AuthDisruptionChance => authDisruptionChance;
        public float AuthDisruptionSeconds => authDisruptionSeconds;
        public bool ShowUserInInspect { get => showUserInInspect; set => showUserInInspect = value; }
        public bool AuthNodeUsable(NodeView node) => UserIdentity.IsType(node, "AUTH") && !IsNodeOffline(node) && ConditionFor(node, ConditionKind.Disrupted) == null;
        public bool UserLookupAvailable => authWasUsable && showUserInInspect;
        public bool AuthUsable { get { foreach (var n in nodes) if (AuthNodeUsable(n.View)) return true; return false; } }
        public UserAccount Account(string id) => id != null && accountById.TryGetValue(id, out var a) ? a : null;
        public bool AccountPermitted(string id) => !AuthUsable || Account(id)?.Enabled != false || id == "PUBLIC";
        private void ResetAuth()
        {
            accounts.Clear(); accountById.Clear();
            foreach (string id in UserIdentity.Accounts) { var a = new UserAccount(id); accounts.Add(a); accountById.Add(id, a); }
            authWasUsable = AuthUsable; nextAuthTelemetry = 0;
        }
        public bool ToggleAccount(string id, out string result)
        {
            var a = Account(id);
            if (RunEnded || !AuthUsable || a == null || a.IsPublic) { result = "ACCOUNT CONTROL UNAVAILABLE"; return false; }
            bool boundary = BeginBoundaryMutation();
            try
            {
                a.Enabled = !a.Enabled;
                recorder?.RecordAccount("account_access_changed", a.Id, simulationTimeSeconds, a.Enabled ? "enabled" : "disabled");
                if (!a.Enabled) RevokeAccounts();
                RefreshAuthTelemetry(); result = a.Id + (a.Enabled ? " ENABLED" : " DISABLED"); return true;
            }
            finally { EndBoundaryMutation(boundary); }
        }
        private void RevokeAccounts()
        {
            if (!AuthUsable || runtimeConnections == null) return;
            var snapshot = runtimeConnections;
            foreach (var c in snapshot)
                if (c.IsLive && !AccountPermitted(c.UserId))
                {
                    recorder?.RecordAccount("account_revoked_connection", c.UserId, simulationTimeSeconds, c.ConnectionId);
                    KillConnection(c.ConnectionId);
                }
        }
        public bool AuthKill(LogicalConnectionState c)
        {
            if (!AuthUsable || c?.IsLive != true) return false;
            string visible = c.KnownIdentity;
            bool killed = KillConnection(visible);
            int action = recorder?.RecordPlayerAction("SSH AUTH / X", visible, killed) ?? 0;
            if (!killed) NotifyFailedIdentityAddress(visible, "kill", action);
            return killed;
        }
        private void RefuseAccount(LogicalConnectionState c)
        {
            recorder?.RecordAccount("account_refused_connection", c.UserId, simulationTimeSeconds, c.ConnectionId);
            CancelConnection(c, c.Route[0].Node.NodeId, ConnectionTerminationCause.AccountDisabled);
        }
        private void UpdateAuthCapability()
        {
            bool usable = AuthUsable;
            if (usable != authWasUsable)
            {
                authWasUsable = usable;
                recorder?.RecordAccount(usable ? "auth_capability_restored" : "auth_capability_lost", null, simulationTimeSeconds, usable ? "enforce_stored_policy" : "fail_open");
                if (usable) RevokeAccounts();
            }
            if (simulationTimeSeconds >= nextAuthTelemetry) { nextAuthTelemetry = simulationTimeSeconds + .2f; RefreshAuthTelemetry(); }
        }
        public void RefreshAuthTelemetry()
        {
            foreach (var a in accounts) { a.ActiveCount = 0; a.AllocatedLoad = 0; }
            if (runtimeConnections == null) return;
            foreach (var c in runtimeConnections)
                if (c.IsLive && Account(c.UserId) is UserAccount a) { a.ActiveCount++; a.AllocatedLoad += c.AllocatedLoad; }
        }
        public int ActiveNamedUsers { get { int count = 0; foreach (var a in accounts) if (!a.IsPublic && a.ActiveCount > 0) count++; return count; } }
        public string AuthSummary()
        {
            if (!AuthUsable) return "USER CAPABILITY UNAVAILABLE\nSTORED ACCESS POLICIES RETAINED\nENFORCEMENT FAIL-OPEN";
            UserAccount recent = null, load = null, count = null;
            foreach (var a in accounts)
            {
                if (a.IsPublic) continue;
                if (a.LastActivity >= 0 && (recent == null || a.LastActivity > recent.LastActivity)) recent = a;
                if (a.ActiveCount == 0) continue;
                if (load == null || a.AllocatedLoad > load.AllocatedLoad) load = a;
                if (count == null || a.ActiveCount > count.ActiveCount) count = a;
            }
            return $"{ActiveNamedUsers} ACTIVE NAMED USERS\nRECENT {recent?.Id ?? "NONE"}\nLOAD {load?.Id ?? "NONE"} {load?.AllocatedLoad ?? 0:0.#}\nCOUNT {count?.Id ?? "NONE"} {count?.ActiveCount ?? 0}\nSSH / USERS + CONNECTIONS";
        }
    }
}
