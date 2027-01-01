using TMPro;
using UnityEditor;
using UnityEngine;

namespace Uptime.Connections.EditorTools
{
    public static class JobsAuthAuthoring
    {
        private static void Bind(Object owner, string field, Object value)
        { var s=new SerializedObject(owner); s.FindProperty(field).objectReferenceValue=value; s.ApplyModifiedPropertiesWithoutUndo(); }
        private static TMP_Text Label(Transform parent, string name, TMP_Text source, float x, float y, float width, float height, float size)
        {
            var text=new GameObject(name,typeof(RectTransform),typeof(TextMeshProUGUI)).GetComponent<TMP_Text>(); text.transform.SetParent(parent,false);
            text.font=source.font; text.fontSharedMaterial=source.fontSharedMaterial; text.fontSize=size; text.color=source.color; text.raycastTarget=false;
            text.textWrappingMode=TextWrappingModes.NoWrap; text.overflowMode=TextOverflowModes.Ellipsis; text.richText=false; text.text=name;
            var r=text.rectTransform; r.anchorMin=r.anchorMax=new Vector2(0,1); r.pivot=new Vector2(0,1); r.anchoredPosition=new Vector2(x,y); r.sizeDelta=new Vector2(width,height);
            return text;
        }
        public static void Apply()
        {
            string path=ApiConfigurationAuthoring.Prefab;
            var root=PrefabUtility.LoadPrefabContents(path); var ssh=root.GetComponent<ConnectionsSshOverlay>(); var s=new SerializedObject(ssh);
            var source=(TMP_Text)s.FindProperty("title").objectReferenceValue;
            var prior=root.transform.Find("AUTH sections"); if(prior!=null) Object.DestroyImmediate(prior.gameObject);
            var section=new GameObject("AUTH sections",typeof(RectTransform)); var frame=(RectTransform)section.transform; frame.SetParent(root.transform,false);
            frame.anchorMin=Vector2.zero; frame.anchorMax=Vector2.one; frame.offsetMin=frame.offsetMax=Vector2.zero;
            var users=Label(frame,"Users heading",source,22,-268,316,32,16);
            var connections=Label(frame,"Connections heading",source,356,-268,322,32,16);
            Bind(ssh,"authContent",section); Bind(ssh,"authUsersHeading",users); Bind(ssh,"authConnectionsHeading",connections);
            s=new SerializedObject(ssh); var u=s.FindProperty("authUsers");var c=s.FindProperty("authConnections");u.arraySize=c.arraySize=5;
            for(int i=0;i<5;i++)
            {
                u.GetArrayElementAtIndex(i).objectReferenceValue=Label(frame,"User "+i,source,22,-310-i*54,316,48,16);
                c.GetArrayElementAtIndex(i).objectReferenceValue=Label(frame,"Connection "+i,source,356,-310-i*54,322,48,15);
            }
            s.ApplyModifiedPropertiesWithoutUndo(); section.SetActive(false);
            PrefabUtility.SaveAsPrefabAsset(root,path); PrefabUtility.UnloadPrefabContents(root);
            path="Assets/Prefabs/Connections/InspectOutput.prefab"; root=PrefabUtility.LoadPrefabContents(path);
            foreach(var entry in root.GetComponentsInChildren<InspectEntry>(true))
            {
                var fields=new SerializedObject(entry); var purpose=(TMP_Text)fields.FindProperty("purpose").objectReferenceValue;
                var old=purpose.transform.parent.Find("AUTH user"); if(old!=null) Object.DestroyImmediate(old.gameObject);
                var user=Label(purpose.transform.parent,"AUTH user",purpose,16,-80,400,22,15); user.text="USER svc_inventory"; user.gameObject.SetActive(false);
                Bind(entry,"userLabel",user);
            }
            PrefabUtility.SaveAsPrefabAsset(root,path); PrefabUtility.UnloadPrefabContents(root); AssetDatabase.SaveAssets();
        }
    }
}
