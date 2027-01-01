using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Uptime.Connections
{
    public sealed partial class ConnectionsSshOverlay
    {
        [SerializeField] private GameObject authContent;
        [SerializeField] private TMP_Text authUsersHeading, authConnectionsHeading;
        [SerializeField] private TMP_Text[] authUsers, authConnections;
        private JobsState configuredJobs;
        private bool configuringAuth, authConnectionFocus;
        private string selectedTaskId, selectedUser = "PUBLIC";
        private LogicalConnectionState selectedAuthConnection;
        private int userOffset, connectionOffset;
        private readonly List<UserAccount> userRows = new();
        private readonly List<LogicalConnectionState> connectionRows = new();
        private bool Special => configuredJobs != null || configuringAuth;
        private void BindJobsAuth()
        {
            configuredJobs = host.JobsFor(configuredNode); configuringAuth = UserIdentity.IsType(configuredNode, "AUTH");
            selectedTaskId = configuredJobs?.Queue.Count > 0 ? configuredJobs.Queue[0].Id : null;
            selectedUser = "PUBLIC"; selectedAuthConnection = null; authConnectionFocus = false; userOffset = connectionOffset = 0;
        }
        private void RefreshAuthRows()
        {
            userRows.Clear(); string key = SearchKey(filter);
            foreach (var a in host.Accounts)
            {
                bool match = SearchKey(a.Id).Contains(key);
                if (!match) foreach (var c in host.RuntimeConnections)
                    if (c.IsLive && c.UserId == a.Id && c.KnownIdentity != "??" && SearchKey(c.KnownIdentity).Contains(key)) { match = true; break; }
                if (match) userRows.Add(a);
            }
            if (!userRows.Exists(a => a.Id == selectedUser)) { selectedUser = userRows.Count > 0 ? userRows[0].Id : null; selectedAuthConnection = null; }
            connectionRows.Clear(); foreach (var c in host.RuntimeConnections) if (c.IsLive && c.UserId == selectedUser) connectionRows.Add(c);
            if (selectedAuthConnection != null && !connectionRows.Contains(selectedAuthConnection)) selectedAuthConnection = null;
        }
        private bool InfrastructureKeys(Keyboard k)
        {
            if (!Special) return false;
            if (configuringAuth && !host.AuthNodeUsable(configuredNode)) return true;
            if (k.tabKey.wasPressedThisFrame) CyclePanel(k.shiftKey.isPressed ? -1 : 1);
            if (k.downArrowKey.wasPressedThisFrame) MoveSelection(1);
            if (k.upArrowKey.wasPressedThisFrame) MoveSelection(-1);
            if (configuringAuth)
            {
                if (k.leftArrowKey.wasPressedThisFrame) { authConnectionFocus = false; Render(); }
                if (k.rightArrowKey.wasPressedThisFrame)
                { RefreshAuthRows(); authConnectionFocus = true; if (selectedAuthConnection == null && connectionRows.Count > 0) selectedAuthConnection = connectionRows[0]; Render(); }
                if (!authConnectionFocus && k.backspaceKey.wasPressedThisFrame && filter.Length > 0) { filter=filter.Substring(0,filter.Length-1); Render(); }
                if (!authConnectionFocus && k.enterKey.wasPressedThisFrame) ApplySelected();
                if (authConnectionFocus && k.xKey.wasPressedThisFrame && selectedAuthConnection != null)
                {
                    var c=selectedAuthConnection; string id=c.KnownIdentity;
                    bool killed=host.AuthKill(c); terminal.AppendText(killed ? "KILLED " + id : "KILL FAILED " + id, ordinaryColor);
                    selectedAuthConnection=null; Render();
                }
            }
            else if (page == 1)
            {
                var t = SelectedTask();
                if (k.leftArrowKey.wasPressedThisFrame) { host.MoveTask(t,-1); Render(); }
                if (k.rightArrowKey.wasPressedThisFrame) { host.MoveTask(t,1); Render(); }
                if (k.xKey.wasPressedThisFrame) { host.CancelTask(t); selectedTaskId=null; Render(); }
            }
            else if (k.enterKey.wasPressedThisFrame) ApplySelected();
            return true;
        }
        private JobsTask SelectedTask()
        { if (configuredJobs != null) foreach(var t in configuredJobs.Queue) if(t.Id==selectedTaskId) return t; return null; }
        private void InfrastructureMove(int direction)
        {
            if (configuredJobs != null)
            {
                if (page != 1) return;
                int index=-1; for(int i=0;i<configuredJobs.Queue.Count;i++) if(configuredJobs.Queue[i].Id==selectedTaskId) index=i;
                if(configuredJobs.Queue.Count>0) selectedTaskId=configuredJobs.Queue[Mathf.Clamp(index+direction,0,configuredJobs.Queue.Count-1)].Id;
            }
            else
            {
                RefreshAuthRows();
                if (authConnectionFocus)
                {
                    int index=connectionRows.IndexOf(selectedAuthConnection);
                    if(connectionRows.Count>0) selectedAuthConnection=connectionRows[Mathf.Clamp(index+direction,0,connectionRows.Count-1)];
                }
                else
                {
                    int index=userRows.FindIndex(a=>a.Id==selectedUser);
                    if(userRows.Count>0) selectedUser=userRows[Mathf.Clamp(index+direction,0,userRows.Count-1)].Id;
                    selectedAuthConnection=null; connectionOffset=0;
                }
            }
            Render();
        }
        private void RenderInfrastructure()
        {
            authContent?.SetActive(configuringAuth && host.AuthNodeUsable(configuredNode));
            foreach(var choice in choices) choice.transform.parent.gameObject.SetActive(false);
            filterLabel.gameObject.SetActive(false); information.gameObject.SetActive(false);
            if (configuringAuth)
            {
                panelTabs.text="USERS / CONNECTIONS";
                bool available=host.AuthNodeUsable(configuredNode);
                currentPolicy.text=available ? host.ActiveNamedUsers + " ACTIVE NAMED USERS · NETWORK-WIDE ACCESS" : "CAPABILITY UNAVAILABLE · STORED POLICIES RETAINED";
                description.text=available ? "←→ SECTION · ENTER ACCESS · X KILL CONNECTION" : "LOOKUP AND CONTROL NEED A USABLE AUTH";
                filterLabel.gameObject.SetActive(available); filterLabel.text="FIND: " + filter + "_";
                if(available)
                {
                    RefreshAuthRows(); int ui=userRows.FindIndex(a=>a.Id==selectedUser), ci=connectionRows.IndexOf(selectedAuthConnection);
                    userOffset=Mathf.Clamp(userOffset,Math.Max(0,ui-4),Math.Max(0,ui));
                    connectionOffset=Mathf.Clamp(connectionOffset,Math.Max(0,ci-4),Math.Max(0,ci));
                    authUsersHeading.text=(authConnectionFocus?"USERS":"[USERS]")+" · ACTIVE / ACCESS";
                    authConnectionsHeading.text=(authConnectionFocus?"[CONNECTIONS]":"CONNECTIONS")+" / " + (selectedUser ?? "NONE");
                    for(int i=0;i<5;i++)
                    {
                        int a=i+userOffset; authUsers[i].gameObject.SetActive(a<userRows.Count);
                        if(a<userRows.Count) { var u=userRows[a]; authUsers[i].color=u.Id==selectedUser?selectedColor:ordinaryColor; authUsers[i].text=(u.Id==selectedUser?"> ":"  ")+u.Id+"  "+u.ActiveCount+"  "+(u.IsPublic?"--":u.Enabled?"ON":"OFF"); }
                        int b=i+connectionOffset; authConnections[i].gameObject.SetActive(b<connectionRows.Count);
                        if(b<connectionRows.Count) { var c=connectionRows[b]; authConnections[i].color=c==selectedAuthConnection?selectedColor:ordinaryColor; authConnections[i].text=(c==selectedAuthConnection?"> ":"  ")+(c.SchedulerControlled?"~":"")+c.KnownIdentity+(c.IsImportant?"!":"")+"  "+c.TargetNode.NodeId+"\n  "+c.Definition.ClaimedPurpose; }
                    }
                }
                hint.text=available?"←→ SECTION  ↑↓ SELECT  ENTER ACCESS / X KILL  ESC CLOSE":"CAPABILITY UNAVAILABLE · ESC CLOSE";
            }
            else
            {
                int running=0; foreach(var t in configuredJobs.Queue) if(t.Execution?.IsLive==true) running++;
                panelTabs.text=page==0?"[CONTROL]    QUEUE":"CONTROL    [QUEUE]";
                currentPolicy.text=(configuredJobs.Paused?"PAUSED":"PLAYING")+$"  {running}/{configuredJobs.Slots} EXECUTION SLOTS";
                description.text=page==0?"ENTER PLAY / PAUSE · DEADLINES CONTINUE":"TASK / CONN · TARGET · EXEC LEFT / DUE IN";
                if(page==1)
                {
                    var task=SelectedTask(); int index=-1; for(int i=0;i<configuredJobs.Queue.Count;i++) if(configuredJobs.Queue[i]==task) index=i;
                    if(index>=0) { firstVisible=Mathf.Clamp(firstVisible,Math.Max(0,index-4),index); }
                    firstVisible=Mathf.Clamp(firstVisible,0,Math.Max(0,configuredJobs.Queue.Count-5));
                    for(int r=0;r<Math.Min(5,configuredJobs.Queue.Count-firstVisible);r++)
                    {
                        var t=configuredJobs.Queue[firstVisible+r]; var c=t.Execution;
                        string status=configuredJobs.Paused?"PAUSED":c==null?"WAIT":c.IsSuspended?"HOLD":c.IsTraversing?"CONNECT":"RUN";
                        choices[r].transform.parent.gameObject.SetActive(true);
                        choices[r].text=(t.Id==selectedTaskId?"> ":"  ")+t.Id.Substring(t.Id.IndexOf(':')+1)+" "+t.VisibleConnection+" "+t.Target+
                            $" {t.NominalRemaining:0}s / {Mathf.Max(0,t.Deadline-host.SimulationTimeSeconds):0}s "+status+(t.Source.WorkPlan.Importance==BusinessImportance.Important?" !":"");
                        choices[r].color=t.Id==selectedTaskId?selectedColor:ordinaryColor;
                        choiceButtons[r].interactable=false;
                    }
                }
                hint.text=page==0?"TAB QUEUE  ENTER PLAY/PAUSE  ESC CLOSE":"TAB CONTROL  ↑↓ SELECT  ←→ MOVE  X CANCEL  ESC CLOSE";
            }
            if(!OwnsInput) hint.text="INPUT SUSPENDED";
            if(!escapeTarget) hint.text=hint.text.Replace(" ESC CLOSE","");
        }
    }
}
