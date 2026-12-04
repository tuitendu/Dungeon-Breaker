using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    /// Row phân bổ chỉ số: [Icon] | [Name\nDesc] | [Value] [(+pending)] | [+]
    public class UIStatAllocRow : MonoBehaviour
    {
        [SerializeField] public Image    iconImage;
        [SerializeField] public TMP_Text nameText;
        [SerializeField] public TMP_Text descText;
        [SerializeField] public TMP_Text valueText;
        [SerializeField] public TMP_Text pendingText;
        [SerializeField] public Button   addButton;

        private Action _onAdd;

        private void Awake()
        {
            EnsureReferences();
            addButton?.onClick.AddListener(() => _onAdd?.Invoke());
        }

        public void EnsureReferences()
        {
            // 1. Tìm theo tên child
            if (nameText == null)
            {
                var t = transform.Find("NameCol/NameText") ?? transform.Find("NameText") ?? transform.Find("Name");
                if (t != null) nameText = t.GetComponent<TMP_Text>();
            }
            if (descText == null)
            {
                var t = transform.Find("NameCol/DescText") ?? transform.Find("DescText") ?? transform.Find("Desc");
                if (t != null) descText = t.GetComponent<TMP_Text>();
            }
            if (valueText == null)
            {
                var t = transform.Find("ValueText") ?? transform.Find("Value") ?? transform.Find("Val");
                if (t != null) valueText = t.GetComponent<TMP_Text>();
            }
            if (pendingText == null)
            {
                var t = transform.Find("PendingText") ?? transform.Find("Pending");
                if (t != null) pendingText = t.GetComponent<TMP_Text>();
            }
            if (addButton == null)
            {
                var t = transform.Find("AddButton") ?? transform.Find("Button") ?? transform.Find("PlusButton");
                if (t != null) addButton = t.GetComponent<Button>();
            }
            if (iconImage == null)
            {
                var t = transform.Find("IconImage") ?? transform.Find("Icon");
                if (t != null) iconImage = t.GetComponent<Image>();
            }

            // 2. Fallback tìm theo danh sách TextMeshProUGUI trong child nếu trường bị null trong Prefab Inspector
            var allTexts = GetComponentsInChildren<TMP_Text>(true);
            if (allTexts.Length > 0)
            {
                if (nameText == null && allTexts.Length >= 1) nameText = allTexts[0];
                if (descText == null && allTexts.Length >= 2) descText = allTexts[1];
                if (valueText == null && allTexts.Length >= 3) valueText = allTexts[2];
                if (pendingText == null && allTexts.Length >= 4) pendingText = allTexts[3];
            }
            if (addButton == null) addButton = GetComponentInChildren<Button>(true);
            if (iconImage == null) iconImage = GetComponentInChildren<Image>(true);
        }

        public void Bind(string name_, string desc, string value, string pending, bool canAdd, Action onAdd)
        {
            EnsureReferences();
            _onAdd = onAdd;
            if (nameText    != null) nameText.text    = name_;
            if (descText    != null) descText.text    = desc;
            if (valueText   != null) valueText.text   = value;
            if (pendingText != null) pendingText.text = pending;
            if (addButton   != null) addButton.interactable = canAdd;
        }
    }
}
