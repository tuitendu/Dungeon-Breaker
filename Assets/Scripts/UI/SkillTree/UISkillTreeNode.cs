using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.SkillTree;

namespace RPG.UI.SkillTree
{
    public class UISkillTreeNode : MonoBehaviour
    {
        [Header("Data Config")]
        [SerializeField] private SkillTreeNodeData nodeData;

        [Header("UI Components")]
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private Image iconImage;
        [SerializeField] private Image frameImage;
        [SerializeField] private Image selectionHighlight;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private GameObject lockOverlay;
        [SerializeField] private Button nodeButton;

        [Header("Skill Tree Pixel Art Batch 1 (optional visual skin)")]
        [SerializeField] private Image pixelNodeFrame;
        [SerializeField] private Sprite pixelLocked;
        [SerializeField] private Sprite pixelAvailable;
        [SerializeField] private Sprite pixelUnlocked;
        [SerializeField] private Sprite pixelSelected;
        [SerializeField] private Sprite pixelMaxed;

        private bool isPixelSelected;
        private bool isButtonBound;


        [Header("Frame Colors")]
        [SerializeField] private Color lockedColor = new Color(0.4f, 0.4f, 0.4f, 0.8f);
        [SerializeField] private Color unlockedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        [SerializeField] private Color leveledColor = new Color(0.2f, 0.8f, 0.2f, 1f);
        [SerializeField] private Color maxedColor = new Color(1f, 0.84f, 0f, 1f);

        public SkillTreeNodeData NodeData => nodeData;

        public event Action<UISkillTreeNode> OnNodeClicked;

        private void Awake()
        {
            BindButton();
        }

        private void BindButton()
        {
            if (isButtonBound || nodeButton == null) return;
            nodeButton.onClick.AddListener(HandleClick);
            isButtonBound = true;
        }

        public void Setup(SkillTreeNodeData data)
        {
            BindButton();
            nodeData = data;
            Refresh();
        }

        public void Refresh()
        {
            if (nodeData == null) return;

            if (nameText != null)
            {
                nameText.text = nodeData.nodeName;
            }

            if (iconImage != null && nodeData.icon != null)
            {
                iconImage.sprite = nodeData.icon;
            }

            int currentLevel = SkillTreeManager.Instance != null ? SkillTreeManager.Instance.GetNodeLevel(nodeData) : 0;
            bool isUnlocked = SkillTreeManager.Instance != null && SkillTreeManager.Instance.IsNodeUnlocked(nodeData);

            if (levelText != null)
            {
                levelText.text = $"{currentLevel}/{nodeData.maxLevel}";
            }

            if (lockOverlay != null)
            {
                lockOverlay.SetActive(!isUnlocked);
            }

            if (frameImage != null)
            {
                if (!isUnlocked)
                {
                    frameImage.color = lockedColor;
                }
                else if (currentLevel >= nodeData.maxLevel)
                {
                    frameImage.color = maxedColor;
                }
                else if (currentLevel > 0)
                {
                    frameImage.color = leveledColor;
                }
                else
                {
                    frameImage.color = unlockedColor;
                }
            }

            // Preserve card, icon, labels and gameplay logic. Only replace
            // the independent 64x64 icon-frame sprite for the current state.
            if (pixelNodeFrame != null && pixelLocked != null && pixelAvailable != null &&
                pixelUnlocked != null && pixelSelected != null && pixelMaxed != null)
            {
                Sprite stateSprite = isPixelSelected ? pixelSelected :
                    !isUnlocked ? pixelLocked :
                    currentLevel >= nodeData.maxLevel ? pixelMaxed :
                    currentLevel > 0 ? pixelUnlocked : pixelAvailable;

                pixelNodeFrame.sprite = stateSprite;
                pixelNodeFrame.color = Color.white;
                pixelNodeFrame.type = Image.Type.Simple;
                pixelNodeFrame.preserveAspect = true;
                pixelNodeFrame.raycastTarget = false;

                // The Pixel "Selected" border replaces the old full-card tint overlay.
                if (selectionHighlight != null)
                    selectionHighlight.gameObject.SetActive(false);
            }
        }

        public void SetSelected(bool isSelected)
        {
            isPixelSelected = isSelected;
            if (pixelNodeFrame != null && nodeData != null && pixelSelected != null)
            {
                Refresh();
                return;
            }

            if (selectionHighlight != null)
            {
                selectionHighlight.gameObject.SetActive(isSelected);
            }
        }

        private void HandleClick()
        {
            OnNodeClicked?.Invoke(this);
        }
    }
}
