using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    /// <summary>
    /// Tab LINH THÚ — Khởi tạo, hiển thị danh sách Linh Thú, chỉ số tăng thêm và nút Đồng Hành.
    /// </summary>
    public class UIPetPanel : MonoBehaviour
    {
        /* ─── Left: Pet Card ─────────────────────────────────────────── */
        [Header("Pet Card (Left)")]
        [SerializeField] Image    petThumb;           // thumbnail nhỏ góc trên
        [SerializeField] TMP_Text petNameText;
        [SerializeField] TMP_Text petLevelText;
        [SerializeField] TMP_Text petRarityText;
        [SerializeField] Image    petLargeImage;      // ảnh lớn
        [SerializeField] TMP_Text petDescText;
        [SerializeField] TMP_Text skillNameText;
        [SerializeField] TMP_Text skillDescText;
        [SerializeField] GameObject skillActiveTag;   // "Đang hoạt động" badge

        /* ─── Middle: Bonus + Đồng Hành ─────────────────────────────── */
        [Header("Bonus + Dong Hanh (Middle)")]
        [SerializeField] Transform       bonusContent;   // parent của UIPetBonusRow
        [SerializeField] UIPetBonusRow   bonusRowPrefab;
        [SerializeField] Image           dongHanhPetIcon;
        [SerializeField] TMP_Text        dongHanhStatusText;
        [SerializeField] Button          doiLinhThuButton;

        /* ─── Right: Pet List ────────────────────────────────────────── */
        [Header("Pet List (Right)")]
        [SerializeField] Transform  petListContent;  // parent của UIPetSlot
        [SerializeField] UIPetSlot  petSlotPrefab;
        [SerializeField] TMP_Text   petCountText;    // "3/5"

        readonly List<UIPetBonusRow> _bonusPool = new();
        RPG.Pet.PetData              _selected;

        void Awake() => doiLinhThuButton?.onClick.AddListener(OnDoiLinhThu);

        void OnEnable()
        {
            if (RPG.Pet.PetManager.Instance != null)
                RPG.Pet.PetManager.Instance.OnPetChanged += RefreshView;
            RefreshView();
        }
        void OnDisable()
        {
            if (RPG.Pet.PetManager.Instance != null)
                RPG.Pet.PetManager.Instance.OnPetChanged -= RefreshView;
        }

        public void RefreshView()
        {
            RefreshPetList();
            if (_selected == null && RPG.Pet.PetManager.Instance != null)
            {
                var list = RPG.Pet.PetManager.Instance.AvailablePetDatas;
                if (list.Count > 0) _selected = list[0];
            }
            RefreshPetCard();
            RefreshBonusList();
            RefreshDongHanh();
        }

        /* ─── Right: Pet List ─────────────────────────────────────────  */
        void RefreshPetList()
        {
            if (petListContent == null || petSlotPrefab == null) return;
            foreach (Transform c in petListContent) Destroy(c.gameObject);

            var pm = RPG.Pet.PetManager.Instance;
            if (pm == null) return;

            var all = pm.AvailablePetDatas;
            int owned = 0;
            foreach (var pet in all)
            {
                if (pet == null) continue;
                bool isOwned  = pm.IsPetOwned(pet.PetType);
                bool isActive = pm.ActivePetData?.PetType == pet.PetType;
                if (isOwned) owned++;

                var slot = Instantiate(petSlotPrefab, petListContent);
                slot.BindPetData(pet, isOwned, isActive, OnPetSelected);
            }
            if (petCountText != null) petCountText.text = $"{owned}/{all.Count}";
        }

        void OnPetSelected(RPG.Pet.PetData pet) { _selected = pet; RefreshPetCard(); RefreshBonusList(); RefreshDongHanh(); }

        /* ─── Left: Pet Card ───────────────────────────────────────────  */
        void RefreshPetCard()
        {
            if (_selected == null) return;
            if (petThumb     != null && _selected.Icon != null) petThumb.sprite     = _selected.Icon;
            if (petLargeImage!= null && _selected.Icon != null) petLargeImage.sprite= _selected.Icon;
            if (petNameText  != null) petNameText.text  = _selected.PetName;
            if (petLevelText != null) petLevelText.text = "Cấp 1";
            if (petRarityText!= null) petRarityText.text= GetRarity(_selected);
            if (petDescText  != null) petDescText.text  = _selected.Description;
            if (skillNameText!= null) skillNameText.text = $"Kỹ năng {_selected.PetName}";
            if (skillDescText!= null) skillDescText.text = "Tăng chỉ số cho chủ nhân khi đồng hành.";
            bool isActive = RPG.Pet.PetManager.Instance?.ActivePetData?.PetType == _selected.PetType;
            skillActiveTag?.SetActive(isActive);
        }

        string GetRarity(RPG.Pet.PetData p)
        {
            float t = Mathf.Abs(p.HpPercent) + Mathf.Abs(p.AtkPercent) + Mathf.Abs(p.DefPercent)
                    + Mathf.Abs(p.MdefPercent) + Mathf.Abs(p.SpeedPercent) + Mathf.Abs(p.CritRatePercent);
            if (t >= 80) return "Huyền Thoại";
            if (t >= 50) return "Hiếm";
            if (t >= 25) return "Sử Thi";
            return "Thường";
        }

        /* ─── Middle: Chỉ Số Tăng Thêm ────────────────────────────────  */
        void RefreshBonusList()
        {
            if (bonusContent == null || bonusRowPrefab == null) return;

            var pet = _selected;
            var entries = new List<(string lbl, string val, Color color)>();

            if (pet != null)
            {
                TryAddStat(entries, "Máu Tối Đa (HP)", pet.HpPercent);
                TryAddStat(entries, "Năng Lượng (MP)", pet.MpPercent);
                TryAddStat(entries, "Tấn Công (ATK)", pet.AtkPercent);
                TryAddStat(entries, "Giáp Vật Lý (DEF)", pet.DefPercent);
                TryAddStat(entries, "Giáp Phép (MDEF)", pet.MdefPercent);
                TryAddStat(entries, "Tốc Độ", pet.SpeedPercent);
                TryAddStat(entries, "Tỉ Lệ Bạo Kích", pet.CritRatePercent);
                TryAddStat(entries, "Nhận Debuff", pet.StatusEffectVulnerabilityPercent, isDebuffReverse: true);
            }

            while (_bonusPool.Count < entries.Count)
                _bonusPool.Add(Instantiate(bonusRowPrefab, bonusContent));

            for (int i = 0; i < _bonusPool.Count; i++)
            {
                _bonusPool[i].gameObject.SetActive(i < entries.Count);
                if (i < entries.Count)
                    _bonusPool[i].Bind(entries[i].lbl, entries[i].val, entries[i].color);
            }
        }

        void TryAddStat(List<(string lbl, string val, Color color)> list, string lbl, float pct, bool isDebuffReverse = false)
        {
            if (Mathf.Approximately(pct, 0f)) return;

            // Nếu isDebuffReverse: pct > 0 là bất lợi (Đỏ), pct < 0 là có lợi (Xanh)
            // Ngược lại (chỉ số thông thường): pct > 0 là có lợi (Xanh), pct < 0 là bất lợi (Đỏ)
            bool isGood = !isDebuffReverse ? (pct > 0f) : (pct < 0f);

            Color c = isGood ? new Color(0.3f, 0.9f, 0.5f, 1f) : new Color(0.95f, 0.35f, 0.35f, 1f);
            string valStr = pct > 0f ? $"+{pct:F0}%" : $"{pct:F0}%";
            list.Add((lbl, valStr, c));
        }

        /* ─── Middle: Đồng Hành ─────────────────────────────────────── */
        void RefreshDongHanh()
        {
            if (_selected == null) return;
            var pm = RPG.Pet.PetManager.Instance;
            bool owned  = pm != null && pm.IsPetOwned(_selected.PetType);
            bool active = pm?.ActivePetData?.PetType == _selected.PetType;

            if (dongHanhPetIcon != null && _selected.Icon != null) dongHanhPetIcon.sprite = _selected.Icon;

            if (dongHanhStatusText != null)
            {
                if (active)
                    dongHanhStatusText.text = "Hiện đang đồng hành  ✓";
                else if (owned)
                    dongHanhStatusText.text = "Đang nghỉ ngơi";
                else
                    dongHanhStatusText.text = "Chưa sở hữu (Cần ấp trứng)";
            }

            if (doiLinhThuButton != null)
            {
                var btnTxt = doiLinhThuButton.GetComponentInChildren<TMP_Text>();
                if (!owned)
                {
                    doiLinhThuButton.interactable = false;
                    if (btnTxt != null) btnTxt.text = "Chưa Sở Hữu";
                }
                else if (active)
                {
                    doiLinhThuButton.interactable = true;
                    if (btnTxt != null) btnTxt.text = "Nghỉ Ngơi";
                }
                else
                {
                    doiLinhThuButton.interactable = true;
                    if (btnTxt != null) btnTxt.text = "Đồng Hành";
                }
            }
        }

        void OnDoiLinhThu()
        {
            if (_selected == null) return;
            var pm = RPG.Pet.PetManager.Instance;
            if (pm == null) return;
            if (!pm.IsPetOwned(_selected.PetType)) return;

            bool active = pm.ActivePetData?.PetType == _selected.PetType;
            if (active) pm.UnequipPet(); else pm.EquipPet(_selected);
        }
    }
}
