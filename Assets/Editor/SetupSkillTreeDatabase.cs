using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.SkillTree;
using RPG.UI.SkillTree;
using RPG.UI.Profile;

namespace RPG.SkillTree.EditorTools
{
    [InitializeOnLoad]
    public static class SetupSkillTreeDatabase
    {
        private const string DATABASE_PATH = "Assets/Resources/SkillTree";
        private const string NODE_PREFAB_PATH = "Assets/Resources/UISkillTreeNode.prefab";

        static SetupSkillTreeDatabase()
        {
            EditorApplication.delayCall += AutoCheckAndSetup;
        }

        private static void AutoCheckAndSetup()
        {
            if (!System.IO.Directory.Exists(DATABASE_PATH) || System.IO.Directory.GetFiles(DATABASE_PATH, "*.asset").Length == 0)
            {
                SetupAll();
            }
        }

        [MenuItem("Tools/Setup Skill Tree (Data & UI)")]
        public static void SetupAll()
        {
            EnsureFolder("Assets/Resources");
            EnsureFolder(DATABASE_PATH);

            // 1. Create Node ScriptableObject Assets in Resources/SkillTree
            List<SkillTreeNodeData> createdNodes = CreateAllNodeAssets();

            // 2. Create Node UI Prefab in Resources/UISkillTreeNode.prefab
            GameObject nodePrefab = CreateNodeUIPrefab();

            // 3. Ensure SkillTreeManager in Scene
            SkillTreeManager manager = Object.FindFirstObjectByType<SkillTreeManager>();
            if (manager == null)
            {
                GameObject managerGO = new GameObject("SkillTreeManager");
                manager = managerGO.AddComponent<SkillTreeManager>();
                Undo.RegisterCreatedObjectUndo(managerGO, "Create SkillTreeManager");
            }

            SerializedObject managerSO = new SerializedObject(manager);
            SerializedProperty allNodesProp = managerSO.FindProperty("allNodes");
            if (allNodesProp != null)
            {
                allNodesProp.arraySize = createdNodes.Count;
                for (int i = 0; i < createdNodes.Count; i++)
                {
                    allNodesProp.GetArrayElementAtIndex(i).objectReferenceValue = createdNodes[i];
                }
                managerSO.ApplyModifiedProperties();
            }

            // 4. Run ProfilePanelCreator to recreate UI_ProfilePanel prefab with SkillTree wired up
            RPG.UI.EditorTools.ProfilePanelCreator.Create();

            // 5. Wire nodePrefab & allNodes into UISkillTreePanel in scene and prefab
            UISkillTreePanel panel = Object.FindFirstObjectByType<UISkillTreePanel>();
            if (panel != null)
            {
                SerializedObject panelSO = new SerializedObject(panel);
                var prefabProp = panelSO.FindProperty("nodePrefab");
                if (prefabProp != null && nodePrefab != null)
                {
                    prefabProp.objectReferenceValue = nodePrefab.GetComponent<UISkillTreeNode>();
                }

                var nodesProp = panelSO.FindProperty("allNodes");
                if (nodesProp != null)
                {
                    nodesProp.arraySize = createdNodes.Count;
                    for (int i = 0; i < createdNodes.Count; i++)
                    {
                        nodesProp.GetArrayElementAtIndex(i).objectReferenceValue = createdNodes[i];
                    }
                }
                panelSO.ApplyModifiedProperties();

                // Save Prefab Asset again to lock in nodePrefab reference
                const string profilePrefabPath = "Assets/Prefabs/TuitenDu/Profiel/UI_ProfilePanel.prefab";
                GameObject rootPanelObj = panel.transform.root.gameObject;
                PrefabUtility.SaveAsPrefabAsset(rootPanelObj, profilePrefabPath);
            }

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
        }

        private static List<SkillTreeNodeData> CreateAllNodeAssets()
        {
            List<SkillTreeNodeData> list = new List<SkillTreeNodeData>();

            // ── Branch 0: Chiến Binh (War) ───────────────────────────
            list.Add(CreateNode("SO_SkillNode_War_T1_CoBap", "war_t1_cobap", "CƠ BẮP", "Tăng 5 điểm tấn công vật lý (ATK) cố định cho mỗi cấp nâng.", SkillTreeBranch.War, 1, 5, 200, flatAtk: 5f));
            list.Add(CreateNode("SO_SkillNode_War_T1_LuyenKiem", "war_t1_luyenkiem", "LUYỆN KIẾM", "Tăng 10 điểm tấn công vật lý (ATK) cố định cho mỗi cấp nâng.", SkillTreeBranch.War, 1, 5, 200, flatAtk: 10f));
            list.Add(CreateNode("SO_SkillNode_War_T1_NhanChien", "war_t1_nhanchien", "NHÃN CHIẾN", "Tăng 2% tỉ lệ chí mạng cho mỗi cấp nâng.", SkillTreeBranch.War, 1, 5, 200, critRate: 0.02f));
            list.Add(CreateNode("SO_SkillNode_War_T2_ChiMangSau", "war_t2_chimangsau", "CHÍ MẠNG SÂU", "Tăng 3% tổng tấn công vật lý (ATK) cho mỗi cấp nâng.", SkillTreeBranch.War, 2, 5, 600, percentAtk: 0.03f));
            list.Add(CreateNode("SO_SkillNode_War_T2_LuoiSacBen", "war_t2_luoisacben", "LƯỠI SẮC BÉN", "Tăng 5% sát thương chí mạng cho mỗi cấp nâng.", SkillTreeBranch.War, 2, 5, 600, critDamage: 0.05f));
            list.Add(CreateNode("SO_SkillNode_War_T2_ThoiBay", "war_t2_thoibay", "THỔI BAY", "Tăng 10% tỉ lệ đẩy lùi quái khi gây đòn chí mạng.", SkillTreeBranch.War, 2, 3, 600, knockbackChance: 0.10f));
            list.Add(CreateNode("SO_SkillNode_War_T3_TuyetKyST", "war_t3_tuyetkyst", "TUYỆT KỸ SÁT THƯƠNG", "Tăng 6% tổng tấn công vật lý (ATK) cho mỗi cấp nâng.", SkillTreeBranch.War, 3, 3, 1200, percentAtk: 0.06f));
            list.Add(CreateNode("SO_SkillNode_War_T3_BanNangChien", "war_t3_bannangchien", "BẢN NĂNG CHIẾN", "Đảm bảo tỉ lệ chí mạng tối thiểu 10% (kỹ năng bị động).", SkillTreeBranch.War, 3, 1, 5000, isPassive: true, passiveCostGold: 5000, critRate: 0.10f));

            // ── Branch 1: Vận May (Luck) ─────────────────────────────
            list.Add(CreateNode("SO_SkillNode_Luck_T1_NhatVang", "luck_t1_nhatvang", "NHẶT VÀNG", "Tăng thêm 10 vàng cố định mỗi lần nhặt.", SkillTreeBranch.Luck, 1, 5, 200, flatGold: 10f));
            list.Add(CreateNode("SO_SkillNode_Luck_T1_NhatExp", "luck_t1_nhatexp", "NHẶT EXP", "Nhận thêm 15 EXP cố định cho mỗi quái bị tiêu diệt.", SkillTreeBranch.Luck, 1, 5, 200, flatExp: 15f));
            list.Add(CreateNode("SO_SkillNode_Luck_T1_ConMatLoi", "luck_t1_conmatloi", "CON MẮT LỢI", "Tăng 3% tỉ lệ rơi trang bị thường.", SkillTreeBranch.Luck, 1, 5, 200, commonDropRate: 0.03f));
            list.Add(CreateNode("SO_SkillNode_Luck_T2_TayVang", "luck_t2_tayvang", "TAY VÀNG", "Tăng 5% lượng vàng nhận được từ mọi nguồn.", SkillTreeBranch.Luck, 2, 5, 600, percentGold: 0.05f));
            list.Add(CreateNode("SO_SkillNode_Luck_T2_HocHoiNhanh", "luck_t2_hochoinhanh", "HỌC HỎI NHANH", "Tăng 5% EXP nhận được từ mọi nguồn.", SkillTreeBranch.Luck, 2, 5, 600, percentExp: 0.05f));
            list.Add(CreateNode("SO_SkillNode_Luck_T2_VanHoi", "luck_t2_vanhoi", "VẬN HỘI", "Tăng 2% tỉ lệ rơi vật phẩm hoặc trang bị hiếm.", SkillTreeBranch.Luck, 2, 3, 600, rareDropRate: 0.02f));
            list.Add(CreateNode("SO_SkillNode_Luck_T3_PhuQuy", "luck_t3_phuquy", "PHÚ QUÝ", "Tăng 10% tổng lượng vàng nhận được cho mỗi cấp nâng.", SkillTreeBranch.Luck, 3, 3, 1200, percentGold: 0.10f));
            list.Add(CreateNode("SO_SkillNode_Luck_T3_ThienTai", "luck_t3_thientai", "THIÊN TÀI", "Tăng 10% tổng EXP nhận được cho mỗi cấp nâng.", SkillTreeBranch.Luck, 3, 3, 1200, percentExp: 0.10f));
            list.Add(CreateNode("SO_SkillNode_Luck_T3_HaoQuangMayMan", "luck_t3_haoquangmayman", "HÀO QUANG MAY MẮN", "Có 5% cơ hội nhận gấp đôi số vàng khi nhặt (kỹ năng bị động).", SkillTreeBranch.Luck, 3, 1, 5000, isPassive: true, passiveCostGold: 5000, doubleGoldChance: 0.05f));

            // ── Branch 2: Phòng Thủ (Defense) ────────────────────────
            list.Add(CreateNode("SO_SkillNode_Def_T1_TheChat", "def_t1_thechat", "THỂ CHẤT", "Tăng 50 máu tối đa (HP) cho mỗi cấp nâng.", SkillTreeBranch.Defense, 1, 5, 200, flatHp: 50f));
            list.Add(CreateNode("SO_SkillNode_Def_T1_GiapDay", "def_t1_giapday", "GIÁP DÀY", "Tăng 5 giáp vật lý (DEF) cho mỗi cấp nâng.", SkillTreeBranch.Defense, 1, 5, 200, flatDef: 5f));
            list.Add(CreateNode("SO_SkillNode_Def_T1_GiapPhep", "def_t1_giapphep", "GIÁP PHÉP", "Tăng 5 kháng phép (MDEF) cho mỗi cấp nâng.", SkillTreeBranch.Defense, 1, 5, 200, flatMdef: 5f));
            list.Add(CreateNode("SO_SkillNode_Def_T2_YChiSat", "def_t2_ychisat", "Ý CHÍ SẮT", "Tăng 3% tổng máu tối đa (HP) cho mỗi cấp nâng.", SkillTreeBranch.Defense, 2, 5, 600, percentHp: 0.03f));
            list.Add(CreateNode("SO_SkillNode_Def_T2_DaDay", "def_t2_daday", "DA DÀY", "Tăng 3% tổng giáp vật lý (DEF) cho mỗi cấp nâng.", SkillTreeBranch.Defense, 2, 5, 600, percentDef: 0.03f));
            list.Add(CreateNode("SO_SkillNode_Def_T2_HoiPhuc", "def_t2_hoiphuc", "HỒI PHỤC", "Hồi phục thêm 2 HP mỗi 5 giây.", SkillTreeBranch.Defense, 2, 3, 600, hpRegen: 2f));
            list.Add(CreateNode("SO_SkillNode_Def_T3_BatTu", "def_t3_battu", "BẤT TỬ", "Tăng 8% tổng máu tối đa (HP) cho mỗi cấp nâng.", SkillTreeBranch.Defense, 3, 3, 1200, percentHp: 0.08f));
            list.Add(CreateNode("SO_SkillNode_Def_T3_ThanhDong", "def_t3_thanhdong", "THÀNH ĐỒNG", "Giảm 20% sát thương nhận vào (kỹ năng bị động).", SkillTreeBranch.Defense, 3, 1, 5000, isPassive: true, passiveCostGold: 5000, damageReduction: 0.20f));

            // ── Branch 3: Thần Bí (Mystic) ───────────────────────────
            list.Add(CreateNode("SO_SkillNode_Mystic_T1_TriTue", "mystic_t1_tritue", "TRÍ TUỆ", "Tăng 30 năng lượng tối đa (MP) cho mỗi cấp nâng.", SkillTreeBranch.Mystic, 1, 5, 200, flatMp: 30f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T1_PhepThuat", "mystic_t1_phepthuat", "PHÉP THUẬT", "Tăng 5 sát thương phép (MATK) cho mỗi cấp nâng.", SkillTreeBranch.Mystic, 1, 5, 200, flatMatk: 5f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T1_LinhHonPet", "mystic_t1_linhhonpet", "LINH HỒN LINH THÚ", "Tăng 5% hiệu quả chỉ số cộng thêm từ linh thú.", SkillTreeBranch.Mystic, 1, 3, 200, petBonusEffect: 0.05f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T2_DongChayMana", "mystic_t2_dongchaymana", "DÒNG CHẢY MANA", "Tăng 4% tổng năng lượng tối đa (MP) cho mỗi cấp nâng.", SkillTreeBranch.Mystic, 2, 5, 600, percentMp: 0.04f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T2_PhepThuatSau", "mystic_t2_phepthuatsau", "PHÉP THUẬT SÂU", "Tăng 4% tổng sát thương phép (MATK) cho mỗi cấp nâng.", SkillTreeBranch.Mystic, 2, 5, 600, percentMatk: 0.04f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T2_KetNoiLinhHon", "mystic_t2_ketnoilinhhon", "KẾT NỐI LINH HỒN", "Giảm 10% thời gian ấp trứng linh thú.", SkillTreeBranch.Mystic, 2, 3, 600, incubatorTimeReduction: 0.10f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T3_ThanPhap", "mystic_t3_thanphap", "THẦN PHÁP", "Tăng 8% tổng sát thương phép (MATK) cho mỗi cấp nâng.", SkillTreeBranch.Mystic, 3, 3, 1200, percentMatk: 0.08f));
            list.Add(CreateNode("SO_SkillNode_Mystic_T3_IncubatorSlot", "mystic_t3_incubatorslot", "TINH THÔNG LINH THÚ", "Mở khóa ô ấp trứng linh thú thứ 4 (kỹ năng bị động).", SkillTreeBranch.Mystic, 3, 1, 8000, isPassive: true, passiveCostGold: 8000));

            return list;
        }

        private static SkillTreeNodeData CreateNode(
            string assetName, string nodeId, string nodeName, string description,
            SkillTreeBranch branch, int tier, int maxLevel, int baseCostGold,
            bool isPassive = false, int passiveCostGold = 5000,
            float flatHp = 0, float flatMp = 0, float flatAtk = 0, float flatMatk = 0, float flatDef = 0, float flatMdef = 0,
            float flatGold = 0, float flatExp = 0,
            float percentHp = 0, float percentMp = 0, float percentAtk = 0, float percentMatk = 0, float percentDef = 0, float percentMdef = 0,
            float percentGold = 0, float percentExp = 0,
            float critRate = 0, float critDamage = 0, float knockbackChance = 0, float hpRegen = 0,
            float commonDropRate = 0, float rareDropRate = 0, float doubleGoldChance = 0,
            float damageReduction = 0, float lowHpDefBonus = 0, float petBonusEffect = 0, float incubatorTimeReduction = 0)
        {
            string path = $"{DATABASE_PATH}/{assetName}.asset";
            SkillTreeNodeData asset = AssetDatabase.LoadAssetAtPath<SkillTreeNodeData>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<SkillTreeNodeData>();
                AssetDatabase.CreateAsset(asset, path);
            }

            asset.nodeId = nodeId;
            asset.nodeName = nodeName;
            asset.description = description;
            asset.branch = branch;
            asset.tier = tier;
            asset.maxLevel = maxLevel;
            asset.baseCostGold = baseCostGold;
            asset.isPassive = isPassive;
            asset.passiveCostGold = passiveCostGold;

            asset.flatHp = flatHp; asset.flatMp = flatMp; asset.flatAtk = flatAtk; asset.flatMatk = flatMatk;
            asset.flatDef = flatDef; asset.flatMdef = flatMdef; asset.flatGold = flatGold; asset.flatExp = flatExp;

            asset.percentHp = percentHp; asset.percentMp = percentMp; asset.percentAtk = percentAtk; asset.percentMatk = percentMatk;
            asset.percentDef = percentDef; asset.percentMdef = percentMdef; asset.percentGold = percentGold; asset.percentExp = percentExp;

            asset.critRate = critRate; asset.critDamage = critDamage; asset.knockbackChance = knockbackChance;
            asset.hpRegen = hpRegen; asset.commonDropRate = commonDropRate; asset.rareDropRate = rareDropRate;
            asset.doubleGoldChance = doubleGoldChance; asset.damageReduction = damageReduction;
            asset.lowHpDefBonus = lowHpDefBonus; asset.petBonusEffect = petBonusEffect;
            asset.incubatorTimeReduction = incubatorTimeReduction;

            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static GameObject CreateNodeUIPrefab()
        {
            string path = NODE_PREFAB_PATH;
            GameObject existingPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existingPrefab != null) return existingPrefab;

            GameObject root = new GameObject("UISkillTreeNode");
            RectTransform rt = root.AddComponent<RectTransform>();
            rt.sizeDelta = new Vector2(110, 110);

            // Frame Image (Background)
            Image frame = root.AddComponent<Image>();
            frame.color = new Color(0.2f, 0.28f, 0.45f, 1f);

            Button btn = root.AddComponent<Button>();
            btn.targetGraphic = frame;

            // Icon Image
            GameObject iconGO = new GameObject("IconImage");
            iconGO.transform.SetParent(root.transform, false);
            RectTransform iconRT = iconGO.AddComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0.15f, 0.15f);
            iconRT.anchorMax = new Vector2(0.85f, 0.85f);
            iconRT.offsetMin = iconRT.offsetMax = Vector2.zero;
            Image iconImg = iconGO.AddComponent<Image>();
            iconImg.color = Color.white;

            // Lock Overlay Image
            GameObject lockGO = new GameObject("LockOverlay");
            lockGO.transform.SetParent(root.transform, false);
            RectTransform lockRT = lockGO.AddComponent<RectTransform>();
            lockRT.anchorMin = Vector2.zero; lockRT.anchorMax = Vector2.one;
            lockRT.offsetMin = lockRT.offsetMax = Vector2.zero;
            Image lockImg = lockGO.AddComponent<Image>();
            lockImg.color = new Color(0.05f, 0.05f, 0.05f, 0.75f);

            TMP_Text lockTxt = CreateText(lockGO.transform, "LockText", "LOCKED", 14, Color.red, TextAlignmentOptions.Center);
            RectTransform ltRT = lockTxt.GetComponent<RectTransform>();
            ltRT.anchorMin = Vector2.zero; ltRT.anchorMax = Vector2.one;
            ltRT.offsetMin = ltRT.offsetMax = Vector2.zero;

            // Level Text
            TMP_Text levelTxt = CreateText(root.transform, "LevelText", "0/5", 14, Color.yellow, TextAlignmentOptions.Center);
            RectTransform lvlRT = levelTxt.GetComponent<RectTransform>();
            lvlRT.anchorMin = new Vector2(0, 0); lvlRT.anchorMax = new Vector2(1, 0.25f);
            lvlRT.offsetMin = lvlRT.offsetMax = Vector2.zero;

            // Selection Highlight
            GameObject hlGO = new GameObject("SelectionHighlight");
            hlGO.transform.SetParent(root.transform, false);
            RectTransform hlRT = hlGO.AddComponent<RectTransform>();
            hlRT.anchorMin = Vector2.zero; hlRT.anchorMax = Vector2.one;
            hlRT.offsetMin = hlRT.offsetMax = Vector2.zero;
            Image hlImg = hlGO.AddComponent<Image>();
            hlImg.color = new Color(1f, 0.84f, 0f, 0.4f);
            hlGO.SetActive(false);

            // Script setup
            UISkillTreeNode script = root.AddComponent<UISkillTreeNode>();
            SerializedObject so = new SerializedObject(script);
            Set(so, "iconImage", iconImg);
            Set(so, "frameImage", frame);
            Set(so, "selectionHighlight", hlImg);
            Set(so, "levelText", levelTxt);
            Set(so, "lockOverlay", lockGO);
            Set(so, "nodeButton", btn);
            so.ApplyModifiedProperties();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);

            return savedPrefab;
        }

        private static TMP_Text CreateText(Transform parent, string name, string text, int size, Color color, TextAlignmentOptions align)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            TMP_Text tmp = go.AddComponent<TextMeshProUGUI>();
            tmp.text = text;
            tmp.fontSize = size;
            tmp.color = color;
            tmp.alignment = align;
            return tmp;
        }

        private static void Set(SerializedObject so, string prop, Object value)
        {
            var p = so.FindProperty(prop);
            if (p != null) p.objectReferenceValue = value;
        }

        private static void EnsureFolder(string path)
        {
            if (!System.IO.Directory.Exists(path))
            {
                System.IO.Directory.CreateDirectory(path);
                AssetDatabase.Refresh();
            }
        }
    }
}
