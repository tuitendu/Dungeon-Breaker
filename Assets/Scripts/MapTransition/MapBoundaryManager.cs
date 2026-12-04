using System.Collections;
using UnityEngine;
using Unity.Cinemachine;

/// <summary>
/// Quản lý giới hạn bản đồ (Map Boundary) và cấu hình Camera Confiner cho từng Scene riêng biệt.
/// Sử dụng [ExecuteAlways] để tự động phát hiện thay đổi điểm Collider trong Scene View ngay thời gian thực
/// và tự động làm mới bộ đệm (Invalidate Cache) cho CinemachineConfiner2D mà không cần bấm tay.
/// </summary>
[ExecuteAlways]
[DefaultExecutionOrder(-50)]
public class MapBoundaryManager : MonoBehaviour
{
    public static MapBoundaryManager Current { get; private set; }

    [Header("=== Cấu Hình Giới Hạn Bản Đồ ===")]
    [Tooltip("Collider2D giới hạn bản đồ (PolygonCollider2D, CompositeCollider2D, BoxCollider2D). Nếu để trống, script sẽ tự động tìm đối tượng có tên chứa 'Boundary' trong Scene.")]
    [SerializeField] private Collider2D boundaryCollider;

    [Tooltip("Điểm xuất hiện/hồi sinh mặc định của Scene này (tùy chọn). Nếu để trống, script sẽ tự động tìm GameObject 'SpawnPoint'.")]
    [SerializeField] private Transform defaultSpawnPoint;

    [Header("=== Tự Động Gán Camera ===")]
    [Tooltip("Tự động tìm CinemachineConfiner2D, gán boundary và xóa cache khi Scene bắt đầu.")]
    [SerializeField] private bool autoApplyOnStart = true;

    public Collider2D BoundaryCollider => boundaryCollider;
    public Transform DefaultSpawnPoint => defaultSpawnPoint;

    private int lastColliderHash = 0;

    private void Awake()
    {
        Current = this;
        AutoResolveReferences();
    }

    private void OnEnable()
    {
        Current = this;
        AutoResolveReferences();
        if (autoApplyOnStart)
        {
            ApplyBoundaryToCamera();
        }
    }

    private void Start()
    {
        if (autoApplyOnStart)
        {
            ApplyBoundaryToCamera();
        }
    }

    private void Update()
    {
        // Tự động kiểm tra xem bạn có vừa kéo sửa điểm PolygonCollider2D trong Scene View không
        if (boundaryCollider != null)
        {
            int currentHash = GetColliderStateHash();
            if (currentHash != lastColliderHash)
            {
                lastColliderHash = currentHash;
                ApplyConfinerInstant();
            }
        }
    }

    private void OnDestroy()
    {
        if (Current == this)
        {
            Current = null;
        }
    }

#if UNITY_EDITOR
    private void OnValidate()
    {
        AutoResolveReferences();
    }
#endif

    /// <summary>
    /// Tính toán hash trạng thái các đỉnh và toạ độ của Collider để phát hiện khi người dùng vừa chỉnh sửa.
    /// </summary>
    private int GetColliderStateHash()
    {
        if (boundaryCollider == null) return 0;

        unchecked
        {
            int hash = 17;
            hash = hash * 31 + boundaryCollider.transform.position.GetHashCode();
            hash = hash * 31 + boundaryCollider.transform.lossyScale.GetHashCode();
            hash = hash * 31 + boundaryCollider.bounds.GetHashCode();

            if (boundaryCollider is PolygonCollider2D poly)
            {
                hash = hash * 31 + poly.pathCount;
                for (int p = 0; p < poly.pathCount; p++)
                {
                    Vector2[] path = poly.GetPath(p);
                    hash = hash * 31 + path.Length;
                    for (int i = 0; i < path.Length; i++)
                    {
                        hash = hash * 31 + path[i].GetHashCode();
                    }
                }
            }
            return hash;
        }
    }

    /// <summary>
    /// Tự động tìm kiếm Boundary Collider và SpawnPoint nếu chưa được gán trong Inspector.
    /// </summary>
    public void AutoResolveReferences()
    {
        // 1. Tự tìm Boundary Collider
        if (boundaryCollider == null)
        {
            boundaryCollider = GetComponent<Collider2D>();

            if (boundaryCollider == null)
            {
                Collider2D[] allColliders = FindObjectsByType<Collider2D>(FindObjectsSortMode.None);
                foreach (var col in allColliders)
                {
                    if (col.gameObject.scene != gameObject.scene) continue;

                    string nameLower = col.gameObject.name.ToLower();
                    if (nameLower.Contains("boundary") || nameLower.Contains("confiner") || nameLower.Contains("border"))
                    {
                        boundaryCollider = col;
                        break;
                    }
                }
            }
        }

        // 2. Tự tìm Default Spawn Point
        if (defaultSpawnPoint == null)
        {
            SceneSpawnPoint spawn = FindFirstObjectByType<SceneSpawnPoint>();
            if (spawn != null && spawn.gameObject.scene == gameObject.scene)
            {
                defaultSpawnPoint = spawn.transform;
            }
            else
            {
                GameObject spawnObj = GameObject.Find("SpawnPoint") ?? GameObject.Find("Spawn_Point");
                if (spawnObj != null && spawnObj.scene == gameObject.scene)
                {
                    defaultSpawnPoint = spawnObj.transform;
                }
            }
        }
    }

    /// <summary>
    /// Gán Collider giới hạn vào Cinemachine Confiner 2D, xóa Cache và bảo đảm Camera bám theo Player.
    /// </summary>
    [ContextMenu("🔄 Force Apply Boundary & Invalidate Cache")]
    public void ApplyBoundaryToCamera()
    {
        AutoResolveReferences();

        if (boundaryCollider == null)
        {
            return;
        }

        if (Application.isPlaying)
        {
            StopAllCoroutines();
            StartCoroutine(ApplyCameraConfinerRoutine());
        }
        else
        {
            ApplyConfinerInstant();
        }
    }

    private IEnumerator ApplyCameraConfinerRoutine()
    {
        ApplyConfinerInstant();
        yield return new WaitForEndOfFrame();
        ApplyConfinerInstant();
        yield return null;
        ApplyConfinerInstant();
    }

    public void ApplyConfinerInstant()
    {
        if (boundaryCollider == null) return;

        CinemachineConfiner2D confiner = FindFirstObjectByType<CinemachineConfiner2D>();
        if (confiner == null) return;

        // Force gán và xóa cache
        confiner.BoundingShape2D = boundaryCollider;
        confiner.InvalidateBoundingShapeCache();

        PlayerStats player = FindFirstObjectByType<PlayerStats>();
        CinemachineCamera cam = confiner.GetComponent<CinemachineCamera>();
        if (cam != null && player != null)
        {
            if (cam.Target.TrackingTarget == null)
            {
                cam.Target.TrackingTarget = player.transform;
            }

            if (Application.isPlaying)
            {
                cam.ForceCameraPosition(player.transform.position, cam.transform.rotation);
            }
        }
    }

    /// <summary>
    /// Kiểm tra xem một tọa độ có nằm trong phạm vi giới hạn của bản đồ hay không.
    /// </summary>
    public bool IsInsideBoundary(Vector2 point)
    {
        if (boundaryCollider == null) return true;
        return boundaryCollider.OverlapPoint(point);
    }
}
