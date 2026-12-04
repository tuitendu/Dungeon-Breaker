using System;
using System.IO;
using System.Text;
using RPG.UI.SkillTree;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SkillTreeBatch2FinalQA
{
    private const string Report = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch2/FINAL_QA.txt";
    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 2/Full Verification")]
    public static void Run()
    {
        SkillTreeBatch2Importer.Verify();
        SkillTreeBatch2Integration.Verify();
        string path = "Assets/Prefabs/TuitenDu/Canvas/Canvas.prefab";
        var go = PrefabUtility.LoadPrefabContents(path);
        int errors=0, tiles=0, nodes=0, branches=0;
        var output=new StringBuilder("Skill Tree Batch2 | In-Game Canvas Integration QA\n");
        try
        {
            var panel=go.GetComponentInChildren<UISkillTreePanel>(true);
            if(panel==null) throw new Exception("UISkillTreePanel missing from Canvas nested Profile");
            var so=new SerializedObject(panel);
            var groups=so.FindProperty("branchContainers");
            if(groups==null||groups.arraySize!=4) throw new Exception("Missing 4 branch groups");
            for(int i=0;i<4;i++)
            {
                var group=groups.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                var skin=group==null?null:group.GetComponent<SkillTreeBatch2ConnectorSkin>();
                var layer=group==null?null:group.transform.Find("PixelConnectorLayer");
                bool ok=skin!=null&&layer!=null&&skin.PieceCount>=15;
                if(ok) { branches++;tiles+=skin.PieceCount; }
                else errors++;
                output.AppendLine((ok?"PASS ":"FAIL ")+"Canvas Branch "+i+" : "+(skin==null?0:skin.PieceCount)+" tiles");
            }
            nodes=go.GetComponentsInChildren<UISkillTreeNode>(true).Length;
            if(nodes!=33)errors++;
            output.AppendLine("Canvas UI_ProfilePanel static node count: "+nodes);
            var upgrade=so.FindProperty("upgradeButton")?.objectReferenceValue as Button;
            Image plus=upgrade==null?null:upgrade.transform.Find("PixelUpgradePlus")?.GetComponent<Image>();
            if(plus==null||plus.sprite==null||plus.raycastTarget)errors++;
            output.AppendLine(plus==null?"FAIL Upgrade Plus":"PASS Upgrade Plus (existing Button retained)");
        }
        finally {PrefabUtility.UnloadPrefabContents(go);}

        output.AppendLine("TOTAL: "+branches+"/4 branches, "+tiles+" connector tiles, "+nodes+
            " nodes, "+errors+" errors; Unity imported 10/10 sprites");
        File.WriteAllText(Report, output.ToString());
        AssetDatabase.ImportAsset(Report);
        Debug.Log("[SkillTreeBatch2FinalQA] "+output.ToString());
        if(errors!=0||branches!=4||nodes!=33||tiles<80)
            throw new InvalidOperationException("Batch2 Canvas integration check FAILED. See "+Report);
    }
}