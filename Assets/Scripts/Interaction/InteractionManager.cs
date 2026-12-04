using System;
using UnityEngine;

/// <summary>
/// Singleton theo dõi IInteractable gần Player nhất.
/// Thay thế _nearbyQuestBoard / _nearbyShop pattern trong Player_Combat.
/// Đặt vào một GameObject rỗng trong Scene (hoặc cùng GameObject với DialogueManager).
/// </summary>
public class InteractionManager : MonoBehaviour
{
    public static InteractionManager Instance { get; private set; }

    public event Action<IInteractable> OnInteractableEntered;
    public event Action                OnInteractableExited;

    private IInteractable _current;
    public  IInteractable Current => _current;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        DontDestroyOnLoad(gameObject);
    }

    /// <summary>Gọi bởi NPCController khi Player bước vào Trigger.</summary>
    public void Register(IInteractable target)
    {
        _current = target;
        OnInteractableEntered?.Invoke(target);
    }

    /// <summary>Gọi bởi NPCController khi Player rời khỏi Trigger.</summary>
    public void Unregister(IInteractable target)
    {
        if (_current != target) return;
        _current = null;
        OnInteractableExited?.Invoke();
    }

    /// <summary>Gọi bởi Player_Combat.BtnBasic() khi đang ở chế độ Interact.</summary>
    public void TriggerInteract()
    {
        _current?.Interact();
    }
}
