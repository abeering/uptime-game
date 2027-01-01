using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

namespace Uptime.Connections.EditorTools
{
    // Milestone authoring only: ordinary UI hierarchies are serialized in scenes/prefabs.
    public static class InfrastructureAuthoring
    {
        public const string Card = "Assets/Prefabs/Connections/InfrastructureInstrument.prefab";
        public static readonly string[] Scenes = { "Assets/Scenes/Connections.unity", "Assets/Scenes/ConnectionsAdvanced.unity", "Assets/Scenes/ConnectionsEndgame.unity", "Assets/Scenes/ConnectionsTopologySnapshot.unity" };
        private static void Set(Object obj, string field, Object value)
        { var s = new SerializedObject(obj); s.FindProperty(field).objectReferenceValue = value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static TMP_Text Label(Transform parent, string name, TMP_Text source, float x, float y, float width, float height, float size)
        {
            var label = new GameObject(name, typeof(RectTransform), typeof(TextMeshProUGUI)).GetComponent<TMP_Text>(); label.transform.SetParent(parent, false);
            label.font = source.font; label.fontSharedMaterial = source.fontSharedMaterial; label.fontSize = size;
            label.color = new Color(.7f, .89f, .83f); label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.Normal; label.overflowMode = TextOverflowModes.Ellipsis;
            var r = label.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(0, 1);
            r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(width, height); return label;
        }
        private static void BuildCard(TMP_Text source)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(Card) != null) return;
            var root = new GameObject("Infrastructure instrument", typeof(RectTransform), typeof(Image), typeof(Outline), typeof(InfrastructureInstrument));
            var rect = (RectTransform)root.transform; rect.sizeDelta = new Vector2(320, 266); rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            root.GetComponent<Image>().color = new Color(.035f, .105f, .125f, 1);
            root.GetComponent<Outline>().effectColor = new Color(.42f, .65f, .64f); root.GetComponent<Outline>().effectDistance = Vector2.one;
            var view = root.GetComponent<InfrastructureInstrument>();
            var heading = Label(root.transform, "Node identity", source, 16, -14, 288, 36, 27); heading.text = "DB1";
            var load = Label(root.transform, "Authoritative LOAD", source, 16, -53, 288, 30, 17); load.text = "LOAD 0 / 10   GRANTED 0";
            var status = Label(root.transform, "Known status", source, 16, -85, 288, 26, 17); status.text = "OPERATING";
            var detail = Label(root.transform, "Live instrument", source, 16, -119, 288, 136, 18); detail.text = "LOWEST 100% · 0 NEED CARE\n0 TABLES AT ZERO\nVACUUM IDLE\nNO TABLE ACCESS YET\nSSH DB1 / MAINTENANCE + ACTIVITY";
            Set(view, "heading", heading); Set(view, "load", load); Set(view, "status", status); Set(view, "detail", detail);
            PrefabUtility.SaveAsPrefabAsset(root, Card); Object.DestroyImmediate(root);
        }
        private static void UpdateSsh()
        {
            var root = PrefabUtility.LoadPrefabContents(ApiConfigurationAuthoring.Prefab); var overlay = root.GetComponent<ConnectionsSshOverlay>();
            var s = new SerializedObject(overlay); var source = (TMP_Text)s.FindProperty("title").objectReferenceValue;
            ((RectTransform)root.transform).sizeDelta = new Vector2(700, 660);
            source.rectTransform.sizeDelta = new Vector2(656, 42);
            var policy = (TMP_Text)s.FindProperty("currentPolicy").objectReferenceValue; policy.rectTransform.anchoredPosition = new Vector2(22, -104); policy.rectTransform.sizeDelta = new Vector2(656, 64); policy.fontSize = 20;
            var description = (TMP_Text)s.FindProperty("description").objectReferenceValue; description.rectTransform.anchoredPosition = new Vector2(22, -171); description.rectTransform.sizeDelta = new Vector2(656, 42); description.fontSize = 18;
            var tabs = root.transform.Find("Panel tabs")?.GetComponent<TMP_Text>() ?? Label(root.transform, "Panel tabs", source, 22, -62, 656, 30, 21);
            tabs.text = "[CONFIGURATION]    ACTIVITY";
            var filter = root.transform.Find("Search and position")?.GetComponent<TMP_Text>() ?? Label(root.transform, "Search and position", source, 22, -222, 656, 36, 20); filter.text = "FIND: _";
            var info = root.transform.Find("Activity information")?.GetComponent<TMP_Text>() ?? Label(root.transform, "Activity information", source, 22, -222, 656, 366, 19); info.gameObject.SetActive(false);
            info.textWrappingMode = TextWrappingModes.Normal;
            var rows = s.FindProperty("choices");
            for (int i = 0; i < rows.arraySize; i++)
            {
                var row = (TMP_Text)rows.GetArrayElementAtIndex(i).objectReferenceValue;
                var rect = (RectTransform)row.transform.parent; rect.anchoredPosition = new Vector2(16, -268 - i * 55); rect.sizeDelta = new Vector2(668, 49);
                row.rectTransform.sizeDelta = new Vector2(648, 46); row.fontSize = 20; row.textWrappingMode = TextWrappingModes.NoWrap;
                rect.gameObject.SetActive(i < 5);
            }
            var hint = (TMP_Text)s.FindProperty("hint").objectReferenceValue;
            hint.rectTransform.anchoredPosition = new Vector2(22, -615); hint.rectTransform.sizeDelta = new Vector2(656, 35); hint.fontSize = 18;
            Set(overlay, "panelTabs", tabs); Set(overlay, "filterLabel", filter); Set(overlay, "information", info);
            PrefabUtility.SaveAsPrefabAsset(root, ApiConfigurationAuthoring.Prefab); PrefabUtility.UnloadPrefabContents(root);
        }
        private static void InheritSshFrameSize(ConnectionsSshOverlay overlay)
        {
            // Old scene instances retained the original 660x550 shell dimensions.
            // Inherit the existing 700x660 prefab so its five rows and footer fit.
            var frame = new SerializedObject((RectTransform)overlay.transform);
            PrefabUtility.RevertPropertyOverride(frame.FindProperty("m_SizeDelta"), InteractionMode.AutomatedAction);
        }
        public static void CorrectSshFrames()
        {
            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path);
                InheritSshFrameSize(Object.FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include));
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
        }
        public static void Apply()
        {
            EditorSceneManager.OpenScene(Scenes[0]);
            var source = Object.FindFirstObjectByType<Terminal>().GetComponentsInChildren<TMP_Text>(true).First();
            BuildCard(source); UpdateSsh();
            var card = PrefabUtility.LoadPrefabContents(Card);
            ((RectTransform)card.transform).sizeDelta = new Vector2(296, 220);
            foreach (var text in card.GetComponentsInChildren<TMP_Text>(true))
            {
                var size = text.rectTransform.sizeDelta; size.x = 264;
                float y = text.name == "Node identity" ? -10 : text.name == "Authoritative LOAD" ? -45 : text.name == "Known status" ? -72 : -102;
                size.y = text.name == "Node identity" ? 36 : text.name == "Live instrument" ? 108 : 26;
                text.rectTransform.sizeDelta = size; text.rectTransform.anchoredPosition = new Vector2(16, y);
                if (text.name != "Node identity") text.fontSize = 16;
            }
            PrefabUtility.SaveAsPrefabAsset(card, Card); PrefabUtility.UnloadPrefabContents(card);
            foreach (string path in Scenes)
            {
                var scene = EditorSceneManager.OpenScene(path);
                var host = Object.FindFirstObjectByType<SimulationHost>(); var terminal = Object.FindFirstObjectByType<Terminal>();
                var ssh = Object.FindFirstObjectByType<ConnectionsSshOverlay>(FindObjectsInactive.Include);
                InheritSshFrameSize(ssh);
                var clean = Object.FindFirstObjectByType<ConnectionsCleanOverlay>(FindObjectsInactive.Include);
                var intrusion = Object.FindFirstObjectByType<ConnectionsDuelOverlay>(FindObjectsInactive.Include);
                var topology = (RectTransform)host.Nodes[0].View.transform.parent.parent;
                var window = topology.parent.gameObject;
                var monitoring = window.GetComponent<ConnectionsMonitoringWindow>() ?? window.AddComponent<ConnectionsMonitoringWindow>();
                var group = topology.GetComponent<CanvasGroup>(); if (group == null) group = topology.gameObject.AddComponent<CanvasGroup>();
                var area = window.transform.Find("Infrastructure instruments") as RectTransform;
                if (area == null)
                {
                    area = new GameObject("Infrastructure instruments", typeof(RectTransform), typeof(CanvasGroup)).GetComponent<RectTransform>(); area.SetParent(window.transform, false);
                    area.anchorMin = topology.anchorMin; area.anchorMax = topology.anchorMax; area.pivot = topology.pivot;
                    area.sizeDelta = topology.sizeDelta; area.anchoredPosition = topology.anchoredPosition;
                    area.SetSiblingIndex(topology.GetSiblingIndex() + 1);
                }
                area.GetComponent<CanvasGroup>().alpha = 0; area.gameObject.SetActive(false);
                var label = window.GetComponentsInChildren<TMP_Text>(true).First(t => t.text == "NETWORK / PHYSICAL TOPOLOGY" || t.text.Contains("[NETWORK]"));
                label.text = "[NETWORK]    INFRASTRUCTURE    TAB / SWITCH VIEW"; label.fontSize = 20;
                label.rectTransform.anchorMin = new Vector2(0, 1); label.rectTransform.anchorMax = new Vector2(1, 1);
                label.rectTransform.pivot = new Vector2(.5f, 1); label.rectTransform.anchoredPosition = new Vector2(0, -8);
                label.rectTransform.sizeDelta = new Vector2(-40, 34);
                foreach (var obj in new Object[] { label, label.rectTransform }) PrefabUtility.RecordPrefabInstancePropertyModifications(obj);
                Set(monitoring, "host", host); Set(monitoring, "terminal", terminal); Set(monitoring, "ssh", ssh); Set(monitoring, "clean", clean); Set(monitoring, "intrusion", intrusion);
                Set(monitoring, "statuses", Object.FindFirstObjectByType<NodeStatusPresenter>());
                Set(monitoring, "topologyArea", topology); Set(monitoring, "infrastructureArea", area);
                Set(monitoring, "networkGroup", group); Set(monitoring, "infrastructureGroup", area.GetComponent<CanvasGroup>());
                Set(monitoring, "instrumentPrefab", AssetDatabase.LoadAssetAtPath<GameObject>(Card).GetComponent<InfrastructureInstrument>()); Set(monitoring, "tabs", label);
                Set(ssh, "cleanOverlay", clean);
                var placement = Object.FindFirstObjectByType<ConnectionsWindowPlacement>();
                var placementFields = new SerializedObject(placement); var content = placementFields.FindProperty("sshContent");
                var sshLabels = ssh.GetComponentsInChildren<TMP_Text>(true); content.arraySize = sshLabels.Length;
                for (int i = 0; i < sshLabels.Length; i++) content.GetArrayElementAtIndex(i).objectReferenceValue = sshLabels[i].rectTransform;
                placementFields.ApplyModifiedPropertiesWithoutUndo();
                EditorSceneManager.MarkSceneDirty(scene); EditorSceneManager.SaveScene(scene);
            }
            AssetDatabase.SaveAssets();
        }
    }
}
