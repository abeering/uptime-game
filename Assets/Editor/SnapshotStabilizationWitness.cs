using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    [InitializeOnLoad]
    public static class SnapshotStabilizationWitness
    {
        private const string Active="Uptime.SnapshotStabilization.Active";
        private const string Output="Docs/Review/ConnectionsTopologySnapshotV0/stabilization-diagnostics.txt";
        private static readonly (string file,string state,bool hostile)[] Cases={
            ("1701-r.3.2.3","r.3.2",false),
            ("1701-r.3.2.3","r.3.2",true),
            ("1701-r.3.2.3","r",true),
            ("1701-r.1.1.1.2.3.1","r.1.1.1.2.3.1",true) };
        private static readonly Dictionary<string,float[]> peaks=new();
        private static int index
        {get=>SessionState.GetInt("Uptime.SnapshotStabilization.Index",0);set=>SessionState.SetInt("Uptime.SnapshotStabilization.Index",value);}
        private static int phase
        {get=>SessionState.GetInt("Uptime.SnapshotStabilization.Phase",0);set=>SessionState.SetInt("Uptime.SnapshotStabilization.Phase",value);}
        private static double deadline;
        static SnapshotStabilizationWitness()=>EditorApplication.update+=Tick;
        public static void Run()
        {
            if(!Application.isBatchMode || SessionState.GetBool(Active,false))
                throw new InvalidOperationException("Stabilization witness needs one batch Editor.");
            VerifyCompatibility();
            EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsEndgame.unity");
            var endgame=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
            var sshPrefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Connections/ConnectionsSshOverlay.prefab");
            Check(endgame.ApiPurposeChoices.Count==9 &&
                new SerializedObject(sshPrefab.GetComponent<ConnectionsSshOverlay>()).FindProperty("choices").arraySize==10,
                "Endgame nine PURPOSEs plus NONE fit authored SSH rows");
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            File.WriteAllText(Output,"Unity batch Play Mode; deterministic traffic seed 1701; 180 simulation seconds or natural ending.\n"+
                "Peak fields: legitimate/hostile processing requested and allocated LOAD, then total node requested/allocated/shortfall.\n");
            index=phase=0;SessionState.SetBool(Active,true);
        }
        public static void VerifyCompatibility()
        {
            var allowed=new HashSet<string>(new[]{"product-lookup","customer-login","cart-pricing",
                "order-submit","inventory-sync","sales-export"},StringComparer.OrdinalIgnoreCase);
            foreach(var circumstance in new[]{CompanyCircumstance.ProductLaunch,CompanyCircumstance.AccidentalVirality})
            {
                var settings=new CompanyShiftSettings{forceCircumstance=circumstance,eventCount=20};
                var shift=CompanyShiftComposer.Compose(settings,1701,SmallCompanyBusinessEvents.PromotionSettings(),
                    CompanyContentVariant.Advanced,allowed);
                var record=shift.Record();
                Check(record.events.Length==20 && record.compatibilityDecisions.Any(d=>d.StartsWith("opening[")),
                    "Advanced missing-WEB opening substituted and recorded: "+circumstance);
                foreach(var plan in shift.Events)
                    Check(plan.Instructions.All(i=>i.kind!=CompanyInstructionKind.SpawnLegitimate || allowed.Contains(i.purposeId)),
                        "Advanced missing-WEB event compatible: "+plan.EventTypeId);
            }
            Debug.Log("Snapshot company compatibility substitutions PASS");
        }
        public static void RunLargeOnly()
        {
            if(!Application.isBatchMode || SessionState.GetBool(Active,false))
                throw new InvalidOperationException("Stabilization witness needs one batch Editor.");
            Directory.CreateDirectory(Path.GetDirectoryName(Output));
            index=3;phase=0;SessionState.SetBool(Active,true);
        }
        private static void Tick()
        {
            if(!SessionState.GetBool(Active,false))return;
            try
            {
                if(index==Cases.Length)
                {SessionState.SetBool(Active,false);Debug.Log("Snapshot stabilization diagnostics PASS");EditorApplication.Exit(0);return;}
                var test=Cases[index];
                if(phase==0 && !EditorApplication.isPlaying)
                {
                    EditorSceneManager.OpenScene("Assets/Scenes/ConnectionsTopologySnapshot.unity");
                    var harness=UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
                    var so=new SerializedObject(harness);
                    so.FindProperty("pathExport").objectReferenceValue=AssetDatabase.LoadAssetAtPath<TextAsset>(
                        "Assets/TopologySnapshots/"+test.file+".json");
                    so.FindProperty("stateId").stringValue=test.state;
                    so.FindProperty("trafficSeed").intValue=1701;
                    so.FindProperty("referenceShiftNumber").intValue=3;
                    so.ApplyModifiedPropertiesWithoutUndo();
                    peaks.Clear();deadline=EditorApplication.timeSinceStartup+90;
                    phase=1;EditorApplication.isPlaying=true;
                }
                else if(phase==1 && EditorApplication.isPlaying)
                {
                    var host=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                    var harness=UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>();
                    if(host==null || harness==null || harness.Snapshot==null || host.RuntimeConnections==null)
                    {if(EditorApplication.timeSinceStartup>deadline)throw new Exception("Snapshot initialization timed out");return;}
                    var traffic=host.GetComponent<ConnectionTrafficDirector>();
                    CheckSsh(host);
                    traffic.HostileGenerationEnabled=test.hostile;
                    Debug.Log("Snapshot stabilization before reset "+test.state);
                    host.enabled=false;host.ResetSimulation();
                    Debug.Log("Snapshot stabilization after reset "+test.state);
                    var run=host.GetComponent<RunDirector>();
                    var resolved=RunDirector.Resolve(run.Configuration,run.Configuration.fixedRunSeed,3);
                    Check(Math.Abs(host.ShiftWorkTarget-resolved.creditTarget)<.01f,"CREDIT reference shift");
                    Check(Math.Abs(traffic.LegitimateMeanArrivalSeconds-resolved.legitimateMeanSeconds)<.01f,"legitimate mean");
                    Check(Math.Abs(traffic.HostileMeanIntervalSeconds-resolved.hostileMeanSeconds)<.01f,"hostile mean");
                    var company=host.GetComponent<CompanyOperationsDirector>();
                    Debug.Log("Snapshot stabilization before company check "+test.state);
                    Check(company.CurrentShiftPlan!=null,"company manifest");
                    foreach(var plan in company.CurrentShiftPlan.Events)traffic.ValidateCompanyEvent(plan);
                    Check(host.ApiPurposeChoices.Count<=9,"supported SSH catalog");
                    Debug.Log("Snapshot stabilization initialized "+test.state+" hostile="+test.hostile);
                    phase=2;
                }
                else if(phase==2 && EditorApplication.isPlaying)
                {
                    var host=UnityEngine.Object.FindFirstObjectByType<SimulationHost>();
                    for(int n=0;n<10 && host.SimulationTimeSeconds<180f && !host.RunEnded;n++)
                    {host.StepSimulation(1f);Sample(host);}
                    if((int)host.SimulationTimeSeconds%20<10)
                        Debug.Log("Snapshot stabilization progress "+test.state+" t="+host.SimulationTimeSeconds.ToString("0.0"));
                    if(host.SimulationTimeSeconds<180f && !host.RunEnded)return;
                    Record(host,test);
                    phase=3;EditorApplication.isPlaying=false;
                }
                else if(phase==3 && !EditorApplication.isPlaying){index++;phase=0;}
            }
            catch(Exception e){SessionState.SetBool(Active,false);Debug.LogException(e);EditorApplication.Exit(1);}
        }
        private static void Sample(SimulationHost host)
        {
            foreach(var node in host.Nodes)
            {
                string id=node.View.NodeId;
                if(!peaks.TryGetValue(id,out var values))peaks.Add(id,values=new float[7]);
                float lr=0,la=0,hr=0,ha=0;
                foreach(var state in host.RuntimeConnections)
                    if(state.IsDemanding && state.TargetNode==node.View)
                    {
                        if(state.IsHostile){hr+=state.DesiredLoad;ha+=state.AllocatedLoad;}
                        else{lr+=state.DesiredLoad;la+=state.AllocatedLoad;}
                    }
                values[0]=Math.Max(values[0],lr);values[1]=Math.Max(values[1],la);
                values[2]=Math.Max(values[2],hr);values[3]=Math.Max(values[3],ha);
                values[4]=Math.Max(values[4],node.RequestedLoad);
                values[5]=Math.Max(values[5],node.AllocatedLoad);
                values[6]=Math.Max(values[6],Math.Max(0,node.RequestedLoad-node.AllocatedLoad));
            }
        }
        private static void CheckSsh(SimulationHost host)
        {
            var overlay=UnityEngine.Object.FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);
            var terminal=UnityEngine.Object.FindFirstObjectByType<Terminal>();
            Check(overlay!=null && terminal!=null,"SSH overlay and terminal");
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Prefabs/Connections/ConnectionsSshOverlay.prefab");
            Check(new SerializedObject(prefab.GetComponent<ConnectionsSshOverlay>()).FindProperty("choices").arraySize==10,
                "ten authored SSH rows");
            var buttons=new SerializedObject(overlay).FindProperty("choiceButtons");
            var input=new SerializedObject(terminal).FindProperty("commandInput").objectReferenceValue as TMPro.TMP_InputField;
            Check(overlay.Open(host,terminal),"API SSH opens");
            Check(!input.interactable,"terminal yields keyboard to SSH");
            int last=host.ApiPurposeChoices.Count;
            ((UnityEngine.UI.Button)buttons.GetArrayElementAtIndex(last).objectReferenceValue).onClick.Invoke();
            Check(host.ApiFavoredPurposeId==host.ApiPurposeChoices[last-1].id,"API last choice applies");
            overlay.Close();Check(input.interactable,"terminal keyboard restored");
            if(host.CacheConfigurationNode!=null)
            {
                Check(overlay.Open(host,terminal,host.CacheConfigurationNode),"CACHE SSH opens");
                int choice=host.CachePurposeChoices.ToList().FindIndex(p=>p.id=="product-lookup")+1;
                Check(choice>0,"CACHE READ choice");
                ((UnityEngine.UI.Button)buttons.GetArrayElementAtIndex(choice).objectReferenceValue).onClick.Invoke();
                Check(host.CachePurposeId=="product-lookup","CACHE READ applies");
                if(UnityEngine.Object.FindFirstObjectByType<TopologySnapshotHarness>().StateId=="r.3.2")
                {
                    var origin=host.FindNodeResources("EXT1").View;
                    var api=host.FindNodeResources("API1").View;
                    var db=host.FindNodeResources("DB1").View;
                    var state=host.RegisterConnection(LogicalConnectionDefinition.FromPlan(new ConnectionSpawnPlan(
                        host.SimulationTimeSeconds,"cache-benefit-check",new[]{origin,api,db},"product-lookup",
                        "Cache benefit check",new[]{new OperationStage(OperationKind.Read,100,5,"Read") })));
                    Check(state.IsCached && state.TargetNode==host.CacheConfigurationNode &&
                        Math.Abs(state.DesiredLoad-5*host.CachedLoadMultiplier)<.01f &&
                        Math.Abs(state.CurrentTotalWork-100*host.CachedWorkMultiplier)<.01f,
                        "CACHE READ moves target and reduces authoritative LOAD and WORK");
                }
                overlay.Close();Check(input.interactable,"terminal keyboard restored after CACHE");
            }
        }
        private static void Record(SimulationHost host,(string file,string state,bool hostile) test)
        {
            var recorder=host.GetComponent<ConnectionsRunRecorder>();
            var log=recorder.CurrentLog;
            var arrivals=log.events.Where(e=>e.type=="plan_queued" && e.definition!=null && e.source!="spawner").ToArray();
            var legitimate=arrivals.Where(e=>!e.definition.isHostile).ToArray();
            var hostile=arrivals.Where(e=>e.definition.isHostile).ToArray();
            var traffic=host.GetComponent<ConnectionTrafficDirector>();
            var company=host.GetComponent<CompanyOperationsDirector>();
            var allowed=new HashSet<string>(traffic.SnapshotEligiblePurposes,StringComparer.OrdinalIgnoreCase);
            foreach(var e in legitimate)
                Check(allowed.Contains(e.definition.profileId) && e.definition.operations.All(op=>
                    op.intendedDestinationNodeId==null || host.Nodes.Any(node=>node.View.NodeId==op.intendedDestinationNodeId &&
                        Compatible(e.definition.profileId,node.View.NodeId,host))),
                    "legitimate planned PURPOSE/destination "+e.definition.profileId);
            var lines=new List<string>{"\nstate="+test.state+" hostile="+test.hostile+" time="+host.SimulationTimeSeconds.ToString("0.0")+
                " ending="+host.Ending+" credit="+host.CreditedWork.ToString("0.0")+"/"+host.ShiftWorkTarget+
                " arrivals="+legitimate.Length+" legitimate + "+hostile.Length+" hostile"};
            lines.Add("eligible="+string.Join(",",host.ApiPurposeChoices.Select(p=>p.id)));
            lines.Add("company="+company.CurrentShiftPlan.CircumstanceId+" events="+company.CurrentShiftPlan.Events.Count+
                " planned_requests="+company.CurrentShiftPlan.Record().events.Sum(e=>e.plannedRequestCount)+
                " generated_requests="+company.GeneratedRequestCount+
                " decisions="+string.Join(";",company.CurrentShiftPlan.Record().compatibilityDecisions));
            foreach(var node in host.Nodes)
            {
                string id=node.View.NodeId;var v=peaks[id];
                lines.Add(id+" cap="+node.LoadCapacity.ToString("0.0")+
                    " planned_legitimate="+legitimate.Count(e=>e.definition.target==id)+
                    " planned_hostile="+hostile.Count(e=>e.definition.target==id)+
                    " peak_legitimate_requested/allocated="+v[0].ToString("0.0")+"/"+v[1].ToString("0.0")+
                    " peak_hostile_requested/allocated="+v[2].ToString("0.0")+"/"+v[3].ToString("0.0")+
                    " peak_total_requested/allocated/shortfall="+v[4].ToString("0.0")+"/"+v[5].ToString("0.0")+"/"+v[6].ToString("0.0"));
            }
            File.AppendAllLines(Output,lines);
            Check(legitimate.Length>0,"legitimate arrivals");
            if(!test.hostile)Check(hostile.Length==0,"hostile generation disabled");
            Debug.Log("Snapshot stabilization " +test.state+" hostile="+test.hostile+" arrivals="+arrivals.Length);
        }
        private static void Check(bool condition,string label){if(!condition)throw new Exception("Snapshot stabilization: "+label);}
        private static bool Compatible(string purpose,string destination,SimulationHost host)
        {
            string kind=destination.TrimEnd('0','1','2','3','4','5','6','7','8','9');
            switch(purpose)
            {
                case "product-lookup":return kind=="DB";
                case "customer-login":return kind=="AUTH";
                case "cart-pricing":case "order-submit":return kind=="API";
                case "inventory-sync":return kind=="JOBS" || kind=="DB" && !host.Nodes.Any(n=>n.View.NodeId.StartsWith("JOBS"));
                case "sales-export":return kind=="RPT" || kind=="DB" && !host.Nodes.Any(n=>n.View.NodeId.StartsWith("RPT"));
                case "storefront-page":return kind=="WEB";
                case "queue-dispatch":return kind=="QUEUE";
                case "file-archive":return kind=="FILES";
                default:return false;
            }
        }
    }
}
