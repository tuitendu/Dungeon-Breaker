using UnityEngine;
using System;
using System.Collections;

public class PlayerStats : MonoBehaviour
{
    public static PlayerStats Instance { get; private set; }

    public PlayerStatsData baseStats;

    public int currentHealth;
    public int currentMana;

    [SerializeField] private UI_HealthBar healthBar;
    [SerializeField] private UI_ManaBar manaBar;

    [Header("Runtime Stats")]
    public int HP;
    public int MP;
    public int STA;

    public int ATK;
    public int MATK;
    public int DEF;
    public int MDEF;

    public float speed;
    public float critRate;
    public float range;

    [SerializeField] private float statusEffectVulnerability = 0f;
    public float StatusEffectVulnerability => statusEffectVulnerability;

    // ─── State ──────────────────────────────────────────────────
    private bool isDead = false;
    public bool IsDead => isDead;

    /// <summary>
    /// True khi player đang có bản lập (shield) — Sword Skill 3.
    /// Dame vật lý bị chặn hoàn toàn trong khi IsShielded = true.
    /// </summary>
    public bool IsShielded = false;

    // ─── Component cache ────────────────────────────────────────
    private Animator anim;

    void Awake()
    {
        if (Instance != null && Instance != this)
        {
            // Duplicate Instance
        }
        Instance = this;

        LoadStats();
        anim = GetComponent<Animator>();
    }

    void LoadStats()
    {
        // Khởi tạo cơ bản, tính toán chi tiết sẽ qua RecomputeStats
        RecomputeStats();
    }

    /// <summary>
    /// Tính toán lại toàn bộ chỉ số dựa trên BaseStats + Trang bị đang mặc
    /// </summary>
    public void RecomputeStats()
    {
        if (baseStats == null) return;

        int previousMaxHp = HP;
        int previousMaxMp = MP;

        // 1. Lấy chỉ số gốc
        HP = baseStats.maxHP;
        MP = baseStats.maxMP;
        STA = baseStats.maxSTA;

        ATK  = baseStats.ATK;
        MATK = baseStats.MATK;
        DEF  = baseStats.DEF;
        MDEF = baseStats.MDEF;

        speed    = baseStats.speed;
        critRate = baseStats.critRate;
        range    = baseStats.range;

        // 2. Cộng thêm chỉ số từ trang bị
        if (EquipmentManager.Instance != null)
        {
            foreach (EquipmentSlot slot in System.Enum.GetValues(typeof(EquipmentSlot)))
            {
                EquipmentItemData item = EquipmentManager.Instance.GetEquippedItem(slot);
                if (item != null)
                {
                    HP += item.hpBonus;
                    MP += item.mpBonus;
                    
                    ATK += item.atkBonus;
                    MATK += item.matkBonus;
                    
                    DEF += item.defBonus;
                    MDEF += item.mdefBonus;
                    
                    speed += item.speedBonus;
                    critRate += item.critRateBonus;
                }
            }
        }

        // 2.5. Cộng thêm chỉ số phân bổ từ StatPointManager
        if (StatPointManager.Instance != null)
        {
            HP += StatPointManager.Instance.AllocatedHp * StatPointManager.Instance.HpPerPoint;
            MP += StatPointManager.Instance.AllocatedMp * StatPointManager.Instance.MpPerPoint;
            ATK += StatPointManager.Instance.AllocatedAtk * StatPointManager.Instance.AtkPerPoint;
            MATK += StatPointManager.Instance.AllocatedMatk * StatPointManager.Instance.MatkPerPoint;
            DEF += StatPointManager.Instance.AllocatedDef * StatPointManager.Instance.DefPerPoint;
            MDEF += StatPointManager.Instance.AllocatedMdef * StatPointManager.Instance.MdefPerPoint;
            speed += StatPointManager.Instance.AllocatedSpeed * StatPointManager.Instance.SpeedPerPoint;
            critRate += StatPointManager.Instance.AllocatedCritRate * StatPointManager.Instance.CritRatePerPoint;
        }

        // 2.6. Cộng thêm chỉ số từ Skill Tree (Flat trước, Percent sau - TRƯỚC khi nhân Pet)
        if (RPG.SkillTree.SkillTreeManager.Instance != null)
        {
            RPG.SkillTree.SkillTreeManager.Instance.ApplyAllBonuses(this);
        }

        // 3. Nhân phần trăm chỉ số từ Pet đang tích hoạt
        if (RPG.Pet.PetManager.Instance != null && RPG.Pet.PetManager.Instance.ActivePetData != null)
        {
            RPG.Pet.PetData activePet = RPG.Pet.PetManager.Instance.ActivePetData;
            HP = Mathf.RoundToInt(HP * (1f + activePet.HpPercent / 100f));
            MP = Mathf.RoundToInt(MP * (1f + activePet.MpPercent / 100f));
            ATK = Mathf.RoundToInt(ATK * (1f + activePet.AtkPercent / 100f));
            MATK = Mathf.RoundToInt(MATK * (1f + activePet.AtkPercent / 100f));
            DEF = Mathf.RoundToInt(DEF * (1f + activePet.DefPercent / 100f));
            MDEF = Mathf.RoundToInt(MDEF * (1f + activePet.MdefPercent / 100f));
            speed = speed * (1f + activePet.SpeedPercent / 100f);
            critRate = critRate * (1f + activePet.CritRatePercent / 100f);
            statusEffectVulnerability = activePet.StatusEffectVulnerabilityPercent / 100f;
        }
        else
        {
            statusEffectVulnerability = 0f;
        }

        // Cập nhật current health/mana khi max tăng
        if (previousMaxHp > 0)
        {
            int hpDelta = HP - previousMaxHp;
            if (hpDelta > 0) currentHealth += hpDelta;
        }
        if (previousMaxMp > 0)
        {
            int mpDelta = MP - previousMaxMp;
            if (mpDelta > 0) currentMana += mpDelta;
        }

        // Đảm bảo HP và MP hiện tại không vượt quá Max mới
        if (currentHealth > HP) currentHealth = HP;
        if (currentMana   > MP) currentMana   = MP;

        // Cập nhật max và GIỮ NGUYÊN giá trị hiện tại (không reset về full)
        if (healthBar != null)
        {
            healthBar.SetMaxHealth(HP);
            healthBar.SetHealth(currentHealth);   // ← FIX: giữ current HP
        }
        if (manaBar != null)
        {
            manaBar.SetMaxMana(MP);
            manaBar.SetMana(currentMana);         // ← FIX: giữ current MP
        }
    }

    void Start()
    {
        // Chỉ khởi tạo về Full nếu chưa có giá trị (new game, chưa load save)
        // GameSaveManager [order 100] sẽ load và gọi RefreshUI SAU đây
        if (currentHealth <= 0) currentHealth = HP;
        if (currentMana   <= 0) currentMana   = MP;

        if (healthBar != null)
        {
            healthBar.SetMaxHealth(HP);
            healthBar.SetHealth(currentHealth, true);
        }
        else Debug.LogWarning("[PlayerStats] HealthBar reference missing in the active scene.");

        if (manaBar != null)
        {
            manaBar.SetMaxMana(MP);
            manaBar.SetMana(currentMana, true);
        }
        else Debug.LogWarning("[PlayerStats] ManaBar reference missing in the active scene.");
    }

    void Update()
    {
        // Debug keys
        if (Input.GetKeyDown(KeyCode.J)) TakeDamage(1);
        if (Input.GetKeyDown(KeyCode.H)) Heal(1);
        if (Input.GetKeyDown(KeyCode.K)) DecreaseMana(10);
        if (Input.GetKeyDown(KeyCode.L)) IncreaseMana(20);
    }

    // ─── Mana ───────────────────────────────────────────────────
    public void DecreaseMana(int amount)
    {
        currentMana -= amount;
        manaBar.SetMana(currentMana);
    }

    public void IncreaseMana(int amount)
    {
        currentMana = Mathf.Min(currentMana + amount, MP);
        manaBar.SetMana(currentMana);
        Debug.Log($"Restored {amount} MP. Current: {currentMana}/{MP}");
    }

    // ─── Nhận sát thương ────────────────────────────────────────
    public void TakeDamage(int damage)
    {
        if (isDead) return;

        // Bản lập (Skill 3 Sword): chặn hoàn toàn dame vật lý
        if (IsShielded)
        {
            Debug.Log("[PlayerStats] Bản lập chặn dame!");
            return;
        }

        int finalDamage = Mathf.Max(damage - DEF, 1);
        currentHealth -= finalDamage;

        healthBar.SetHealth(currentHealth);
        Debug.Log($"Player bị đánh {finalDamage} máu | HP còn {currentHealth}/{HP}");

        if (currentHealth <= 0)
        {
            Die();
        }
        else
        {
            GetComponent<PlayerAudio>()?.PlayTakeDamage();
            if (anim != null) 
            {
                // Xoá hàng chờ của các animation tấn công để Hurt nhảy lên ưu tiên
                anim.ResetTrigger("IsAttackBase");
                anim.ResetTrigger("IsSkill1");
                anim.ResetTrigger("IsSkill2");
                anim.ResetTrigger("IsSkill3");
                anim.ResetTrigger("IsSkill4");

                anim.SetTrigger("IsHurt");
            }
        }
    }

    // ─── Hồi máu ────────────────────────────────────────────────
    public void Heal(int amount)
    {
        if (isDead) return;
        currentHealth = Mathf.Min(currentHealth + amount, HP);
        healthBar.SetHealth(currentHealth);
        Debug.Log($"Healed {amount} HP. Current: {currentHealth}/{HP}");
    }

    // ─── Chết ───────────────────────────────────────────────────
    void Die()
    {
        if (isDead) return;
        isDead = true;

        Debug.Log("Player chết");
        GetComponent<PlayerAudio>()?.PlayDeath();

        // FIX: Dừng toàn bộ vật lý ngay khi chết
        // Tránh bị hất ra xa do knockback từ đòn đánh cuối cùng
        Rigidbody2D rb = GetComponent<Rigidbody2D>();
        if (rb != null)
        {
            rb.linearVelocity = Vector2.zero;
            rb.angularVelocity = 0f;
        }

        // Khoá input & kích hoạt Animation Chết
        if (anim != null) 
        {
            anim.SetBool("IsMoving", false); // Ép ngắt trạng thái di chuyển ngay
            anim.SetBool("IsDead", true);
            
            // Xóa các Trigger tấn công/bị đánh cũ
            anim.ResetTrigger("IsHurt");
            anim.ResetTrigger("IsAttackBase");

            // Thử gửi thêm Trigger "Die" / "Death" phòng trường hợp Animator dùng Trigger
            foreach (var p in anim.parameters)
            {
                if (p.name == "Die") anim.SetTrigger("Die");
                if (p.name == "Death") anim.SetTrigger("Death");
            }

            // Fallback ép chuyển State "Die" hoặc "Death" nếu có state tên đó
            if (anim.HasState(0, Animator.StringToHash("Die"))) anim.Play("Die");
            else if (anim.HasState(0, Animator.StringToHash("Death"))) anim.Play("Death");
        }

        // Bắt đầu quá trình hồi sinh ngầm
        StartCoroutine(HandleDeathRoutine());
    }

    private IEnumerator HandleDeathRoutine()
    {
        // 1. Đợi 2 giây cho player xem animation gục ngã
        yield return new WaitForSeconds(2f);

        // 2. Mờ đen màn hình
        if (SceneFadeManager.Instance != null)
        {
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(1f, 1f)); // Thời gian mờ 1s
        }

        // 3. Phục hồi sinh lực (Revive Logic)
        isDead = false;
        if (anim != null) 
        {
            anim.SetBool("IsDead", false);
            // Ép về Idel/Idle tương thích với tên State trong Animator Controller
            if (anim.HasState(0, Animator.StringToHash("Idel"))) anim.Play("Idel");
            else if (anim.HasState(0, Animator.StringToHash("Idle"))) anim.Play("Idle");
        }

        currentHealth = HP;
        currentMana = MP;
        RefreshUI();

        // 4. Hồi sinh tại điểm Spawn an toàn của Scene hiện tại (Chết ở map nào hồi sinh ngay tại map đó)
        Vector3 spawnPos = Vector3.zero;

        // Ưu tiên 1: Tọa độ Respawn Position được cấu hình trong GameSaveManager của Map này
        if (GameSaveManager.Instance != null && GameSaveManager.Instance.respawnPosition != Vector2.zero)
        {
            spawnPos = new Vector3(GameSaveManager.Instance.respawnPosition.x, GameSaveManager.Instance.respawnPosition.y, transform.position.z);
        }
        // Ưu tiên 2: Điểm DefaultSpawnPoint của MapBoundaryManager
        else if (MapBoundaryManager.Current != null && MapBoundaryManager.Current.DefaultSpawnPoint != null)
        {
            spawnPos = MapBoundaryManager.Current.DefaultSpawnPoint.position;
        }
        // Ưu tiên 3: Tìm SceneSpawnPoint trong Scene
        else
        {
            SceneSpawnPoint spawn = FindFirstObjectByType<SceneSpawnPoint>();
            if (spawn != null)
            {
                spawnPos = spawn.transform.position;
            }
        }

        transform.position = spawnPos;
        Debug.Log($"[PlayerStats] Player đã hồi sinh tại Map '{UnityEngine.SceneManagement.SceneManager.GetActiveScene().name}' toạ độ: {spawnPos}!");

        // 5. Lưu lại dữ liệu game và cập nhật Camera Confiner
        if (GameSaveManager.Instance != null)
        {
            GameSaveManager.Instance.currentMapID = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            GameSaveManager.Instance.respawnMapID = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
            GameSaveManager.Instance.SaveGame();
            GameSaveManager.Instance.LoadGame(restorePosition: false);
        }

        MapBoundaryManager.Current?.ApplyBoundaryToCamera();

        yield return new WaitForSeconds(0.3f);

        // 6. Tắt màn đen, tiếp tục chơi
        if (SceneFadeManager.Instance != null)
        {
            yield return StartCoroutine(SceneFadeManager.Instance.FadeRoutine(0f, 1f));
        }
    }

    // ─── Refresh UI sau khi load save ───────────────────────────
    public void RefreshUI()
    {
        if (healthBar != null) healthBar.SetHealth(currentHealth, true);
        if (manaBar   != null) manaBar.SetMana(currentMana, true);
    }
}
