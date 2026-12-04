using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    public sealed class ProfileV4TabSkin : MonoBehaviour
    {
        public Image[] tabImages = new Image[4];
        public GameObject[] contentPanels = new GameObject[4];
        public Sprite normalSprite;
        public Sprite activeSprite;

        private void LateUpdate()
        {
            if (tabImages == null || contentPanels == null) return;
            for (int i = 0; i < 4 && i < tabImages.Length && i < contentPanels.Length; i++)
            {
                Image image = tabImages[i];
                if (image == null || contentPanels[i] == null) continue;
                bool active = contentPanels[i].activeSelf;
                Sprite expected = active ? activeSprite : normalSprite;
                if (expected != null && image.sprite != expected) image.sprite = expected;
                if (image.color != Color.white) image.color = Color.white;
                Transform dot = image.transform.Find("ActiveDot");
                if (dot != null && dot.gameObject.activeSelf != active)
                    dot.gameObject.SetActive(active);
            }
        }
    }
}
