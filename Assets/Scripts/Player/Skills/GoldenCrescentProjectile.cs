using UnityEngine;

/// <summary>
/// Đạn Sóng Kích Hoàng Kim — Skill 1 của Hiệp Sĩ Cao Cấp sau Chuyển Dạng.
/// Gắn script này lên Prefab GoldenCrescentProjectile.
///
/// Setup Prefab:
///   GoldenCrescentProjectile (root)
///     - Rigidbody2D: Body Type = Kinematic
///     - CapsuleCollider2D: IsTrigger = true
///     - SpriteRenderer (Sprite Sheet Sóng Kiếm Vàng)
///     - Animator (clip chạy animation sóng kiếm)
///     - GoldenCrescentProjectile (script này)
/// </summary>
public class GoldenCrescentProjectile : MonoBehaviour
{
    private Vector2 _dir;
    private float   _speed;
    private int     _damage;
    private float   _maxRange;
    private Vector2 _startPos;
    private LayerMask _hitLayer;

    /// <summary>Khởi tạo đạn sóng kiếm — gọi ngay sau Instantiate.</summary>
    public void Init(Vector2 direction, float speed, int damage, float maxRange, string hitLayerName = "Enemy")
    {
        _dir      = direction.normalized;
        _speed    = speed;
        _damage   = damage;
        _maxRange = maxRange;
        _startPos = transform.position;
        _hitLayer = LayerMask.GetMask(hitLayerName);

        // Xoay Sprite theo hướng bắn
        float angle = Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg;
        transform.rotation = Quaternion.AngleAxis(angle, Vector3.forward);
    }

    private void Update()
    {
        // Di chuyển về phía trước
        transform.Translate(_dir * _speed * Time.deltaTime, Space.World);

        // Tự hủy khi hết tầm
        if (Vector2.Distance(_startPos, transform.position) >= _maxRange)
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        EnemyStats enemy = other.GetComponent<EnemyStats>();
        if (enemy == null) return;

        enemy.TakeDamage(_damage);
        Debug.Log($"[GoldenCrescent] Chém quái {other.name}: -{_damage} HP");
        // Sóng kiếm vàng XUYÊN QUA quái, không hủy khi chạm
        // Nếu muốn hủy khi chạm, bỏ comment dòng dưới:
        // Destroy(gameObject);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.9f, 0f, 0.5f);
        Gizmos.DrawWireSphere(_startPos, _maxRange);
    }
}
