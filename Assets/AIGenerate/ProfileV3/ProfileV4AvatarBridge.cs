using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace RPG.UI.Profile
{
    public sealed class ProfileV4AvatarBridge : MonoBehaviour
    {
        public Image portrait;
        private SpriteRenderer source;
        private int retryFrames;

        private void LateUpdate()
        {
            if (portrait == null) return;
            if (source == null)
            {
                if (++retryFrames % 90 != 1) return;
                var player = FindFirstObjectByType<PlayerStats>();
                if (player == null) return;
                source = player.GetComponent<SpriteRenderer>();
                if (source == null) source = player.GetComponentInChildren<SpriteRenderer>(true);
            }
            if (source != null && source.sprite != null && portrait.sprite != source.sprite)
            {
                portrait.sprite = source.sprite;
                portrait.color = Color.white;
                portrait.preserveAspect = true;
            }
        }
    }
}
