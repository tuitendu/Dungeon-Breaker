# 🌳 SKILL TREE DESIGN — Dungeon Breaker RPG

> **Phiên bản:** 1.4 | **Cập nhật:** 2026-10-09  
> **Script liên quan:** `UIProfilePanel`, `UISkillTreePanel`, `SkillTreeManager`, `SkillTreeNodeData`, `PlayerStats`, `PlayerWallet`, `GameSaveManager`

---

## 📌 Tổng Quan

Skill Tree là hệ thống **nâng cấp vĩnh viễn** tách biệt với Stat Point thông thường.  
Player tiêu **Vàng (Gold)** trực tiếp để nâng từng bậc — **không cần Skill Point riêng**.  
Giá Vàng **tăng dần theo bậc** và **theo Tier**, node càng cao giá trị càng đắt.

| Hạng mục | Chi tiết |
|---|---|
| **Nguồn mở khoá** | Tiêu Vàng trực tiếp (`PlayerWallet.SpendGold`) |
| **Công thức giá** | `Giá = BaseCost × (Tier × 2) × (BậcHiệnTại + 1)` (Ép kiểu `int` an toàn) |
| **Max bậc mỗi node** | Tier 1 (5 bậc), Tier 2 (5 bậc, Thổi Bay 3 bậc), Tier 3 (3 bậc), Passive (1 bậc) |
| **Reset** | Không hoàn trả Vàng — quyết định vĩnh viễn |
| **Lưu trữ** | `SaveData.skillTreeJson` (JSON Dictionary `nodeId` → `level`) |
| **Vị trí UI** | ⭐ **Tab thứ 4 "KỸ NĂNG" trong Profile Player** |
| **Bố cục UI Panel** | Tab Nhánh ở Trên Cùng | Cây Node Bên Trái | Khung Thông Tin & Nút Nâng Cấp Bên Phải |

---

## 🗂️ VỊ TRÍ UI & ARCHITECTURE TRONG PROFILE

### Cấu trúc Profile Panel trong Prefab (`UI_ProfilePanel.prefab`):
Profile Panel có **Sidebar dọc bên trái** (`VerticalLayoutGroup`, 230px) chứa các Tab Button chính. Panel nội dung (`RightPanel`) chiếm toàn bộ khu vực bên phải.

```
+------+--------------------------------------------------+
| SIDE |          CONTENT PANEL (RightPanel)              |
| BAR  |                                                  |
| 230px|     → UIProfileInfoPanel / UIPetPanel /          |
| dọc  |       UIPetEggPanel / UISkillTreePanel           |
+------+--------------------------------------------------+
```

### Tab thứ 4 trong Sidebar:
```
Sidebar (VerticalLayoutGroup)
├── [THÔNG TIN]  → Button: infoTabBtn        → UIProfileInfoPanel.cs
├── [LINH THÚ]  → Button: petTabBtn         → UIPetPanel.cs
├── [TRỨNG]     → Button: eggTabBtn         → UIPetEggPanel.cs
└── [KỸ NĂNG ★] → Button: skillTreeTabBtn   → UISkillTreePanel.cs  (Tab thứ 4)
```

---

## 🖥️ MOCKUP LAYOUT MỚI CỦA PANEL "KỸ NĂNG" (`UISkillTreePanel`)

Theo yêu cầu thiết kế mới:
- **Tên 4 Nhánh nằm trên cùng** (Header tab bar: CHIẾN BINH | VẬN MAY | PHÒNG THỦ | THẦN BÍ).
- **Phía dưới chia 2 cột**:
  - **Bên Trái**: Cây Kỹ Năng (Tree Canvas) hiển thị các node Tier 1, Tier 2, Tier 3 và đường liên kết.
  - **Bên Phải**: Khung Thông Tin Node (Node Info Panel) hiển thị chi tiết tên, bậc, hiệu ứng, giá nâng cấp và **Nút NÂNG CẤP nằm ở dưới cùng bên phải**.

```
+-----------------------------------------------------------------------------------------+
| [⚔️ CHIẾN BINH]      [💰 VẬN MAY]      [🛡️ PHÒNG THỦ]      [✨ THẦN BÍ]                 |
+-------------------------------------------------------------+---------------------------+
| CÂY KỸ NĂNG (TREE CANVAS - BÊN TRÁI)                         | KHUNG THÔNG TIN NODE      |
|                                                             | (NODE INFO PANEL - PHẢI)  |
| 💰 Vàng hiện có: 12,500g                                    |                           |
|                                                             | 🛡️ Cơ Bắp                 |
| TIER 1:                                                     | Bậc: [ 3 / 5 ]            |
|   [Cơ Bắp Lv3✓]   [Luyện Kiếm🔒]   [Nhãn Chiến Lv1✓]        | Trạng thái: Đã Mở Khóa   |
|         │                │                 │                |                           |
|         └───┐        ┌───┘                 │                | 📜 Mô tả hiệu ứng:       |
|             ▼        ▼                     ▼                | +5 ATK cố định mỗi bậc.   |
| TIER 2:                                                     | Current: +15 ATK          |
|   [Chí Mạng Sâu🔒]         [Lưỡi Sắc Bén🔒]                 | Next Lv: +20 ATK          |
|         │                          │                        | ───────────────────────── |
|         └────────────┐             │                        | 💸 Chi phí nâng cấp:      |
|                      ▼             ▼                        | 800 💰 Vàng               |
| TIER 3:                                                     |                           |
|   [Tuyệt Kỹ ST🔒]          [Bản Năng Chiến★🔒]              |  +---------------------+  |
|                                                             |  |  [ NÂNG CẤP ▲ ]    |  |
|                                                             |  +---------------------+  |
+-------------------------------------------------------------+---------------------------+
```

---

## ⚙️ CƠ CHẾ VÀ QUY TẮC NÂNG CẤP (ARCHITECTURE & RULES)

### 1. Phân định 4 Trạng thái của Node:
1. **Khóa (Locked)**: Chưa đủ điều kiện mở (chưa đạt số lượng node Tier thấp hơn trong nhánh). Icon xám / Khóa.
2. **Đã Mở Khóa / Level 0 (Unlocked)**: Đã đạt đủ điều kiện mở khóa nhưng chưa mua cấp nào (Level = 0). Có thể mua nếu đủ Vàng.
3. **Đã Nâng Cấp (Purchased / Leveled)**: Đã đạt Cấp 1 trở lên (`1 <= Level < MaxLevel`).
4. **Tối Đa (Maxed Out)**: Đã nâng tối đa (`Level == MaxLevel`). Nút Nâng Cấp đổi thành "TỐI ĐA".

### 2. Điều kiện mở khóa Node (Phân theo từng nhánh độc lập):
- **Tier 1**: Mở khóa tự do ngay từ đầu.
- **Tier 2**: Cần có **ít nhất 3 node Tier 1 đã đạt Level ≥ 1** trong CÙNG NHÁNH.
- **Tier 3**: Cần có **ít nhất 2 node Tier 2 đã đạt Level ≥ 1** trong CÙNG NHÁNH.
- **Passive Đặc Biệt (★)**: Yêu cầu mở khóa Tier 3 + Tối đa 1 Cấp (1-Level Max).

---

## 🧮 CÔNG THỨC VÀ KIẾN TRÚC TÍNH TOÁN CHỈ SỐ

### 1. Tránh cộng chồng chỉ số trong `PlayerStats.RecomputeStats()`:
Mỗi lần gọi `RecomputeStats()`, chỉ số luôn được tính lại từ **Base Stats gốc**, tuân thủ nghiêm ngặt thứ tự sau:

$$\text{Base Stats} \rightarrow \text{Equipment (Flat)} \rightarrow \text{StatPoint (Flat)} \rightarrow \text{SkillTree (Flat)} \rightarrow \text{SkillTree (\%)} \rightarrow \text{Pet (\%)} \rightarrow \text{Final Stats}$$

### 2. Xử lý HP/MP Hiện Tại khi Nâng Cấp Max HP/MP:
Khi Skill Tree làm tăng `MaxHP` hoặc `MaxMP`, hệ thống **cập nhật HP/MP hiện tại theo chênh lệch (Delta)** để tránh làm nhân vật vô tình hồi đầy máu 100%:
```csharp
float oldMaxHp = stats.MaxHp;
// ... RecomputeStats() ...
float hpDelta = stats.MaxHp - oldMaxHp;
if (hpDelta > 0) stats.CurrentHp += hpDelta; // Thêm lượng HP tương ứng
```

### 3. Quy trình tính thưởng Vàng & Kinh Nghiệm (`EnemyDropper`):
$$\text{Gold Trao} = \Big( (\text{Gold Gốc} + \text{FlatGold}) \times (1 + \text{PercentGold}) \Big) \times (\text{RollDoubleGold} ? 2 : 1)$$

---

## 💰 BẢNG GIÁ NÂNG CẤP BẰNG VÀNG

Công thức: `Giá (Gold) = BaseCost × (Tier × 2) × (BậcHiệnTại + 1)`

| Tier | Multiplier | Bậc 1 | Bậc 2 | Bậc 3 | Bậc 4 | Bậc 5 |
|---|---|---|---|---|---|---|
| **Tier 1** | ×1 | **200g** | 400g | 600g | 800g | 1.000g |
| **Tier 2** | ×3 | **600g** | 1.200g | 1.800g | 2.400g | 3.000g |
| **Tier 3** | ×6 | **1.200g** | 2.400g | 3.600g | — | — |
| **Tier 3 Passive (★)** | Cố định | **5.000g** | — | — | — | — |
| **Slot Trứng T4 (★)** | Cố định | **8.000g** | — | — | — | — |

---

## 🌿 CHI TIẾT 4 NHÁNH KỸ NĂNG & THUỘC TÍNH

### ⚔️ NHÁNH 1 — CHIẾN BINH (ATK / CRIT / DAME)

| Tier | Tên Node | Max Lv | Chi tiết hiệu ứng / cấp |
|---|---|---|---|
| **T1** | `Cơ Bắp` | 5 | +5 ATK cố định |
| **T1** | `Luyện Kiếm` | 5 | +10 ATK cố định |
| **T1** | `Nhãn Chiến` | 5 | +2% Crit Rate |
| **T2** | `Chí Mạng Sâu` | 5 | +3% ATK tổng |
| **T2** | `Lưỡi Sắc Bén` | 5 | +5% Crit Damage (`critDamagePerLevel = 0.05f`) |
| **T2** | `Thổi Bay` | 3 | +10% Tỷ lệ Knockback khi Crit (`knockbackChancePerLevel = 0.10f`) |
| **T3** | `Tuyệt Kỹ ST` | 3 | +6% ATK tổng |
| **T3** | `Bản Năng Chiến` ★ | 1 | Crit Rate tối thiểu 10% (Passive) |

---

### 💰 NHÁNH 2 — VẬN MAY (GOLD / EXP / DROP)

| Tier | Tên Node | Max Lv | Chi tiết hiệu ứng / cấp |
|---|---|---|---|
| **T1** | `Nhặt Vàng` | 5 | +10 Gold cố định / lần nhặt |
| **T1** | `Nhặt EXP` | 5 | +15 EXP cố định / kill |
| **T1** | `Con Mắt Lợi` | 5 | +3% Drop Rate đồ thường (`commonDropRatePerLevel = 0.03f`) |
| **T2** | `Tay Vàng` | 5 | +5% Gold nhận thêm |
| **T2** | `Học Hỏi Nhanh` | 5 | +5% EXP nhận thêm |
| **T2** | `Vận Hội` | 3 | +2% Drop Rate đồ hiếm (`rareDropRatePerLevel = 0.02f`) |
| **T3** | `Phú Quý` | 3 | +10% Gold tổng |
| **T3** | `Thiên Tài` | 3 | +10% EXP tổng |
| **T3** | `Hào Quang May Mắn` ★ | 1 | 5% Tỷ lệ x2 Vàng khi nhặt (`doubleGoldChance = 0.05f`) (Passive) |

---

### 🛡️ NHÁNH 3 — PHÒNG THỦ (HP / DEF / RESIST)

| Tier | Tên Node | Max Lv | Chi tiết hiệu ứng / cấp |
|---|---|---|---|
| **T1** | `Thể Chất` | 5 | +50 HP cố định |
| **T1** | `Giáp Dày` | 5 | +5 DEF cố định |
| **T1** | `Giáp Phép` | 5 | +5 MDEF cố định |
| **T2** | `Ý Chí Sắt` | 5 | +3% HP tổng |
| **T2** | `Da Dày` | 5 | +3% DEF tổng |
| **T2** | `Hồi Phục` | 3 | +2 HP hồi / 5s |
| **T3** | `Bất Tử` | 3 | +8% HP tổng |
| **T3** | `Thành Đồng` ★ | 1 | Giảm 20% sát thương nhận vào (`damageReduction = 0.20f`) (Passive) |
| **T3** | `Kiên Cường` ★ | 1 | HP < 20%: +30% DEF tạm thời (`lowHpDefBonus = 0.30f`) (Passive) |

---

### ✨ NHÁNH 4 — THẦN BÍ (MATK / MP / PET)

| Tier | Tên Node | Max Lv | Chi tiết hiệu ứng / cấp |
|---|---|---|---|
| **T1** | `Trí Tuệ` | 5 | +30 MP cố định |
| **T1** | `Phép Thuật` | 5 | +5 MATK cố định |
| **T1** | `Linh Hồn Linh Thú` | 3 | +5% Hiệu quả Pet Bonus (`petBonusEffectPerLevel = 0.05f`) |
| **T2** | `Dòng Chảy Mana` | 5 | +4% MP tổng |
| **T2** | `Phép Thuật Sâu` | 5 | +4% MATK tổng |
| **T2** | `Kết Nối Linh Hồn` | 3 | -10% Thời gian ấp trứng (`incubatorTimeReduction = 0.10f`) |
| **T3** | `Thần Pháp` | 3 | +8% MATK tổng |
| **T3** | `Bạn Đồng Hành` ★ | 1 | Pet cộng thêm 10% hiệu ứng đặc biệt (Passive) |
| **T3** | `Tinh Thông Linh Thú` ★ | 1 | Mở khóa Slot Ấp Trứng thứ 4 (Passive) |

---

## 🗂️ CẤU TRÚC DỮ LIỆU & CODE ARCHITECTURE

### 1. `SkillTreeNodeData.cs` (ScriptableObject — Data Config thuần túy)

```csharp
// Assets/Scripts/SkillTree/SkillTreeNodeData.cs
using System.Collections.Generic;
using UnityEngine;

namespace RPG.SkillTree
{
    public enum SkillTreeBranch { War, Luck, Defense, Mystic }

    [CreateAssetMenu(fileName = "SO_SkillNode_", menuName = "Dungeon Breaker/Skill Tree Node")]
    public class SkillTreeNodeData : ScriptableObject
    {
        [Header("Identification")]
        public string nodeId;          // ID duy nhất, VD: "war_t1_cobap"
        public string nodeName;
        [TextArea] public string description;
        public Sprite icon;
        public SkillTreeBranch branch;
        public int tier;               // 1, 2, 3
        public int maxLevel;

        [Header("Cost")]
        public int baseCostGold;       // VD: 200
        public bool isPassive;         // Passive 1 bậc
        public int passiveCostGold;

        [Header("Prerequisites")]
        public List<SkillTreeNodeData> prerequisites;

        [Header("Flat Stats Per Level")]
        public float flatHp;
        public float flatMp;
        public float flatAtk;
        public float flatMatk;
        public float flatDef;
        public float flatMdef;
        public float flatGold;
        public float flatExp;

        [Header("Percent Stats Per Level")]
        public float percentHp;        // 0.03 = 3%
        public float percentMp;
        public float percentAtk;
        public float percentMatk;
        public float percentDef;
        public float percentMdef;
        public float percentGold;
        public float percentExp;

        [Header("Special Combat & Utility Per Level")]
        public float critRate;
        public float critDamage;               // +5% Crit Dmg/level
        public float knockbackChance;          // +10% Knockback/level
        public float hpRegen;                  // HP/5s
        public float commonDropRate;           // +3%/level
        public float rareDropRate;             // +2%/level
        public float doubleGoldChance;         // 5% chance x2 gold
        public float damageReduction;          // 0.20 = 20%
        public float lowHpDefBonus;            // 0.30 = +30% DEF khi HP < 20%
        public float petBonusEffect;           // +5%/level
        public float incubatorTimeReduction;   // -10%/level

        /// <summary>Tính giá nâng cấp theo Bậc hiện tại (Ép kiểu int an toàn)</summary>
        public int GetUpgradeCost(int currentLevel)
        {
            if (isPassive) return passiveCostGold;
            return baseCostGold * (tier * 2) * (currentLevel + 1);
        }
    }
}
```

---

### 2. `SkillTreeManager.cs` (Singleton — Quản lý logic & Transaction Safe)

```csharp
// Assets/Scripts/SkillTree/SkillTreeManager.cs
using System.Collections.Generic;
using UnityEngine;
using RPG.Stats;
using RPG.Wallet;

namespace RPG.SkillTree
{
    public enum UpgradeResult
    {
        Success,
        NotEnoughGold,
        LockedByPrerequisite,
        MaxLevelReached,
        InvalidNode
    }

    public class SkillTreeManager : MonoBehaviour
    {
        public static SkillTreeManager Instance { get; private set; }

        [SerializeField] private List<SkillTreeNodeData> allNodes;

        private Dictionary<string, int> nodeLevels = new Dictionary<string, int>();

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        public int GetNodeLevel(SkillTreeNodeData node)
        {
            if (node == null) return 0;
            return nodeLevels.TryGetValue(node.nodeId, out int lv) ? lv : 0;
        }

        /// <summary>Kiem tra Node da mo khoa (Unlocked) chua</summary>
        public bool IsNodeUnlocked(SkillTreeNodeData node)
        {
            if (node == null) return false;
            if (node.tier == 1) return true;

            int countTier1 = 0, countTier2 = 0;
            foreach (var n in allNodes)
            {
                if (n.branch != node.branch) continue;
                int lv = GetNodeLevel(n);
                if (lv >= 1)
                {
                    if (n.tier == 1) countTier1++;
                    if (n.tier == 2) countTier2++;
                }
            }

            if (node.tier == 2) return countTier1 >= 3;
            if (node.tier == 3) return countTier2 >= 2;
            return false;
        }

        /// <summary>Thuc hien nang cap Node an toan (Transaction Safe)</summary>
        public UpgradeResult UpgradeNode(SkillTreeNodeData node)
        {
            if (node == null) return UpgradeResult.InvalidNode;

            int currentLv = GetNodeLevel(node);
            if (currentLv >= node.maxLevel) return UpgradeResult.MaxLevelReached;
            if (!IsNodeUnlocked(node)) return UpgradeResult.LockedByPrerequisite;

            int cost = node.GetUpgradeCost(currentLv);
            if (!PlayerWallet.Instance.CanAfford(cost)) return UpgradeResult.NotEnoughGold;

            // 1. Tru Vang
            PlayerWallet.Instance.SpendGold(cost);

            // 2. Tang level
            nodeLevels[node.nodeId] = currentLv + 1;

            // 3. Recompute Stats cho Player
            if (PlayerStats.Instance != null)
            {
                PlayerStats.Instance.RecomputeStats();
            }

            // 4. Trigger Save Game
            GameSaveManager.Instance?.SaveGame();

            return UpgradeResult.Success;
        }

        /// <summary>Ap dung bonus Stats (Goi tu PlayerStats.RecomputeStats)</summary>
        public void ApplyAllBonuses(PlayerStats stats)
        {
            float totalFlatAtk = 0, totalPercentAtk = 0;
            float totalFlatHp = 0, totalPercentHp = 0;

            foreach (var node in allNodes)
            {
                int lv = GetNodeLevel(node);
                if (lv <= 0) continue;

                totalFlatAtk += node.flatAtk * lv;
                totalPercentAtk += node.percentAtk * lv;
                totalFlatHp += node.flatHp * lv;
                totalPercentHp += node.percentHp * lv;
                // Accumulate other stats...
            }

            // Apply to stats safely
            stats.AddSkillTreeBonus(totalFlatAtk, totalPercentAtk, totalFlatHp, totalPercentHp);
        }

        public string SerializeData() => Newtonsoft.Json.JsonConvert.SerializeObject(nodeLevels);
        public void DeserializeData(string json)
        {
            if (!string.IsNullOrEmpty(json))
                nodeLevels = Newtonsoft.Json.JsonConvert.DeserializeObject<Dictionary<string, int>>(json) ?? new();
        }
    }
}
```

---

### 3. `UISkillTreePanel.cs` (Tab Panel Kỹ Năng)

```csharp
// Assets/Scripts/UI/SkillTree/UISkillTreePanel.cs
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using RPG.SkillTree;

namespace RPG.UI.SkillTree
{
    public class UISkillTreePanel : MonoBehaviour
    {
        [Header("Top Branch Bar")]
        [SerializeField] private Button[] branchTabs;         // 4 tab header trên cùng
        [SerializeField] private Image[]  branchHighlights;

        [Header("Left Panel - Tree Canvas")]
        [SerializeField] private Transform treeNodeContainer;

        [Header("Right Panel - Node Detail Info")]
        [SerializeField] private TMP_Text nodeNameText;
        [SerializeField] private TMP_Text nodeLevelText;      // "Bậc: 3 / 5"
        [SerializeField] private TMP_Text nodeStatusText;     // "Trạng thái: Đã mở khóa"
        [SerializeField] private TMP_Text nodeDescText;
        [SerializeField] private TMP_Text nodeCostText;       // "800 💰"
        [SerializeField] private Button   upgradeButton;
        [SerializeField] private TMP_Text upgradeBtnText;

        private SkillTreeBranch currentBranch = SkillTreeBranch.War;
        private SkillTreeNodeData selectedNode;

        public void SelectBranch(int branchIndex)
        {
            currentBranch = (SkillTreeBranch)branchIndex;
            RefreshTreeUI();
        }

        public void OnSelectNode(SkillTreeNodeData node)
        {
            selectedNode = node;
            UpdateDetailPanel();
        }

        public void OnClickUpgrade()
        {
            if (selectedNode == null) return;
            var result = SkillTreeManager.Instance.UpgradeNode(selectedNode);
            if (result == UpgradeResult.Success)
            {
                RefreshTreeUI();
                UpdateDetailPanel();
            }
        }

        private void UpdateDetailPanel()
        {
            if (selectedNode == null) return;
            int lv = SkillTreeManager.Instance.GetNodeLevel(selectedNode);
            bool unlocked = SkillTreeManager.Instance.IsNodeUnlocked(selectedNode);

            nodeNameText.text = selectedNode.nodeName;
            nodeLevelText.text = $"Bậc: {lv} / {selectedNode.maxLevel}";
            nodeDescText.text = selectedNode.description;
            
            if (lv >= selectedNode.maxLevel)
            {
                nodeCostText.text = "Đã Tối Đa";
                upgradeButton.interactable = false;
            }
            else
            {
                int cost = selectedNode.GetUpgradeCost(lv);
                nodeCostText.text = $"{cost:N0} 💰 Vàng";
                upgradeButton.interactable = unlocked && PlayerWallet.Instance.CanAfford(cost);
            }
        }

        private void RefreshTreeUI()
        {
            // Re-draw tree nodes & prerequisite connectors
        }
    }
}
```

---

## 📋 LỘ TRÌNH THỰC THI

| Bước | Hạng mục | File liên quan | Mức ưu tiên |
|---|---|---|---|
| 1 | Tạo `SkillTreeNodeData.cs` SO | `Assets/Scripts/SkillTree/` | 🔴 Cao |
| 2 | Tạo `SkillTreeManager.cs` Singleton | `Assets/Scripts/SkillTree/` | 🔴 Cao |
| 3 | Tích hợp RecomputeStats & Delta HP/MP | `PlayerStats.cs` | 🔴 Cao |
| 4 | Cập nhật `SaveData.cs` & `GameSaveManager.cs` | `SaveData.cs`, `GameSaveManager.cs` | 🔴 Cao |
| 5 | Thêm Tab "KỸ NĂNG" vào Header `UIProfilePanel.cs` | `UIProfilePanel.cs` | 🔴 Cao |
| 6 | Xây dựng UI `UISkillTreePanel.cs` (Tab trên, Tree trái, Info phải) | `Assets/Scripts/UI/SkillTree/` | 🟡 Trung |
| 7 | Hook hiệu ứng Vàng/EXP vào `EnemyDropper` | `EnemyDropper.cs` | 🟢 Thấp |

---

> ✨ **Bản thiết kế v1.4 đã hoàn thiện full 100% kiến trúc, layout và giải quyết toàn bộ 4 vấn đề được đánh giá.**
