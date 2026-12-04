using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    public sealed class ProfileV4StatIconSkin : MonoBehaviour
    {
        public Image icon;
        public TMP_Text label;
        public Sprite attack;
        public Sprite magic;
        public Sprite defense;
        public Sprite magicDefense;
        public Sprite hp;
        public Sprite mp;
        public Sprite speed;
        public Sprite critical;
        private string previous;

        private void LateUpdate()
        {
            if (icon == null || label == null) return;
            string name = label.text ?? "";
            if (name == previous) return;
            previous = name;
            string s = name.ToLowerInvariant();
            Sprite selected = null;
            if (s.Contains("matk") || s.Contains("sát thương phép")) selected = magic;
            else if (s.Contains("mdef") || s.Contains("giáp phép")) selected = magicDefense;
            else if (s.Contains("atk") || s.Contains("tấn công") || s.Contains("công vt")) selected = attack;
            else if (s.Contains("def") || s.Contains("giáp vật") || s.Contains("phòng thủ")) selected = defense;
            else if (s.Contains("hp") || s.Contains("máu") || s.Contains("sinh lực")) selected = hp;
            else if (s.Contains("mp") || s.Contains("mana") || s.Contains("năng lượng")) selected = mp;
            else if (s.Contains("spd") || s.Contains("tốc độ")) selected = speed;
            else if (s.Contains("crit") || s.Contains("chí mạng")) selected = critical;
            if (selected != null)
            {
                icon.sprite = selected;
                icon.preserveAspect = true;
                icon.color = Color.white;
            }
        }
    }
}
