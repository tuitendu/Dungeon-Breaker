using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.Pet;

namespace RPG.UI.PetEgg
{
    public class UIPetEggSlot : MonoBehaviour
    {
        [Header("UI Elements")]
        [SerializeField] private Image eggIcon;
        [SerializeField] private TMP_Text slotTitleText;  // VD: "Máy Ấp 1"
        [SerializeField] private TMP_Text timerText;      // VD: "00:30" hoặc "Hoàn tất!"
        [SerializeField] private TMP_Text statusText;     // VD: "Đang ấp..." hoặc "Sẵn sàng nở!"
        [SerializeField] private Button actionButton;     // Nút bấm "Nở Trứng"
        [SerializeField] private TMP_Text buttonText;     // Chữ hiển thị trên nút

        private int slotIndex;
        private PetIncubatorSlot slotData;

        public int SlotIndex => slotIndex;

        public void SetupSlot(int index, PetIncubatorSlot data)
        {
            slotIndex = index;
            slotData = data;
            if (slotTitleText != null) slotTitleText.text = $"Máy Ấp {index + 1}";

            if (actionButton != null)
            {
                actionButton.onClick.RemoveAllListeners();
                actionButton.onClick.AddListener(OnActionButtonClicked);
            }

            RefreshUI();
        }

        private void Update()
        {
            if (slotData != null && slotData.IsOccupied)
            {
                RefreshTimerText();
            }
        }

        public void RefreshUI()
        {
            if (slotData == null || !slotData.IsOccupied)
            {
                if (eggIcon != null) eggIcon.gameObject.SetActive(false);
                if (timerText != null) timerText.text = "--:--";
                if (statusText != null) statusText.text = "Máy Ấp Trống";
                if (actionButton != null) actionButton.gameObject.SetActive(false);
                return;
            }

            if (eggIcon != null)
            {
                eggIcon.gameObject.SetActive(true);
                if (slotData.CurrentEggData != null) eggIcon.sprite = slotData.CurrentEggData.EggIcon;
            }

            RefreshTimerText();
        }

        private void RefreshTimerText()
        {
            if (slotData == null || !slotData.IsOccupied) return;

            float remaining = slotData.GetRemainingSeconds();
            if (remaining > 0f)
            {
                int minutes = Mathf.FloorToInt(remaining / 60f);
                int seconds = Mathf.FloorToInt(remaining % 60f);
                if (timerText != null) timerText.text = $"{minutes:D2}:{seconds:D2}";
                if (statusText != null) statusText.text = "Đang ấp trứng...";
                if (actionButton != null) actionButton.gameObject.SetActive(false);
            }
            else
            {
                if (timerText != null) timerText.text = "Hoàn tất!";
                if (statusText != null) statusText.text = "Trứng đã sẵn sàng nở!";
                if (actionButton != null)
                {
                    actionButton.gameObject.SetActive(true);
                    if (buttonText != null) buttonText.text = "Nở Trứng";
                }
            }
        }

        private void OnActionButtonClicked()
        {
            if (PetEggInventory.Instance != null)
            {
                PetEggInventory.Instance.ClaimHatchedPet(slotIndex);
            }
        }
    }
}
