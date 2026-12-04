using System;
using System.IO;
using System.Text;
using RPG.UI.SkillTree;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SkillTreeBatch2Audit
{
  [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 2/Audit Layout")]
  public static void Run()
  {
    const string prefab="Assets/Prefabs/TuitenDu/Profiel/UI_ProfilePanel.prefab";
    var sb=new StringBuilder();
    var go=PrefabUtility.LoadPrefabContents(prefab);
    try
    {
      var panel=go.GetComponentInChildren<UISkillTreePanel>(true);
      if(panel==null) throw new Exception("UISkillTreePanel missing");
      sb.AppendLine("PANEL "+PathOf(panel.transform)+" size "+Size(panel.GetComponent<RectTransform>()));
      var so=new SerializedObject(panel);
      var groups=so.FindProperty("branchContainers");
      sb.AppendLine("GROUPS "+(groups==null?-1:groups.arraySize));
      for(int i=0;groups!=null&&i<groups.arraySize;i++)
      {
        var group=groups.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
        if(group==null)continue;
        sb.AppendLine("GROUP "+i+" "+PathOf(group.transform)+" size "+Size(group.GetComponent<RectTransform>())+" children "+group.transform.childCount);
        foreach(Transform child in group.transform)
        {
          var r=child.GetComponent<RectTransform>();
          sb.AppendLine(" CHILD "+child.name+" pos "+(r==null?"na":r.anchoredPosition.ToString("F0"))+" size "+Size(r)+" grandkids "+child.childCount);
        }
      }
      var upgrade=so.FindProperty("upgradeButton")?.objectReferenceValue as Button;
      sb.AppendLine("UPGRADE "+(upgrade==null?"missing":PathOf(upgrade.transform)+" size "+Size(upgrade.GetComponent<RectTransform>())));
      var nodes=go.GetComponentsInChildren<UISkillTreeNode>(true);
      sb.AppendLine("NODES "+nodes.Length);
      foreach(var n in nodes)
      {
        var r=n.GetComponent<RectTransform>();
        var ns=new SerializedObject(n);
        var data=ns.FindProperty("nodeData")?.objectReferenceValue as UnityEngine.Object;
        sb.AppendLine("NODE "+n.name+" path "+PathOf(n.transform)+" pos "+(r==null?"na":r.anchoredPosition.ToString("F0"))+
          " size "+Size(r)+" data "+(data==null?"NULL":data.name)+" parent "+n.transform.parent.name);
      }
      var tmp=go.GetComponentsInChildren<TMP_Text>(true);
      foreach(var t in tmp)
        if(t.name.ToLower().Contains("tier")||t.name.ToLower().Contains("bac"))
          sb.AppendLine("TIER_LABEL "+PathOf(t.transform)+" TEXT "+t.text+" pos "+t.rectTransform.anchoredPosition.ToString("F0"));
      var images=go.GetComponentsInChildren<Image>(true);
      foreach(var im in images)
        if(im.name.ToLower().Contains("connector")||im.name.ToLower().Contains("line"))
          sb.AppendLine("EXISTING_CONNECTOR "+PathOf(im.transform));
    }
    finally {PrefabUtility.UnloadPrefabContents(go);}
    const string report="Assets/Sprites/UI_ProfilePanel/SkillTree_Batch2/LAYOUT_AUDIT.txt";
    File.WriteAllText(report,sb.ToString());
    Debug.Log("[SkillTreeBatch2Audit] "+report+" bytes "+sb.Length);
  }
  private static string PathOf(Transform t)
  {
    string s=t.name;while(t.parent!=null){t=t.parent;s=t.name+"/"+s;}return s;
  }
  private static string Size(RectTransform r){return r==null?"na":r.rect.size.ToString("F0");}
}