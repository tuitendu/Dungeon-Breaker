using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.UI.PetEgg;
using RPG.UI.SkillTree;

namespace RPG.UI.Profile
{
    public class UIProfilePanel : MonoBehaviour
    {
        [Header("Root")]
        [SerializeField] private GameObject profilePanelRoot;
        [SerializeField] private Button     closeButton;

        [Header("Tab Buttons")]
        [SerializeField] private Button infoTabBtn;
        [SerializeField] private Button petTabBtn;
        [SerializeField] private Button eggTabBtn;
        [SerializeField] private Button skillTreeTabBtn;

        [Header("Tab Highlight Images")]
        [SerializeField] private Image infoTabHL;
        [SerializeField] private Image petTabHL;
        [SerializeField] private Image eggTabHL;
        [SerializeField] private Image skillTreeTabHL;

        [Header("Panels")]
        [SerializeField] private UIProfileInfoPanel infoPanel;
        [SerializeField] private UIPetPanel         petPanel;
        [SerializeField] private UIPetEggPanel      eggPanel;
        [SerializeField] private UISkillTreePanel   skillTreePanel;

        static readonly Color kActive   = new Color32( 42, 110, 200, 255);
        static readonly Color kInactive = new Color32( 22,  30,  52, 255);

        void Awake()
        {
            closeButton?.onClick.AddListener(ClosePanel);
            infoTabBtn?.onClick.AddListener(ShowInfo);
            petTabBtn?.onClick.AddListener(ShowPet);
            eggTabBtn?.onClick.AddListener(ShowEgg);
            skillTreeTabBtn?.onClick.AddListener(ShowSkillTree);
        }

        void Start()
        {
            // Mặc định ẩn UI khi bắt đầu game
            ClosePanel();
        }

        void Update()
        {
            if ((Input.GetKeyDown(KeyCode.P) || Input.GetKeyDown(KeyCode.C)))
                TogglePanel();
            if (Input.GetKeyDown(KeyCode.Escape) && IsOpen) ClosePanel();
        }

        public bool IsOpen => profilePanelRoot != null && profilePanelRoot.activeSelf;

        public void OpenPanel()  { profilePanelRoot?.SetActive(true);  Time.timeScale = 0f; ShowInfo(); }
        public void ClosePanel() { profilePanelRoot?.SetActive(false); Time.timeScale = 1f; }
        public void TogglePanel() { if (IsOpen) ClosePanel(); else OpenPanel(); }

        public void ShowInfo()
        {
            SetActive(true, false, false, false);
            infoPanel?.RefreshView();
            Highlight(infoTabHL, petTabHL, eggTabHL, skillTreeTabHL);
        }

        public void ShowPet()
        {
            SetActive(false, true, false, false);
            petPanel?.RefreshView();
            Highlight(petTabHL, infoTabHL, eggTabHL, skillTreeTabHL);
        }

        public void ShowEgg()
        {
            SetActive(false, false, true, false);
            eggPanel?.RefreshView();
            Highlight(eggTabHL, infoTabHL, petTabHL, skillTreeTabHL);
        }

        public void ShowSkillTree()
        {
            SetActive(false, false, false, true);
            skillTreePanel?.RefreshView();
            Highlight(skillTreeTabHL, infoTabHL, petTabHL, eggTabHL);
        }

        void SetActive(bool info, bool pet, bool egg, bool skillTree)
        {
            if (infoPanel)       infoPanel.gameObject.SetActive(info);
            if (petPanel)        petPanel.gameObject.SetActive(pet);
            if (eggPanel)        eggPanel.gameObject.SetActive(egg);
            if (skillTreePanel)  skillTreePanel.gameObject.SetActive(skillTree);
        }

        void Highlight(Image activeTab, Image off1, Image off2, Image off3)
        {
            if (activeTab) activeTab.color = kActive;
            if (off1)      off1.color      = kInactive;
            if (off2)      off2.color      = kInactive;
            if (off3)      off3.color      = kInactive;
        }
    }
}
