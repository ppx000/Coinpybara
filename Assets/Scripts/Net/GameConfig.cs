using System;
using UnityEngine;

namespace Coinpybara.Net
{
    /// <summary>
    /// Cấu hình game tải từ máy chủ (GET /v1/config — Docs/KeHoach_CauHinhMayChu.md Đợt 3): giá món, ưu đãi, Rung Cây, quà ngày, gói Nạp,
    /// mốc + thưởng nhiệm vụ / thành tựu, thưởng Quýt Hướng dẫn. Chỉnh trên trang quản trị của máy chủ, không cần build lại app.
    ///   • Màn Loading tải bắt buộc (<see cref="Coinpybara.Loading.ConfigStep"/>): chưa có cấu hình thì không vào màn hình chính, lỗi thì
    ///     hộp MẤT KẾT NỐI + THỬ LẠI. KHÔNG có số dự phòng trong app — đọc khi chưa có thì log lỗi, mọi tra cứu trả "không có".
    ///   • Mở Cửa hàng / Rung Cây / Nhiệm vụ / Thành tựu thì <see cref="Refresh"/> ngầm; có bản mới → <see cref="Changed"/> để màn vẽ lại.
    ///   • Gửi <c>If-None-Match</c> = version đang giữ; 304 = không đổi (không tải lại thân).
    /// App không ghi số vào ScriptableObject (trong Editor sẽ lưu luôn vào asset): các lớp truy cập (ShopConfig, QuestConfig,
    /// AchievementConfig) đọc thẳng bản này.
    /// </summary>
    public static class GameConfig
    {
        public enum Status
        {
            /// <summary>Đã có cấu hình (bản mới hoặc không đổi).</summary>
            Ok,
            /// <summary>Mất mạng / máy chủ lỗi / trả sai dạng (đã log) — hộp MẤT KẾT NỐI, THỬ LẠI.</summary>
            Failed,
            /// <summary>Lời từ chối chung (bảo trì, bắt cập nhật, bị đẩy ra, bị khoá): ServerRefusal đã đưa về màn Loading — dừng im.</summary>
            Refused,
        }

        private static GameConfigData current;
        private static GameConfigData empty;
        private static bool warnedEmpty;
        private static bool asking;
        /// <summary>Người chờ lượt hỏi đang chạy — gọi Refresh lúc đang hỏi thì chờ chung, không gọi thêm.</summary>
        private static Action<Status> waiting;

        /// <summary>Có bản cấu hình trong bộ nhớ.</summary>
        public static bool Loaded => current != null;

        /// <summary>Mã bản đang giữ (rỗng = chưa có).</summary>
        public static string Version => current != null ? current.version : string.Empty;

        /// <summary>Có bản MỚI (khác version đang giữ) — màn đang mở vẽ lại.</summary>
        public static event Action Changed;

        /// <summary>
        /// Bản cấu hình để ĐỌC. Chưa có (mở thẳng một scene trong Editor, không qua màn Loading) thì trả bản rỗng và báo lỗi MỘT lần —
        /// không bịa số.
        /// </summary>
        public static GameConfigData Data
        {
            get
            {
                if (current != null) return current;
                if (!warnedEmpty)
                {
                    warnedEmpty = true;
                    Debug.LogError("[Cấu hình] Chưa có cấu hình từ máy chủ (mở thẳng một scene mà không qua màn Loading?) — giá, mốc, thưởng đều trống cho tới khi tải xong.");
                }
                return empty ?? (empty = GameConfigData.Empty());
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStatics()
        {
            current = null;
            warnedEmpty = false;
            asking = false;
            waiting = null;
            Changed = null;
        }

        /// <summary>
        /// Hỏi máy chủ có bản mới không. <paramref name="done"/>(trạng thái) — gọi sau khi đã đổi bản trong bộ nhớ và đã báo <see cref="Changed"/>.
        /// Hỏi hỏng (mạng, sai dạng) thì giữ bản đang có.
        /// </summary>
        public static void Refresh(Action<Status> done = null)
        {
            waiting += done;
            if (asking) return;
            asking = true;
            string etag = current != null ? "\"" + current.version + "\"" : null;
            ServerHttp.GetPublicIfNoneMatch("/v1/config", etag, (code, text) =>
            {
                asking = false;
                var status = Accept(code, text);
                var all = waiting;
                waiting = null;
                all?.Invoke(status);
            });
        }

        private static Status Accept(long code, string text)
        {
            if (code == 304)
            {
                if (current != null) return Status.Ok;
                Debug.LogError($"[Cấu hình] GET /v1/config trả 304 (không đổi) nhưng máy chưa giữ bản nào — {ServerConfig.Label}.");
                return Status.Failed;
            }
            if (code == 403 || code == 426 || code == 503) return Status.Refused;   // ServerRefusal (trong ServerHttp) đã xử lý
            if (code != 200)
            {
                Debug.LogWarning($"[Cấu hình] GET /v1/config {(code == 0 ? "không kết nối được" : "trả mã " + code)} — {ServerConfig.Label}.");
                return Status.Failed;
            }

            GameConfigData parsed;
            try { parsed = GameConfigData.Parse(text); }
            catch (Exception e)
            {
                Debug.LogError($"[Cấu hình] /v1/config trả sai dạng: {e.Message}");
                return Status.Failed;
            }

            if (current != null && current.version == parsed.version) return Status.Ok;
            bool first = current == null;
            current = parsed;
            Debug.Log($"[Cấu hình] {(first ? "Đã tải" : "Có bản mới")} cấu hình máy chủ, bản {parsed.version}.");
            RaiseChanged();
            return Status.Ok;
        }

        /// <summary>Báo từng màn, một màn lỗi không chặn màn khác (và không chặn <c>done</c> của Refresh).</summary>
        private static void RaiseChanged()
        {
            var handlers = Changed;
            if (handlers == null) return;
            foreach (Action h in handlers.GetInvocationList())
            {
                try { h(); }
                catch (Exception e) { Debug.LogException(e); }
            }
        }
    }
}
