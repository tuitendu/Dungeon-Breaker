using RPG.UI.Profile;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Avatar
{
    public class UIProfileManager : MonoBehaviour
    {
        [Header("Target UI Profile Panel")]
        [SerializeField] private UIProfilePanel profilePanel;

        [Header("Optional Avatar Button")]
        [SerializeField] private Button avatarButton;

        private void Awake()
        {
            if (avatarButton != null)
            {
                avatarButton.onClick.AddListener(TogglePanel);
            }
        }

        private void Start()
        {
            // Mặc định ẩn Profile Panel khi bắt đầu game
            if (profilePanel != null && profilePanel.IsOpen)
            {
                profilePanel.ClosePanel();
            }
        }

        private void Update()
        {
            // Phím tắt P hoặc C để bật/tắt Profile UI kể cả khi GameObject ProfilePanel đang ẩn
            if (Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.C))
            {
                TogglePanel();
            }
        }

        public void OpenCharacterPanel()
        {
            if (profilePanel != null)
            {
                profilePanel.OpenPanel();
            }
        }

        public void CloseCharacterPanel()
        {
            if (profilePanel != null)
            {
                profilePanel.ClosePanel();
            }
        }

        public void TogglePanel()
        {
            if (profilePanel != null)
            {
                profilePanel.TogglePanel();
            }
        }
    }
}