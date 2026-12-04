using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    public class UIProfileStatsPanel : MonoBehaviour
    {
        [Header("Points Information")]
        [SerializeField] private TMP_Text availablePointsText;

        [Header("Stat Value Displays")]
        [SerializeField] private TMP_Text hpValueText;
        [SerializeField] private TMP_Text mpValueText;
        [SerializeField] private TMP_Text atkValueText;
        [SerializeField] private TMP_Text matkValueText;
        [SerializeField] private TMP_Text defValueText;
        [SerializeField] private TMP_Text mdefValueText;
        [SerializeField] private TMP_Text speedValueText;
        [SerializeField] private TMP_Text critRateValueText;

        [Header("Plus Buttons")]
        [SerializeField] private Button addHpButton;
        [SerializeField] private Button addMpButton;
        [SerializeField] private Button addAtkButton;
        [SerializeField] private Button addMatkButton;
        [SerializeField] private Button addDefButton;
        [SerializeField] private Button addMdefButton;
        [SerializeField] private Button addSpeedButton;
        [SerializeField] private Button addCritRateButton;

        [Header("Control Buttons")]
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private void Awake()
        {
            if (addHpButton != null) addHpButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.HP));
            if (addMpButton != null) addMpButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.MP));
            if (addAtkButton != null) addAtkButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.ATK));
            if (addMatkButton != null) addMatkButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.MATK));
            if (addDefButton != null) addDefButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.DEF));
            if (addMdefButton != null) addMdefButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.MDEF));
            if (addSpeedButton != null) addSpeedButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.Speed));
            if (addCritRateButton != null) addCritRateButton.onClick.AddListener(() => AddDraftPoint(global::StatPointManager.StatType.CritRate));

            if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirmPressed);
            if (cancelButton != null) cancelButton.onClick.AddListener(OnCancelPressed);
        }

        private void OnEnable()
        {
            if (global::StatPointManager.Instance != null)
            {
                global::StatPointManager.Instance.OnPointsChanged += RefreshView;
                global::StatPointManager.Instance.ResetDraft();
            }
            RefreshView();
        }

        private void OnDisable()
        {
            if (global::StatPointManager.Instance != null)
            {
                global::StatPointManager.Instance.OnPointsChanged -= RefreshView;
            }
        }

        private void AddDraftPoint(global::StatPointManager.StatType statType)
        {
            if (global::StatPointManager.Instance != null)
            {
                global::StatPointManager.Instance.AllocateDraftPoint(statType);
            }
        }

        private void OnConfirmPressed()
        {
            if (global::StatPointManager.Instance != null)
            {
                global::StatPointManager.Instance.ConfirmAllocation();
            }
        }

        private void OnCancelPressed()
        {
            if (global::StatPointManager.Instance != null)
            {
                if (global::StatPointManager.Instance.HasDraftChanges)
                    global::StatPointManager.Instance.ResetDraft();
                else
                    global::StatPointManager.Instance.ResetAllAllocatedPoints();
            }
        }

        public void RefreshView()
        {
            global::PlayerStats stats = FindFirstObjectByType<global::PlayerStats>();
            global::StatPointManager pointManager = global::StatPointManager.Instance;

            if (pointManager == null) return;

            if (availablePointsText != null)
            {
                availablePointsText.text = $"Stat Points: {pointManager.DraftAvailablePoints}";
            }

            if (stats != null)
            {
                int hpAlloc = pointManager.AllocatedHp * pointManager.HpPerPoint;
                int hpTotal = pointManager.DraftHp * pointManager.HpPerPoint;
                int baseHp = Mathf.Max(0, stats.HP - hpAlloc);

                int mpAlloc = pointManager.AllocatedMp * pointManager.MpPerPoint;
                int mpTotal = pointManager.DraftMp * pointManager.MpPerPoint;
                int baseMp = Mathf.Max(0, stats.MP - mpAlloc);

                int atkAlloc = pointManager.AllocatedAtk * pointManager.AtkPerPoint;
                int atkTotal = pointManager.DraftAtk * pointManager.AtkPerPoint;
                int baseAtk = Mathf.Max(0, stats.ATK - atkAlloc);

                int matkAlloc = pointManager.AllocatedMatk * pointManager.MatkPerPoint;
                int matkTotal = pointManager.DraftMatk * pointManager.MatkPerPoint;
                int baseMatk = Mathf.Max(0, stats.MATK - matkAlloc);

                int defAlloc = pointManager.AllocatedDef * pointManager.DefPerPoint;
                int defTotal = pointManager.DraftDef * pointManager.DefPerPoint;
                int baseDef = Mathf.Max(0, stats.DEF - defAlloc);

                int mdefAlloc = pointManager.AllocatedMdef * pointManager.MdefPerPoint;
                int mdefTotal = pointManager.DraftMdef * pointManager.MdefPerPoint;
                int baseMdef = Mathf.Max(0, stats.MDEF - mdefAlloc);

                float spdAlloc = pointManager.AllocatedSpeed * pointManager.SpeedPerPoint;
                float spdTotal = pointManager.DraftSpeed * pointManager.SpeedPerPoint;
                float baseSpd = Mathf.Max(0f, stats.speed - spdAlloc);

                float rawCrit = stats.critRate > 1f ? stats.critRate : stats.critRate * 100f;
                float baseCrit = Mathf.Max(0f, rawCrit - pointManager.AllocatedCritRate);
                int critTotal = pointManager.DraftCritRate;

                if (hpValueText != null) hpValueText.text = $"HP: {baseHp}" + (hpTotal > 0 ? $" (+{hpTotal})" : "");
                if (mpValueText != null) mpValueText.text = $"MP: {baseMp}" + (mpTotal > 0 ? $" (+{mpTotal})" : "");
                if (atkValueText != null) atkValueText.text = $"ATK: {baseAtk}" + (atkTotal > 0 ? $" (+{atkTotal})" : "");
                if (matkValueText != null) matkValueText.text = $"MATK: {baseMatk}" + (matkTotal > 0 ? $" (+{matkTotal})" : "");
                if (defValueText != null) defValueText.text = $"DEF: {baseDef}" + (defTotal > 0 ? $" (+{defTotal})" : "");
                if (mdefValueText != null) mdefValueText.text = $"MDEF: {baseMdef}" + (mdefTotal > 0 ? $" (+{mdefTotal})" : "");
                if (speedValueText != null) speedValueText.text = $"Speed: {baseSpd:F1}" + (spdTotal > 0 ? $" (+{spdTotal:F1})" : "");
                if (critRateValueText != null) critRateValueText.text = $"Crit Rate: {baseCrit:F0}%" + (critTotal > 0 ? $" (+{critTotal}%)" : "");
            }
        }
    }
}
