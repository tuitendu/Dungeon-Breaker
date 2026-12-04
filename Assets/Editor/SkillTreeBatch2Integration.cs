using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using RPG.UI.SkillTree;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static class SkillTreeBatch2Integration
{
    private const string PrefabPath = "Assets/Prefabs/TuitenDu/Profiel/UI_ProfilePanel.prefab";
    private const string SpriteFolder = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch2/Sprites/";
    private const string Report = "Assets/Sprites/UI_ProfilePanel/SkillTree_Batch2/INTEGRATION_QA.txt";

    private static readonly Dictionary<string, Sprite> Assets = new Dictionary<string, Sprite>();
    private static int piecesCreated, oldLinesHidden;

    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 2/Integrate into UI Profile Panel")]
    public static void Integrate()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
            throw new InvalidOperationException("Exit Unity Play Mode before editing prefabs.");
        string[] types = { "Horizontal", "Vertical", "Corner", "Branch" };
        foreach (string type in types)
            foreach (string state in new[] { "Locked", "Unlocked" })
                Load("Connector_" + type + "_" + state + "_32x32.png");
        Load("Upgrade_Plus_32x32.png");
        Load("Tier_Badge_32x32.png");
        piecesCreated = oldLinesHidden = 0;

        GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            UISkillTreePanel panel = prefab.GetComponentInChildren<UISkillTreePanel>(true);
            if (panel == null) throw new InvalidOperationException("UI_ProfilePanel has no UISkillTreePanel");
            var so = new SerializedObject(panel);
            var branches = so.FindProperty("branchContainers");
            if (branches == null || branches.arraySize != 4)
                throw new InvalidOperationException("Expected 4 SkillTree branch groups");

            for (int i = 0; i < branches.arraySize; i++)
            {
                GameObject group = branches.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                if (group == null) throw new InvalidOperationException("Missing branch group " + i);
                InstallBranch(group);
            }

            var content = FindChildRecursive(panel.transform, "Content");
            if (content == null) throw new InvalidOperationException("Skill Tree Content not found");
            int badges = 0;
            for (int tier=1; tier<=3; tier++)
            {
                Transform tierRoot = content.Find("Tier" + tier + "_Badge");
                if (tierRoot == null) throw new InvalidOperationException("Missing Tier"+tier+"_Badge");
                PlaceIcon(tierRoot, "PixelTierEmblem", Assets["Tier_Badge_32x32.png"], new Vector2(6,0), true);
                badges++;
            }

            Button upgrade = so.FindProperty("upgradeButton")?.objectReferenceValue as Button;
            if (upgrade == null) throw new InvalidOperationException("Upgrade Button missing");
            PlaceIcon(upgrade.transform, "PixelUpgradePlus", Assets["Upgrade_Plus_32x32.png"], new Vector2(8,0), true);

            if (badges != 3 || piecesCreated < 50 || oldLinesHidden < 20)
                throw new InvalidOperationException("Incomplete integration: "+piecesCreated+" tile pieces, "+oldLinesHidden+" original lines.");

            PrefabUtility.SaveAsPrefabAsset(prefab, PrefabPath);
            Debug.Log("[SkillTreeBatch2Integration] Saved 4 branches, "+piecesCreated+
                " pixel connector tiles, "+oldLinesHidden+" placeholders hidden, 3 tier badges, 1 upgrade plus.");
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }

        AssetDatabase.SaveAssets();
        Verify();
    }

    [MenuItem("Tools/Dungeon Breaker/Skill Tree Batch 2/Verify Integrated Prefab")]
    public static void Verify()
    {
        var sb = new System.Text.StringBuilder("Skill Tree Batch 2 / UI_ProfilePanel Prefab QA\n");
        int fail = 0, branchesChecked = 0, tileCount = 0, hiddenCount=0;
        GameObject prefab = PrefabUtility.LoadPrefabContents(PrefabPath);
        try
        {
            var panel=prefab.GetComponentInChildren<UISkillTreePanel>(true);
            if(panel==null) throw new InvalidOperationException("UISkillTreePanel is missing");
            var so=new SerializedObject(panel);
            var props=so.FindProperty("branchContainers");
            if(props==null || props.arraySize!=4) throw new InvalidOperationException("Branch array must have four entries");

            for(int i=0;i<4;i++)
            {
                GameObject group=props.GetArrayElementAtIndex(i).objectReferenceValue as GameObject;
                var skin=group==null?null:group.GetComponent<SkillTreeBatch2ConnectorSkin>();
                Transform layer=group==null?null:group.transform.Find("PixelConnectorLayer");
                bool ok=skin!=null&&layer!=null&&skin.PieceCount>8;
                if(ok) { branchesChecked++; tileCount+=skin.PieceCount; }
                else fail++;
                int old=0;
                if(group!=null)foreach(Transform child in group.transform)
                    if(child.name.StartsWith("Line_"))
                    {
                        if(child.gameObject.activeSelf) { fail++; sb.AppendLine("FAIL old connector enabled: "+child.name); }
                        else old++;
                    }
                hiddenCount+=old;
                sb.AppendLine((ok?"PASS ":"FAIL ")+"branch "+i+
                    " tiles="+(skin==null?0:skin.PieceCount)+" placeholdersHidden="+old);
            }

            var content=FindChildRecursive(panel.transform,"Content");
            for(int tier=1;tier<=3;tier++)
            {
                Image img=content?.Find("Tier"+tier+"_Badge/PixelTierEmblem")?.GetComponent<Image>();
                bool ok=img!=null&&img.sprite==Load("Tier_Badge_32x32.png")&&!img.raycastTarget;
                sb.AppendLine((ok?"PASS ":"FAIL ")+"tier badge "+tier);
                if(!ok)fail++;
            }
            Button button=so.FindProperty("upgradeButton")?.objectReferenceValue as Button;
            Image plus=button==null?null:button.transform.Find("PixelUpgradePlus")?.GetComponent<Image>();
            bool plusOk=plus!=null&&plus.sprite==Load("Upgrade_Plus_32x32.png")&&!plus.raycastTarget;
            if(!plusOk)fail++;
            sb.AppendLine((plusOk?"PASS ":"FAIL ")+"upgrade plus / button retained");

            var nodes=prefab.GetComponentsInChildren<UISkillTreeNode>(true);
            if(nodes.Length!=33){fail++;sb.AppendLine("FAIL static nodes count "+nodes.Length);}
            sb.AppendLine("STATIC_NODES="+nodes.Length);
        }
        finally { PrefabUtility.UnloadPrefabContents(prefab); }

        sb.AppendLine("TOTAL="+tileCount+" CONNECTOR_TILES, "+hiddenCount+" old lines hidden, "+branchesChecked+"/4 branches, ERRORS="+fail);
        File.WriteAllText(Report,sb.ToString());
        AssetDatabase.ImportAsset(Report);
        Debug.Log("[SkillTreeBatch2Integration] "+tileCount+" pieces, "+fail+" errors. "+Report);
        if(fail!=0||branchesChecked!=4||tileCount<50)
            throw new InvalidOperationException("Skill Tree Batch 2 verification failed. See "+Report);
    }

    private static void InstallBranch(GameObject group)
    {
        Transform old=group.transform.Find("PixelConnectorLayer");
        if(old!=null) UnityEngine.Object.DestroyImmediate(old.gameObject);
        var root=new GameObject("PixelConnectorLayer",typeof(RectTransform));
        root.transform.SetParent(group.transform,false);
        root.transform.SetSiblingIndex(0);
        var rect=(RectTransform)root.transform;
        rect.anchorMin=rect.anchorMax=rect.pivot=new Vector2(0.5f,0.5f);
        rect.anchoredPosition=Vector2.zero;
        rect.sizeDelta=((RectTransform)group.transform).rect.size;

        foreach(Transform child in group.transform)
            if(child.name.StartsWith("Line_") && child.gameObject.activeSelf)
            { child.gameObject.SetActive(false); oldLinesHidden++; }

        var nodes=group.GetComponentsInChildren<UISkillTreeNode>(true);
        var tier1=nodes.Where(n=>n.NodeData!=null&&n.NodeData.tier==1).ToArray();
        var tier2=nodes.Where(n=>n.NodeData!=null&&n.NodeData.tier==2).ToArray();
        var tier3=nodes.Where(n=>n.NodeData!=null&&n.NodeData.tier==3).ToArray();
        if(tier1.Length<3||tier2.Length<3||tier3.Length<2)
            throw new InvalidOperationException(group.name+" missing tier node layout");

        var tiles=new List<SkillTreeBatch2ConnectorSkin.ConnectorPiece>();
        foreach(var upper in tier1)
        {
            float x=Pos(upper).x;
            if(tier2.Any(n=>Mathf.Abs(Pos(n).x-x)<2f))
                Vertical(tiles,root.transform,x,120f,55f,2);
        }

        foreach(var lower in tier3)
        {
            float x=Pos(lower).x;
            if(tier2.Any(n=>Mathf.Abs(Pos(n).x-x)<2f))
                Vertical(tiles,root.transform,x,-55f,-120f,3);
        }

        // Two branches (War and Defense) converge at Tier 3, X = -80.
        // Assemble a true T-junction using 32px tiles aligned on the same
        // grid as the horizontal, vertical and corner pieces.
        if(tier3.Any(n=>Mathf.Abs(Pos(n).x+80f)<2f))
        {
            const float left=-215f,right=41f,junction=-87f,y=-88f;
            Tile(tiles,root.transform,"Corner",new Vector2(left,y),180,3);
            Tile(tiles,root.transform,"Corner",new Vector2(right,y),-90,3);
            Tile(tiles,root.transform,"Branch",new Vector2(junction,y),0,3);
            Tile(tiles,root.transform,"Vertical",new Vector2(left,-56),0,3);
            Tile(tiles,root.transform,"Vertical",new Vector2(right,-56),0,3);
            for(float x=left+32;x<junction;x+=32)
                Tile(tiles,root.transform,"Horizontal",new Vector2(x,y),0,3);
            for(float x=junction+32;x<right;x+=32)
                Tile(tiles,root.transform,"Horizontal",new Vector2(x,y),0,3);
            Tile(tiles,root.transform,"Vertical",new Vector2(junction,-120),0,3);
        }

        var skin=group.GetComponent<SkillTreeBatch2ConnectorSkin>();
        if(skin==null)skin=group.AddComponent<SkillTreeBatch2ConnectorSkin>();
        skin.Assign(tiles.ToArray());
        piecesCreated+=tiles.Count;
    }

    private static void Vertical(List<SkillTreeBatch2ConnectorSkin.ConnectorPiece> tiles,
        Transform parent,float x,float upperBottom,float lowerTop,int targetTier)
    {
        // Repeat native 32px tiles; final tile sits behind the destination card.
        for(float y=upperBottom-16f;y+16f>lowerTop;y-=32f)
            Tile(tiles,parent,"Vertical",new Vector2(x,y),0,targetTier);
    }

    private static void Tile(List<SkillTreeBatch2ConnectorSkin.ConnectorPiece> items,
        Transform parent,string kind,Vector2 center,float zRot,int targetTier)
    {
        var go=new GameObject("Connector_"+kind+"_T"+targetTier,typeof(RectTransform),typeof(Image));
        go.transform.SetParent(parent,false);
        var rt=(RectTransform)go.transform;
        rt.anchorMin=rt.anchorMax=rt.pivot=new Vector2(0.5f,0.5f);
        rt.sizeDelta=new Vector2(32,32);
        rt.anchoredPosition=new Vector2(Mathf.Round(center.x),Mathf.Round(center.y));
        rt.localRotation=Quaternion.Euler(0,0,zRot);
        Image img=go.GetComponent<Image>();
        Sprite locked=Load("Connector_"+kind+"_Locked_32x32.png");
        Sprite unlocked=Load("Connector_"+kind+"_Unlocked_32x32.png");
        img.sprite=locked;img.color=Color.white;img.type=Image.Type.Simple;
        img.raycastTarget=false;img.preserveAspect=false;
        items.Add(new SkillTreeBatch2ConnectorSkin.ConnectorPiece{
            image=img,lockedSprite=locked,unlockedSprite=unlocked,targetTier=targetTier});
    }

    private static Vector2 Pos(UISkillTreeNode node)
    {
        return ((RectTransform)node.transform).anchoredPosition;
    }

    private static void PlaceIcon(Transform parent,string name,Sprite sprite,Vector2 offset,bool first)
    {
        Transform existing=parent.Find(name);
        GameObject go;
        if(existing!=null)go=existing.gameObject;
        else {
            go=new GameObject(name,typeof(RectTransform),typeof(Image));
            go.transform.SetParent(parent,false);
        }
        if(first)go.transform.SetAsFirstSibling();
        var rt=(RectTransform)go.transform;
        rt.anchorMin=new Vector2(0,0.5f);
        rt.anchorMax=new Vector2(0,0.5f);
        rt.pivot=new Vector2(0,0.5f);
        rt.anchoredPosition=offset;
        rt.sizeDelta=new Vector2(32,32);
        var img=go.GetComponent<Image>();
        img.sprite=sprite;
        img.raycastTarget=false;
        img.color=Color.white;
        img.type=Image.Type.Simple;
        img.preserveAspect=true;
    }

    private static Transform FindChildRecursive(Transform t,string name)
    {
        if(t.name==name)return t;
        foreach(Transform child in t)
        {
            var found=FindChildRecursive(child,name);
            if(found!=null)return found;
        }
        return null;
    }

    private static Sprite Load(string name)
    {
        if(Assets.TryGetValue(name,out Sprite sprite))return sprite;
        sprite=AssetDatabase.LoadAssetAtPath<Sprite>(SpriteFolder+name);
        if(sprite==null)throw new FileNotFoundException(SpriteFolder+name);
        Assets[name]=sprite;
        return sprite;
    }
}
