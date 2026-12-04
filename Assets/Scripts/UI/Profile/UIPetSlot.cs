using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    /// Slot trong Danh Sách Linh Thú: [Icon] | Name Lv.X | [Rarity] | Status text
    public class UIPetSlot : MonoBehaviour
    {
        [SerializeField] public Image    petIconImage;
        [SerializeField] public TMP_Text petNameText;
        [SerializeField] public TMP_Text petLevelText;
        [SerializeField] public TMP_Text rarityText;
        [SerializeField] public TMP_Text statusText;
        [SerializeField] public Image    rarityBg;
        [SerializeField] public GameObject lockOverlayObject;
        [SerializeField] public GameObject activeIndicatorObject;
        [SerializeField] public Button   slotButton;

        Action<RPG.Pet.PetData> _callback;
        RPG.Pet.PetData          _data;
        bool                     _buttonBound;

        void Awake() => BindButton();

        void BindButton()
        {
            if (_buttonBound || slotButton == null) return;
            slotButton.onClick.AddListener(() => _callback?.Invoke(_data));
            _buttonBound = true;
        }

        public void BindPetData(RPG.Pet.PetData data, bool owned, bool active,
                                Action<RPG.Pet.PetData> onSelect)
        {
            BindButton();
            _data     = data;
            _callback = onSelect;
            if (data == null) return;

            if (petIconImage != null)
            {
                if (data.Icon != null) petIconImage.sprite = data.Icon;
                // Luôn hiển thị sẵn icon linh thú kể cả khi chưa sở hữu, chỉ làm tối nhẹ khi đang khóa
                petIconImage.color = owned ? Color.white : new Color(0.65f, 0.68f, 0.75f, 0.95f);
            }
            if (petNameText  != null) petNameText.text  = data.PetName;
            if (petLevelText != null) petLevelText.text = "Lv. 1";

            // Rarity
            float t = Mathf.Abs(data.HpPercent) + Mathf.Abs(data.AtkPercent)
                    + Mathf.Abs(data.DefPercent) + Mathf.Abs(data.MdefPercent)
                    + Mathf.Abs(data.SpeedPercent) + Mathf.Abs(data.CritRatePercent);
            string rarity   = t >= 80 ? "Huyền Thoại" : t >= 50 ? "Hiếm" : t >= 25 ? "Sử Thi" : "Thường";
            Color  rarityC  = t >= 80 ? new Color32(255,140,0,255)
                            : t >= 50 ? new Color32(40,200,200,255)
                            : t >= 25 ? new Color32(160,80,220,255)
                            :           new Color32(100,180,100,255);
            if (rarityText != null) rarityText.text  = rarity;
            if (rarityBg   != null) rarityBg.color   = rarityC;

            if (statusText != null)
                statusText.text = active ? "Đang đồng hành" : owned ? "Chưa đồng hành" : "Chưa sở hữu";
            if (statusText != null)
                statusText.color = active ? new Color(0.2f,0.9f,0.4f,1) : new Color(0.6f,0.6f,0.6f,1);

            lockOverlayObject?.SetActive(!owned);
            activeIndicatorObject?.SetActive(active);
        }
    }
}
