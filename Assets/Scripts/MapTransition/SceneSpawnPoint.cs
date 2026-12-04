using UnityEngine;

public class SceneSpawnPoint : MonoBehaviour
{
    [Header("Spawn Config")]
    [Tooltip("ID duy nhất của điểm xuất hiện này để MapTransitionPoint từ cảnh khác có thể nhắm tới.")]
    [SerializeField] public string spawnPointID;

    private void OnDrawGizmos()
    {
        // Vẽ vòng tròn và hướng chỉ thị trong Editor để dễ quan sát vị trí spawn
        Gizmos.color = Color.green;
        Gizmos.DrawWireSphere(transform.position, 0.5f);
        
        // Vẽ mũi tên chỉ hướng hướng lên (hoặc hướng nhìn mặc định)
        Vector3 arrowDirection = transform.up * 0.8f;
        Gizmos.DrawLine(transform.position, transform.position + arrowDirection);
        
        // Vẽ đầu mũi tên
        Vector3 right = Quaternion.LookRotation(Vector3.forward) * Quaternion.Euler(0, 0, 135) * arrowDirection * 0.3f;
        Vector3 left = Quaternion.LookRotation(Vector3.forward) * Quaternion.Euler(0, 0, -135) * arrowDirection * 0.3f;
        Gizmos.DrawLine(transform.position + arrowDirection, transform.position + arrowDirection + right);
        Gizmos.DrawLine(transform.position + arrowDirection, transform.position + arrowDirection + left);
    }
}
