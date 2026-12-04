using System;
using UnityEngine;

public class StatPointManager : MonoBehaviour
{
    public enum StatType
    {
        HP,
        MP,
        ATK,
        MATK,
        DEF,
        MDEF,
        Speed,
        CritRate
    }

    public static StatPointManager Instance { get; private set; }

    [Header("Configuration")]
    [SerializeField] private int pointsPerLevel = 3;

    [Header("Stat Multipliers Per Point")]
    [SerializeField] private int hpPerPoint = 15;
    [SerializeField] private int mpPerPoint = 10;
    [SerializeField] private int atkPerPoint = 3;
    [SerializeField] private int matkPerPoint = 3;
    [SerializeField] private int defPerPoint = 2;
    [SerializeField] private int mdefPerPoint = 2;
    [SerializeField] private float speedPerPoint = 0.1f;
    [SerializeField] private float critRatePerPoint = 0.01f;

    // Permanent allocated points
    private int availablePoints;
    private int allocatedHp;
    private int allocatedMp;
    private int allocatedAtk;
    private int allocatedMatk;
    private int allocatedDef;
    private int allocatedMdef;
    private int allocatedSpeed;
    private int allocatedCritRate;

    // Temporary draft allocation (for UI preview before confirmation)
    private int draftAvailablePoints;
    private int draftHp;
    private int draftMp;
    private int draftAtk;
    private int draftMatk;
    private int draftDef;
    private int draftMdef;
    private int draftSpeed;
    private int draftCritRate;

    public event Action OnPointsChanged;

    public int PointsPerLevel => pointsPerLevel;
    public int AvailablePoints => availablePoints;
    public int DraftAvailablePoints => draftAvailablePoints;

    public int AllocatedHp => allocatedHp;
    public int AllocatedMp => allocatedMp;
    public int AllocatedAtk => allocatedAtk;
    public int AllocatedMatk => allocatedMatk;
    public int AllocatedDef => allocatedDef;
    public int AllocatedMdef => allocatedMdef;
    public int AllocatedSpeed => allocatedSpeed;
    public int AllocatedCritRate => allocatedCritRate;

    public int DraftHp => draftHp;
    public int DraftMp => draftMp;
    public int DraftAtk => draftAtk;
    public int DraftMatk => draftMatk;
    public int DraftDef => draftDef;
    public int DraftMdef => draftMdef;
    public int DraftSpeed => draftSpeed;
    public int DraftCritRate => draftCritRate;

    public bool HasDraftChanges =>
        draftHp != allocatedHp ||
        draftMp != allocatedMp ||
        draftAtk != allocatedAtk ||
        draftMatk != allocatedMatk ||
        draftDef != allocatedDef ||
        draftMdef != allocatedMdef ||
        draftSpeed != allocatedSpeed ||
        draftCritRate != allocatedCritRate;

    public int TotalAllocatedPoints =>
        allocatedHp + allocatedMp + allocatedAtk + allocatedMatk +
        allocatedDef + allocatedMdef + allocatedSpeed + allocatedCritRate;

    public int HpPerPoint => hpPerPoint;
    public int MpPerPoint => mpPerPoint;
    public int AtkPerPoint => atkPerPoint;
    public int MatkPerPoint => matkPerPoint;
    public int DefPerPoint => defPerPoint;
    public int MdefPerPoint => mdefPerPoint;
    public float SpeedPerPoint => speedPerPoint;
    public float CritRatePerPoint => critRatePerPoint;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
    }

    private void Start()
    {
        LoadStatPoints();
    }

    public void AddPoints(int amount)
    {
        if (amount <= 0) return;

        availablePoints += amount;
        ResetDraft();
        SaveStatPoints();
        OnPointsChanged?.Invoke();
    }

    public void ResetDraft()
    {
        draftAvailablePoints = availablePoints;
        draftHp = allocatedHp;
        draftMp = allocatedMp;
        draftAtk = allocatedAtk;
        draftMatk = allocatedMatk;
        draftDef = allocatedDef;
        draftMdef = allocatedMdef;
        draftSpeed = allocatedSpeed;
        draftCritRate = allocatedCritRate;
        OnPointsChanged?.Invoke();
    }

    /// <summary>
    /// Đặt lại toàn bộ điểm chỉ số đã phân bổ (hoàn trả toàn bộ về availablePoints để cộng lại từ đầu).
    /// </summary>
    public void ResetAllAllocatedPoints()
    {
        int total = TotalAllocatedPoints;
        if (total > 0)
        {
            availablePoints += total;
            allocatedHp = 0;
            allocatedMp = 0;
            allocatedAtk = 0;
            allocatedMatk = 0;
            allocatedDef = 0;
            allocatedMdef = 0;
            allocatedSpeed = 0;
            allocatedCritRate = 0;

            ResetDraft();

            PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerStats.RecomputeStats();
            }

            SaveStatPoints();
            OnPointsChanged?.Invoke();
            Debug.Log($"[StatPointManager] Đã đặt lại toàn bộ điểm chỉ số thành công! Hoàn trả {total} điểm. Điểm khả dụng hiện tại: {availablePoints}");
        }
        else
        {
            ResetDraft();
        }
    }

    public bool AllocateDraftPoint(StatType statType)
    {
        if (draftAvailablePoints <= 0) return false;

        switch (statType)
        {
            case StatType.HP: draftHp++; break;
            case StatType.MP: draftMp++; break;
            case StatType.ATK: draftAtk++; break;
            case StatType.MATK: draftMatk++; break;
            case StatType.DEF: draftDef++; break;
            case StatType.MDEF: draftMdef++; break;
            case StatType.Speed: draftSpeed++; break;
            case StatType.CritRate: draftCritRate++; break;
            default: return false;
        }

        draftAvailablePoints--;
        OnPointsChanged?.Invoke();
        return true;
    }

    public void ConfirmAllocation()
    {
        availablePoints = draftAvailablePoints;
        allocatedHp = draftHp;
        allocatedMp = draftMp;
        allocatedAtk = draftAtk;
        allocatedMatk = draftMatk;
        allocatedDef = draftDef;
        allocatedMdef = draftMdef;
        allocatedSpeed = draftSpeed;
        allocatedCritRate = draftCritRate;

        PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();
        if (playerStats != null)
        {
            playerStats.RecomputeStats();
        }

        SaveStatPoints();
        OnPointsChanged?.Invoke();
    }

    public void SaveStatPoints()
    {
        PlayerPrefs.SetInt("Stat_AvailablePoints", availablePoints);
        PlayerPrefs.SetInt("Stat_AllocatedHp", allocatedHp);
        PlayerPrefs.SetInt("Stat_AllocatedMp", allocatedMp);
        PlayerPrefs.SetInt("Stat_AllocatedAtk", allocatedAtk);
        PlayerPrefs.SetInt("Stat_AllocatedMatk", allocatedMatk);
        PlayerPrefs.SetInt("Stat_AllocatedDef", allocatedDef);
        PlayerPrefs.SetInt("Stat_AllocatedMdef", allocatedMdef);
        PlayerPrefs.SetInt("Stat_AllocatedSpeed", allocatedSpeed);
        PlayerPrefs.SetInt("Stat_AllocatedCritRate", allocatedCritRate);
        PlayerPrefs.Save();
    }

    public void LoadStatPoints()
    {
        if (PlayerPrefs.HasKey("Stat_AvailablePoints"))
        {
            availablePoints = PlayerPrefs.GetInt("Stat_AvailablePoints", 0);
            allocatedHp = PlayerPrefs.GetInt("Stat_AllocatedHp", 0);
            allocatedMp = PlayerPrefs.GetInt("Stat_AllocatedMp", 0);
            allocatedAtk = PlayerPrefs.GetInt("Stat_AllocatedAtk", 0);
            allocatedMatk = PlayerPrefs.GetInt("Stat_AllocatedMatk", 0);
            allocatedDef = PlayerPrefs.GetInt("Stat_AllocatedDef", 0);
            allocatedMdef = PlayerPrefs.GetInt("Stat_AllocatedMdef", 0);
            allocatedSpeed = PlayerPrefs.GetInt("Stat_AllocatedSpeed", 0);
            allocatedCritRate = PlayerPrefs.GetInt("Stat_AllocatedCritRate", 0);
            ResetDraft();

            PlayerStats playerStats = FindFirstObjectByType<PlayerStats>();
            if (playerStats != null)
            {
                playerStats.RecomputeStats();
            }
        }
    }

    public void SetSaveData(int points, int hp, int mp, int atk, int matk, int def, int mdef, int speed, int critRate)
    {
        availablePoints = points;
        allocatedHp = hp;
        allocatedMp = mp;
        allocatedAtk = atk;
        allocatedMatk = matk;
        allocatedDef = def;
        allocatedMdef = mdef;
        allocatedSpeed = speed;
        allocatedCritRate = critRate;

        ResetDraft();
        SaveStatPoints();
    }
}
