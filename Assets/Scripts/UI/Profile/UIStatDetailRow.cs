using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    /// Cell trong 2-col grid Chỉ Số Chi Tiết: [Icon] Label    Value
    public class UIStatDetailRow : MonoBehaviour
    {
        [SerializeField] public Image    iconImage;
        [SerializeField] public TMP_Text labelText;
        [SerializeField] public TMP_Text valueText;

        public void EnsureReferences()
        {
            if (labelText == null)
            {
                var t = transform.Find("LabelText") ?? transform.Find("Label") ?? transform.Find("Text");
                if (t != null) labelText = t.GetComponent<TMP_Text>();
            }
            if (valueText == null)
            {
                var t = transform.Find("ValueText") ?? transform.Find("Value") ?? transform.Find("Val");
                if (t != null) valueText = t.GetComponent<TMP_Text>();
            }
            if (iconImage == null)
            {
                var t = transform.Find("IconImage") ?? transform.Find("Icon");
                if (t != null) iconImage = t.GetComponent<Image>();
            }

            var allTexts = GetComponentsInChildren<TMP_Text>(true);
            if (allTexts.Length > 0)
            {
                if (labelText == null && allTexts.Length >= 1) labelText = allTexts[0];
                if (valueText == null && allTexts.Length >= 2) valueText = allTexts[1];
            }
            if (iconImage == null) iconImage = GetComponentInChildren<Image>(true);
        }

        public void Bind(string label, string value)
        {
            EnsureReferences();
            if (labelText != null) labelText.text = label;
            if (valueText != null) valueText.text = value;
        }
    }
}
