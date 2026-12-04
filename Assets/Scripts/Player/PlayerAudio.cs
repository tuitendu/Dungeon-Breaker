using UnityEngine;

/// <summary>
/// PlayerAudio — Gắn vào Player prefab.
/// Footstep dùng AudioSource riêng (không qua pool) → không chồng lằn.
/// Các SFX khác đi qua AudioManager pool.
/// </summary>
[RequireComponent(typeof(AudioSource))]
public class PlayerAudio : MonoBehaviour
{
    [Header("── Di chuyển (SFX)")]
    [Tooltip("Tiếng bước chân. Phát mỗi 0.35s khi di chuyển.")]
    public AudioClip footstepClip;

    [Header("── Chiến đấu (SFX) — Dạng Thường")]
    [Tooltip("Đánh thường (kiếm / cung / phép).")]
    public AudioClip basicAttackClip;
    [Tooltip("Khi dùng Skill 1.")]
    public AudioClip skill1Clip;
    [Tooltip("Khi dùng Skill 2.")]
    public AudioClip skill2Clip;
    [Tooltip("Khi dùng Skill 3.")]
    public AudioClip skill3Clip;
    [Tooltip("Khi dùng Skill 4.")]
    public AudioClip skill4Clip;

    [Header("── Chiến đấu (SFX) — Dạng Chuyển Dạng (Hiệp Sĩ Cao Cấp)")]
    [Tooltip("Đánh thường sau chuyển dạng (để trống = dùng clip dạng thường).")]
    public AudioClip basicAttackTransformedClip;
    [Tooltip("Skill 1 — Sóng Kích Hoàng Kim (để trống = dùng clip dạng thường).")]
    public AudioClip skill1TransformedClip;
    [Tooltip("Skill 2 — Buff Hoàng Kim (để trống = dùng clip dạng thường).")]
    public AudioClip skill2TransformedClip;
    [Tooltip("Skill 3 — Cự Kiếm Giáng Thế (để trống = dùng clip dạng thường).")]
    public AudioClip skill3TransformedClip;
    [Tooltip("Skill 4 — Siêu Trảm Kích (để trống = dùng clip dạng thường).")]
    public AudioClip skill4TransformedClip;

    [Header("── Trạng thái (SFX)")]
    [Tooltip("Bị quái đánh trúng.")]
    public AudioClip takeDamageClip;
    [Tooltip("Khi HP = 0, player chết.")]
    public AudioClip deathClip;
    [Tooltip("Dùng potion / hồi máu.")]
    public AudioClip healClip;
    [Tooltip("Nhặt item rơi.")]
    public AudioClip pickupClip;
    [Tooltip("Trang bị item.")]
    public AudioClip equipClip;

    // ─── Footstep AudioSource riêng ───────────────────────────────────────────
    private AudioSource _footstepSrc;

    // ─── Skill3 Loop AudioSource riêng ───────────────────────────────────────
    // loop = true → phát đến khi StopSkill3() được gọi (hết spinDuration)
    private AudioSource _skill3Src;

    void Awake()
    {
        // Footstep source (AudioSource do [RequireComponent] đã tạo)
        _footstepSrc              = GetComponent<AudioSource>();
        _footstepSrc.loop         = false;
        _footstepSrc.playOnAwake  = false;
        _footstepSrc.spatialBlend = 0f;

        // Skill3 source — thêm 1 AudioSource mới trên cùng GameObject
        _skill3Src              = gameObject.AddComponent<AudioSource>();
        _skill3Src.loop         = true;   // ← loop đến khi Stop
        _skill3Src.playOnAwake  = false;
        _skill3Src.spatialBlend = 0f;
    }

    // ─── Public API — gọi từ Player_Combat, PlayerStats, Playermove ──────────

    // Di chuyển
    /// <summary>
    /// Gọi từ Playermove.Update() mỗi frame khi đang di chuyển.
    /// Guard isPlaying → clip 3-nhịp (0.3s) tự xong rồi mới phát lại.
    /// Không bao giờ chồng lằn.
    /// </summary>
    public void TickFootstep()
    {
        if (footstepClip == null || _footstepSrc.isPlaying) return;

        _footstepSrc.clip   = footstepClip;
        _footstepSrc.volume = AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume * 0.7f
            : 0.7f;
        _footstepSrc.Play();
    }

    public void StopFootstep()
    {
        if (_footstepSrc != null && _footstepSrc.isPlaying)
            _footstepSrc.Stop();
    }

    // Chiến đấu — Dạng Thường
    public void PlayBasicAttack() => Play(basicAttackClip);
    public void PlaySkill1()      => Play(skill1Clip);
    public void PlaySkill2()      => Play(skill2Clip);
    public void PlaySkill4()      => Play(skill4Clip);

    // Chiến đấu — Dạng Chuyển Dạng
    // Nếu clip transformed chưa gán → fallback về clip dạng thường
    public void PlayBasicAttackTransformed() => Play(basicAttackTransformedClip ?? basicAttackClip);
    public void PlaySkill1Transformed()      => Play(skill1TransformedClip  ?? skill1Clip);
    public void PlaySkill2Transformed()      => Play(skill2TransformedClip  ?? skill2Clip);
    public void PlaySkill4Transformed()      => Play(skill4TransformedClip  ?? skill4Clip);

    // Helper: tự chọn đúng clip theo isTransformed
    public void PlayBasicAttackAuto(bool transformed) { if (transformed) PlayBasicAttackTransformed(); else PlayBasicAttack(); }
    public void PlaySkill1Auto(bool transformed)      { if (transformed) PlaySkill1Transformed();      else PlaySkill1(); }
    public void PlaySkill2Auto(bool transformed)      { if (transformed) PlaySkill2Transformed();      else PlaySkill2(); }
    public void PlaySkill3Auto(bool transformed)      { if (transformed) PlaySkill3Transformed();      else PlaySkill3(); }
    public void PlaySkill4Auto(bool transformed)      { if (transformed) PlaySkill4Transformed();      else PlaySkill4(); }

    /// <summary>Bắt đầu loop clip skill3 — gọi khi Skill3 kích hoạt.</summary>
    public void PlaySkill3()
    {
        PlaySkill3Internal(skill3Clip);
    }

    /// <summary>Phát SFX 1 lần cho skill3 Transformed (Thánh Kiếm Giáng Thế) — không lặp lại.</summary>
    public void PlaySkill3Transformed()
    {
        StopSkill3(); // Stop any previous looping skill3 sound
        AudioClip clip = skill3TransformedClip ?? skill3Clip;
        Play(clip);
    }

    private void PlaySkill3Internal(AudioClip clip)
    {
        if (clip == null) return;
        _skill3Src.clip   = clip;
        _skill3Src.volume = AudioManager.Instance != null
            ? AudioManager.Instance.sfxVolume
            : 1f;
        _skill3Src.Play();
    }

    /// <summary>Dừng loop skill3 — gọi khi SpinCooldownRoutine kết thúc.</summary>
    public void StopSkill3()
    {
        if (_skill3Src.isPlaying) _skill3Src.Stop();
    }

    // Trạng thái
    public void PlayTakeDamage()  => Play(takeDamageClip);
    public void PlayDeath()       => Play(deathClip);
    public void PlayHeal()        => Play(healClip);
    public void PlayPickup()      => Play(pickupClip);
    public void PlayEquip()       => Play(equipClip);

    // ─── Internal helper ──────────────────────────────────────────────────────
    private void Play(AudioClip clip, float vol = 1f)
    {
        if (AudioManager.Instance != null)
            AudioManager.Instance.PlaySFX(clip, vol);
    }
}
