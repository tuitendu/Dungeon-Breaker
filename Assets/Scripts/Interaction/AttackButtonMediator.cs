using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Gắn vào Attack Button trên UI.
/// Lắng nghe InteractionManager để đổi icon/text khi Player đứng gần NPC.
/// Button.OnClick vẫn gọi Player_Combat.BtnBasic() — logic chuyển hướng ở đó.
/// </summary>
public class AttackButtonMediator : MonoBehaviour
{
    [Header("Icon trên nút (chỉ cần 1 trong 2 hoặc cả 2)")]
    [SerializeField] private GameObject _attackVisual;  // Icon / Text Attack
    [SerializeField] private GameObject _talkVisual;    // Icon / Text Nói chuyện

    [Header("Label (tuỳ chọn)")]
    [SerializeField] private TMP_Text _label;

    private void Start()
    {
        // Dùng Start thay OnEnable để đảm bảo InteractionManager đã Awake
        if (InteractionManager.Instance == null)
        {
            Debug.LogError("[AttackButtonMediator] Không tìm thấy InteractionManager trong Scene!");
            return;
        }
        InteractionManager.Instance.OnInteractableEntered += HandleEntered;
        InteractionManager.Instance.OnInteractableExited  += HandleExited;
    }

    private void OnDestroy()
    {
        if (InteractionManager.Instance == null) return;
        InteractionManager.Instance.OnInteractableEntered -= HandleEntered;
        InteractionManager.Instance.OnInteractableExited  -= HandleExited;
    }

    private void HandleEntered(IInteractable target)
    {
        if (_attackVisual) _attackVisual.SetActive(false);
        if (_talkVisual)   _talkVisual.SetActive(true);
        if (_label)        _label.text = target.InteractLabel;
    }

    private void HandleExited()
    {
        if (_attackVisual) _attackVisual.SetActive(true);
        if (_talkVisual)   _talkVisual.SetActive(false);
        if (_label)        _label.text = "Attack";
    }
}
