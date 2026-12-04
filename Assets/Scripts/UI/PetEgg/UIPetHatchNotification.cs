using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.Pet;
using RPG.UI.Profile;

namespace RPG.UI.PetEgg
{
    public class UIPetHatchNotification : MonoBehaviour
    {
        [Header("Root Popup")]
        [SerializeField] private GameObject popupRoot;

        [Header("Visual Components")]
        [SerializeField] private Image petImage;
        [SerializeField] private TMP_Text petNameText;
        [SerializeField] private TMP_Text petStatsText;

        [Header("Buttons")]
        [SerializeField] private Button openPetTabButton; // Nút "Xem Tinh Linh"
        [SerializeField] private Button closeButton;       // Nút "Đóng"

        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(HideNotification);
            }

            if (openPetTabButton != null)
            {
                openPetTabButton.onClick.AddListener(OnOpenPetTabClicked);
            }

            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        private void OnEnable()
        {
            if (PetEggInventory.Instance != null)
            {
                PetEggInventory.Instance.OnEggHatched += ShowHatchResult;
            }
        }

        private void OnDisable()
        {
            if (PetEggInventory.Instance != null)
            {
                PetEggInventory.Instance.OnEggHatched -= ShowHatchResult;
            }
        }

        public void ShowHatchResult(PetData pet)
        {
            if (pet == null) return;

            if (petImage != null)
            {
                petImage.sprite = pet.Icon;
                petImage.gameObject.SetActive(pet.Icon != null);
            }

            if (petNameText != null)
            {
                petNameText.text = $"Linh Thú: {pet.PetName}";
            }

            if (petStatsText != null)
            {
                petStatsText.text = BuildStatsString(pet);
            }

            if (popupRoot != null)
            {
                popupRoot.SetActive(true);
            }
        }

        public void HideNotification()
        {
            if (popupRoot != null)
            {
                popupRoot.SetActive(false);
            }
        }

        private void OnOpenPetTabClicked()
        {
            HideNotification();

            // Tìm và mở UIProfilePanel
            UIProfilePanel profilePanel = FindFirstObjectByType<UIProfilePanel>();
            if (profilePanel != null)
            {
                profilePanel.OpenPanel();
                profilePanel.ShowPet();
            }
        }

        private string BuildStatsString(PetData pet)
        {
            StringBuilder sb = new StringBuilder();

            if (pet.HpPercent != 0f) sb.AppendLine($"• Máu (HP): {(pet.HpPercent > 0 ? "+" : "")}{pet.HpPercent}%");
            if (pet.MpPercent != 0f) sb.AppendLine($"• Năng lượng/Thể lực: {(pet.MpPercent > 0 ? "+" : "")}{pet.MpPercent}%");
            if (pet.AtkPercent != 0f) sb.AppendLine($"• Tấn công vật lý: {(pet.AtkPercent > 0 ? "+" : "")}{pet.AtkPercent}%");
            if (pet.DefPercent != 0f) sb.AppendLine($"• Giáp vật lý: {(pet.DefPercent > 0 ? "+" : "")}{pet.DefPercent}%");
            if (pet.MdefPercent != 0f) sb.AppendLine($"• Giáp phép: {(pet.MdefPercent > 0 ? "+" : "")}{pet.MdefPercent}%");
            if (pet.SpeedPercent != 0f) sb.AppendLine($"• Tốc độ di chuyển: {(pet.SpeedPercent > 0 ? "+" : "")}{pet.SpeedPercent}%");
            if (pet.CritRatePercent != 0f) sb.AppendLine($"• Tốc độ đánh / Chí mạng: {(pet.CritRatePercent > 0 ? "+" : "")}{pet.CritRatePercent}%");
            if (pet.StatusEffectVulnerabilityPercent != 0f) sb.AppendLine($"• Nhạy cảm hiệu ứng: {(pet.StatusEffectVulnerabilityPercent > 0 ? "+" : "")}{pet.StatusEffectVulnerabilityPercent}%");

            return sb.Length > 0 ? sb.ToString() : pet.Description;
        }
    }
}
