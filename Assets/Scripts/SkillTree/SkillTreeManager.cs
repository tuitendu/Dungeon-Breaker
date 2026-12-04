using System;
using System.Collections.Generic;
using UnityEngine;

namespace RPG.SkillTree
{
    [Serializable]
    public class SkillTreeSaveEntry
    {
        public string nodeId;
        public int level;
    }

    [Serializable]
    public class SkillTreeSaveContainer
    {
        public List<SkillTreeSaveEntry> entries = new List<SkillTreeSaveEntry>();
    }

    // Chạy sau GameSaveManager (100) để đồng bộ Map ID/Respawn trước khi GameManager trùng bị hủy
    [DefaultExecutionOrder(150)]
    public class SkillTreeManager : MonoBehaviour
    {
        public static SkillTreeManager Instance { get; private set; }

        [Header("Node Database")]
        [SerializeField] private List<SkillTreeNodeData> allNodes = new List<SkillTreeNodeData>();

        // Lookup: nodeId -> current level
        private Dictionary<string, int> nodeLevels = new Dictionary<string, int>();

        public List<SkillTreeNodeData> AllNodes => allNodes;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
            DontDestroyOnLoad(gameObject);

            AutoLoadNodesIfEmpty();
        }

        /// <summary>
        /// Mô tả: Đảm bảo SkillTreeManager.Instance luôn tồn tại kể cả khi Scene test chưa gắn sẵn vào GameManager.
        /// Tham số: Không.
        /// Trả về: Instance đang hoạt động của SkillTreeManager.
        /// Lỗi: Không.
        /// Tác dụng phụ: Nếu chưa có trong Scene, tìm theo FindFirstObjectByType hoặc tạo mới trên GameSaveManager/GameObject độc lập.
        /// </summary>
        public static SkillTreeManager EnsureInstance()
        {
            if (Instance != null) return Instance;

            SkillTreeManager existing = FindFirstObjectByType<SkillTreeManager>(FindObjectsInactive.Include);
            if (existing != null)
            {
                Instance = existing;
                existing.AutoLoadNodesIfEmpty();
                return Instance;
            }

            GameObject host = GameSaveManager.Instance != null
                ? GameSaveManager.Instance.gameObject
                : new GameObject("SkillTreeManager");
            Instance = host.AddComponent<SkillTreeManager>();
            DontDestroyOnLoad(host);
            Debug.LogWarning("[SkillTreeManager] Tự khởi tạo SkillTreeManager vì Scene hiện tại chưa cấu hình sẵn.");
            return Instance;
        }

        private void AutoLoadNodesIfEmpty()
        {
            if (allNodes == null || allNodes.Count == 0)
            {
#if UNITY_EDITOR
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:SkillTreeNodeData", new string[] { "Assets/AIGenerate/ProfileV3/SkillData" });
                if (guids == null || guids.Length == 0)
                {
                    guids = UnityEditor.AssetDatabase.FindAssets("t:SkillTreeNodeData", new string[] { "Assets/Resources/SkillTree" });
                }
                if (guids != null && guids.Length > 0)
                {
                    allNodes = new List<SkillTreeNodeData>();
                    foreach (string guid in guids)
                    {
                        string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                        SkillTreeNodeData asset = UnityEditor.AssetDatabase.LoadAssetAtPath<SkillTreeNodeData>(path);
                        if (asset != null) allNodes.Add(asset);
                    }
                }
#endif
                if (allNodes == null || allNodes.Count == 0)
                {
                    SkillTreeNodeData[] loaded = Resources.LoadAll<SkillTreeNodeData>("");
                    if (loaded != null && loaded.Length > 0)
                    {
                        allNodes = new List<SkillTreeNodeData>(loaded);
                    }
                }
            }
        }

        /// <summary>
        /// Lay cap do hien tai cua node. Trả ve 0 neu chua nang cap.
        /// </summary>
        public int GetNodeLevel(SkillTreeNodeData node)
        {
            if (node == null || string.IsNullOrEmpty(node.nodeId)) return 0;
            return nodeLevels.TryGetValue(node.nodeId, out int level) ? level : 0;
        }

        /// <summary>
        /// Lay cap do hien tai theo nodeId string.
        /// </summary>
        public int GetNodeLevelById(string nodeId)
        {
            if (string.IsNullOrEmpty(nodeId)) return 0;
            return nodeLevels.TryGetValue(nodeId, out int level) ? level : 0;
        }

        /// <summary>
        /// Kiểm tra một node đã đạt cấp tối đa (Full) chưa.
        /// </summary>
        public bool IsNodeMaxed(SkillTreeNodeData node)
        {
            if (node == null) return false;
            return GetNodeLevel(node) >= Mathf.Max(1, node.maxLevel);
        }

        /// <summary>
        /// Lấy danh sách các node điều kiện (node cha) chưa nâng tối đa.
        /// </summary>
        public List<SkillTreeNodeData> GetMissingPrerequisites(SkillTreeNodeData node)
        {
            List<SkillTreeNodeData> missing = new List<SkillTreeNodeData>();
            if (node == null || node.prerequisites == null) return missing;

            foreach (var prereq in node.prerequisites)
            {
                if (prereq != null && !IsNodeMaxed(prereq))
                {
                    missing.Add(prereq);
                }
            }
            return missing;
        }

        /// <summary>
        /// Kiểm tra xem node đã đạt điều kiện mở khóa chưa.
        /// Mở khóa theo đúng đường nối cây kỹ năng (prerequisites): mọi node cha gắn trực tiếp phải nâng tối đa (maxLevel).
        /// </summary>
        public bool IsNodeUnlocked(SkillTreeNodeData node)
        {
            if (node == null) return false;

            // 1. Khi node có điều kiện tiên quyết theo cây (đường nối UI): bắt buộc nâng tối đa mọi node cha
            if (node.prerequisites != null && node.prerequisites.Count > 0)
            {
                foreach (var prereq in node.prerequisites)
                {
                    if (prereq != null && !IsNodeMaxed(prereq))
                    {
                        return false;
                    }
                }
                return true;
            }

            // 2. Fallback cho node không gắn prerequisites: Tầng 1 luôn mở; Tầng 2/3 cần tối thiểu 1 node tầng trước nâng tối đa
            if (node.tier <= 1) return true;

            int requiredTier = node.tier - 1;
            foreach (var n in allNodes)
            {
                if (n == null || n.branch != node.branch || n.tier != requiredTier) continue;
                if (IsNodeMaxed(n))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// Nâng cap node an toan (Transaction Safe).
        /// </summary>
        public UpgradeResult UpgradeNode(SkillTreeNodeData node)
        {
            if (node == null || string.IsNullOrEmpty(node.nodeId))
            {
                return UpgradeResult.InvalidNode;
            }

            int currentLevel = GetNodeLevel(node);
            if (currentLevel >= node.maxLevel)
            {
                return UpgradeResult.MaxLevelReached;
            }

            if (!IsNodeUnlocked(node))
            {
                return UpgradeResult.LockedByPrerequisite;
            }

            int cost = node.GetUpgradeCost(currentLevel);
            PlayerWallet wallet = PlayerWallet.Instance != null ? PlayerWallet.Instance : FindFirstObjectByType<PlayerWallet>();
            if (wallet == null || !wallet.HasEnoughGold(cost))
            {
                return UpgradeResult.NotEnoughGold;
            }

            // 1. Tru Vang
            if (!wallet.RemoveGold(cost))
            {
                return UpgradeResult.NotEnoughGold;
            }

            // 2. Tang level
            nodeLevels[node.nodeId] = currentLevel + 1;

            // 3. Recompute Stats cho Player
            PlayerStats stats = PlayerStats.Instance != null ? PlayerStats.Instance : FindFirstObjectByType<PlayerStats>();
            if (stats != null)
            {
                stats.RecomputeStats();
            }

            // 4. Luu game
            if (GameSaveManager.Instance != null)
            {
                GameSaveManager.Instance.SaveGame();
            }

            return UpgradeResult.Success;
        }

        /// <summary>
        /// Ap dung tat ca bonus flat va percent tu Skill Tree vao PlayerStats.
        /// Goi tu PlayerStats.RecomputeStats().
        /// </summary>
        public void ApplyAllBonuses(PlayerStats stats)
        {
            if (stats == null) return;

            float totalFlatHp = 0f;
            float totalFlatMp = 0f;
            float totalFlatAtk = 0f;
            float totalFlatMatk = 0f;
            float totalFlatDef = 0f;
            float totalFlatMdef = 0f;
            float totalCritRate = 0f;

            float totalPercentHp = 0f;
            float totalPercentMp = 0f;
            float totalPercentAtk = 0f;
            float totalPercentMatk = 0f;
            float totalPercentDef = 0f;
            float totalPercentMdef = 0f;

            foreach (var node in allNodes)
            {
                if (node == null) continue;

                int lv = GetNodeLevel(node);
                if (lv <= 0) continue;

                totalFlatHp += node.flatHp * lv;
                totalFlatMp += node.flatMp * lv;
                totalFlatAtk += node.flatAtk * lv;
                totalFlatMatk += node.flatMatk * lv;
                totalFlatDef += node.flatDef * lv;
                totalFlatMdef += node.flatMdef * lv;
                totalCritRate += node.critRate * lv;

                totalPercentHp += node.percentHp * lv;
                totalPercentMp += node.percentMp * lv;
                totalPercentAtk += node.percentAtk * lv;
                totalPercentMatk += node.percentMatk * lv;
                totalPercentDef += node.percentDef * lv;
                totalPercentMdef += node.percentMdef * lv;
            }

            // 1. Cong Flat Stats
            stats.HP += Mathf.RoundToInt(totalFlatHp);
            stats.MP += Mathf.RoundToInt(totalFlatMp);
            stats.ATK += Mathf.RoundToInt(totalFlatAtk);
            stats.MATK += Mathf.RoundToInt(totalFlatMatk);
            stats.DEF += Mathf.RoundToInt(totalFlatDef);
            stats.MDEF += Mathf.RoundToInt(totalFlatMdef);
            stats.critRate += totalCritRate;

            // 2. Nhan Percent Stats
            if (totalPercentHp > 0f) stats.HP = Mathf.RoundToInt(stats.HP * (1f + totalPercentHp));
            if (totalPercentMp > 0f) stats.MP = Mathf.RoundToInt(stats.MP * (1f + totalPercentMp));
            if (totalPercentAtk > 0f) stats.ATK = Mathf.RoundToInt(stats.ATK * (1f + totalPercentAtk));
            if (totalPercentMatk > 0f) stats.MATK = Mathf.RoundToInt(stats.MATK * (1f + totalPercentMatk));
            if (totalPercentDef > 0f) stats.DEF = Mathf.RoundToInt(stats.DEF * (1f + totalPercentDef));
            if (totalPercentMdef > 0f) stats.MDEF = Mathf.RoundToInt(stats.MDEF * (1f + totalPercentMdef));
        }

        #region Query Bonus Helpers for External Systems

        public float GetCritDamageBonus()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.critDamage * lv;
            }
            return total;
        }

        public float GetKnockbackChance()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.knockbackChance * lv;
            }
            return total;
        }

        public float GetHpRegenRate()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.hpRegen * lv;
            }
            return total;
        }

        public void GetGoldBonus(out float flatGold, out float percentGold, out float doubleGoldChance)
        {
            flatGold = 0f;
            percentGold = 0f;
            doubleGoldChance = 0f;

            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0)
                {
                    flatGold += node.flatGold * lv;
                    percentGold += node.percentGold * lv;
                    doubleGoldChance += node.doubleGoldChance * lv;
                }
            }
        }

        public void GetExpBonus(out float flatExp, out float percentExp)
        {
            flatExp = 0f;
            percentExp = 0f;

            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0)
                {
                    flatExp += node.flatExp * lv;
                    percentExp += node.percentExp * lv;
                }
            }
        }

        public float GetCommonDropRateBonus()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.commonDropRate * lv;
            }
            return total;
        }

        public float GetRareDropRateBonus()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.rareDropRate * lv;
            }
            return total;
        }

        public float GetDamageReduction()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.damageReduction * lv;
            }
            return Mathf.Clamp01(total);
        }

        public float GetIncubatorTimeReduction()
        {
            float total = 0f;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0) total += node.incubatorTimeReduction * lv;
            }
            return total;
        }

        public int GetExtraIncubatorSlots()
        {
            int extraSlots = 0;
            foreach (var node in allNodes)
            {
                if (node == null) continue;
                int lv = GetNodeLevel(node);
                if (lv > 0 && node.nodeId == "mystic_t3_incubatorslot")
                {
                    extraSlots += 1;
                }
            }
            return extraSlots;
        }

        #endregion

        #region Save / Load Serialization

        public string SerializeData()
        {
            SkillTreeSaveContainer container = new SkillTreeSaveContainer();
            foreach (var kvp in nodeLevels)
            {
                container.entries.Add(new SkillTreeSaveEntry
                {
                    nodeId = kvp.Key,
                    level = kvp.Value
                });
            }
            return JsonUtility.ToJson(container);
        }

        public void DeserializeData(string json)
        {
            nodeLevels.Clear();
            if (string.IsNullOrEmpty(json)) return;

            try
            {
                SkillTreeSaveContainer container = JsonUtility.FromJson<SkillTreeSaveContainer>(json);
                if (container != null && container.entries != null)
                {
                    foreach (var entry in container.entries)
                    {
                        if (!string.IsNullOrEmpty(entry.nodeId))
                        {
                            nodeLevels[entry.nodeId] = entry.level;
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Debug.LogError($"[SkillTreeManager] Parse JSON string loi: {ex.Message}");
            }
        }

        #endregion
    }
}
