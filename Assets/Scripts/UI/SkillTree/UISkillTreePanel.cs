using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.SkillTree;

namespace RPG.UI.SkillTree
{
    public class UISkillTreePanel : MonoBehaviour
    {
        [Header("Top Branch Selector Header")]
        [SerializeField] private Button[] branchButtons;          // 4 Branch Header buttons
        [SerializeField] private Image[] branchHighlights;        // Highlights for branch tabs

        [Header("Left Panel - Tree Canvas")]
        [SerializeField] private Transform treeNodeContainer;
        [SerializeField] private UISkillTreeNode nodePrefab;
        [SerializeField] private List<SkillTreeNodeData> allNodes = new List<SkillTreeNodeData>();
        [SerializeField] private List<UISkillTreeNode> nodeInstances = new List<UISkillTreeNode>();

        [Header("Right Panel - Node Detail Info")]
        [SerializeField] private Image nodeDetailIcon;
        [SerializeField] private TMP_Text nodeNameText;
        [SerializeField] private TMP_Text nodeLevelText;          // "Bac: 3 / 5"
        [SerializeField] private TMP_Text nodeStatusText;         // "Trang thai: Da mo khoa"
        [SerializeField] private TMP_Text nodeDescText;
        [SerializeField] private TMP_Text nodeCostText;           // "800 Gold"
        [SerializeField] private Button upgradeButton;
        [SerializeField] private TMP_Text upgradeButtonText;
        [SerializeField] private TMP_Text playerGoldText;         // Gold balance

        [Header("Branch Groups (Optional for manual layout)")]
        [SerializeField] private GameObject[] branchContainers;

        [Header("Branch Tab Colors")]
        [SerializeField] private Color tabActiveColor = new Color(0.16f, 0.43f, 0.78f, 1f);
        [SerializeField] private Color tabInactiveColor = new Color(0.08f, 0.11f, 0.20f, 1f);

        private SkillTreeBranch currentBranch = SkillTreeBranch.War;
        private UISkillTreeNode selectedNodeUI;
        private PlayerWallet subscribedWallet;

        private void Awake()
        {
            SetupBranchTabs();
            InitStaticNodes();

            if (upgradeButton != null)
            {
                upgradeButton.onClick.AddListener(OnUpgradeButtonClicked);
            }
        }

        private void InitStaticNodes()
        {
            if (nodeInstances != null)
            {
                foreach (var nodeUI in nodeInstances)
                {
                    if (nodeUI != null)
                    {
                        nodeUI.OnNodeClicked -= HandleNodeSelected;
                        nodeUI.OnNodeClicked += HandleNodeSelected;
                    }
                }
            }
        }

        private void OnEnable()
        {
            SubscribeWallet();
            RefreshView();
        }

        private void OnDisable()
        {
            UnsubscribeWallet();
        }

        private void SubscribeWallet()
        {
            PlayerWallet wallet = PlayerWallet.Instance != null ? PlayerWallet.Instance : FindFirstObjectByType<PlayerWallet>();
            if (wallet == null || wallet == subscribedWallet) return;
            UnsubscribeWallet();
            subscribedWallet = wallet;
            subscribedWallet.OnGoldChanged += HandleGoldChanged;
        }

        private void UnsubscribeWallet()
        {
            if (subscribedWallet != null)
            {
                subscribedWallet.OnGoldChanged -= HandleGoldChanged;
                subscribedWallet = null;
            }
        }

        private void HandleGoldChanged(int _)
        {
            UpdatePlayerGoldDisplay();
            if (selectedNodeUI != null && selectedNodeUI.NodeData != null)
            {
                UpdateDetailPanel(selectedNodeUI.NodeData);
            }
        }

        private void SetupBranchTabs()
        {
            if (branchButtons == null) return;

            for (int i = 0; i < branchButtons.Length; i++)
            {
                int index = i;
                if (branchButtons[i] != null)
                {
                    branchButtons[i].onClick.AddListener(() => SwitchBranch((SkillTreeBranch)index));
                }
            }
        }

        public void SwitchBranch(SkillTreeBranch branch)
        {
            currentBranch = branch;
            UpdateBranchTabVisuals();
            RefreshTreeNodes();
            SelectFirstAvailableNode();
        }

        public void RefreshView()
        {
            if (Application.isPlaying)
            {
                SkillTreeManager.EnsureInstance();
                SubscribeWallet();
            }

            UpdatePlayerGoldDisplay();
            UpdateBranchTabVisuals();
            RefreshTreeNodes();
            RefreshBranchConnectors();

            if (selectedNodeUI != null && selectedNodeUI.NodeData != null && selectedNodeUI.NodeData.branch == currentBranch)
            {
                UpdateDetailPanel(selectedNodeUI.NodeData);
            }
            else
            {
                SelectFirstAvailableNode();
            }
        }

        private void RefreshBranchConnectors()
        {
            if (branchContainers == null) return;
            for (int i = 0; i < branchContainers.Length; i++)
            {
                if (branchContainers[i] == null || !branchContainers[i].activeInHierarchy) continue;
                var skin = branchContainers[i].GetComponent<SkillTreeBatch2ConnectorSkin>();
                if (skin != null) skin.Refresh();
            }
        }

        private void UpdateBranchTabVisuals()
        {
            if (branchButtons != null)
            {
                for (int i = 0; i < branchButtons.Length; i++)
                {
                    bool isActive = (i == (int)currentBranch);
                    if (branchButtons[i] != null)
                    {
                        var img = branchButtons[i].GetComponent<Image>();
                        if (img != null) img.color = isActive ? tabActiveColor : tabInactiveColor;
                        var txt = branchButtons[i].GetComponentInChildren<TMP_Text>();
                        if (txt != null) txt.color = isActive ? new Color(1f, 0.84f, 0f, 1f) : Color.white;
                    }
                }
            }

            if (branchHighlights != null)
            {
                for (int i = 0; i < branchHighlights.Length; i++)
                {
                    if (branchHighlights[i] != null)
                    {
                        branchHighlights[i].gameObject.SetActive(i == (int)currentBranch);
                    }
                }
            }
        }

        private void RefreshTreeNodes()
        {
            if (branchContainers != null && branchContainers.Length > 0)
            {
                for (int i = 0; i < branchContainers.Length; i++)
                {
                    if (branchContainers[i] != null)
                    {
                        branchContainers[i].SetActive(i == (int)currentBranch);
                    }
                }
            }

            // Clear existing UI nodes if using dynamic instantiation
            if (nodeContainerHasDynamicPrefabs())
            {
                RebuildDynamicNodes();
            }
            else
            {
                // Refresh statically placed nodes in scene prefab
                foreach (var nodeUI in nodeInstances)
                {
                    if (nodeUI == null || nodeUI.NodeData == null) continue;
                    bool matchBranch = nodeUI.NodeData.branch == currentBranch;
                    if (branchContainers == null || branchContainers.Length == 0)
                    {
                        nodeUI.gameObject.SetActive(matchBranch);
                    }
                    if (matchBranch)
                    {
                        nodeUI.Refresh();
                    }
                }
            }
        }

        private bool nodeContainerHasDynamicPrefabs()
        {
            return nodePrefab != null && treeNodeContainer != null && nodeInstances.Count == 0;
        }

        private void RebuildDynamicNodes()
        {
            if (treeNodeContainer == null) return;

            foreach (Transform child in treeNodeContainer)
            {
                Destroy(child.gameObject);
            }
            nodeInstances.Clear();

            List<SkillTreeNodeData> sourceNodes = null;
            if (SkillTreeManager.Instance != null && SkillTreeManager.Instance.AllNodes != null && SkillTreeManager.Instance.AllNodes.Count > 0)
            {
                sourceNodes = SkillTreeManager.Instance.AllNodes;
            }
            else if (allNodes != null && allNodes.Count > 0)
            {
                sourceNodes = allNodes;
            }

            if (sourceNodes == null || sourceNodes.Count == 0)
            {
#if UNITY_EDITOR
                string[] guids = UnityEditor.AssetDatabase.FindAssets("t:SkillTreeNodeData", new string[] { "Assets/Resources/SkillTree" });
                if (guids != null && guids.Length > 0)
                {
                    sourceNodes = new List<SkillTreeNodeData>();
                    foreach (string guid in guids)
                    {
                        string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                        SkillTreeNodeData asset = UnityEditor.AssetDatabase.LoadAssetAtPath<SkillTreeNodeData>(path);
                        if (asset != null) sourceNodes.Add(asset);
                    }
                }
#endif
                if (sourceNodes == null || sourceNodes.Count == 0)
                {
                    SkillTreeNodeData[] loaded = Resources.LoadAll<SkillTreeNodeData>("");
                    if (loaded != null && loaded.Length > 0)
                    {
                        sourceNodes = new List<SkillTreeNodeData>(loaded);
                    }
                }
            }

            if (nodePrefab == null)
            {
#if UNITY_EDITOR
                string[] pGuids = UnityEditor.AssetDatabase.FindAssets("UISkillTreeNode t:Prefab");
                if (pGuids != null && pGuids.Length > 0)
                {
                    string pPath = UnityEditor.AssetDatabase.GUIDToAssetPath(pGuids[0]);
                    GameObject pObj = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(pPath);
                    if (pObj != null) nodePrefab = pObj.GetComponent<UISkillTreeNode>();
                }
#endif
                if (nodePrefab == null)
                {
                    GameObject prefabObj = Resources.Load<GameObject>("UISkillTreeNode");
                    if (prefabObj != null)
                    {
                        nodePrefab = prefabObj.GetComponent<UISkillTreeNode>();
                    }
                }
            }

            if (sourceNodes == null || nodePrefab == null) return;

            foreach (var nodeData in sourceNodes)
            {
                if (nodeData == null || nodeData.branch != currentBranch) continue;

                UISkillTreeNode nodeUI = Instantiate(nodePrefab, treeNodeContainer);
                nodeUI.Setup(nodeData);
                nodeUI.OnNodeClicked += HandleNodeSelected;
                nodeInstances.Add(nodeUI);
            }
        }

        private void SelectFirstAvailableNode()
        {
            UISkillTreeNode firstNode = null;

            foreach (var nodeUI in nodeInstances)
            {
                if (nodeUI == null || !nodeUI.gameObject.activeInHierarchy || nodeUI.NodeData == null) continue;
                if (nodeUI.NodeData.branch != currentBranch) continue;

                // Ưu tiên chọn node Bậc 1 đầu tiên trong nhánh đang mở
                if (firstNode == null || nodeUI.NodeData.tier < firstNode.NodeData.tier)
                {
                    firstNode = nodeUI;
                    if (firstNode.NodeData.tier == 1) break;
                }
            }

            if (firstNode != null)
            {
                HandleNodeSelected(firstNode);
            }
            else
            {
                ClearDetailPanel();
            }
        }

        private void HandleNodeSelected(UISkillTreeNode nodeUI)
        {
            if (selectedNodeUI != null)
            {
                selectedNodeUI.SetSelected(false);
            }

            selectedNodeUI = nodeUI;

            if (selectedNodeUI != null)
            {
                selectedNodeUI.SetSelected(true);
                UpdateDetailPanel(selectedNodeUI.NodeData);
            }
        }

        private void UpdateDetailPanel(SkillTreeNodeData data)
        {
            if (data == null)
            {
                ClearDetailPanel();
                return;
            }

            int currentLevel = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetNodeLevel(data) : 0;
            bool isUnlocked = SkillTreeManager.Instance != null && SkillTreeManager.Instance.IsNodeUnlocked(data);

            if (nodeDetailIcon != null && data.icon != null)
            {
                nodeDetailIcon.sprite = data.icon;
                nodeDetailIcon.gameObject.SetActive(true);
            }

            if (nodeNameText != null) nodeNameText.text = data.nodeName;
            if (nodeLevelText != null) nodeLevelText.text = $"Bậc: {currentLevel} / {data.maxLevel}";
            if (nodeDescText != null) nodeDescText.text = data.description;

            if (nodeStatusText != null)
            {
                if (!isUnlocked)
                {
                    var missing = SkillTreeManager.Instance != null
                        ? SkillTreeManager.Instance.GetMissingPrerequisites(data)
                        : null;
                    if (missing != null && missing.Count > 0)
                    {
                        var reqNames = new List<string>(missing.Count);
                        foreach (var req in missing)
                        {
                            int reqLv = SkillTreeManager.Instance.GetNodeLevel(req);
                            reqNames.Add($"{req.nodeName} ({reqLv}/{req.maxLevel})");
                        }
                        nodeStatusText.text = "Trạng thái: Đã khóa — Cần tối đa " + string.Join(", ", reqNames);
                    }
                    else
                    {
                        nodeStatusText.text = $"Trạng thái: Đã khóa — Cần tối đa 1 kỹ năng Tầng {Mathf.Max(1, data.tier - 1)}";
                    }
                }
                else if (currentLevel >= data.maxLevel)
                    nodeStatusText.text = "Trạng thái: Đã tối đa";
                else if (currentLevel > 0)
                    nodeStatusText.text = "Trạng thái: Đã mở khóa (Có thể nâng tiếp)";
                else
                    nodeStatusText.text = "Trạng thái: Đã mở khóa (Có thể mua)";
            }

            if (currentLevel >= data.maxLevel)
            {
                if (nodeCostText != null) nodeCostText.text = "ĐÃ TỐI ĐA";
                if (upgradeButtonText != null) upgradeButtonText.text = "TỐI ĐA";
                if (upgradeButton != null) upgradeButton.interactable = false;
            }
            else
            {
                int cost = data.GetUpgradeCost(currentLevel);
                if (nodeCostText != null) nodeCostText.text = $"{cost:N0} Vàng";
                if (upgradeButtonText != null) upgradeButtonText.text = "NÂNG CẤP";

                PlayerWallet wallet = PlayerWallet.Instance != null ? PlayerWallet.Instance : FindFirstObjectByType<PlayerWallet>();
                bool hasEnoughGold = wallet != null && wallet.HasEnoughGold(cost);
                if (upgradeButton != null)
                {
                    upgradeButton.interactable = isUnlocked && hasEnoughGold;
                }
            }
        }

        private void ClearDetailPanel()
        {
            if (nodeDetailIcon != null) nodeDetailIcon.gameObject.SetActive(false);
            if (nodeNameText != null) nodeNameText.text = "Chon mot ky nang";
            if (nodeLevelText != null) nodeLevelText.text = "Bac: - / -";
            if (nodeStatusText != null) nodeStatusText.text = "";
            if (nodeDescText != null) nodeDescText.text = "Chon node trong cay ky nang de xem chi tiet.";
            if (nodeCostText != null) nodeCostText.text = "- Vang";
            if (upgradeButton != null) upgradeButton.interactable = false;
        }

        private void OnUpgradeButtonClicked()
        {
            if (selectedNodeUI == null || selectedNodeUI.NodeData == null) return;

            UpgradeResult result = SkillTreeManager.Instance != null
                ? SkillTreeManager.Instance.UpgradeNode(selectedNodeUI.NodeData)
                : UpgradeResult.InvalidNode;

            if (result == UpgradeResult.Success)
            {
                RefreshView();
            }
            else
            {
                Debug.LogWarning($"[UISkillTreePanel] Nang cap that bai: {result}");
            }
        }

        private void UpdatePlayerGoldDisplay()
        {
            PlayerWallet wallet = PlayerWallet.Instance != null ? PlayerWallet.Instance : FindFirstObjectByType<PlayerWallet>();
            if (playerGoldText != null && wallet != null)
            {
                playerGoldText.text = $"{wallet.CurrentGold:N0} Vang";
            }
        }
    }
}
