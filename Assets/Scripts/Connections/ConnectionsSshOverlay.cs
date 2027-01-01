using System;
using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Uptime.Connections
{
    // One authored local shell; input ownership is independent of LIFO Escape targeting.
    public sealed partial class ConnectionsSshOverlay : MonoBehaviour, IEscapeTarget
    {
        [SerializeField] private EscapeCoordinator escapeCoordinator;
        [SerializeField] private ConnectionsWindowPlacement placement;
        [SerializeField] private ConnectionsDuelOverlay duelOverlay;
        [SerializeField] private ConnectionsCleanOverlay cleanOverlay;
        [SerializeField] private TMP_Text title, currentPolicy, hint, description, panelTabs, filterLabel, information;
        [SerializeField] private TMP_Text[] choices;
        [SerializeField] private Button[] choiceButtons;
        [SerializeField] private Color selectedColor = new(.64f, .94f, .81f);
        [SerializeField] private Color ordinaryColor = new(.47f, .64f, .62f);
        private SimulationHost host;
        private Terminal terminal;
        private NodeView configuredNode;
        private DatabaseState database;
        private IReadOnlyList<ConnectionTrafficProfile> catalog;
        private readonly List<int> filtered = new();
        private int selected, firstVisible, page, activityOffset;
        private string filter = "";
        private bool configuringCache, opened, suspended, waitingForRelease, escapeTarget;
        private Keyboard subscribedKeyboard;
        private float nextRender;
        public bool IsOpen => opened && gameObject.activeInHierarchy;
        public bool OwnsInput => IsOpen && !suspended && !(duelOverlay != null && duelOverlay.IsOpen) &&
            !(cleanOverlay != null && cleanOverlay.WantsKeyboardFocus);
        public bool CanDismissWithEscape => IsOpen;
        public int SelectedIndex => selected;
        public int PanelIndex => page;
        public string Filter => filter;
        public int MatchCount => filtered.Count;
        public int VisibleCount => page == 0 ? Math.Min(5, database != null ? database.Tables.Count + (database.Vacuum != null ? 1 : 0) : filtered.Count) : 0;
        public string PanelText => information != null ? information.text : "";
        public NodeView ConfiguredNode => configuredNode;

        public bool Open(SimulationHost simulation, Terminal owner) => Open(simulation, owner, simulation?.ApiConfigurationNode);
        public bool Open(SimulationHost simulation, Terminal owner, NodeView node)
        {
            if (simulation == null || simulation.RunEnded || node == null || owner == null) return false;
            if (node != simulation.ApiConfigurationNode && node != simulation.CacheConfigurationNode && simulation.DatabaseFor(node) == null && simulation.JobsFor(node) == null && !UserIdentity.IsType(node,"AUTH")) return false;
            if (opened) Close();
            host = simulation; terminal = owner; configuredNode = node;
            configuringCache = node == host.CacheConfigurationNode; database = host.DatabaseFor(node);
            catalog = configuringCache ? host.CachePurposeChoices : host.ApiPurposeChoices;
            selected = firstVisible = page = activityOffset = 0; filter = ""; Refilter();
            if (database == null) for (int i = 0; i < filtered.Count; i++)
                if (filtered[i] >= 0 && catalog[filtered[i]].id == SelectedPurpose) selected = i;
            BindJobsAuth();
            opened = true; suspended = false; if (filterLabel != null) filterLabel.richText = false;
            host.ApiPolicyChanged += Render; host.CachePolicyChanged += Render; host.SimulationReset += Abort; host.RunFinished += Abort;
            gameObject.SetActive(true); title.text = "SSH / " + configuredNode.NodeId;
            for (int i = 0; i < choiceButtons.Length; i++)
            {
                int row = i; choiceButtons[i].onClick.RemoveAllListeners();
                choiceButtons[i].onClick.AddListener(() => { if (!OwnsInput || page != 0) return; selected = firstVisible + row; ApplySelected(); });
            }
            terminal.SuspendKeyboard(true);
            SubscribeKeyboard(); waitingForRelease = subscribedKeyboard != null && subscribedKeyboard.anyKey.isPressed;
            placement.PlaceSsh(configuredNode); transform.SetAsLastSibling();
            escapeCoordinator.Register(this); EventSystem.current?.SetSelectedGameObject(gameObject);
            Render(); return true;
        }
        private void SubscribeKeyboard()
        {
            if (subscribedKeyboard == Keyboard.current) return;
            if (subscribedKeyboard != null) subscribedKeyboard.onTextInput -= OnText;
            subscribedKeyboard = Keyboard.current;
            if (subscribedKeyboard != null) subscribedKeyboard.onTextInput += OnText;
        }
        private void OnText(char character)
        {
            if (configuringAuth)
            { if (OwnsInput && !waitingForRelease && !authConnectionFocus && host.AuthNodeUsable(configuredNode) && !char.IsControl(character) && filter.Length<64) { filter+=character; Render(); } return; }
            if (configuredJobs != null) return;
            if (!OwnsInput || waitingForRelease || page != 0 || database != null || char.IsControl(character)) return;
            if (subscribedKeyboard != null && (subscribedKeyboard.ctrlKey.isPressed || subscribedKeyboard.leftMetaKey.isPressed || subscribedKeyboard.rightMetaKey.isPressed)) return;
            if (filter.Length < 64) SetFilter(filter + character);
        }
        public static string SearchKey(string text)
        {
            var b = new StringBuilder(); foreach (char c in text ?? "") if (char.IsLetterOrDigit(c)) b.Append(char.ToLowerInvariant(c));
            return b.ToString();
        }
        public void SetFilter(string value)
        {
            if (!OwnsInput || page != 0 || database != null) return;
            filter = value ?? ""; selected = firstVisible = 0; Refilter(); Render();
        }
        private void Refilter()
        {
            filtered.Clear(); string key = SearchKey(filter);
            if (SearchKey("NONE CLEAR POLICY").Contains(key)) filtered.Add(-1);
            for (int i = 0; catalog != null && i < catalog.Count; i++)
                if (SearchKey(catalog[i].claimedPurpose).Contains(key) || SearchKey(catalog[i].id).Contains(key)) filtered.Add(i);
        }
        public void SuspendKeyboard(bool value, bool guardHeldKeys = false)
        { suspended = value; if (guardHeldKeys) waitingForRelease = true; }
        public void RestoreKeyboardFocus()
        {
            if (!IsOpen || host.RunEnded) return;
            terminal.SuspendKeyboard(true); waitingForRelease = true;
            EventSystem.current?.SetSelectedGameObject(gameObject);
        }
        private void Update()
        {
            if (!IsOpen) return;
            if (host == null || host.RunEnded) { Abort(); return; }
            SubscribeKeyboard();
            if (Time.unscaledTime >= nextRender) { nextRender = Time.unscaledTime + .15f; Render(); }
            if (!OwnsInput) return;
            var keyboard = Keyboard.current; if (keyboard == null) return;
            if (waitingForRelease) { if (!keyboard.anyKey.isPressed) waitingForRelease = false; return; }
            if (InfrastructureKeys(keyboard)) return;
            if (keyboard.tabKey.wasPressedThisFrame) CyclePanel(keyboard.shiftKey.isPressed ? -1 : 1);
            if (keyboard.downArrowKey.wasPressedThisFrame) MoveSelection(1);
            if (keyboard.upArrowKey.wasPressedThisFrame) MoveSelection(-1);
            if (keyboard.backspaceKey.wasPressedThisFrame && filter.Length > 0) SetFilter(filter.Substring(0, filter.Length - 1));
            if (keyboard.enterKey.wasPressedThisFrame || keyboard.numpadEnterKey.wasPressedThisFrame) ApplySelected();
        }
        public void CyclePanel(int direction = 1)
        { if (!OwnsInput || configuringAuth) return; page = (page + direction + 2) % 2; Render(); }
        public void MoveSelection(int direction)
        {
            if (!OwnsInput) return;
            if (Special) { InfrastructureMove(direction); return; }
            if (page == 1)
            {
                int count = database?.Activity.Count ?? 0;
                if (database == null && host.RuntimeConnections != null) foreach (var c in host.RuntimeConnections)
                    if (c.IsLive && (configuredNode == host.ApiConfigurationNode ? InfrastructureReadout.PolicyRoute(c, configuredNode) : c.CurrentOperation == OperationKind.Read)) count++;
                activityOffset = Mathf.Clamp(activityOffset + direction, 0, Math.Max(0, count - 5));
            }
            else selected = Mathf.Clamp(selected + direction, 0, Math.Max(0, database != null ? database.Tables.Count + (database.Vacuum != null ? 1 : 0) - 1 : filtered.Count - 1));
            Render();
        }
        public void ApplySelected()
        {
            if (!OwnsInput) return;
            if (configuringAuth) { if (!authConnectionFocus && host.AuthNodeUsable(configuredNode)) { host.ToggleAccount(selectedUser,out var text); terminal.AppendText(text,ordinaryColor); Render(); } return; }
            if (configuredJobs != null) { if(page==0) host.SetJobsPaused(configuredNode,!configuredJobs.Paused); Render(); return; }
            if (page != 0) return;
            bool accepted; string result;
            if (database != null)
            {
                if (selected == database.Tables.Count && database.Vacuum != null) accepted = host.TryCancelVacuum(configuredNode, out result);
                else if (selected < database.Tables.Count) accepted = host.TryStartVacuum(configuredNode, database.Tables[selected].Id, out result);
                else return;
            }
            else
            {
                if (filtered.Count == 0 || selected >= filtered.Count) return;
                int index = filtered[selected]; string id = index < 0 ? null : catalog[index].id;
                accepted = configuringCache ? host.TrySetCachePurpose(id, out result) : host.TrySetApiPurpose(id, out result);
            }
            terminal.AppendText(result, accepted ? selectedColor : new Color(1f, .63f, .39f));
            Render(); EventSystem.current?.SetSelectedGameObject(gameObject);
        }
        private string SelectedPurpose => configuringCache ? host.CachePurposeId : host.ApiFavoredPurposeId;
        private void Render()
        {
            if (host == null || catalog == null) return;
            if (Special) { RenderInfrastructure(); return; }
            authContent?.SetActive(false);
            if (panelTabs != null) panelTabs.text = page == 0 ? (database != null ? "[MAINTENANCE]    ACTIVITY" : "[CONFIGURATION]    ACTIVITY") :
                (database != null ? "MAINTENANCE    [ACTIVITY]" : "CONFIGURATION    [ACTIVITY]");
            currentPolicy.text = database != null ? InfrastructureReadout.Vacuum(database) :
                (configuringCache ? "CACHED: " : "FAVORED: ") + (string.IsNullOrEmpty(SelectedPurpose) ? "NONE" : SelectedPurpose) +
                (configuringCache ? "" : $"   ×{host.ApiAllocationWeight:G3}");
            description.text = database != null ? "↑↓ TABLE / CANCEL · ENTER START · RESTORES AT COMPLETION" : configuringCache ?
                $"READ ONLY · WORK ×{host.CachedWorkMultiplier:G3} · LOAD ×{host.CachedLoadMultiplier:G3}" : "FAVOR ONE PURPOSE · TOTAL CAPACITY UNCHANGED";
            selected = Mathf.Clamp(selected, 0, Math.Max(0, database != null ? database.Tables.Count + (database.Vacuum != null ? 1 : 0) - 1 : filtered.Count - 1));
            if (selected < firstVisible) firstVisible = selected;
            if (selected >= firstVisible + 5) firstVisible = selected - 4;
            firstVisible = Math.Max(0, Math.Min(firstVisible, Math.Max(0, filtered.Count - 5)));
            if (database != null) firstVisible = 0;
            if (filterLabel != null) { filterLabel.gameObject.SetActive(page == 0 && database == null);
                filterLabel.text = "FIND: " + (filter.Length == 0 ? "_" : filter + "_") + (filtered.Count == 0 ? "   NO MATCH" : $"   {firstVisible + 1}–{Math.Min(firstVisible + 5, filtered.Count)} / {filtered.Count}"); }
            for (int row = 0; row < choices.Length; row++)
            {
                int i = firstVisible + row; bool show = page == 0 && row < 5 && i < (database != null ? database.Tables.Count + (database.Vacuum != null ? 1 : 0) : filtered.Count);
                choices[row].transform.parent.gameObject.SetActive(show); if (!show) continue;
                string text;
                if (database != null) text = i == database.Tables.Count ? "CANCEL VACUUM / " + database.Vacuum.Table.Id :
                    database.Tables[i].Id.ToUpperInvariant() + $"   {database.Tables[i].Efficiency * 100:0.##}%" + (host.CorruptorFor(configuredNode)?.TableId == database.Tables[i].Id ? "   VACUUM BLOCKED" : database.Vacuum?.Table == database.Tables[i] ? "   VACUUMING" : database.Tables[i].Efficiency == 0 ? "   WAITING / 0 LOAD" : "");
                else { int index = filtered[i]; string id = index < 0 ? null : catalog[index].id;
                    bool active = id == (string.IsNullOrEmpty(SelectedPurpose) ? null : SelectedPurpose);
                    text = (active ? "[X] " : "[ ] ") + (index < 0 ? "NONE / CLEAR POLICY" : catalog[index].claimedPurpose); }
                choices[row].text = (i == selected ? "> " : "  ") + text;
                choices[row].color = i == selected ? selectedColor : ordinaryColor;
                choiceButtons[row].interactable = OwnsInput;
            }
            if (information != null) { information.gameObject.SetActive(page == 1); if (page == 1) information.text = InfrastructureReadout.Activity(host, configuredNode, activityOffset, 5); }
            hint.text = (OwnsInput ? "TAB / SHIFT TAB PANELS" : "INPUT SUSPENDED") + (page == 0 ? "   ↑↓ ENTER" : "   ↑↓ SCROLL") + (escapeTarget ? "   ESC CLOSE" : "");
        }
        public void SetEscapeTarget(bool targeted) { escapeTarget = targeted; if (IsOpen) Render(); }
        public void DismissFromEscape() => Close();
        public void Abort() => Close();
        public void Close()
        {
            if (!opened) return; opened = false;
            if (subscribedKeyboard != null) subscribedKeyboard.onTextInput -= OnText; subscribedKeyboard = null;
            if (host != null) { host.ApiPolicyChanged -= Render; host.CachePolicyChanged -= Render; host.SimulationReset -= Abort; host.RunFinished -= Abort; }
            escapeCoordinator?.Unregister(this); gameObject.SetActive(false);
            if (duelOverlay == null || !duelOverlay.IsOpen)
            { terminal?.SuspendKeyboard(false, true); if (cleanOverlay != null && cleanOverlay.WantsKeyboardFocus) cleanOverlay.RestoreKeyboardFocus(); else terminal?.RestoreKeyboardFocus(); }
        }
        private void OnDisable() { if (opened) Close(); }
    }
}
