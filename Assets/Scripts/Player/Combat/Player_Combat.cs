using UnityEngine;
using UnityEngine.UI;
using System.Collections;

public class Player_Combat : MonoBehaviour
{
    private Player_CombatBase combat;
    private Animator anim;

    private bool basicOnCD;
    private bool skill1OnCD;
    private bool skill2OnCD;
    private bool skill3OnCD;
    private bool skill4OnCD;

    // Cơ chế Global Cooldown (Khoá các action khác khi đang ra chiêu)
    private bool isActionLocked;
    public float actionLockTime = 0.5f;

    // ===== SHOP HOOK =====
    // NPC Shop sẽ đăng ký vào đây khi player bước vào vùng trigger
    private NPC_Shop _nearbyShop = null;

    /// <summary>Được gọi bởi NPC_Shop khi player bước vào vùng trigger</summary>
    public void RegisterNearbyShop(NPC_Shop shop)
    {
        _nearbyShop = shop;
        Debug.Log("[Player_Combat] Đã đăng ký NPC Shop gần đây");
    }

    /// <summary>Được gọi bởi NPC_Shop khi player bước ra khỏi vùng trigger</summary>
    public void UnregisterNearbyShop(NPC_Shop shop)
    {
        if (_nearbyShop == shop)
        {
            _nearbyShop = null;
            Debug.Log("[Player_Combat] Đã huỷ đăng ký NPC Shop");
        }
    }

    // ===== TELEPORT NPC HOOK =====
    private NPCTeleportInteraction _nearbyTeleportNPC = null;

    /// <summary>Được gọi bởi NPCTeleportInteraction khi player bước vào vùng trigger</summary>
    public void RegisterNearbyTeleportNPC(NPCTeleportInteraction npc)
    {
        _nearbyTeleportNPC = npc;
        Debug.Log("[Player_Combat] Đã đăng ký NPC Dịch Chuyển gần đây");
    }

    /// <summary>Được gọi bởi NPCTeleportInteraction khi player bước ra khỏi vùng trigger</summary>
    public void UnregisterNearbyTeleportNPC(NPCTeleportInteraction npc)
    {
        if (_nearbyTeleportNPC == npc)
        {
            _nearbyTeleportNPC = null;
            Debug.Log("[Player_Combat] Đã huỷ đăng ký NPC Dịch Chuyển");
        }
    }

    // ===== QUEST BOARD HOOK =====
    private QuestGiverNPC _nearbyQuestBoard = null;

    public void RegisterNearbyQuestBoard(QuestGiverNPC board)
    {
        _nearbyQuestBoard = board;
        Debug.Log("[Player_Combat] Đã đăng ký Quest Board gần đây");
    }

    public void UnregisterNearbyQuestBoard(QuestGiverNPC board)
    {
        if (_nearbyQuestBoard == board)
        {
            _nearbyQuestBoard = null;
            Debug.Log("[Player_Combat] Đã huỷ đăng ký Quest Board");
        }
    }

    [Header("UI")]
    public Image basicFill;
    public Image skill1Fill;
    public Image skill2Fill;
    public Image skill3Fill;
    public Image skill4Fill;

    private PlayerAudio _audio;

    private void Awake()
    {
        combat = GetComponent<Player_CombatBase>();
        anim   = GetComponent<Animator>();
        _audio = GetComponent<PlayerAudio>();

        // Install the circular 2-form skill icons without changing button/cooldown wiring.
        if (GetComponent<PlayerSkillIconSwitcher>() == null)
            gameObject.AddComponent<PlayerSkillIconSwitcher>();

        if (combat == null)
            Debug.LogError("Không tìm thấy Player_CombatBase");
    }

    // ===== BASIC =====
    private void FaceNearestEnemy()
    {
        if (combat == null) return;
        
        // Quét quái trong bán kính 10 đơn vị
        Collider2D[] cols = Physics2D.OverlapCircleAll(transform.position, 10f, combat.enemyLayer);
        if (cols.Length == 0) return;

        Transform nearest = null;
        float minDist = float.MaxValue;

        foreach (var c in cols)
        {
            float d = Vector2.Distance(transform.position, c.transform.position);
            if (d < minDist)
            {
                minDist = d;
                nearest = c.transform;
            }
        }

        if (nearest != null)
        {
            PlayerMove pm = GetComponent<PlayerMove>();
            // Ép Player nhìn về hướng con quái gần nhất
            if (pm != null) pm.FaceDirection(nearest.position - transform.position);
        }
    }

    private void ClearCombatTriggers()
    {
        if (anim == null) return;
        anim.ResetTrigger("IsAttackBase");
        anim.ResetTrigger("IsSkill1");
        anim.ResetTrigger("IsSkill2");
        anim.ResetTrigger("IsSkill3");
        anim.ResetTrigger("IsSkill4");
    }

    private bool IsPlayingHurt()
    {
        if (anim == null) return false;
        // Kiểm tra xem có đang ở chuỗi animation Hurt không
        return anim.GetCurrentAnimatorStateInfo(0).IsName("Hurt") ||
               anim.GetNextAnimatorStateInfo(0).IsName("Hurt");
    }

    public void BtnBasic()
    {
        Debug.Log($"[Player_Combat] BtnBasic() được bấm. Shop gần đó: {_nearbyShop != null}, NPC Teleport gần đó: {_nearbyTeleportNPC != null}, QuestBoard gần đó: {_nearbyQuestBoard != null}");

        // Tích hợp hệ thống InteractionManager mới (Nói chuyện với NPC)
        if (InteractionManager.Instance != null && InteractionManager.Instance.Current != null)
        {
            InteractionManager.Instance.TriggerInteract();
            return;
        }

        // Dang dung gan Quest Board → mo bang nhiem vu thay vi danh
        if (_nearbyQuestBoard != null)
        {
            _nearbyQuestBoard.OnClickInteract();
            return;
        }

        // Nếu đang đứng gần NPC Shop → mở shop thay vì đánh
        if (_nearbyShop != null)
        {
            _nearbyShop.OpenShop();
            return;
        }

        // Nếu đang đứng gần NPC Dịch Chuyển → tương tác dịch chuyển thay vì đánh
        if (_nearbyTeleportNPC != null)
        {
            _nearbyTeleportNPC.Interact();
            return;
        }

        if (basicOnCD || isActionLocked || IsPlayingHurt()) return;
        FaceNearestEnemy();
        if (!combat.BasicAttack()) return;

        _audio?.PlayBasicAttackAuto(combat.isTransformed);
        ClearCombatTriggers();
        if (anim != null) anim.SetTrigger("IsAttackBase");

        StartCoroutine(LockAction());
        basicOnCD = true;
        StartCoroutine(Cooldown(
            basicFill,
            combat.GetBasicCooldown(),
            () => basicOnCD = false
        ));
    }

    public void BtnSkill1()
    {
        if (skill1OnCD || isActionLocked || IsPlayingHurt()) return;
        FaceNearestEnemy();

        if (combat.isTransformed)
        {
            // ── Dạng Chuyển Dạng: Phát animation đánh trước, rồi delay spawn sóng kiếm ──
            // Kiểm tra điều kiện (mana...) trước khi commit animation
            if (!combat.CanSkill1()) return;

            _audio?.PlaySkill1Auto(true);
            ClearCombatTriggers();
            if (anim != null) anim.SetTrigger("IsAttackBase"); // animation đánh đúng hướng

            StartCoroutine(LockAction());
            StartCoroutine(DelayThenFireSkill1()); // spawn đạn sau delay
        }
        else
        {
            // ── Dạng Thường ──
            if (!combat.Skill1()) return;

            _audio?.PlaySkill1Auto(false);
            ClearCombatTriggers();
            if (anim != null) anim.SetTrigger("IsSkill1");

            StartCoroutine(LockAction());
        }

        skill1OnCD = true;
        StartCoroutine(Cooldown(
            skill1Fill,
            combat.GetSkill1Cooldown(),
            () => skill1OnCD = false
        ));
    }

    [Header("Skill 1 Transformed — Timing")]
    [Tooltip("Thời gian chờ (giây) sau khi animation đánh bắt đầu rồi mới spawn sóng kiếm.")]
    public float skill1FireDelay = 0.2f;

    private IEnumerator DelayThenFireSkill1()
    {
        yield return new UnityEngine.WaitForSeconds(skill1FireDelay);
        // Gọi phần spawn đạn (không kiểm tra mana lần 2 vì đã kiểm tra ở CanSkill1)
        combat.FireSkill1Projectile();
    }

    public void BtnSkill2()
    {
        if (skill2OnCD || isActionLocked || IsPlayingHurt()) return;
        FaceNearestEnemy();
        if (!combat.Skill2()) return;

        _audio?.PlaySkill2Auto(combat.isTransformed);
        ClearCombatTriggers();
        // Dạng Chuyển Dạng: không trigger IsSkill2 (animation củ) mà dùng IsAttackBase
        // để tránh flash animation player cũ hiện lên.
        if (anim != null)
            anim.SetTrigger(combat.isTransformed ? "IsAttackBase" : "IsSkill2");

        StartCoroutine(LockAction());
        skill2OnCD = true;
        StartCoroutine(Cooldown(
            skill2Fill,
            combat.GetSkill2Cooldown(),
            () => skill2OnCD = false
        ));
    }

    public void BtnSkill3()
    {
        if (skill3OnCD || isActionLocked || IsPlayingHurt()) return;
        FaceNearestEnemy();
        if (!combat.Skill3()) return;

        _audio?.PlaySkill3Auto(combat.isTransformed);
        ClearCombatTriggers();
        // Dạng Chuyển Dạng: không trigger IsSkill3 (animation củ) mà dùng IsAttackBase
        // để tránh flash animation player cũ hiện lên.
        if (anim != null)
            anim.SetTrigger(combat.isTransformed ? "IsAttackBase" : "IsSkill3");

        StartCoroutine(LockAction());
        skill3OnCD = true;
        StartCoroutine(Cooldown(
            skill3Fill,
            combat.GetSkill3Cooldown(),
            () => skill3OnCD = false
        ));
    }

    public void BtnSkill4()
    {
        if (skill4OnCD || isActionLocked || IsPlayingHurt()) return;
        FaceNearestEnemy();
        if (!combat.Skill4()) return;

        _audio?.PlaySkill4Auto(combat.isTransformed);
        ClearCombatTriggers();
        if (anim != null) anim.SetTrigger("IsSkill4");

        StartCoroutine(LockAction());
        skill4OnCD = true;
        StartCoroutine(Cooldown(
            skill4Fill,
            combat.GetSkill4Cooldown(),
            () => skill4OnCD = false
        ));
    }

    IEnumerator LockAction()
    {
        isActionLocked = true;
        yield return new WaitForSeconds(actionLockTime);
        isActionLocked = false;
    }

    IEnumerator Cooldown(Image fill, float time, System.Action onDone)
    {
        fill.fillAmount = 0f;
        float t = 0f;

        while (t < time)
        {
            t += Time.deltaTime;
            fill.fillAmount = t / time;
            yield return null;
        }

        fill.fillAmount = 1f;
        onDone?.Invoke();
    }
}
