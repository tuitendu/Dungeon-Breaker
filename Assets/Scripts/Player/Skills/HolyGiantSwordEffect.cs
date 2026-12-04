using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hiệu ứng Thánh Kiếm Giáng Thế (Skill 3 Transformed - Ultimate).
/// Kết cấu đa tầng đồng bộ với Hiệp Sĩ Cao Cấp:
///   - GroundPlane/TargetSeal      (Order -3): Vòng ấn AoE định vị mục tiêu (xoay + co lại khóa tâm trước khi nổ)
///   - GroundPlane/ImpactShockwave (Order -2): Vòng chấn động bùng nổ tại thời điểm cắm kiếm
///   - DivineBeam                  (Order 18): Cột thánh quang giáng từ trời cao
///   - SwordVisual                 (Order 20): Đại Thánh Kiếm giáng từ trên cao cắm xuống tâm vòng ấn
/// </summary>
public class HolyGiantSwordEffect : MonoBehaviour
{
    private int       _damage;
    private float     _radius;
    private float     _stunDuration;
    private LayerMask _enemyLayer;

    [Tooltip("Delay trước khi vùng nổ kích hoạt (khớp với frame kiếm cắm xuống đất)")]
    [SerializeField] private float impactDelay = 0.4f;

    [Tooltip("Tổng thời gian tồn tại Prefab trước khi tự huỷ")]
    [SerializeField] private float lifetime = 1.5f;

    [Tooltip("Thời gian mờ dần trước khi kết thúc")]
    [SerializeField] private float fadeOutDuration = 0.35f;

    [Tooltip("Độ cao khởi điểm so với vị trí cắm đất của đại kiếm")]
    [SerializeField] private float dropHeightOffset = 2.75f;

    [Header("Multi-Layer Visuals (Tự tìm nếu chưa gán)")]
    [SerializeField] private Transform groundPlane;
    [SerializeField] private Transform targetSeal;
    [SerializeField] private Transform impactShockwave;
    [SerializeField] private Transform divineBeam;
    [SerializeField] private Transform swordVisual;

    private SpriteRenderer _sealRenderer;
    private SpriteRenderer _shockwaveRenderer;
    private SpriteRenderer _beamRenderer;
    private SpriteRenderer _swordRenderer;
    private Vector3 _swordLandLocalPos = new Vector3(0f, 1.46f, 0f);
    private float _sealBaseScale = 1.6f;

    /// <summary>Khởi tạo thông số — gọi ngay sau Instantiate.</summary>
    public void Init(int damage, float radius, float stunDuration, LayerMask enemyLayer)
    {
        _damage       = damage;
        _radius       = Mathf.Max(radius, 0.5f);
        _stunDuration = stunDuration;
        _enemyLayer   = enemyLayer;

        ResolveVisualRefs();
        StartCoroutine(ImpactRoutine());
    }

    private void ResolveVisualRefs()
    {
        if (groundPlane == null) groundPlane = transform.Find("GroundPlane");
        if (targetSeal == null)
            targetSeal = groundPlane != null ? groundPlane.Find("TargetSeal") : transform.Find("TargetSeal");
        if (impactShockwave == null)
            impactShockwave = groundPlane != null ? groundPlane.Find("ImpactShockwave") : transform.Find("ImpactShockwave");
        if (divineBeam == null) divineBeam = transform.Find("DivineBeam");
        if (swordVisual == null) swordVisual = transform.Find("SwordVisual");

        if (targetSeal != null) _sealRenderer = targetSeal.GetComponent<SpriteRenderer>();
        if (impactShockwave != null) _shockwaveRenderer = impactShockwave.GetComponent<SpriteRenderer>();
        if (divineBeam != null) _beamRenderer = divineBeam.GetComponent<SpriteRenderer>();
        if (swordVisual != null)
        {
            _swordRenderer = swordVisual.GetComponent<SpriteRenderer>();
            _swordLandLocalPos = swordVisual.localPosition;
        }

        // Quy chuẩn kích thước vòng ấn theo bán kính AoE thực tế (~4 world units at PPU 16)
        _sealBaseScale = Mathf.Clamp(_radius * 0.40f, 0.85f, 2.2f);
    }

    private IEnumerator ImpactRoutine()
    {
        float delay = Mathf.Max(impactDelay, 0.05f);

        // Phase 1: Kiếm giáng từ trời cao + Vòng ấn co lại khóa mục tiêu
        float elapsed = 0f;
        while (elapsed < delay)
        {
            elapsed += Time.deltaTime;
            float u = Mathf.Clamp01(elapsed / delay);
            float accel = u * u;

            if (swordVisual != null)
            {
                float y = Mathf.Lerp(_swordLandLocalPos.y + dropHeightOffset, _swordLandLocalPos.y, accel);
                swordVisual.localPosition = new Vector3(_swordLandLocalPos.x, y, _swordLandLocalPos.z);
                SetAlpha(_swordRenderer, Mathf.Lerp(0.35f, 1f, Mathf.Clamp01(u * 2.2f)));
            }

            if (targetSeal != null)
            {
                float s = _sealBaseScale * Mathf.Lerp(1.32f, 1f, u);
                targetSeal.localScale = new Vector3(s, s, 1f);
                targetSeal.Rotate(0f, 0f, 95f * Time.deltaTime);
                SetAlpha(_sealRenderer, Mathf.Lerp(0.25f, 0.95f, Mathf.Clamp01(u * 1.5f)));
            }

            if (divineBeam != null)
            {
                float bx = Mathf.Lerp(0.28f, 0.65f, u);
                divineBeam.localScale = new Vector3(bx, 1.5f, 1f);
                SetAlpha(_beamRenderer, Mathf.Lerp(0.05f, 0.42f, u));
            }

            if (_shockwaveRenderer != null)
                SetAlpha(_shockwaveRenderer, 0f);

            yield return null;
        }

        // Khoảnh khắc va chạm mặt đất — Kích hoạt AoE
        if (swordVisual != null)
            swordVisual.localPosition = _swordLandLocalPos;

        ApplyAoEDamage();

        // Phase 2: Sóng xung kích bùng nổ + Cột thánh quang lóe sáng + Độ rung kiếm cắm đất
        float postDuration = Mathf.Max(lifetime - delay, 0.2f);
        float fadeDur = Mathf.Clamp(fadeOutDuration, 0.1f, postDuration * 0.65f);
        float shockDuration = Mathf.Min(0.45f, postDuration * 0.65f);
        float postElapsed = 0f;

        while (postElapsed < postDuration)
        {
            postElapsed += Time.deltaTime;

            // Nhún kiếm cắm đất + rung nhẹ trong 0.16s đầu sau va chạm
            if (swordVisual != null)
            {
                float shakeX = 0f;
                float bounceY = 0f;
                if (postElapsed < 0.16f)
                {
                    float decay = 1f - (postElapsed / 0.16f);
                    shakeX = Mathf.Sin(postElapsed * 95f) * 0.055f * decay;
                    bounceY = -Mathf.Sin((postElapsed / 0.16f) * Mathf.PI) * 0.09f;
                }
                swordVisual.localPosition = new Vector3(_swordLandLocalPos.x + shakeX, _swordLandLocalPos.y + bounceY, _swordLandLocalPos.z);
            }

            // Vòng xung kích tỏa rộng trong 0.45s
            if (impactShockwave != null)
            {
                float swU = Mathf.Clamp01(postElapsed / shockDuration);
                float swEase = 1f - (1f - swU) * (1f - swU);
                float swScale = _sealBaseScale * Mathf.Lerp(0.32f, 1.38f, swEase);
                impactShockwave.localScale = new Vector3(swScale, swScale, 1f);
                SetAlpha(_shockwaveRenderer, (1f - swU) * 0.95f);
            }

            // Cột ánh sáng trời lóe cực đại rồi tan dần
            if (divineBeam != null)
            {
                float beamU = Mathf.Clamp01(postElapsed / (postDuration * 0.72f));
                float bx = Mathf.Lerp(1.65f, 0.85f, beamU);
                divineBeam.localScale = new Vector3(bx, Mathf.Lerp(1.65f, 1.35f, beamU), 1f);
                SetAlpha(_beamRenderer, (1f - beamU) * 0.92f);
            }

            // Vòng ấn giữ dưới chân và mờ dần cuối thời gian
            float remaining = postDuration - postElapsed;
            float fadeAlpha = remaining < fadeDur ? Mathf.Clamp01(remaining / fadeDur) : 1f;

            if (targetSeal != null)
            {
                targetSeal.Rotate(0f, 0f, -35f * Time.deltaTime);
                SetAlpha(_sealRenderer, 0.92f * fadeAlpha);
            }
            if (_swordRenderer != null)
                SetAlpha(_swordRenderer, fadeAlpha);

            yield return null;
        }

        Destroy(gameObject);
    }

    private void ApplyAoEDamage()
    {
        Collider2D[] hits = Physics2D.OverlapCircleAll(transform.position, _radius, _enemyLayer);
        HashSet<EnemyStats> damaged = new HashSet<EnemyStats>();

        foreach (var hit in hits)
        {
            if (hit == null) continue;
            EnemyStats enemyStats = hit.GetComponent<EnemyStats>() ?? hit.GetComponentInParent<EnemyStats>();
            if (enemyStats != null && damaged.Add(enemyStats))
            {
                enemyStats.TakeDamage(_damage);
            }
        }
    }

    private static void SetAlpha(SpriteRenderer sr, float alpha)
    {
        if (sr == null) return;
        Color c = sr.color;
        c.a = Mathf.Clamp01(alpha);
        sr.color = c;
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 0.85f, 0.1f, 0.6f);
        Gizmos.DrawWireSphere(transform.position, _radius > 0 ? _radius : 4f);
    }
}
