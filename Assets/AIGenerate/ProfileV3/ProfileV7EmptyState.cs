using UnityEngine;

namespace RPG.UI.Profile
{
    /// <summary>
    /// Purely visual placeholders for the UI_ProfilePanel V7 skin.
    /// Hides each placeholder as soon as its data-driven rows/slots exist.
    /// Does not modify PetManager or gameplay state.
    /// </summary>
    public sealed class ProfileV7EmptyState : MonoBehaviour
    {
        [SerializeField] Transform bonusContent;
        [SerializeField] Transform petListContent;
        [SerializeField] GameObject bonusEmptyView;
        [SerializeField] GameObject petListEmptyView;

        static bool HasVisibleChildren(Transform content)
        {
            if (content == null) return false;
            foreach (Transform child in content)
            {
                if (child.gameObject.activeSelf) return true;
            }
            return false;
        }

        void OnEnable() => UpdateStates();

        void LateUpdate() => UpdateStates();

        void UpdateStates()
        {
            if (bonusEmptyView != null)
            {
                bool empty = !HasVisibleChildren(bonusContent);
                if (bonusEmptyView.activeSelf != empty)
                    bonusEmptyView.SetActive(empty);
            }
            if (petListEmptyView != null)
            {
                bool empty = !HasVisibleChildren(petListContent);
                if (petListEmptyView.activeSelf != empty)
                    petListEmptyView.SetActive(empty);
            }
        }
    }
}
