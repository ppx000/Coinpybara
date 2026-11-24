using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Audio
{
    /// <summary>
    /// Âm bấm nút (HANDOFF Âm thanh đợt 1 mục 3): gắn vào Canvas gốc, tự đăng ký onClick của mọi Button con
    /// (kể cả nút sinh sau — quét lại khi số Transform trong cây đổi). Nút thường phát <c>ui_tap</c>; nút đóng / quay lại /
    /// huỷ phát <c>ui_back</c> thay vào (không bao giờ cả hai). Nút bị khoá không bắn onClick nên không phát.
    ///
    /// Không gắn tay: AudioService tự gắn vào mọi Canvas gốc khi nạp scene và mỗi giây quét Canvas mới sinh.
    /// </summary>
    [DisallowMultipleComponent]
    public class UiClickSound : MonoBehaviour
    {
        public const string TapId = "ui_tap";
        public const string BackId = "ui_back";

        /// <summary>
        /// Tên GameObject của nút "quay lại" (so khớp phần đầu tên): tên tiếng Anh theo bàn giao + tên tiếng Việt mà các
        /// builder đang đặt (NutDong = ×, NutQuayLai = mũi tên quay lại, NutHuy = HUỶ, NutKhong = nút trái hộp hỏi Ở LẠI / HUỶ).
        /// </summary>
        private static readonly string[] BackNames =
        {
            "CloseButton", "BackButton", "Cancel", "Stay",
            "NutDong", "NutQuayLai", "NutHuy", "NutKhong",
        };

        private readonly HashSet<Button> hooked = new HashSet<Button>();
        private int lastCount = -1;

        public static void AttachToRootCanvases()
        {
            foreach (var c in FindObjectsOfType<Canvas>(true))
                if (c != null && c.isRootCanvas && c.GetComponent<UiClickSound>() == null)
                    c.gameObject.AddComponent<UiClickSound>();
        }

        private void OnEnable() => Scan();

        private void LateUpdate()
        {
            if (transform.hierarchyCount != lastCount) Scan();
        }

        private void Scan()
        {
            lastCount = transform.hierarchyCount;
            foreach (var b in GetComponentsInChildren<Button>(true))
            {
                if (!hooked.Add(b)) continue;
                string id = IsBack(b) ? BackId : TapId;
                b.onClick.AddListener(() => AudioService.Play(id));
            }
        }

        private static bool IsBack(Button b)
        {
            if (b.GetComponent<BackSound>() != null) return true;
            string n = b.gameObject.name;
            foreach (var prefix in BackNames)
                if (n.StartsWith(prefix, System.StringComparison.Ordinal)) return true;
            return false;
        }
    }
}
