using System;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gan vao moi QuestItem prefab trong ScrollView.
/// Nhan QuestData roi tu render dung trang thai.
///
/// [Mo rong]:
///   - Them animation khi chuyen trang thai (DOTween hoac Coroutine)
///   - Them tooltip mo ta chi tiet khi hover
///   - Them hieu ung phat sang khi quest Completed
/// </summary>
public class QuestItemUI : MonoBehaviour
{
    [Header("Thong Tin")]
    [SerializeField] private TextMeshProUGUI questNameText;
    [SerializeField] private TextMeshProUGUI descriptionText;

    [Header("Phan Thuong")]
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private TextMeshProUGUI expText;
    [SerializeField] private Transform       itemRewardContainer;  // Chua cac ItemRewardSlot
    [SerializeField] private GameObject      itemRewardSlotPrefab; // Prefab co Icon + QuantityText

    [Header("Progress")]
    [SerializeField] private TextMeshProUGUI progressText; // "5 / 10"
    [SerializeField] private Slider          progressBar;  // Optional visual bar

    [Header("Status Icon")]
    [SerializeField] private Image           statusIcon;      // Icon Image duy nhat ben trai
    [SerializeField] private Sprite          completedIcon;   // Sprite ruy ban xanh ✓ khi Hoan Thanh
    [SerializeField] private TextMeshProUGUI resetTimerText;  // "Reset sau: 01:30:00"

    [Header("Action Button")]
    [SerializeField] private Button          actionButton;
    [SerializeField] private TextMeshProUGUI actionButtonText;

    [Header("Sprite Nut Bam (Tuy chon)")]
    [SerializeField] private Sprite spriteAccept;    // Sprite nut ACCEPT (Xanh la)
    [SerializeField] private Sprite spriteClaim;     // Sprite nut CLAIM (Vang sang)
    [SerializeField] private Sprite spriteDisabled;  // Sprite nut bi khoa

    [Header("Mau Button")]
    [SerializeField] private Color colorAccept   = Color.white; // Mac dinh Trang (giu nguyen mau anh Sprite)
    [SerializeField] private Color colorClaim    = Color.white;
    [SerializeField] private Color colorDisabled = new Color(0.7f, 0.7f, 0.7f, 1f);

    // ─── Private ──────────────────────────────────────────────────────────────
    private QuestData _quest;
    private bool      _showingResetTimer;

    // ─── Setup ───────────────────────────────────────────────────────────────

    public void Setup(QuestData quest)
    {
        _quest = quest;
        Refresh();
    }

    /// <summary>
    /// Cap nhat toan bo UI cua item nay theo state hien tai.
    /// QuestBoardUI goi ham nay khi nhan su kien OnQuestStateChanged.
    /// </summary>
    public void Refresh()
    {
        if (_quest == null || QuestManager.Instance == null) return;

        QuestState state    = QuestManager.Instance.GetState(_quest.questID);
        int        progress = QuestManager.Instance.GetProgress(_quest.questID);

        if (state == QuestState.Hidden)
        {
            gameObject.SetActive(false);
            return;
        }

        // Thong tin co ban
        if (questNameText)   questNameText.text   = _quest.questName;
        if (descriptionText) descriptionText.text = _quest.description;

        // Thuong – chi hien so
        if (goldText) goldText.text = _quest.goldReward.ToString("N0");
        if (expText)  expText.text  = _quest.expReward.ToString("N0");

        // Item rewards
        PopulateItemRewards();

        // Progress – chi hien khi InProgress hoac Completed
        bool showProgress = state == QuestState.InProgress || state == QuestState.Completed;
        if (progressText)
        {
            progressText.gameObject.SetActive(showProgress);
            progressText.text = $"{progress} / {_quest.requiredAmount}";
        }
        if (progressBar)
        {
            progressBar.gameObject.SetActive(showProgress);
            progressBar.value = _quest.requiredAmount > 0
                ? (float)progress / _quest.requiredAmount
                : 0f;
        }

        // Badges
        SetBadges(state);

        // Reset countdown – chi cho Repeatable + Claimed
        _showingResetTimer = state == QuestState.Claimed && _quest.questType == QuestType.Repeatable;
        if (resetTimerText) resetTimerText.gameObject.SetActive(_showingResetTimer);

        // Button
        SetupButton(state);
    }

    // ─── Update: dem nguoc reset ──────────────────────────────────────────────

    private void Update()
    {
        if (!_showingResetTimer || _quest == null || resetTimerText == null) return;

        TimeSpan remaining = QuestManager.Instance.GetResetTimeRemaining(_quest.questID);
        if (remaining <= TimeSpan.Zero)
        {
            _showingResetTimer = false;
            Refresh(); // Quest da reset ve Available
        }
        else
        {
            resetTimerText.text = "Reset sau: " + remaining.ToString(@"hh\:mm\:ss");
        }
    }

    // ─── Helpers ─────────────────────────────────────────────────────────────

    private void SetBadges(QuestState state)
    {
        // 1. Set Icon dong ben trai
        if (statusIcon != null && _quest != null)
        {
            statusIcon.gameObject.SetActive(true);
            statusIcon.enabled = true;

            if (state == QuestState.Completed || state == QuestState.Claimed)
            {
                // Hoan thanh / Da nhan thuong -> Chuyen sang Icon Hoan Thanh (Checkmark)
                statusIcon.sprite = completedIcon != null ? completedIcon : _quest.questIcon;
            }
            else
            {
                // Chưa nhan / Dang lam -> Hien Icon rieng cua Quest tu QuestData
                if (_quest.questIcon != null)
                {
                    statusIcon.sprite = _quest.questIcon;
                }
            }
        }
    }

    private void SetupButton(QuestState state)
    {
        if (actionButton == null) return;

        // 1. Ep buoc GameObject va Image cua nut bam luon Active & Visible
        actionButton.gameObject.SetActive(true);
        actionButton.onClick.RemoveAllListeners();

        var btnImage = actionButton.GetComponent<Image>();
        if (btnImage != null)
        {
            btnImage.enabled = true;
            btnImage.color = Color.white; // Dam bao anh Sprite goc hien thi 100% khong bi mo/trong suot
        }

        // 2. Set bang mau an toan cho Button Component
        var colors = actionButton.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(0.9f, 0.9f, 0.9f, 1f);
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f, 1f);
        colors.selectedColor = Color.white;
        colors.disabledColor = new Color(0.75f, 0.75f, 0.75f, 1f);

        // 3. Doi Sprite va Text theo trang thai Quest
        switch (state)
        {
            case QuestState.Available:
                actionButton.interactable = true;
                if (btnImage != null && spriteAccept != null) btnImage.sprite = spriteAccept;
                if (actionButtonText) actionButtonText.text = "ACCEPT";
                actionButton.onClick.AddListener(OnAcceptClicked);
                break;

            case QuestState.InProgress:
                actionButton.interactable = false;
                if (btnImage != null && spriteDisabled != null) btnImage.sprite = spriteDisabled;
                if (actionButtonText) actionButtonText.text = "In Progress";
                break;

            case QuestState.Completed:
                actionButton.interactable = true;
                if (btnImage != null && spriteClaim != null) btnImage.sprite = spriteClaim;
                if (actionButtonText) actionButtonText.text = "CLAIM REWARD";
                actionButton.onClick.AddListener(OnClaimClicked);
                break;

            case QuestState.Claimed:
                actionButton.interactable = false;
                if (btnImage != null && spriteDisabled != null) btnImage.sprite = spriteDisabled;
                if (actionButtonText) actionButtonText.text = "Claimed";
                break;

            case QuestState.Hidden:
                actionButton.interactable = false;
                gameObject.SetActive(false);
                break;
        }

        actionButton.colors = colors;
    }

    private void PopulateItemRewards()
    {
        if (itemRewardContainer == null) return;

        // Xoa slot cu an toan (hoat dong ca Editor va PlayMode)
        for (int i = itemRewardContainer.childCount - 1; i >= 0; i--)
        {
            GameObject childObj = itemRewardContainer.GetChild(i).gameObject;
            if (Application.isPlaying)
                Destroy(childObj);
            else
                DestroyImmediate(childObj);
        }

        if (_quest == null || _quest.itemRewards == null || itemRewardSlotPrefab == null) return;

        foreach (var reward in _quest.itemRewards)
        {
            if (reward?.item == null) continue;

            var slot = Instantiate(itemRewardSlotPrefab, itemRewardContainer, false);

            // Tim cac child co ten "Icon" va "QuantityText" trong prefab slot
            var iconImg = slot.transform.Find("Icon")?.GetComponent<Image>();
            var qtyText = slot.transform.Find("QuantityText")?.GetComponent<TextMeshProUGUI>();

            if (iconImg != null && reward.item.icon != null)
                iconImg.sprite = reward.item.icon;

            if (qtyText != null)
                qtyText.text = reward.quantity >= 1 ? "x" + reward.quantity : string.Empty;
        }
    }

    // ─── Button Handlers ─────────────────────────────────────────────────────

    private void OnAcceptClicked()
    {
        if (_quest == null) return;
        if (QuestManager.Instance.AcceptQuest(_quest.questID))
        {
            Refresh();
            Debug.Log("[QuestItemUI] Da nhan nhiem vu: " + _quest.questName);
        }
    }

    private void OnClaimClicked()
    {
        if (_quest == null) return;
        if (QuestManager.Instance.ClaimReward(_quest.questID))
        {
            Refresh();
            Debug.Log("[QuestItemUI] Da thu thuong: " + _quest.questName);
        }
    }
}
