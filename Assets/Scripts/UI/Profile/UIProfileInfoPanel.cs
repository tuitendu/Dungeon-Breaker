using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    /// <summary>
    /// Tab THÔNG TIN — Chứa toàn bộ thông tin nhân vật, phân bổ điểm chỉ số (+) và chỉ số chi tiết.
    /// </summary>
    public class UIProfileInfoPanel : MonoBehaviour
    {
        /* ─── Left: Character Card ──────────────────────────────────── */
        [Header("Character Card")]
        [SerializeField] private Image    avatarImage;
        [SerializeField] private TMP_Text charNameText;
        [SerializeField] private TMP_Text levelText;
        [SerializeField] private TMP_Text classText;
        [SerializeField] private TMP_Text expText;
        [SerializeField] private Slider   expSlider;
        [SerializeField] private TMP_Text combatPowerText;
        [SerializeField] private TMP_Text hpText;
        [SerializeField] private Slider   hpSlider;
        [SerializeField] private TMP_Text mpText;
        [SerializeField] private Slider   mpSlider;

        /* ─── Right-Top: Stat Allocation (Scrollable List) ───────────── */
        [Header("Stat Allocation")]
        [SerializeField] private TMP_Text       availablePointsText;
        [SerializeField] private Button         resetButton;
        [SerializeField] private Button         confirmButton;
        [SerializeField] private Transform      allocContainer; // Content transform of ScrollView
        [SerializeField] private UIStatAllocRow allocRowPrefab;

        /* ─── Right-Bottom: Chỉ Số Chi Tiết ──────────────────────────*/
        [Header("Chi So Chi Tiet")]
        [SerializeField] private Transform       detailContainer; // Grid container for detail stats
        [SerializeField] private UIStatDetailRow detailRowPrefab;

        private readonly List<UIStatAllocRow>  _allocPool  = new();
        private readonly List<UIStatDetailRow> _detailPool = new();

        private struct StatAllocData
        {
            public StatPointManager.StatType type;
            public string label;
            public string desc;
            public Func<PlayerStats, StatPointManager, (string baseVal, string pendingStr)> getValFunc;
        }

        private readonly List<StatAllocData> _allocStatTypes = new()
        {
            new StatAllocData {
                type = StatPointManager.StatType.ATK,
                label = "Tấn Công Vật Lý (ATK)",
                desc = "Tăng +3 Tấn công vật lý",
                getValFunc = (ps, pm) => {
                    int allocatedBonus = pm != null ? pm.AllocatedAtk * pm.AtkPerPoint : 0;
                    int draftBonus = pm != null ? pm.DraftAtk * pm.AtkPerPoint : 0;
                    int baseVal = ps != null ? Mathf.Max(0, ps.ATK - allocatedBonus) : 0;
                    return (baseVal.ToString("N0"), draftBonus > 0 ? $"(+{draftBonus})" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.MATK,
                label = "Sát Thương Phép (MATK)",
                desc = "Tăng +3 Sát thương phép",
                getValFunc = (ps, pm) => {
                    int allocatedBonus = pm != null ? pm.AllocatedMatk * pm.MatkPerPoint : 0;
                    int draftBonus = pm != null ? pm.DraftMatk * pm.MatkPerPoint : 0;
                    int baseVal = ps != null ? Mathf.Max(0, ps.MATK - allocatedBonus) : 0;
                    return (baseVal.ToString("N0"), draftBonus > 0 ? $"(+{draftBonus})" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.DEF,
                label = "Giáp Vật Lý (DEF)",
                desc = "Tăng +2 Giáp phòng thủ vật lý",
                getValFunc = (ps, pm) => {
                    int allocatedBonus = pm != null ? pm.AllocatedDef * pm.DefPerPoint : 0;
                    int draftBonus = pm != null ? pm.DraftDef * pm.DefPerPoint : 0;
                    int baseVal = ps != null ? Mathf.Max(0, ps.DEF - allocatedBonus) : 0;
                    return (baseVal.ToString("N0"), draftBonus > 0 ? $"(+{draftBonus})" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.MDEF,
                label = "Giáp Phép (MDEF)",
                desc = "Tăng +2 Giáp phòng thủ phép",
                getValFunc = (ps, pm) => {
                    int allocatedBonus = pm != null ? pm.AllocatedMdef * pm.MdefPerPoint : 0;
                    int draftBonus = pm != null ? pm.DraftMdef * pm.MdefPerPoint : 0;
                    int baseVal = ps != null ? Mathf.Max(0, ps.MDEF - allocatedBonus) : 0;
                    return (baseVal.ToString("N0"), draftBonus > 0 ? $"(+{draftBonus})" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.HP,
                label = "Sinh Lực (Máu HP)",
                desc = "Tăng +15 Máu HP tối đa",
                getValFunc = (ps, pm) => {
                    int allocatedBonus = pm != null ? pm.AllocatedHp * pm.HpPerPoint : 0;
                    int draftBonus = pm != null ? pm.DraftHp * pm.HpPerPoint : 0;
                    int baseVal = ps != null ? Mathf.Max(0, ps.HP - allocatedBonus) : 0;
                    return (baseVal.ToString("N0"), draftBonus > 0 ? $"(+{draftBonus})" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.MP,
                label = "Năng Lượng (Mana MP)",
                desc = "Tăng +10 Mana MP tối đa",
                getValFunc = (ps, pm) => {
                    int allocatedBonus = pm != null ? pm.AllocatedMp * pm.MpPerPoint : 0;
                    int draftBonus = pm != null ? pm.DraftMp * pm.MpPerPoint : 0;
                    int baseVal = ps != null ? Mathf.Max(0, ps.MP - allocatedBonus) : 0;
                    return (baseVal.ToString("N0"), draftBonus > 0 ? $"(+{draftBonus})" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.CritRate,
                label = "Tỉ Lệ Chí Mạng (CRIT)",
                desc = "Tăng +1% Tỉ lệ đánh chí mạng",
                getValFunc = (ps, pm) => {
                    int allocatedPts = pm != null ? pm.AllocatedCritRate : 0;
                    int draftPts = pm != null ? pm.DraftCritRate : 0;
                    float currentCrit = ps != null ? (ps.critRate > 1f ? ps.critRate : ps.critRate * 100f) : 0f;
                    float baseCrit = Mathf.Max(0f, currentCrit - allocatedPts);
                    return ($"{Mathf.RoundToInt(baseCrit)}%", draftPts > 0 ? $"(+{draftPts}%)" : "");
                }
            },
            new StatAllocData {
                type = StatPointManager.StatType.Speed,
                label = "Tốc Độ Di Chuyển (SPD)",
                desc = "Tăng +0.1 Tốc độ di chuyển",
                getValFunc = (ps, pm) => {
                    float allocatedBonus = pm != null ? pm.AllocatedSpeed * pm.SpeedPerPoint : 0f;
                    float draftBonus = pm != null ? pm.DraftSpeed * pm.SpeedPerPoint : 0f;
                    float baseVal = ps != null ? Mathf.Max(0f, ps.speed - allocatedBonus) : 0f;
                    return (baseVal.ToString("F1"), draftBonus > 0 ? $"(+{draftBonus:F1})" : "");
                }
            }
        };

        private void Awake()
        {
            resetButton?.onClick.AddListener(OnResetButtonClicked);
            confirmButton?.onClick.AddListener(OnConfirmButtonClicked);
        }

        private void OnResetButtonClicked()
        {
            var pm = StatPointManager.Instance;
            if (pm == null) return;

            // Nếu đang có điểm nháp cộng tạm -> Hủy bỏ điểm nháp, hoàn lại điểm
            if (pm.HasDraftChanges)
            {
                pm.ResetDraft();
            }
            // Nếu không có điểm nháp nhưng có điểm đã cộng -> Đặt lại toàn bộ điểm đã cộng (Tẩy điểm)
            else if (pm.TotalAllocatedPoints > 0)
            {
                pm.ResetAllAllocatedPoints();
            }
            else
            {
                pm.ResetDraft();
            }

            RefreshView();
        }

        private void OnConfirmButtonClicked()
        {
            var pm = StatPointManager.Instance;
            if (pm != null)
            {
                pm.ConfirmAllocation();
            }
            RefreshView();
        }

        private void OnEnable()
        {
            if (StatPointManager.Instance != null)
            {
                StatPointManager.Instance.OnPointsChanged += RefreshView;
                StatPointManager.Instance.ResetDraft();
            }
            EnsureLayoutComponents();
            RefreshView();
        }

        private void OnDisable()
        {
            if (StatPointManager.Instance != null)
            {
                StatPointManager.Instance.OnPointsChanged -= RefreshView;
                StatPointManager.Instance.ResetDraft();
            }
        }

        private void EnsureLayoutComponents()
        {
            if (allocContainer != null)
            {
                // Dọn dẹp LẬP TỨC các GameObject con tĩnh/rác không có component UIStatAllocRow
                var invalidChildren = new List<GameObject>();
                foreach (Transform child in allocContainer)
                {
                    var comp = child.GetComponent<UIStatAllocRow>();
                    if (comp == null || !_allocPool.Contains(comp))
                    {
                        invalidChildren.Add(child.gameObject);
                    }
                }
                foreach (var go in invalidChildren)
                {
                    go.transform.SetParent(null);
                    if (Application.isPlaying) Destroy(go);
                    else DestroyImmediate(go);
                }

                // Tự động bọc allocContainer vào ScrollRect nếu chưa có
                var parentSR = allocContainer.GetComponentInParent<ScrollRect>();
                if (parentSR == null && allocContainer.parent != null)
                {
                    Transform oldParent = allocContainer.parent;
                    int siblingIndex = allocContainer.GetSiblingIndex();

                    var svGO = new GameObject("AllocScroll", typeof(RectTransform));
                    svGO.transform.SetParent(oldParent, false);
                    svGO.transform.SetSiblingIndex(siblingIndex);
                    var svRT = svGO.GetComponent<RectTransform>();
                    svRT.anchorMin = new Vector2(0, 0.44f); svRT.anchorMax = new Vector2(1, 1f);
                    svRT.offsetMin = new Vector2(6, 0);    svRT.offsetMax = new Vector2(-6, -55);

                    var bgImg = svGO.AddComponent<Image>();
                    bgImg.color = new Color(0.04f, 0.05f, 0.1f, 0.5f);

                    var vpGO = new GameObject("Viewport", typeof(RectTransform));
                    vpGO.transform.SetParent(svGO.transform, false);
                    var vpRT = vpGO.GetComponent<RectTransform>();
                    vpRT.anchorMin = Vector2.zero; vpRT.anchorMax = Vector2.one;
                    vpRT.offsetMin = vpRT.offsetMax = Vector2.zero;
                    vpGO.AddComponent<RectMask2D>();

                    allocContainer.SetParent(vpGO.transform, false);
                    var acRT = allocContainer as RectTransform;
                    if (acRT != null)
                    {
                        acRT.anchorMin = new Vector2(0, 1); acRT.anchorMax = new Vector2(1, 1);
                        acRT.pivot = new Vector2(0.5f, 1);
                        acRT.anchoredPosition = Vector2.zero; acRT.sizeDelta = Vector2.zero;
                    }

                    var sr = svGO.AddComponent<ScrollRect>();
                    sr.viewport = vpRT;
                    sr.content = acRT;
                    sr.horizontal = false;
                    sr.vertical = true;
                    sr.scrollSensitivity = 35;
                    sr.movementType = ScrollRect.MovementType.Clamped;
                }

                var vlg = allocContainer.GetComponent<VerticalLayoutGroup>();
                if (vlg == null)
                {
                    vlg = allocContainer.gameObject.AddComponent<VerticalLayoutGroup>();
                }
                vlg.spacing = 6;
                vlg.childControlWidth = true;
                vlg.childControlHeight = false;
                vlg.childForceExpandWidth = true;
                vlg.padding = new RectOffset(4, 4, 4, 4);

                var csf = allocContainer.GetComponent<ContentSizeFitter>();
                if (csf == null)
                {
                    csf = allocContainer.gameObject.AddComponent<ContentSizeFitter>();
                }
                csf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            }

            if (detailContainer != null)
            {
                var invalidDetailChildren = new List<GameObject>();
                foreach (Transform child in detailContainer)
                {
                    var comp = child.GetComponent<UIStatDetailRow>();
                    if (comp == null || !_detailPool.Contains(comp))
                    {
                        invalidDetailChildren.Add(child.gameObject);
                    }
                }
                foreach (var go in invalidDetailChildren)
                {
                    go.transform.SetParent(null);
                    if (Application.isPlaying) Destroy(go);
                    else DestroyImmediate(go);
                }

                var glg = detailContainer.GetComponent<GridLayoutGroup>();
                var vlg = detailContainer.GetComponent<VerticalLayoutGroup>();
                if (glg == null && vlg == null)
                {
                    glg = detailContainer.gameObject.AddComponent<GridLayoutGroup>();
                }
                if (glg != null)
                {
                    // Tăng kích thước cell lên rộng 430px, cao 48px để lấp đầy không gian bên phải
                    glg.cellSize = new Vector2(430, 48);
                    glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
                    glg.constraintCount = 2;
                    glg.spacing = new Vector2(16, 8);
                    glg.childAlignment = TextAnchor.UpperLeft;
                }
            }
        }

        public void RefreshView()
        {
            RefreshCard();
            RefreshAlloc();
            RefreshDetail();
        }

        /* ─── Left: Character Card ─────────────────────────────────── */
        private void RefreshCard()
        {
            var ps  = FindFirstObjectByType<PlayerStats>();
            var lvl = PlayerLevel.Instance;

            if (lvl != null)
            {
                if (levelText != null) levelText.text = $"Lv. {lvl.CurrentLevel}";
                if (expText   != null) expText.text   = $"EXP   {lvl.CurrentExp:N0} / {lvl.ExpToNextLevel:N0}";
                if (expSlider != null) expSlider.value = lvl.GetExpProgress();
            }
            if (ps != null)
            {
                if (charNameText    != null) charNameText.text    = ps.baseStats?.name ?? "Nhân Vật";
                if (classText       != null) classText.text       = ps.baseStats?.className ?? "";
                if (hpText         != null) hpText.text          = $"{ps.currentHealth:N0} / {ps.HP:N0}";
                if (mpText         != null) mpText.text          = $"{ps.currentMana:N0} / {ps.MP:N0}";
                if (hpSlider       != null) { hpSlider.maxValue = ps.HP; hpSlider.value = ps.currentHealth; }
                if (mpSlider       != null) { mpSlider.maxValue = ps.MP; mpSlider.value = ps.currentMana;   }

                int cp = ps.HP + ps.MP + ps.ATK * 5 + ps.MATK * 5 + ps.DEF * 3 + ps.MDEF * 3;
                if (combatPowerText != null) combatPowerText.text = $"{cp:N0}";
            }
        }

        /* ─── Right-Top: Stat Allocation Scrollable List ────────────────── */
        private void RefreshAlloc()
        {
            var pm      = StatPointManager.Instance;
            var ps      = FindFirstObjectByType<PlayerStats>();
            bool canAdd = pm != null && pm.DraftAvailablePoints > 0;

            if (availablePointsText != null)
                availablePointsText.text = pm != null ? $"{pm.DraftAvailablePoints}" : "0";

            if (confirmButton != null)
                confirmButton.interactable = pm != null && pm.HasDraftChanges;

            if (resetButton != null)
                resetButton.interactable = pm != null && (pm.HasDraftChanges || pm.TotalAllocatedPoints > 0);

            if (allocContainer == null) return;

            // Adopt existing child UIStatAllocRow components if pool is empty
            if (_allocPool.Count == 0)
            {
                foreach (Transform child in allocContainer)
                {
                    var rowComp = child.GetComponent<UIStatAllocRow>();
                    if (rowComp != null && !_allocPool.Contains(rowComp))
                        _allocPool.Add(rowComp);
                }
            }

            // Pool or instantiate extra rows for all 8 stats
            while (_allocPool.Count < _allocStatTypes.Count)
            {
                UIStatAllocRow rowInst = null;
                if (allocRowPrefab != null)
                {
                    rowInst = Instantiate(allocRowPrefab, allocContainer);
                }
                else
                {
                    rowInst = CreateAllocRowRuntime(allocContainer);
                }
                if (rowInst != null) _allocPool.Add(rowInst);
            }

            for (int i = 0; i < _allocPool.Count; i++)
            {
                if (i < _allocStatTypes.Count)
                {
                    _allocPool[i].gameObject.SetActive(true);
                    var info = _allocStatTypes[i];
                    var (baseValStr, pendingStr) = info.getValFunc(ps, pm);
                    StatPointManager.StatType stType = info.type;

                    _allocPool[i].Bind(
                        info.label,
                        info.desc,
                        baseValStr,
                        pendingStr,
                        canAdd,
                        () => {
                            if (pm != null)
                            {
                                pm.AllocateDraftPoint(stType);
                            }
                        }
                    );
                }
                else
                {
                    _allocPool[i].gameObject.SetActive(false);
                }
            }
        }

        /* ─── Right-Bottom: Detail Stats Grid ─────────────────────────── */
        private void RefreshDetail()
        {
            if (detailContainer == null) return;
            var ps = FindFirstObjectByType<PlayerStats>();
            if (ps == null) return;

            var rows = new List<(string lbl, string val)>();
            if (ps.HP   != 0) rows.Add(("HP Tối Đa",     $"{ps.HP:N0}"));
            if (ps.MP   != 0) rows.Add(("MP Tối Đa",     $"{ps.MP:N0}"));
            if (ps.ATK  != 0) rows.Add(("Tấn Công VT",   $"{ps.ATK:N0}"));
            if (ps.MATK != 0) rows.Add(("Sát Thương Phép", $"{ps.MATK:N0}"));
            if (ps.DEF  != 0) rows.Add(("Giáp Vật Lý",   $"{ps.DEF:N0}"));
            if (ps.MDEF != 0) rows.Add(("Giáp Phép",     $"{ps.MDEF:N0}"));
            if (ps.speed != 0) rows.Add(("Tốc Độ",       $"{ps.speed:F1}"));
            
            float critVal = ps.critRate > 1f ? ps.critRate : ps.critRate * 100f;
            if (ps.critRate != 0) rows.Add(("Tỉ Lệ Chí Mạng", $"{Mathf.RoundToInt(critVal)}%"));
            
            if (ps.StatusEffectVulnerability != 0)
                rows.Add(("Né Tránh", $"{Mathf.RoundToInt(ps.StatusEffectVulnerability > 1f ? ps.StatusEffectVulnerability : ps.StatusEffectVulnerability * 100f)}%"));

            if (_detailPool.Count == 0)
            {
                foreach (Transform child in detailContainer)
                {
                    var rowComp = child.GetComponent<UIStatDetailRow>();
                    if (rowComp != null && !_detailPool.Contains(rowComp))
                        _detailPool.Add(rowComp);
                }
            }

            while (_detailPool.Count < rows.Count)
            {
                UIStatDetailRow rowInst = null;
                if (detailRowPrefab != null)
                {
                    rowInst = Instantiate(detailRowPrefab, detailContainer);
                }
                else
                {
                    rowInst = CreateDetailRowRuntime(detailContainer);
                }
                if (rowInst != null) _detailPool.Add(rowInst);
            }

            for (int i = 0; i < _detailPool.Count; i++)
            {
                _detailPool[i].gameObject.SetActive(i < rows.Count);
                if (i < rows.Count) _detailPool[i].Bind(rows[i].lbl, rows[i].val);
            }
        }

        /* ─── Programmatic Runtime Factories (Fallback if Prefabs Null) ─── */
        private UIStatAllocRow CreateAllocRowRuntime(Transform parent)
        {
            var rowGO = new GameObject("AllocRow_Runtime", typeof(RectTransform));
            rowGO.transform.SetParent(parent, false);

            var rowImg = rowGO.AddComponent<Image>();
            rowImg.color = new Color(0.11f, 0.14f, 0.27f, 0.92f);

            var le = rowGO.AddComponent<LayoutElement>();
            le.preferredHeight = 52;
            le.minHeight = 52;

            var rowComp = rowGO.AddComponent<UIStatAllocRow>();

            // Icon Image
            var iconGO = new GameObject("IconImage", typeof(RectTransform));
            iconGO.transform.SetParent(rowGO.transform, false);
            var iconRT = iconGO.GetComponent<RectTransform>();
            iconRT.anchorMin = new Vector2(0, 0.12f); iconRT.anchorMax = new Vector2(0, 0.88f);
            iconRT.pivot = new Vector2(0, 0.5f);
            iconRT.anchoredPosition = new Vector2(8, 0); iconRT.sizeDelta = new Vector2(36, 0);
            rowComp.iconImage = iconGO.AddComponent<Image>();
            rowComp.iconImage.color = new Color(0.25f, 0.35f, 0.6f, 1f);

            // Name + Desc Container
            var nameCol = new GameObject("NameCol", typeof(RectTransform));
            nameCol.transform.SetParent(rowGO.transform, false);
            var ncRT = nameCol.GetComponent<RectTransform>();
            ncRT.anchorMin = new Vector2(0, 0); ncRT.anchorMax = new Vector2(0.55f, 1);
            ncRT.offsetMin = new Vector2(50, 2); ncRT.offsetMax = new Vector2(0, -2);
            var vlg = nameCol.AddComponent<VerticalLayoutGroup>();
            vlg.childControlHeight = false; vlg.childForceExpandWidth = true; vlg.spacing = 1;

            var nameTxtGO = new GameObject("NameText", typeof(RectTransform));
            nameTxtGO.transform.SetParent(nameCol.transform, false);
            rowComp.nameText = nameTxtGO.AddComponent<TextMeshProUGUI>();
            rowComp.nameText.fontSize = 18;
            rowComp.nameText.fontStyle = FontStyles.Bold;
            rowComp.nameText.color = Color.white;
            rowComp.nameText.textWrappingMode = TextWrappingModes.NoWrap;
            rowComp.nameText.overflowMode = TextOverflowModes.Ellipsis;
            nameTxtGO.AddComponent<LayoutElement>().preferredHeight = 24;

            var descTxtGO = new GameObject("DescText", typeof(RectTransform));
            descTxtGO.transform.SetParent(nameCol.transform, false);
            rowComp.descText = descTxtGO.AddComponent<TextMeshProUGUI>();
            rowComp.descText.fontSize = 13;
            rowComp.descText.color = new Color(0.7f, 0.75f, 0.85f, 1f);
            rowComp.descText.textWrappingMode = TextWrappingModes.NoWrap;
            rowComp.descText.overflowMode = TextOverflowModes.Ellipsis;
            descTxtGO.AddComponent<LayoutElement>().preferredHeight = 18;

            // Value Text
            var valTxtGO = new GameObject("ValueText", typeof(RectTransform));
            valTxtGO.transform.SetParent(rowGO.transform, false);
            var vRT = valTxtGO.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.56f, 0); vRT.anchorMax = new Vector2(0.72f, 1);
            vRT.offsetMin = vRT.offsetMax = Vector2.zero;
            rowComp.valueText = valTxtGO.AddComponent<TextMeshProUGUI>();
            rowComp.valueText.fontSize = 20;
            rowComp.valueText.fontStyle = FontStyles.Bold;
            rowComp.valueText.color = new Color(1f, 0.84f, 0f, 1f);
            rowComp.valueText.alignment = TextAlignmentOptions.Right;

            // Pending Text
            var pendTxtGO = new GameObject("PendingText", typeof(RectTransform));
            pendTxtGO.transform.SetParent(rowGO.transform, false);
            var pRT = pendTxtGO.GetComponent<RectTransform>();
            pRT.anchorMin = new Vector2(0.73f, 0.1f); pRT.anchorMax = new Vector2(0.86f, 0.9f);
            pRT.offsetMin = new Vector2(4, 0); pRT.offsetMax = Vector2.zero;
            rowComp.pendingText = pendTxtGO.AddComponent<TextMeshProUGUI>();
            rowComp.pendingText.fontSize = 15;
            rowComp.pendingText.fontStyle = FontStyles.Bold;
            rowComp.pendingText.color = new Color(0.35f, 0.9f, 0.5f, 1f);

            // Add Button
            var addBtnGO = new GameObject("AddButton", typeof(RectTransform));
            addBtnGO.transform.SetParent(rowGO.transform, false);
            var aRT = addBtnGO.GetComponent<RectTransform>();
            aRT.anchorMin = new Vector2(0.87f, 0.1f); aRT.anchorMax = new Vector2(0.98f, 0.9f);
            aRT.offsetMin = aRT.offsetMax = Vector2.zero;
            var btnImg = addBtnGO.AddComponent<Image>();
            btnImg.color = new Color(0.16f, 0.43f, 0.78f, 1f);
            rowComp.addButton = addBtnGO.AddComponent<Button>();

            var btnTxtGO = new GameObject("Text", typeof(RectTransform));
            btnTxtGO.transform.SetParent(addBtnGO.transform, false);
            var btRT = btnTxtGO.GetComponent<RectTransform>();
            btRT.anchorMin = Vector2.zero; btRT.anchorMax = Vector2.one;
            btRT.offsetMin = btRT.offsetMax = Vector2.zero;
            var btnTxt = btnTxtGO.AddComponent<TextMeshProUGUI>();
            btnTxt.text = "+";
            btnTxt.fontSize = 24;
            btnTxt.fontStyle = FontStyles.Bold;
            btnTxt.color = Color.white;
            btnTxt.alignment = TextAlignmentOptions.Center;

            return rowComp;
        }

        private UIStatDetailRow CreateDetailRowRuntime(Transform parent)
        {
            var rowGO = new GameObject("DetailRow_Runtime", typeof(RectTransform));
            rowGO.transform.SetParent(parent, false);

            var rowImg = rowGO.AddComponent<Image>();
            rowImg.color = new Color(0.12f, 0.16f, 0.30f, 0.95f);

            var le = rowGO.AddComponent<LayoutElement>();
            le.preferredHeight = 48;
            le.minHeight = 48;

            var rowComp = rowGO.AddComponent<UIStatDetailRow>();

            // Icon (left 10px, size 28px)
            var iconGO = new GameObject("Icon", typeof(RectTransform));
            iconGO.transform.SetParent(rowGO.transform, false);
            var iRT = iconGO.GetComponent<RectTransform>();
            iRT.anchorMin = new Vector2(0, 0.5f); iRT.anchorMax = new Vector2(0, 0.5f);
            iRT.pivot = new Vector2(0, 0.5f);
            iRT.anchoredPosition = new Vector2(10, 0); iRT.sizeDelta = new Vector2(28, 28);
            rowComp.iconImage = iconGO.AddComponent<Image>();
            rowComp.iconImage.color = new Color(0.28f, 0.45f, 0.75f, 1f);

            // Label (left 46px to 65%)
            var lblGO = new GameObject("LabelText", typeof(RectTransform));
            lblGO.transform.SetParent(rowGO.transform, false);
            var lRT = lblGO.GetComponent<RectTransform>();
            lRT.anchorMin = new Vector2(0, 0); lRT.anchorMax = new Vector2(0.65f, 1);
            lRT.offsetMin = new Vector2(46, 0); lRT.offsetMax = Vector2.zero;
            rowComp.labelText = lblGO.AddComponent<TextMeshProUGUI>();
            rowComp.labelText.fontSize = 19;
            rowComp.labelText.fontStyle = FontStyles.Bold;
            rowComp.labelText.color = new Color(0.85f, 0.9f, 0.98f, 1f);
            rowComp.labelText.alignment = TextAlignmentOptions.MidlineLeft;

            // Value (65% to right 12px)
            var valGO = new GameObject("ValueText", typeof(RectTransform));
            valGO.transform.SetParent(rowGO.transform, false);
            var vRT = valGO.GetComponent<RectTransform>();
            vRT.anchorMin = new Vector2(0.65f, 0); vRT.anchorMax = Vector2.one;
            vRT.offsetMin = Vector2.zero; vRT.offsetMax = new Vector2(-12, 0);
            rowComp.valueText = valGO.AddComponent<TextMeshProUGUI>();
            rowComp.valueText.fontSize = 22;
            rowComp.valueText.fontStyle = FontStyles.Bold;
            rowComp.valueText.color = new Color(1f, 0.85f, 0.2f, 1f);
            rowComp.valueText.alignment = TextAlignmentOptions.MidlineRight;

            return rowComp;
        }
    }
}
