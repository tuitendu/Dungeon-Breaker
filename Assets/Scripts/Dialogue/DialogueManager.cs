using System;
using UnityEngine;

/// <summary>
/// Singleton điều khiển toàn bộ luồng hội thoại.
/// Hỗ trợ: Villager (lần lượt từng dòng) + Quest NPC (state-based).
/// Đặt vào cùng GameObject với InteractionManager.
/// </summary>
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    /// <summary>PlayerMove subscribe để khóa di chuyển.</summary>
    public event Action OnDialogueOpened;
    /// <summary>PlayerMove subscribe để mở khóa di chuyển.</summary>
    public event Action OnDialogueClosed;

    [SerializeField] private DialogueUI _ui;

    // ── Runtime state ─────────────────────────────────────────────────────────
    private NPCData _npc;
    private int     _lineIndex;          // Villager line index
    private int     _introIndex;         // Quest NPC intro line index
    private bool    _inIntroPhase;       // Đang ở giai đoạn thoại intro
    private bool    _showingConfirmText; // Đang hiện lineConfirm, chưa hiện nút Có/Không
    private bool    _waitingQuestConfirm;
    private bool    _waitingClaimReward;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void Start()
    {
        if (_ui == null)
        {
            _ui = FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include);
        }
    }

    // ── Open ─────────────────────────────────────────────────────────────────

    /// <summary>
    /// Mở hộp thoại đơn giản với nội dung tuỳ chỉnh — dùng cho ClassAdvancementNPC và các script tương tự.
    /// </summary>
    public void OpenRaw(NPCData npc, string message)
    {
        if (_ui == null) _ui = FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include);
        if (_ui == null) return;

        ResetState();
        _npc = npc;
        OnDialogueOpened?.Invoke();
        _ui.ShowBasic(npc, message);
    }

    /// <summary>
    /// Mở hộp thoại với nút lựa chọn Có/Không — dùng cho ClassAdvancementNPC.
    /// </summary>
    public void OpenWithChoices(NPCData npc, string message, (string label, System.Action callback)[] choices)
    {
        if (_ui == null) _ui = FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include);
        if (_ui == null) return;

        ResetState();
        _npc = npc;
        OnDialogueOpened?.Invoke();
        _ui.ShowChoices(npc, message, choices);
    }

    public void Open(NPCData npcData)
    {
        if (_ui == null)
        {
            _ui = FindFirstObjectByType<DialogueUI>(FindObjectsInactive.Include);
        }

        if (_ui == null)
        {
            Debug.LogWarning("[DialogueManager] _ui chưa được gán và không tìm thấy DialogueUI trong Scene! Hãy gắn DialogueUI vào slot _ui trong Inspector của DialogueManager.");
            return;
        }

        ResetState();       // ← Reset trước
        _npc = npcData;     // ← Sau đó mới gán NPC
        OnDialogueOpened?.Invoke();

        switch (npcData.npcType)
        {
            case NPCType.Villager:     OpenVillager();  break;
            case NPCType.QuestNPC:     OpenQuestNPC();  break;
            case NPCType.ClassMaster:  /* ClassAdvancementNPC tự gọi OpenRaw/OpenWithChoices */ break;
        }
    }

    // ── Villager ──────────────────────────────────────────────────────────────

    private void OpenVillager()
    {
        if (_npc.villagerLines == null || _npc.villagerLines.Length == 0)
        {
            Debug.LogWarning($"[DialogueManager] Villager '{_npc.npcName}': villagerLines trống!");
            Close();
            return;
        }
        _lineIndex = 0;
        _ui.ShowBasic(_npc, _npc.villagerLines[_lineIndex]);
    }

    // ── Quest NPC ─────────────────────────────────────────────────────────────

    private void OpenQuestNPC()
    {
        if (string.IsNullOrEmpty(_npc.questID))
        {
            Debug.LogWarning($"[DialogueManager] Quest NPC '{_npc.npcName}': questID trống!");
            Close();
            return;
        }

        if (QuestManager.Instance == null)
        {
            Debug.LogError("[DialogueManager] KHÔNG TÌM THẤY QuestManager.Instance trong Scene! Hãy kéo Prefab/Script QuestManager vào Scene.");
        }

        var state = QuestManager.Instance != null
            ? QuestManager.Instance.GetState(_npc.questID)
            : QuestState.Available;

        Debug.Log($"[DialogueManager] Mở NPC '{_npc.npcName}' | QuestID: '{_npc.questID}' | Trạng thái hiện tại: {state}");

        switch (state)
        {
            case QuestState.Available:
                _introIndex = 0;
                if (_npc.lineAvailableIntro != null)
                {
                    while (_introIndex < _npc.lineAvailableIntro.Length && string.IsNullOrWhiteSpace(_npc.lineAvailableIntro[_introIndex]))
                    {
                        _introIndex++;
                    }
                }

                if (_npc.lineAvailableIntro != null && _introIndex < _npc.lineAvailableIntro.Length)
                {
                    _inIntroPhase        = true;
                    _waitingQuestConfirm = false;
                    _ui.ShowBasic(_npc, _npc.lineAvailableIntro[_introIndex]);
                }
                else
                {
                    // Không có intro → hiện lineConfirm text trước, bấm Next mới hiện Có/Không
                    _inIntroPhase        = false;
                    _showingConfirmText  = true;
                    _waitingQuestConfirm = false;
                    string confirmText = !string.IsNullOrEmpty(_npc.lineConfirm)
                        ? _npc.lineConfirm
                        : "Bạn có muốn nhận nhiệm vụ này không?";
                    _ui.ShowBasic(_npc, confirmText);
                }
                break;

            case QuestState.InProgress:
                _ui.ShowBasic(_npc, _npc.lineInProgress);
                break;

            case QuestState.Completed:
                _waitingClaimReward = true;
                _ui.ShowBasic(_npc, _npc.lineCompleted);
                break;

            case QuestState.Claimed:
            case QuestState.Hidden:
                _ui.ShowBasic(_npc, _npc.lineClaimed);
                break;
        }
    }

    // ── OnNext — gọi từ NextButton.OnClick() ─────────────────────────────────

    public void OnNext()
    {
        if (_npc == null) { Close(); return; }

        switch (_npc.npcType)
        {
            case NPCType.Villager:
                _lineIndex++;
                while (_lineIndex < _npc.villagerLines.Length && string.IsNullOrWhiteSpace(_npc.villagerLines[_lineIndex]))
                {
                    _lineIndex++;
                }
                if (_lineIndex < _npc.villagerLines.Length)
                    _ui.ShowBasic(_npc, _npc.villagerLines[_lineIndex]);
                else
                    Close();
                break;

            case NPCType.QuestNPC:
                HandleQuestNext();
                break;

            case NPCType.ClassMaster:
            case NPCType.TeleportLocal:
            case NPCType.TeleportMap:
            case NPCType.TeleportNPC:
            default:
                // Các NPC dạng thông báo/Single-line hoặc tự quản lý luồng: bấm Next sẽ đóng hộp thoại
                Close();
                break;
        }
    }

    private void HandleQuestNext()
    {
        // ── Đang ở giai đoạn intro → Next sang dòng tiếp theo
        if (_inIntroPhase)
        {
            _introIndex++;
            while (_introIndex < _npc.lineAvailableIntro.Length && string.IsNullOrWhiteSpace(_npc.lineAvailableIntro[_introIndex]))
            {
                _introIndex++;
            }

            if (_introIndex < _npc.lineAvailableIntro.Length)
            {
                _ui.ShowBasic(_npc, _npc.lineAvailableIntro[_introIndex]);
                return;
            }

            // Hết intro → hiện thẳng nút Có/Không cùng với câu hỏi xác nhận
            _inIntroPhase        = false;
            _waitingQuestConfirm = true;
            string confirmText = !string.IsNullOrEmpty(_npc.lineConfirm)
                ? _npc.lineConfirm
                : "Bạn có muốn nhận nhiệm vụ này không?";
                
            _ui.ShowChoices(_npc, confirmText, new (string, System.Action)[]
            {
                ("Có",    AcceptQuest),
                ("Không", RefuseQuest)
            });
            return;
        }


        // NPC with no intro: the first Next after the question must show Yes/No.
        if (_showingConfirmText)
        {
            _showingConfirmText = false;
            _waitingQuestConfirm = true;
            string confirmText = !string.IsNullOrEmpty(_npc.lineConfirm)
                ? _npc.lineConfirm : "Bạn có muốn nhận nhiệm vụ này không?";
            _ui.ShowChoices(_npc, confirmText, new (string, System.Action)[]
            {
                ("Có", AcceptQuest),
                ("Không", RefuseQuest)
            });
            return;
        }
        // ── Đang chờ xác nhận (không nên vào đây nếu đú́ng luồng)
        if (_waitingQuestConfirm)
        {
            _waitingQuestConfirm = false;
            _ui.ShowChoices(_npc, _npc.lineConfirm, new (string, System.Action)[]
            {
                ("Có",    AcceptQuest),
                ("Không", RefuseQuest)
            });
            return;
        }

        // ── Quest Completed → Player bấm Next → Phát thưởng ngay qua NPC
        if (_waitingClaimReward)
        {
            _waitingClaimReward = false;
            bool claimed = QuestManager.Instance != null && QuestManager.Instance.ClaimReward(_npc.questID);
            if (claimed)
                Debug.Log($"[DialogueManager] Đã phát thưởng cho quest: {_npc.questID}");
            else
                Debug.LogWarning($"[DialogueManager] ClaimReward thất bại cho quest: {_npc.questID}");
            Close();
            return;
        }

        Close();
    }

    private void AcceptQuest()
    {
        _waitingQuestConfirm = false;
        _inIntroPhase        = false;
        QuestManager.Instance?.AcceptQuest(_npc.questID);
        string acceptedText = !string.IsNullOrEmpty(_npc.lineAccepted) 
            ? _npc.lineAccepted 
            : "Cảm ơn bạn! Hãy cố lên nhé.";
        _ui.ShowBasic(_npc, acceptedText);
    }

    private void RefuseQuest()
    {
        _waitingQuestConfirm = false;
        _inIntroPhase        = false;
        string refusedText = !string.IsNullOrEmpty(_npc.lineRefused) 
            ? _npc.lineRefused 
            : "Tiếc thật, khi nào cần hãy quay lại nhé.";
        _ui.ShowBasic(_npc, refusedText);
    }

    // ── Close ─────────────────────────────────────────────────────────────────

    public void Close()
    {
        _ui?.Hide();
        OnDialogueClosed?.Invoke();
        ResetState();
    }

    // ── Helpers ───────────────────────────────────────────────────────────────

    private void ResetState()
    {
        _npc                 = null;
        _lineIndex           = 0;
        _introIndex          = 0;
        _inIntroPhase        = false;
        _showingConfirmText  = false;
        _waitingQuestConfirm = false;
        _waitingClaimReward  = false;
    }
}
