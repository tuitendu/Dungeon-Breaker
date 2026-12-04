using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Controller toan bo QuestBoard panel.
/// Gan vao QuestBoardPanel GameObject trong Canvas.
///
/// [Mo rong]:
///   - Them tab loc theo category (Main / Side / Daily / Boss)
///   - Them tinh nang tim kiem theo ten nhiem vu
///   - Them hieu ung Open/Close qua DOTween thay vi Animator
/// </summary>
public class QuestBoardUI : MonoBehaviour
{
    public static QuestBoardUI Instance { get; private set; }

    [Header("Panel")]
    [SerializeField] private GameObject      boardPanel;
    [SerializeField] private Button          closeButton;
    [SerializeField] private TextMeshProUGUI titleText;

    [Header("Scroll List")]
    [SerializeField] private Transform  contentParent;   // Content cua ScrollView
    [SerializeField] private GameObject questItemPrefab;

    [Header("Animation (tuy chon)")]
    [Tooltip("Neu khong gan Animator, panel se hien/an ngay lap tuc")]
    [SerializeField] private Animator panelAnimator;
    [SerializeField] private string   openTrigger  = "Open";
    [SerializeField] private string   closeTrigger = "Close";

    // [Mo rong] Them cac tab filter category
    // [Header("Tab Filter (mo rong)")]
    // [SerializeField] private Button tabAll;
    // [SerializeField] private Button tabMain;
    // [SerializeField] private Button tabDaily;
    // private string _activeCategory = "";

    private int              _currentMapID;
    private List<QuestItemUI> _spawnedItems = new();
    private bool              _isOpen;

    public bool IsOpen => _isOpen || (boardPanel != null && boardPanel.activeSelf);

    // ─────────────────────────────────────────────────────────────────────────

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;

        // Khong co code an panel o day
        // Trang thai hien/an duoc kiem soat boi Inspector trong Editor
        // Truoc khi Play, tat panel trong Inspector neu muon an luc dau game
        if (closeButton) closeButton.onClick.AddListener(Close);
    }

    private void OnEnable()
    {
        if (QuestManager.Instance != null)
            QuestManager.Instance.OnQuestStateChanged += RefreshAll;
    }

    private void OnDisable()
    {
        if (QuestManager.Instance != null)
            QuestManager.Instance.OnQuestStateChanged -= RefreshAll;
    }

    private void Update()
    {
        if (_isOpen && Input.GetKeyDown(KeyCode.Escape))
            Close();
    }

    // ─── Public API ──────────────────────────────────────────────────────────

    /// <summary>
    /// NPC / QuestGiverNPC goi method nay de mo bang cua dung map.
    /// </summary>
    public void Open(int mapID)
    {
        _currentMapID = mapID;

        if (boardPanel) boardPanel.SetActive(true);
        _isOpen = true;

        if (titleText)
        {
            if (mapID <= 0)
            {
                titleText.text = "BẢNG NHIỆM VỤ CHÍNH TUYẾN";
            }
            else
            {
                bool isUnlocked = QuestManager.Instance != null && QuestManager.Instance.IsMapUnlocked(mapID);
                titleText.text = isUnlocked
                    ? "BẢNG NHIỆM VỤ - MAP " + mapID
                    : "BẢNG NHIỆM VỤ - MAP " + mapID + " [CHƯA MỞ KHÓA]";
            }
        }

        if (panelAnimator)
            panelAnimator.SetTrigger(openTrigger);

        PopulateList();
    }

    public void Close()
    {
        // Cho phep close ke ca khi _isOpen = false (truong hop mo thu cong)
        bool wasOpen = _isOpen || (boardPanel != null && boardPanel.activeSelf);
        if (!wasOpen) return;

        _isOpen = false;

        if (panelAnimator)
        {
            panelAnimator.SetTrigger(closeTrigger);
        }
        else
        {
            if (boardPanel) boardPanel.SetActive(false);
            ClearList();
        }

        Debug.Log("[QuestBoardUI] Dong bang nhiem vu.");
        // Time.timeScale = 1f;
    }

    /// <summary>
    /// Goi tu Animation Event o cuoi clip Close.
    /// Them "OnCloseAnimationEnd" vao Animation Event cua clip de kich hoat.
    /// </summary>
    public void OnCloseAnimationEnd()
    {
        if (boardPanel) boardPanel.SetActive(false);
        ClearList();
    }

    // ─── List Population ─────────────────────────────────────────────────────

    private void PopulateList()
    {
        ClearList();

        // --- Debug trace ---
        Debug.Log("[QuestBoardUI] PopulateList cho mapID = " + _currentMapID);

        if (QuestManager.Instance == null)
        {
            Debug.LogError("[QuestBoardUI] QuestManager.Instance = NULL! Kiem tra QuestManager co trong scene khong.");
            return;
        }
        if (questItemPrefab == null)
        {
            Debug.LogError("[QuestBoardUI] questItemPrefab chua duoc gan! Keo QuestItem prefab vao slot.");
            return;
        }
        if (contentParent == null)
        {
            Debug.LogError("[QuestBoardUI] contentParent chua duoc gan! Keo ScrollView/Content vao slot.");
            return;
        }

        List<QuestData> quests = QuestManager.Instance.GetQuestsByMap(_currentMapID);
        Debug.Log("[QuestBoardUI] Tim thay " + quests.Count + " quest cho map " + _currentMapID);

        if (quests.Count == 0)
        {
            Debug.LogWarning("[QuestBoardUI] Khong co quest nao cho map " + _currentMapID +
                             ". Kiem tra QuestData.mapID va QuestGiverNPC.mapID co khop nhau khong.");
            return;
        }

        foreach (var quest in quests)
        {
            var go = Instantiate(questItemPrefab, contentParent, false);
            var ui = go.GetComponent<QuestItemUI>();
            if (ui == null)
            {
                Debug.LogError("[QuestBoardUI] QuestItem prefab thieu component QuestItemUI!");
                if (Application.isPlaying) Destroy(go); else DestroyImmediate(go);
                continue;
            }
            ui.Setup(quest);
            _spawnedItems.Add(ui);
            Debug.Log("[QuestBoardUI] Da tao item: " + quest.questName);
        }
    }

    private void ClearList()
    {
        if (contentParent == null) return;
        for (int i = contentParent.childCount - 1; i >= 0; i--)
        {
            GameObject obj = contentParent.GetChild(i).gameObject;
            if (Application.isPlaying)
                Destroy(obj);
            else
                DestroyImmediate(obj);
        }
        _spawnedItems.Clear();
    }

    /// <summary>
    /// Refresh lai toan bo item khi QuestManager bao co thay doi.
    /// Chi chay khi board dang mo.
    /// </summary>
    private void RefreshAll()
    {
        if (!_isOpen) return;
        PopulateList();
    }

    // [Mo rong] Loc theo category
    // public void FilterByCategory(string category)
    // {
    //     _activeCategory = category;
    //     PopulateList();
    // }
}
