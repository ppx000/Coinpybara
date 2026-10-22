using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace Coinpybara.Core
{
    /// <summary>
    /// Bật/tắt TOÀN BỘ bóng trong game bằng một ô tick (Edit mode lẫn Play) hoặc một phím tắt.
    ///
    /// "Bóng" ở đây gồm hai thứ khác hẳn nhau:
    ///   1. Bóng đổ của đèn (shadow map) — tắt bằng Light.shadows.
    ///   2. SSAO — vệt tối vẽ theo screen-space ở kẽ và góc khuất. Nó là renderer feature nằm
    ///      trong asset renderer của URP, KHÔNG thuộc đèn, nên tắt bóng đèn không làm nó biến mất.
    ///      Vệt "rỗ lấm tấm" trên tượng capybara chính là nhiễu của SSAO (Interleaved Gradient,
    ///      bán kính 0.25 trên một tượng cao 0.7), chứ không phải do shadow map hay do mô hình.
    ///
    /// Gắn vào Directional Light là gọn nhất (component nằm ở đâu cũng chạy). Gắn vào là ô
    /// Renderer Datas tự điền cả 3 asset renderer của dự án.
    /// </summary>
    [ExecuteAlways]
    public class ShadowToggle : MonoBehaviour
    {
        [Tooltip("Bo tick = khong co bong nao ca: ca bong do cua den lan SSAO")]
        [SerializeField] private bool shadowsEnabled = false;

        [Tooltip("Kieu bong cua den khi BAT lai")]
        [SerializeField] private LightShadows lightShadowType = LightShadows.Soft;

        [Tooltip("Phim bat/tat luc Play. None = khong dung phim tat")]
        [SerializeField] private KeyCode toggleKey = KeyCode.F6;

        [Tooltip("Cac asset renderer cua URP co SSAO. Tu dien khi gan component (menu ... > Reset)")]
        [SerializeField] private List<ScriptableRendererData> rendererDatas = new List<ScriptableRendererData>();

        public static ShadowToggle Instance { get; private set; }

        /// <summary>Gọi từ nút UI sau này, ví dụ trong bảng cài đặt.</summary>
        public bool ShadowsEnabled
        {
            get => shadowsEnabled;
            set { shadowsEnabled = value; Apply(); }
        }

        public void Toggle() => ShadowsEnabled = !shadowsEnabled;

        private void OnEnable()
        {
            Instance = this;
            // Thoát Play thì scene nạp lại, OnEnable chạy trong Edit mode — đồng bộ lại asset
            // renderer theo ô tick đã lưu, kẻo lần bấm phím lúc Play còn dính lại trong asset.
            Apply();
        }

        private void OnDisable()
        {
            if (Instance == this) Instance = null;
        }

        private void Update()
        {
            if (!Application.isPlaying || toggleKey == KeyCode.None) return;
            if (Input.GetKeyDown(toggleKey)) Toggle();
        }

        private void Apply()
        {
            var shadowType = shadowsEnabled ? lightShadowType : LightShadows.None;
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None))
            {
                if (l.shadows == shadowType) continue;
                l.shadows = shadowType;
                MarkDirty(l);
            }

            foreach (var data in rendererDatas)
            {
                if (data == null) continue;
                foreach (var feature in data.rendererFeatures)
                {
                    // Lớp SSAO của URP 14 là internal nên không dùng `is` được — so theo tên kiểu.
                    if (feature != null && feature.GetType().Name == "ScreenSpaceAmbientOcclusion"
                        && feature.isActive != shadowsEnabled)
                    {
                        feature.SetActive(shadowsEnabled);
                        MarkDirty(data);
                    }
                }
            }
        }

        private static void MarkDirty(Object o)
        {
#if UNITY_EDITOR
            // Trong Edit mode thì ghi xuống đĩa. Lúc Play thì không, vì OnEnable sẽ đồng bộ lại khi thoát Play.
            if (!Application.isPlaying) UnityEditor.EditorUtility.SetDirty(o);
#endif
        }

#if UNITY_EDITOR
        private void OnValidate()
        {
            // Đổi đèn/asset ngay trong OnValidate thì Unity hay kêu cảnh báo, nên để sang frame sau.
            UnityEditor.EditorApplication.delayCall += () => { if (this != null) Apply(); };
        }

        private void Reset()
        {
            rendererDatas.Clear();
            foreach (var guid in UnityEditor.AssetDatabase.FindAssets("t:UniversalRendererData"))
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                var data = UnityEditor.AssetDatabase.LoadAssetAtPath<ScriptableRendererData>(path);
                if (data != null) rendererDatas.Add(data);
            }
        }
#endif
    }
}
