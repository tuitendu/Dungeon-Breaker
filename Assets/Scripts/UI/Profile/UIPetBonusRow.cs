using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    /// Row trong bảng "Chỉ Số Tăng Thêm": [Icon] Label    +Value
    public class UIPetBonusRow : MonoBehaviour
    {
        [SerializeField] public Image    iconDot;
        [SerializeField] public TMP_Text labelText;
        [SerializeField] public TMP_Text valueText;

        public void Bind(string label, string value, Color valueColor)
        {
            if (labelText != null) labelText.text  = label;
            if (valueText != null) { valueText.text = value; valueText.color = valueColor; }
            if (iconDot   != null) iconDot.color   = valueColor;
        }
    }
}
