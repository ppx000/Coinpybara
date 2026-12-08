using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Màu riêng cho phần nhãn [ ... ] ở đầu mỗi dòng của bảng tin và nhật ký, để mắt lướt nhanh.
    /// Năm nhãn có trong Figma lấy màu đo từ frame (Gameplay_BotBidding): LƯỢT, ĐẤU GIÁ, BẢO VẬT, SẮP THẮNG, VÒNG.
    /// Nhãn khác (thẻ Cơ hội, tù, buff…) chọn theo cùng bảng màu; không có trong bảng thì dùng màu vàng mặc định.
    /// </summary>
    public static class EventTagColors
    {
        private const string Default = "FFD45E";

        private static readonly Dictionary<string, string> byTag = new Dictionary<string, string>
        {
            { "LƯỢT", "7FD6FF" },
            { "ĐẤU GIÁ", "FFD45E" },
            { "BẢO VẬT", "8EF0B0" },
            { "SẮP THẮNG", "FF9AA8" },
            { "VÒNG", "FFB066" },
            { "Ở TÙ", "C2CAD6" },
            { "RA TÙ", "8EF0B0" },
            { "ĐÓNG BĂNG", "7FD6FF" },
            { "BUFF", "8EF0B0" },
            { "HẾT BUFF", "C2CAD6" },
            { "MINIGAME", "D9A6FF" },
            { "BỘ BÀI", "C2CAD6" },
            // Cặp bảo vật (HANDOFF_Coinpybara_XungKhacCongHuong mục 3.6).
            { "XUNG KHẮC", "FF9FB0" },
            { "CỘNG HƯỞNG", "8BE8AE" },
        };

        /// <summary>Mã màu (RRGGBB) cho một nhãn, ví dụ "[VÒNG 3]" → màu của VÒNG.</summary>
        public static string For(string tag)
        {
            string t = tag.Trim('[', ']', ' ');
            if (byTag.TryGetValue(t, out var c)) return c;
            // "VÒNG 3" và các nhãn có số đi kèm: so phần chữ đứng đầu.
            foreach (var kv in byTag)
                if (t.StartsWith(kv.Key)) return kv.Value;
            return Default;
        }

        /// <summary>
        /// Bọc phần nhãn đầu dòng trong thẻ màu. bodyHex null = để màu chữ của ô (trắng), không bọc phần còn lại.
        /// </summary>
        public static string Decorate(string message, string bodyHex)
        {
            if (string.IsNullOrEmpty(message)) return message;
            if (message.Length > 2 && message[0] == '[')
            {
                int close = message.IndexOf(']');
                if (close > 0)
                {
                    string tag = message.Substring(0, close + 1);
                    string rest = message.Substring(close + 1);
                    return bodyHex == null
                        ? $"<color=#{For(tag)}>{tag}</color>{rest}"
                        : $"<color=#{For(tag)}>{tag}</color><color=#{bodyHex}>{rest}</color>";
                }
            }
            return bodyHex == null ? message : $"<color=#{bodyHex}>{message}</color>";
        }
    }
}
