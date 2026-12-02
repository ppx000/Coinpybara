using System;
using Newtonsoft.Json.Linq;
using UnityEngine;

namespace Coinpybara.Net
{
    /// <summary>
    /// Trạng thái máy chủ đọc từ GET /v1/health (cùng lượt lấy giờ — <see cref="ServerClock"/>): bảo trì, phiên bản app thấp
    /// nhất, email hỗ trợ (Server/worker/src/game/status.ts — biến trong wrangler.jsonc). User chốt 02/12/2026 khi gỡ bản giả
    /// FakeAuthConfig: trước đây ba thứ này chỉ có trong cấu hình giả.
    /// Dịch vụ tài khoản xét bảo trì / cập nhật trước mỗi lệnh đăng nhập (<see cref="Refresh"/> rồi đọc).
    /// </summary>
    public static class ServerStatus
    {
        /// <summary>Đang bảo trì: giờ dự kiến xong (hiện nguyên văn). null = không bảo trì.</summary>
        public static string MaintenanceUntil { get; private set; }
        /// <summary>Phiên bản app thấp nhất còn chơi được (vd "0.2.0"). null = không bắt.</summary>
        public static string MinAppVersion { get; private set; }
        /// <summary>Email hỗ trợ (hộp TÀI KHOẢN BỊ KHOÁ). Rỗng = không có.</summary>
        public static string SupportEmail { get; private set; } = string.Empty;

        /// <summary>App này cũ hơn phiên bản máy chủ đòi → phải cập nhật.</summary>
        public static bool UpdateRequired => MinAppVersion != null && CompareVersions(Application.version, MinAppVersion) < 0;

        /// <summary>Lần đọc trạng thái gần nhất (Time.realtimeSinceStartup), âm = chưa đọc lần nào.</summary>
        private static double readAt = -1d;

        /// <summary>
        /// Đọc lại trạng thái nếu lần đọc trước đã cũ hơn <paramref name="maxAgeSeconds"/> giây (lúc mở game, bước giờ máy chủ
        /// và bước đăng nhập chạy song song — dùng chung một lượt gọi). done(false) = mất mạng / máy chủ lỗi (đã log).
        /// </summary>
        public static void Refresh(float maxAgeSeconds, Action<bool> done)
        {
            if (readAt >= 0d && Time.realtimeSinceStartupAsDouble - readAt <= maxAgeSeconds) { done?.Invoke(true); return; }
            ServerClock.Sync(done);
        }

        /// <summary>
        /// Máy chủ vừa từ chối vì bảo trì / bắt cập nhật (Coinpybara.Account.ServerRefusal — rà lỗi 02/12 #34): bỏ trạng thái
        /// đang nhớ để lần <see cref="Refresh"/> sau (màn Loading) hỏi lại máy chủ ngay.
        /// </summary>
        public static void Invalidate() => readAt = -1d;

        /// <summary>Ghi trạng thái từ thân trả lời /v1/health (ServerClock gọi). Trường vắng = tắt.</summary>
        internal static void Accept(JObject o, double realtime)
        {
            MaintenanceUntil = Text(o, "maintenanceUntil");
            MinAppVersion = Text(o, "minAppVersion");
            SupportEmail = Text(o, "supportEmail") ?? string.Empty;
            readAt = realtime;
            if (MaintenanceUntil != null) Debug.LogWarning($"[Máy chủ] Đang bảo trì, dự kiến xong lúc {MaintenanceUntil}.");
            if (UpdateRequired) Debug.LogWarning($"[Máy chủ] App {Application.version} cũ hơn bản thấp nhất {MinAppVersion} — phải cập nhật.");
        }

        private static string Text(JObject o, string key)
        {
            var t = o?[key];
            if (t == null || t.Type != JTokenType.String) return null;
            string s = ((string)t).Trim();
            return s.Length == 0 ? null : s;
        }

        /// <summary>So hai phiên bản dạng số chấm ("0.1.0" &lt; "0.2"): từng đoạn theo số, đoạn thiếu = 0. Đoạn không phải số thì log lỗi, coi là 0.</summary>
        public static int CompareVersions(string a, string b)
        {
            var x = (a ?? string.Empty).Split('.');
            var y = (b ?? string.Empty).Split('.');
            for (int i = 0; i < Math.Max(x.Length, y.Length); i++)
            {
                int p = Part(x, i, a), q = Part(y, i, b);
                if (p != q) return p < q ? -1 : 1;
            }
            return 0;
        }

        private static int Part(string[] parts, int i, string whole)
        {
            if (i >= parts.Length) return 0;
            if (int.TryParse(parts[i], out int n)) return n;
            Debug.LogError($"[Máy chủ] Phiên bản \"{whole}\" có đoạn không phải số (\"{parts[i]}\") — coi như 0.");
            return 0;
        }
    }
}
