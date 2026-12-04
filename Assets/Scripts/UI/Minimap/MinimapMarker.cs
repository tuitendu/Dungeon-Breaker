using System.Collections.Generic;
using UnityEngine;

namespace RPG.UI.Minimap
{
    /// <summary>
    /// Gắn lên các công trình, NPC, bãi quái, Boss hoặc cổng chuyển map trong 2 map chính (MainHome & Desert_Map2)
    /// để hiển thị biểu tượng trên Minimap và Bản đồ mở rộng.
    /// </summary>
    public class MinimapMarker : MonoBehaviour
    {
        private static readonly List<MinimapMarker> _activeMarkers = new();
        public static IReadOnlyList<MinimapMarker> ActiveMarkers => _activeMarkers;

        [Header("Thông tin Marker")]
        [SerializeField] private MinimapMarkerType markerType = MinimapMarkerType.GuildHall;
        [SerializeField] private string markerLabel = "";
        [SerializeField] private string markerID = "";
        [SerializeField] private bool showLabelOnFullMap = true;
        [SerializeField] private bool clampToMinimapEdge = true;
        [SerializeField] private float iconSize = 24f;

        [Header("Tùy chỉnh Giao diện (Tùy chọn)")]
        [SerializeField] private Sprite customIcon;
        [SerializeField] private Color customColor = Color.clear;

        public MinimapMarkerType MarkerType => markerType;
        public string MarkerLabel => string.IsNullOrEmpty(markerLabel)
            ? MinimapIconSprites.GetDefaultLabel(markerType)
            : markerLabel;
        public string MarkerID => markerID;
        public bool ShowLabelOnFullMap => showLabelOnFullMap;
        public bool ClampToMinimapEdge => clampToMinimapEdge;
        public float IconSize => iconSize > 0f ? iconSize : 24f;
        public Sprite IconSprite => customIcon != null ? customIcon : MinimapIconSprites.GetForType(markerType);
        public Color IconColor => customColor.a > 0.01f ? customColor : MinimapIconSprites.GetDefaultColor(markerType);

        /// <summary>
        /// Thiết lập thông số marker bằng code khi auto-discover trong Scene.
        /// </summary>
        public void Configure(
            MinimapMarkerType type,
            string label,
            string id = "",
            bool showFullMapLabel = true,
            bool clampEdge = true,
            float size = 24f)
        {
            markerType         = type;
            markerLabel        = label;
            markerID           = id;
            showLabelOnFullMap = showFullMapLabel;
            clampToMinimapEdge = clampEdge;
            iconSize           = size;
        }

        private void OnEnable()
        {
            if (!_activeMarkers.Contains(this))
                _activeMarkers.Add(this);
        }

        private void OnDisable()
        {
            _activeMarkers.Remove(this);
        }
    }
}

