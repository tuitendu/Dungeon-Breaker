using System.Collections;
using UnityEngine;

/// <summary>
/// Hiệu ứng Vòng Tròn Thánh Quang Hoàng Kim (Magic Circle Aura) — Skill 2 Transformed (Buff Hoàng Kim).
/// Thiết kế 3 lớp pixel-art nằm đồng bộ với nhân vật Hiệp Sĩ Cao Cấp:
///   - GroundPlane/InnerMagicCircle (Order 40): Vòng phép cổ ngữ xoay thuận + 8 frame lấp lánh
///   - GroundPlane/OuterHalo        (Order 41): Hào quang thánh xoay ngược chiều
///   - SacredSparks                 (Order 52): Đốm thánh quang bay nhẹ quanh vai/kiếm
/// </summary>
public class HolyBuffAuraEffect : MonoBehaviour
{
    [Tooltip("Tốc độ xoay vòng tròn phép (độ/giây). Giá trị âm = xoay ngược kim đồng hồ.")]
    [SerializeField] private float rotateSpeed = 50f;

    [Tooltip("Thời gian Fade Out (giây) trước khi tự hủy.")]
    [SerializeField] private float fadeOutDuration = 0.5f;

    [Header("Multi-Layer Visuals (Tự tìm nếu chưa gán)")]
    [SerializeField] private Transform groundPlane;
    [SerializeField] private Transform innerCircleTransform;
    [SerializeField] private Transform outerHaloTransform;
    [SerializeField] private Transform sacredSparksTransform;

    private Transform _target;
    private float _lifetime;
    private SpriteRenderer[] _renderers;
    private SpriteRenderer _targetRenderer;
    private LineRenderer _lr;
    private float _elapsed;
    private bool _fadingOut;
    private float _alphaMultiplier = 1f;
    private Vector3 _groundBaseScale = new Vector3(1f, 0.65f, 1f);
    private Vector3 _sparksBaseLocalPos = new Vector3(0f, 0.32f, 0f);

    public void Init(Transform target, float duration)
    {
        _target = target;
        _lifetime = Mathf.Max(duration, 0.1f);
        if (_target != null)
        {
            transform.position = _target.position;
            _targetRenderer = _target.GetComponentInChildren<SpriteRenderer>();
        }

        if (groundPlane != null)
            _groundBaseScale = groundPlane.localScale;
        if (sacredSparksTransform != null)
            _sparksBaseLocalPos = sacredSparksTransform.localPosition;

        _renderers = GetComponentsInChildren<SpriteRenderer>(true);
        _lr = GetComponent<LineRenderer>();

        SyncSortingBehindTarget();

        if (_renderers != null && _renderers.Length > 0)
        {
            SetAllRendererAlpha(0f);
            StartCoroutine(IntroRoutine(0.25f));
        }

        if (_lr != null)
        {
            SetLineAlpha(0f);
            StartCoroutine(FadeInLine(0.25f));
        }
    }

    /// <summary>
    /// Fallback procedural bằng LineRenderer vàng nếu chưa gán prefab trong Scene cũ.
    /// </summary>
    public static HolyBuffAuraEffect CreateProcedural(Transform target, float duration)
    {
        GameObject go = new GameObject("HolyBuffAura_Procedural");
        go.transform.position = target != null ? target.position : Vector3.zero;

        LineRenderer lr = go.AddComponent<LineRenderer>();
        lr.loop = true;
        lr.positionCount = 33;
        lr.startWidth = 0.1f;
        lr.endWidth = 0.1f;
        lr.useWorldSpace = false;

        lr.material = new Material(Shader.Find("Sprites/Default"));
        lr.startColor = new Color(1f, 0.85f, 0.2f, 0.9f);
        lr.endColor = new Color(0.3f, 0.9f, 1f, 0.9f);

        const float rx = 1.45f;
        const float ry = 1.05f;
        for (int i = 0; i <= 32; i++)
        {
            float angle = i / 32f * Mathf.PI * 2f;
            lr.SetPosition(i, new Vector3(Mathf.Cos(angle) * rx, -0.18f + Mathf.Sin(angle) * ry, 0f));
        }

        HolyBuffAuraEffect fx = go.AddComponent<HolyBuffAuraEffect>();
        fx.Init(target, duration);
        return fx;
    }

    private void LateUpdate()
    {
        if (_target != null)
            transform.position = _target.position;

        SyncSortingBehindTarget();

        float dt = Time.deltaTime;
        _elapsed += dt;

        if (innerCircleTransform != null)
            innerCircleTransform.Rotate(0f, 0f, rotateSpeed * dt);
        else
            transform.Rotate(0f, 0f, rotateSpeed * dt);

        if (outerHaloTransform != null)
            outerHaloTransform.Rotate(0f, 0f, -rotateSpeed * 0.65f * dt);

        if (sacredSparksTransform != null)
        {
            sacredSparksTransform.Rotate(0f, 0f, rotateSpeed * 0.2f * dt);
            sacredSparksTransform.localPosition = _sparksBaseLocalPos + new Vector3(0f, Mathf.Sin(_elapsed * 3.2f) * 0.08f, 0f);
        }

        if (!_fadingOut && _elapsed >= 0.25f && _renderers != null && _renderers.Length > 0)
        {
            // Nhịp thở ánh sáng nhẹ trong suốt 8s Buff Hoàng Kim
            float pulse = 0.9f + 0.1f * Mathf.Sin(_elapsed * 4.5f);
            SetAllRendererAlpha(_alphaMultiplier * pulse);
        }

        if (!_fadingOut && _elapsed >= _lifetime - fadeOutDuration)
        {
            _fadingOut = true;
            StartCoroutine(FadeOutAndDestroy());
        }
    }

    private IEnumerator IntroRoutine(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            float u = Mathf.Clamp01(t / duration);
            float ease = 1f - (1f - u) * (1f - u);
            _alphaMultiplier = ease;
            SetAllRendererAlpha(ease);

            if (groundPlane != null)
                groundPlane.localScale = _groundBaseScale * Mathf.Lerp(0.55f, 1f, ease);

            yield return null;
        }
        _alphaMultiplier = 1f;
        if (groundPlane != null) groundPlane.localScale = _groundBaseScale;
    }

    private IEnumerator FadeInLine(float duration)
    {
        float t = 0f;
        while (t < duration)
        {
            t += Time.deltaTime;
            SetLineAlpha(Mathf.Clamp01(t / duration));
            yield return null;
        }
    }

    private IEnumerator FadeOutAndDestroy()
    {
        float startAlpha = _alphaMultiplier;
        float t = 0f;
        float dur = Mathf.Max(fadeOutDuration, 0.05f);

        while (t < dur)
        {
            t += Time.deltaTime;
            float alpha = Mathf.Lerp(startAlpha, 0f, t / dur);
            SetAllRendererAlpha(alpha);
            if (_lr != null) SetLineAlpha(alpha);
            yield return null;
        }

        Destroy(gameObject);
    }

    private void SyncSortingBehindTarget()
    {
        if (_targetRenderer == null) return;
        int layerId = _targetRenderer.sortingLayerID;
        int baseOrder = _targetRenderer.sortingOrder;

        if (innerCircleTransform != null)
        {
            var sr = innerCircleTransform.GetComponent<SpriteRenderer>();
            if (sr != null) { sr.sortingLayerID = layerId; sr.sortingOrder = baseOrder - 3; }
        }
        if (outerHaloTransform != null)
        {
            var sr = outerHaloTransform.GetComponent<SpriteRenderer>();
            if (sr != null) { sr.sortingLayerID = layerId; sr.sortingOrder = baseOrder - 2; }
        }
        if (sacredSparksTransform != null)
        {
            var sr = sacredSparksTransform.GetComponent<SpriteRenderer>();
            if (sr != null) { sr.sortingLayerID = layerId; sr.sortingOrder = baseOrder - 1; }
        }
        if (_lr != null)
        {
            _lr.sortingLayerID = layerId;
            _lr.sortingOrder = baseOrder - 2;
        }
    }

    private void SetAllRendererAlpha(float alpha)
    {
        if (_renderers == null) return;
        for (int i = 0; i < _renderers.Length; i++)
        {
            SpriteRenderer sr = _renderers[i];
            if (sr == null) continue;
            Color c = sr.color;
            c.a = alpha;
            sr.color = c;
        }
    }

    private void SetLineAlpha(float alpha)
    {
        if (_lr == null) return;
        Color sc = _lr.startColor; sc.a = alpha; _lr.startColor = sc;
        Color ec = _lr.endColor;   ec.a = alpha; _lr.endColor   = ec;
    }
}
