using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Script tự động ép buộc cài đặt chữ tên NPC:
/// - Màu chữ (Vertex Color): TRẮNG (White)
/// - Kích thước chữ (Font Size): 5
/// - Kiểu chữ (Font Style): IN ĐẬM (Bold B)
/// - Sorting Layer: UI (Order = 9999)
/// </summary>
[ExecuteAlways]
public class NPCNameDisplay : MonoBehaviour
{
    [Header("===== DỮ LIỆU NPC =====")]
    [Tooltip("NPCData chứa tên NPC. Nếu để trống, script tự động tìm trong NPCController hoặc ClassAdvancementNPC.")]
    [SerializeField] private NPCData npcData;

    [Tooltip("Tên tùy chỉnh nếu NPC không sử dụng NPCData ScriptableObject.")]
    [SerializeField] private string customName = "";

    [Header("===== TÙY CHỈNH HIỂN THỊ UI =====")]
    [Tooltip("Vị trí hiển thị tên so với NPC (Mặc định: y = 1.25 trên đầu).")]
    [SerializeField] private Vector3 offset = new Vector3(0f, 1.25f, 0f);

    [Tooltip("Tên Sorting Layer để hiển thị chữ (Mặc định: Entities).")]
    [SerializeField] private string sortingLayerName = "Entities";

    [Tooltip("Thứ tự Sorting Order lớn để chữ LUÔN NỔI LÊN TRÊN môi trường tilemap (Mặc định: 9999).")]
    [SerializeField] private int sortingOrder = 9999;

    [Tooltip("Màu chữ tên NPC (Ép buộc: Trắng).")]
    [SerializeField] private Color textColor = Color.white;

    [Tooltip("Kích thước chữ (Ép buộc: Size 5).")]
    [SerializeField] private float fontSize = 5f;

    [Tooltip("Kiểu chữ (Ép buộc: Bold - In đậm B).")]
    [SerializeField] private FontStyles fontStyle = FontStyles.Bold;

    [Tooltip("Độ dày đường viền viền đen xung quanh chữ.")]
    [Range(0f, 1f)]
    [SerializeField] private float outlineWidth = 0.25f;

    [Tooltip("Màu đường viền.")]
    [SerializeField] private Color outlineColor = Color.black;

    [Header("===== FONT ASSET (TUỲ CHỌN) =====")]
    [Tooltip("Kéo TMPro FontAsset (như Pixel Font) vào đây nếu muốn dùng font riêng.")]
    [SerializeField] private TMP_FontAsset fontAsset;

    [Header("===== THAM CHIẾU UI COMPONENT =====")]
    [Tooltip("Kéo TextMeshPro hoặc TextMeshProUGUI vào đây (Tự động tạo nếu để trống).")]
    [SerializeField] private TMP_Text tmpText;

    private Canvas _canvas;

    private void Awake()
    {
        InitializeNameDisplay();
    }

    private void Start()
    {
        RefreshName();
        ApplyStyleAndSorting();
    }

    private void OnEnable()
    {
        ApplyStyleAndSorting();
    }

    private void OnValidate()
    {
        // Ép buộc cài đặt chuẩn: Trắng, Size 5, Bold B, Entities
        textColor = Color.white;
        fontSize = 5f;
        fontStyle = FontStyles.Bold;
        sortingLayerName = "Entities";
        sortingOrder = 9999;

        ApplyStyleAndSorting();
    }

    [ContextMenu("Ép Cài Đặt Trắng Size 5 Bold")]
    public void ForceApplyWhiteSize5Bold()
    {
        textColor = Color.white;
        fontSize = 5f;
        fontStyle = FontStyles.Bold;
        sortingLayerName = "Entities";
        sortingOrder = 9999;

        ApplyStyleAndSorting();
    }

    /// <summary>
    /// Khởi tạo và thiết lập hiển thị chữ trên đầu NPC.
    /// </summary>
    public void InitializeNameDisplay()
    {
        // 1. Tự động tìm NPCData nếu chưa được gán
        if (npcData == null)
        {
            NPCTeleportInteraction tele = GetComponent<NPCTeleportInteraction>();
            if (tele != null && tele.GetNPCData() != null)
            {
                npcData = tele.GetNPCData();
            }
            else
            {
                NPCController controller = GetComponent<NPCController>();
                if (controller != null && controller.Data != null)
                {
                    npcData = controller.Data;
                }
                else
                {
                    ClassAdvancementNPC classNPC = GetComponent<ClassAdvancementNPC>();
                    if (classNPC != null && classNPC.NPCData != null)
                    {
                        npcData = classNPC.NPCData;
                    }
                }
            }
        }

        // 2. Tự động tìm hoặc tạo GameObject con chứa TextMeshPro
        if (tmpText == null)
        {
            tmpText = GetComponentInChildren<TMP_Text>();

            if (tmpText == null)
            {
                GameObject textObj = new GameObject("NPC_NameText");
                textObj.transform.SetParent(transform, false);
                textObj.transform.localPosition = offset;

                TextMeshPro tmp3D = textObj.AddComponent<TextMeshPro>();
                tmpText = tmp3D;
            }
        }

        ApplyStyleAndSorting();
    }

    /// <summary>
    /// Áp dụng trực tiếp Font Size = 5, Color = Trắng, Style = Bold (B) và Sorting Layer = UI (9999) vào TextMeshPro.
    /// </summary>
    public void ApplyStyleAndSorting()
    {
        if (tmpText == null)
        {
            tmpText = GetComponentInChildren<TMP_Text>();
        }

        if (tmpText == null) return;

        // Ép trực tiếp thông số chữ lên component TextMeshPro
        tmpText.transform.localPosition = offset;
        tmpText.fontSize = fontSize;
        tmpText.color = textColor;
        tmpText.fontStyle = fontStyle;
        tmpText.alignment = TextAlignmentOptions.Center;

        if (fontAsset != null)
        {
            tmpText.font = fontAsset;
        }

        // Đường viền viền đen nổi bật
        if (outlineWidth > 0f && tmpText.fontSharedMaterial != null)
        {
            try
            {
                if (tmpText.fontMaterial != null)
                {
                    tmpText.fontMaterial.EnableKeyword("OUTLINE_ON");
                    tmpText.fontMaterial.SetFloat(ShaderUtilities.ID_OutlineWidth, outlineWidth);
                    tmpText.fontMaterial.SetColor(ShaderUtilities.ID_OutlineColor, outlineColor);
                }
            }
            catch (System.Exception) { }
        }

        // 1. Nếu dùng Canvas (World Space)
        if (_canvas == null)
        {
            _canvas = GetComponentInChildren<Canvas>();
        }

        if (_canvas != null)
        {
            _canvas.overrideSorting = true;
            _canvas.sortingLayerName = sortingLayerName;
            _canvas.sortingOrder = sortingOrder;
        }

        // 2. Nếu dùng MeshRenderer (TextMeshPro 3D)
        Renderer textRenderer = tmpText.GetComponent<Renderer>();
        if (textRenderer != null)
        {
            textRenderer.sortingLayerName = sortingLayerName;
            textRenderer.sortingOrder = sortingOrder;
        }
    }

    /// <summary>
    /// Cập nhật nội dung tên hiển thị từ NPCData.
    /// </summary>
    public void RefreshName()
    {
        if (tmpText == null)
        {
            InitializeNameDisplay();
        }

        if (tmpText == null) return;

        string displayName = GetDisplayName();
        tmpText.text = displayName;

        ApplyStyleAndSorting();
    }

    /// <summary>
    /// Thay đổi tên trực tiếp bằng code nếu muốn.
    /// </summary>
    public void SetName(string newName)
    {
        customName = newName;
        if (tmpText != null)
        {
            tmpText.text = newName;
        }
        ApplyStyleAndSorting();
    }

    /// <summary>
    /// Lấy tên hiển thị theo thứ tự ưu tiên: NPCData.npcName > customName > gameObject.name
    /// </summary>
    public string GetDisplayName()
    {
        if (npcData != null && !string.IsNullOrEmpty(npcData.npcName))
        {
            return npcData.npcName;
        }

        if (!string.IsNullOrEmpty(customName))
        {
            return customName;
        }

        return gameObject.name;
    }
}
