using UnityEngine;

/// <summary>
/// NPC Chuyển Vị (Class Master) — Cho phép Player Thức Tỉnh và Chuyển Dạng thành Hiệp Sĩ Cao Cấp.
///
/// Tích hợp 100% với DialogueUI & DialogueManager có sẵn:
///   1. Player bước vào trigger → đăng ký với InteractionManager.
///   2. Player bấm nút tương tác → Interact() được gọi.
///   3. DialogueUI ShowChoices: "Con muốn Chuyển Dạng không?" → Có / Để Sau
///   4. Nếu bấm "Có" → Kiểm tra Level và Giáp → Duyệt hoặc từ chối.
///   5. Nếu đủ điều kiện → Gọi ApplyTransformation() tăng chỉ số + đổi Animator.
///   6. Lưu vào SaveData.isTransformedClass = true.
///
/// Setup trong Scene:
///   - Gắn NPCData vào _npcData (npcType = Villager, portrait = ảnh NPC, npcName = tên)
///   - Gắn RuntimeAnimatorController mới (dạng Hiệp Sĩ Giáp Sắt) vào transformedAnimator
///   - Đặt requiredLevel = 10
///   - Đặt requiredArmorID = itemID của Bộ Giáp Hiệp Sĩ (tên đúng trong ItemDatabase)
///   - Gắn statBonusOnTransform để tăng chỉ số base khi chuyển dạng
/// </summary>
[RequireComponent(typeof(Collider2D))]
public class ClassAdvancementNPC : MonoBehaviour, IInteractable
{
    [Header("NPC Info (Dùng cho DialogueUI)")]
    [Tooltip("NPCData cho NPC Chuyển Vị — chứa ảnh đại diện và tên NPC.")]
    [SerializeField] private NPCData _npcData;

    public NPCData NPCData => _npcData;
    public string InteractLabel => "Nói chuyện";

    [Header("Điều Kiện Chuyển Dạng")]
    [Tooltip("Cấp độ tối thiểu yêu cầu để Chuyển Dạng.")]
    [SerializeField] private int requiredLevel = 10;

    [Tooltip("setID của Bộ Giáp yêu cầu. Phải khớp đúng với trường setID trong EquipmentItemData.\n" +
             "Ví dụ: 'KnightSet'. Để trống nếu không yêu cầu giáp.")]
    [SerializeField] private string requiredSetID = "KnightSet";

    [Tooltip("Số món trong bộ giáp phải mặc đủ. Mặc đủ 5 món cùng setID = trọn bộ.\n" +
             "Nhập 5 nếu yêu cầu đủ cả bộ (Weapon + Armor + Pants + Boots + Accessory).")]
    [SerializeField] [Range(1, 5)] private int requiredSetPieceCount = 5;

    [Header("Animator Mới Sau Chuyển Dạng")]
    [Tooltip("RuntimeAnimatorController dạng Hiệp Sĩ Giáp Sắt. Để trống nếu không đổi Animator.")]
    [SerializeField] private RuntimeAnimatorController transformedAnimator;

    [Header("Tăng Chỉ Số Base Khi Chuyển Dạng (Không mất Level)")]
    [Tooltip("Cộng thêm vào maxHP base của PlayerStatsData.")]
    [SerializeField] private int bonusMaxHP  = 100;
    [Tooltip("Cộng thêm vào maxMP base của PlayerStatsData.")]
    [SerializeField] private int bonusMaxMP  = 50;
    [Tooltip("Cộng thêm vào ATK base của PlayerStatsData.")]
    [SerializeField] private int bonusATK    = 20;
    [Tooltip("Cộng thêm vào MATK base của PlayerStatsData.")]
    [SerializeField] private int bonusMATK   = 10;
    [Tooltip("Cộng thêm vào DEF base của PlayerStatsData.")]
    [SerializeField] private int bonusDEF    = 10;
    [Tooltip("Cộng thêm vào MDEF base của PlayerStatsData.")]
    [SerializeField] private int bonusMDEF   = 10;
    [Tooltip("Cộng thêm vào critRate base (0.0 ~ 1.0).")]
    [Range(0f, 0.5f)]
    [SerializeField] private float bonusCritRate = 0.05f;

    // ── IInteractable ─────────────────────────────────────────────────────────

    public void Interact()
    {
        if (_npcData == null)
        {
            Debug.LogWarning($"[ClassAdvancementNPC] {gameObject.name}: Chưa gán NPCData!");
            return;
        }

        if (DialogueManager.Instance == null)
        {
            Debug.LogWarning("[ClassAdvancementNPC] Không tìm thấy DialogueManager trong Scene!");
            return;
        }

        // Kiểm tra nếu Player đã Chuyển Dạng rồi
        Player_CombatBase combat = FindFirstObjectByType<Player_CombatBase>();
        if (combat != null && combat.isTransformed)
        {
            // Đã chuyển dạng rồi — hiện thông báo
            DialogueManager.Instance.OpenRaw(_npcData,
                "Con đã thức tỉnh rồi. Hãy sử dụng sức mạnh ấy thật tốt nhé!");
            return;
        }

        // Chưa chuyển dạng → Hỏi Player có muốn Chuyển Dạng không
        DialogueManager.Instance.OpenWithChoices(
            _npcData,
            "Con đã sẵn sàng thức tỉnh sức mạnh mới và trở thành Hiệp Sĩ Cao Cấp chưa?",
            new (string, System.Action)[]
            {
                ("Có",   OnPlayerConfirmTransform),
                ("Chưa", OnPlayerDecline)
            }
        );
    }

    // ── Callbacks từ DialogueUI ───────────────────────────────────────────────

    private void OnPlayerDecline()
    {
        DialogueManager.Instance?.OpenRaw(_npcData,
            "Khi nào đã sẵn sàng, hãy quay lại gặp ta nhé.");
    }

    private void OnPlayerConfirmTransform()
    {
        // Kiểm tra điều kiện Level
        int currentLevel = PlayerLevel.Instance != null ? PlayerLevel.Instance.CurrentLevel : 0;

        // Đếm số món đang mặc có setID khớp
        int equippedSetPieces = 0;
        if (!string.IsNullOrEmpty(requiredSetID) && EquipmentManager.Instance != null)
        {
            foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
            {
                EquipmentItemData item = EquipmentManager.Instance.GetEquippedItem(slot);
                if (item != null && item.setID == requiredSetID)
                    equippedSetPieces++;
            }
        }

        bool levelOk = currentLevel >= requiredLevel;
        bool armorOk = string.IsNullOrEmpty(requiredSetID) || equippedSetPieces >= requiredSetPieceCount;

        if (!levelOk || !armorOk)
        {
            // Xây dựng thông báo thiếu điều kiện
            string msg = "Con chưa đủ điều kiện!";
            if (!levelOk)
                msg += $" Cần đạt Cấp độ {requiredLevel} (hiện tại: {currentLevel}).";
            if (!armorOk)
                msg += $" Cần mặc đủ {requiredSetPieceCount} món bộ Giáp '{requiredSetID}' " +
                       $"(hiện tại mặc: {equippedSetPieces}/{requiredSetPieceCount} món).";

            DialogueManager.Instance?.OpenRaw(_npcData, msg);
            return;
        }

        // ĐỦ ĐIỀU KIỆN → Thực hiện Chuyển Dạng
        ApplyTransformation();
    }

    // ── Thực Hiện Chuyển Dạng ────────────────────────────────────────────────

    private void ApplyTransformation()
    {
        // 1. Tăng chỉ số Base (không mất Level, không reset EXP)
        PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();
        if (playerStats != null && playerStats.baseStats != null)
        {
            playerStats.baseStats.maxHP    += bonusMaxHP;
            playerStats.baseStats.maxMP    += bonusMaxMP;
            playerStats.baseStats.ATK      += bonusATK;
            playerStats.baseStats.MATK     += bonusMATK;
            playerStats.baseStats.DEF      += bonusDEF;
            playerStats.baseStats.MDEF     += bonusMDEF;
            playerStats.baseStats.critRate  = Mathf.Clamp01(playerStats.baseStats.critRate + bonusCritRate);

            // Tính lại toàn bộ chỉ số runtime (Level + Giáp + Base mới)
            playerStats.RecomputeStats();

            // Hồi đầy máu và mana sau khi Thức Tỉnh
            playerStats.currentHealth = playerStats.HP;
            playerStats.currentMana   = playerStats.MP;

            Debug.Log($"[ClassAdvancement] Tăng chỉ số Base: +{bonusMaxHP} HP, +{bonusATK} ATK, +{bonusDEF} DEF");
        }

        // 2. Đổi Animator sang dạng Hiệp Sĩ Giáp Sắt
        if (transformedAnimator != null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            Animator playerAnim = playerObj != null ? playerObj.GetComponentInChildren<Animator>() : null;
            if (playerAnim != null)
            {
                playerAnim.runtimeAnimatorController = transformedAnimator;
                Debug.Log("[ClassAdvancement] Đã đổi Animator của Player thành công.");
            }
            else
            {
                Debug.LogWarning("[ClassAdvancement] Không tìm thấy Animator trên Player!");
            }
        }

        // 3. Bật flag isTransformed trong Player_CombatBase (Unlock bộ Skill Mới)
        Player_CombatBase combat = FindFirstObjectByType<Player_CombatBase>();
        if (combat != null)
            combat.SetTransformed(true);

        // 4. Lưu trạng thái vào SaveData
        if (GameSaveManager.Instance != null)
            GameSaveManager.Instance.SetTransformedClass(true);

        // 5. Hiện thoại chúc mừng
        DialogueManager.Instance?.OpenRaw(_npcData,
            "Chúc mừng! Con đã thức tỉnh thành công và trở thành Hiệp Sĩ Cao Cấp! " +
            "Chỉ số của con đã được tăng cường và các kỹ năng mới đã mở khóa. Hãy chiến đấu thật oai hùng!");

        Debug.Log("[ClassAdvancement] ✅ Chuyển Dạng Thành Công — Skill 1/2/3 đã nâng cấp!");
    }

    // ── Trigger ───────────────────────────────────────────────────────────────

    private void OnTriggerEnter2D(Collider2D other)
    {
        Debug.Log($"[ClassAdvancementNPC] OnTriggerEnter2D: {other.name} (Tag: {other.tag})");
        if (!other.CompareTag("Player")) return;
        Debug.Log("[ClassAdvancementNPC] ✅ Player đã vào vùng NPC → Đăng ký InteractionManager");
        InteractionManager.Instance?.Register(this);
    }

    private void OnTriggerExit2D(Collider2D other)
    {
        if (!other.CompareTag("Player")) return;
        Debug.Log("[ClassAdvancementNPC] Player rời vùng NPC → Huỷ đăng ký");
        InteractionManager.Instance?.Unregister(this);
    }

    private void OnDestroy()
    {
        InteractionManager.Instance?.Unregister(this);
    }
}
