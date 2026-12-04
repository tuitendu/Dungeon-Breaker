using UnityEngine;
using UnityEngine.UI;
using TMPro;

public class UI_GoldDisplay : MonoBehaviour
{
    [Header("UI References")]
    [SerializeField] private TextMeshProUGUI goldText;
    [SerializeField] private Text goldTextLegacy; // Fallback cho Unity UI Text cũ

    [Header("Animation")]
    [SerializeField] private bool animateOnChange = true;
    [SerializeField] private float animationDuration = 0.3f;

    private int displayedGold = 0;
    private Animator anim;
    private Coroutine animateCoroutine;

    private void Awake()
    {
        anim = GetComponent<Animator>();

        // Kiểm tra UI reference
        if (goldText == null && goldTextLegacy == null)
        {
            Debug.LogError("UI_GoldDisplay: Chưa gán Text component!", this);
        }
    }

    private void OnEnable()
    {
        // Đăng ký event từ PlayerWallet (nếu Instance đã có)
        if (PlayerWallet.Instance != null)
        {
            PlayerWallet.Instance.OnGoldChanged -= OnGoldChanged; // Tránh đăng ký 2 lần
            PlayerWallet.Instance.OnGoldChanged += OnGoldChanged;

            // Đồng bộ tức thì giá trị hiện tại khi bật UI
            SetGoldImmediate(PlayerWallet.Instance.CurrentGold);
        }
    }

    private void Start()
    {
        // Thử đăng ký lại ở Start (chắc chắn PlayerWallet.Awake đã chạy)
        if (PlayerWallet.Instance != null)
        {
            PlayerWallet.Instance.OnGoldChanged -= OnGoldChanged; // Tránh đăng ký 2 lần
            PlayerWallet.Instance.OnGoldChanged += OnGoldChanged;

            // Đồng bộ tức thì giá trị ban đầu
            SetGoldImmediate(PlayerWallet.Instance.CurrentGold);
        }
        else
        {
            Debug.LogWarning("PlayerWallet.Instance vẫn chưa tồn tại trong UI_GoldDisplay Start!");
        }
    }

    private void OnDisable()
    {
        if (animateCoroutine != null)
        {
            StopCoroutine(animateCoroutine);
            animateCoroutine = null;
        }

        // Hủy đăng ký để tránh memory leak
        if (PlayerWallet.Instance != null)
        {
            PlayerWallet.Instance.OnGoldChanged -= OnGoldChanged;
        }
    }

    private void SetGoldImmediate(int gold)
    {
        if (animateCoroutine != null)
        {
            StopCoroutine(animateCoroutine);
            animateCoroutine = null;
        }
        displayedGold = gold;
        UpdateText(gold);
    }

    private void OnGoldChanged(int newGold)
    {
        if (animateOnChange && gameObject.activeInHierarchy && animationDuration > 0f)
        {
            if (animateCoroutine != null)
            {
                StopCoroutine(animateCoroutine);
            }

            // Animation đếm số (dùng unscaledDeltaTime để không bị đứng khi mở Profile/Shop với Time.timeScale = 0)
            animateCoroutine = StartCoroutine(AnimateGoldChange(displayedGold, newGold));

            // Kích hoạt animation (nếu có Animator)
            if (anim != null)
            {
                anim.SetTrigger("GoldChanged");
            }
        }
        else
        {
            SetGoldImmediate(newGold);
        }
    }

    private System.Collections.IEnumerator AnimateGoldChange(int from, int to)
    {
        float elapsed = 0f;

        while (elapsed < animationDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(elapsed / animationDuration);

            // Lerp với easing
            displayedGold = Mathf.RoundToInt(Mathf.Lerp(from, to, t));
            UpdateText(displayedGold);

            yield return null;
        }

        // Đảm bảo giá trị cuối cùng
        displayedGold = to;
        UpdateText(to);
        animateCoroutine = null;
    }

    private void UpdateText(int gold)
    {
        string formattedGold = FormatGold(gold);

        // Cập nhật TextMeshPro
        if (goldText != null)
        {
            goldText.text = formattedGold;
        }

        // Cập nhật Legacy Text
        if (goldTextLegacy != null)
        {
            goldTextLegacy.text = formattedGold;
        }
    }

    private string FormatGold(int gold)
    {
        // Format với dấu phẩy: 1,234,567
        return $"{gold:N0}";
    }

    // ===== DEBUG =====
    private void OnValidate()
    {
        // Auto-find text component nếu chưa gán
        if (goldText == null)
        {
            goldText = GetComponent<TextMeshProUGUI>();
        }

        if (goldTextLegacy == null)
        {
            goldTextLegacy = GetComponent<Text>();
        }
    }
}
