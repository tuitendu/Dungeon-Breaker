using System;
using RPG.SkillTree;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.SkillTree
{
    /// <summary>Visual-only Skill Tree Batch 2 connector skin.
    /// Reads existing unlock conditions per connector segment; never changes levels or costs.</summary>
    public sealed class SkillTreeBatch2ConnectorSkin : MonoBehaviour
    {
        [Serializable]
        public struct ConnectorPiece
        {
            public Image image;
            public Sprite lockedSprite;
            public Sprite unlockedSprite;
            [Range(2,3)] public int targetTier;
            public SkillTreeNodeData targetNode;
            public SkillTreeNodeData requiredNode;
        }

        [SerializeField] private ConnectorPiece[] pieces = Array.Empty<ConnectorPiece>();
        private UISkillTreeNode[] branchNodes;
        private float nextRefreshTime;

        public int PieceCount => pieces == null ? 0 : pieces.Length;
        public void Assign(ConnectorPiece[] newPieces)
        {
            pieces = newPieces ?? Array.Empty<ConnectorPiece>();
        }

        private void OnEnable()
        {
            branchNodes = GetComponentsInChildren<UISkillTreeNode>(true);
            nextRefreshTime = 0f;
            Refresh();
        }

        private void Update()
        {
            if (Time.unscaledTime < nextRefreshTime) return;
            nextRefreshTime = Time.unscaledTime + 0.2f;
            Refresh();
        }

        public void Refresh()
        {
            var manager = SkillTreeManager.Instance;
            if (manager == null || branchNodes == null) return;
            bool fallbackTier2 = AnyNodeAvailable(manager, 2);
            bool fallbackTier3 = AnyNodeAvailable(manager, 3);

            for (int i = 0; i < pieces.Length; i++)
            {
                var p = pieces[i];
                if (p.image == null) continue;
                bool available;
                if (p.requiredNode != null)
                    available = manager.IsNodeMaxed(p.requiredNode);
                else if (p.targetNode != null)
                    available = manager.IsNodeUnlocked(p.targetNode);
                else
                    available = p.targetTier == 3 ? fallbackTier3 : fallbackTier2;

                Sprite desired = available ? p.unlockedSprite : p.lockedSprite;
                if (desired != null && p.image.sprite != desired)
                    p.image.sprite = desired;
            }
        }

        private bool AnyNodeAvailable(SkillTreeManager manager, int tier)
        {
            foreach (var ui in branchNodes)
            {
                SkillTreeNodeData data = ui == null ? null : ui.NodeData;
                if (data != null && data.tier == tier && manager.IsNodeUnlocked(data))
                    return true;
            }
            return false;
        }
    }
}
