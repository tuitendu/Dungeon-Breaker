using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using RPG.Pet;

namespace RPG.UI.PetEgg
{
    public class UIPetEggPanel : MonoBehaviour
    {
        [Header("Máy Ấp Trứng UI")]
        [SerializeField] private UIPetEggSlot[] incubatorSlots;

        [Header("Túi Trứng UI")]
        [SerializeField] private Transform eggListContainer;
        [SerializeField] private GameObject eggListItemPrefab;
        [SerializeField] private TMP_Text emptyEggText;

        [Header("Nút Đóng Panel")]
        [SerializeField] private Button closeButton;


        private void Awake()
        {
            if (closeButton != null)
            {
                closeButton.onClick.AddListener(ClosePanel);
            }
        }

        private void OnEnable()
        {
            PetEggInventory inv = Application.isPlaying ? PetEggInventory.EnsureInstance() : PetEggInventory.Instance;
            if (inv != null)
            {
                inv.OnInventoryChanged += RefreshView;
                inv.OnIncubatorUpdated += RefreshIncubatorSlot;
            }
            RefreshView();
        }

        private void OnDisable()
        {
            if (PetEggInventory.Instance != null)
            {
                PetEggInventory.Instance.OnInventoryChanged -= RefreshView;
                PetEggInventory.Instance.OnIncubatorUpdated -= RefreshIncubatorSlot;
            }
        }

        public void OpenPanel()
        {
            gameObject.SetActive(true);
            RefreshView();
        }

        public void ClosePanel()
        {
            gameObject.SetActive(false);
        }

        public void RefreshView()
        {
            RefreshIncubators();
            RefreshEggInventoryList();
        }

        private void RefreshIncubators()
        {
            if (PetEggInventory.Instance == null || incubatorSlots == null) return;

            var slots = PetEggInventory.Instance.IncubatorSlots;
            for (int i = 0; i < incubatorSlots.Length && i < slots.Length; i++)
            {
                if (incubatorSlots[i] != null)
                {
                    incubatorSlots[i].SetupSlot(i, slots[i]);
                }
            }
        }

        private void RefreshIncubatorSlot(int slotIndex)
        {
            if (incubatorSlots != null && slotIndex >= 0 && slotIndex < incubatorSlots.Length)
            {
                if (PetEggInventory.Instance != null && slotIndex < PetEggInventory.Instance.IncubatorSlots.Length)
                {
                    incubatorSlots[slotIndex].SetupSlot(slotIndex, PetEggInventory.Instance.IncubatorSlots[slotIndex]);
                }
            }
        }

        private void RefreshEggInventoryList()
        {
            if (eggListContainer == null) return;

            // Clear old items
            foreach (Transform child in eggListContainer)
            {
                Destroy(child.gameObject);
            }

            if (PetEggInventory.Instance == null || PetEggInventory.Instance.EggInventory.Count == 0)
            {
                if (emptyEggText != null) emptyEggText.gameObject.SetActive(true);
                return;
            }

            if (emptyEggText != null) emptyEggText.gameObject.SetActive(false);

            var eggs = PetEggInventory.Instance.EggInventory;
            for (int i = 0; i < eggs.Count; i++)
            {
                int index = i;
                PetEggData egg = eggs[i];
                if (egg == null) continue;

                GameObject itemObj = eggListItemPrefab != null
                    ? Instantiate(eggListItemPrefab, eggListContainer)
                    : CreateDefaultEggItemUI(egg, eggListContainer);

                // Gán event click để đặt trứng vào máy ấp trống đầu tiên
                Button btn = itemObj.GetComponent<Button>();
                if (btn != null)
                {
                    btn.onClick.AddListener(() => OnSelectEggToIncubate(index));
                }

                // Gán icon / text nếu prefab có
                Image icon = itemObj.transform.Find("Icon")?.GetComponent<Image>();
                if (icon != null && egg.EggIcon != null) icon.sprite = egg.EggIcon;

                TMP_Text nameTxt = itemObj.transform.Find("Name")?.GetComponent<TMP_Text>();
                if (nameTxt != null) nameTxt.text = egg.EggName;
            }
        }

        private void OnSelectEggToIncubate(int eggIndex)
        {
            if (PetEggInventory.Instance == null) return;

            // Tìm máy ấp trống đầu tiên
            var slots = PetEggInventory.Instance.IncubatorSlots;
            int freeSlotIndex = -1;
            for (int i = 0; i < slots.Length; i++)
            {
                if (!slots[i].IsOccupied)
                {
                    freeSlotIndex = i;
                    break;
                }
            }

            if (freeSlotIndex == -1)
            {
                Debug.LogWarning("[UIPetEggPanel] Tất cả 3 máy ấp đều đã đầy! Hãy chờ trứng nở.");
                return;
            }

            PetEggInventory.Instance.PlaceEggInIncubator(eggIndex, freeSlotIndex);
        }

        private GameObject CreateDefaultEggItemUI(PetEggData egg, Transform parent)
        {
            GameObject obj = new GameObject($"EggItem_{egg.EggName}", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image), typeof(Button));
            obj.transform.SetParent(parent, false);

            Image img = obj.GetComponent<Image>();
            img.sprite = egg.EggIcon;

            return obj;
        }
    }
}
