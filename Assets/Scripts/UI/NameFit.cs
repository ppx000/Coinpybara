using System.Globalization;
using TMPro;
using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Chữ một dòng có chứa tên người chơi: tên dài quá khung thì CẮT RIÊNG PHẦN TÊN thành "Phú Nguyễn Bả…", phần chữ quanh
    /// tên giữ nguyên ("Trả cao nhất: …", "… đang suy nghĩ...") — user chốt 30/11/2026: cắt "…", giữ cỡ chữ.
    /// Khung chưa có bề ngang (chưa dựng layout) thì đặt nguyên chữ.
    /// </summary>
    public static class NameFit
    {
        private const string Dots = "…";

        /// <param name="template">Chữ có chỗ "{0}" là tên, vd "Trả cao nhất: {0}". Chỉ thay "{0}" — không phải string.Format.</param>
        public static void Set(TMP_Text t, string template, string name)
        {
            if (t == null) return;
            name ??= string.Empty;
            template ??= "{0}";
            // Tên là chữ một dòng: không cho xuống dòng (xuống dòng thì tràn khung theo chiều dọc).
            t.enableWordWrapping = false;
            string full = template.Replace("{0}", name);
            t.text = full;

            float w = t.rectTransform.rect.width - t.margin.x - t.margin.z;
            if (w <= 0f || Fits(t, full, w)) return;

            // Cắt theo ký tự hiển thị (không cắt đôi dấu tiếng Việt tổ hợp / emoji).
            var si = new StringInfo(name);
            int lo = 0, hi = si.LengthInTextElements - 1, best = 0;
            while (lo <= hi)
            {
                int mid = (lo + hi) / 2;
                if (Fits(t, template.Replace("{0}", Cut(si, mid)), w)) { best = mid; lo = mid + 1; }
                else hi = mid - 1;
            }
            t.text = template.Replace("{0}", Cut(si, best));
        }

        /// <summary>Chỉ tên (không chữ quanh).</summary>
        public static void Set(TMP_Text t, string name) => Set(t, "{0}", name);

        private static string Cut(StringInfo si, int n) => si.SubstringByTextElements(0, Mathf.Max(0, n)).TrimEnd() + Dots;

        private static bool Fits(TMP_Text t, string s, float w) => t.GetPreferredValues(s, Mathf.Infinity, Mathf.Infinity).x <= w + 0.5f;
    }
}
