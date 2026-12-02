using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Shop;

namespace Coinpybara.Net
{
    /// <summary>
    /// Lấy giờ máy chủ cho <see cref="ShopClock"/> (Đợt 5, user chốt 30/11/2026): GET /v1/health → { ok, time } (time = ms từ
    /// 1970, UTC — Server/worker/src/index.ts), không cần vé đăng nhập. Mốc giờ lấy ở giữa lượt đi-về.
    ///   • Màn Loading hỏi một lần mỗi lần mở game (<see cref="Coinpybara.Loading.ServerClockStep"/>, bước bắt buộc: lỗi thì hộp
    ///     MẤT KẾT NỐI có THỬ LẠI, không vào màn hình chính).
    ///   • Vào game rồi: quay lại từ nền (OnApplicationPause false) thì hỏi lại ngầm — đồng hồ đơn điệu của máy có thể đứng
    ///     khi máy ngủ sâu. Hỏi lại hỏng thì giữ mốc cũ (vào game rồi mà mất mạng vẫn dùng độ lệch đã lấy — user chốt).
    /// Cùng lượt trả lời còn có trạng thái máy chủ (bảo trì / phiên bản app thấp nhất / email hỗ trợ) → <see cref="ServerStatus"/>.
    /// Một GameObject ẩn sống qua mọi scene, tạo lần đầu hỏi xong.
    /// </summary>
    public class ServerClock : MonoBehaviour
    {
        private static ServerClock instance;
        private static bool asking;
        /// <summary>Người chờ lượt hỏi đang chạy — gọi Sync lúc đang hỏi thì chờ chung, không gọi thêm.</summary>
        private static Action<bool> waiting;

        /// <summary>Hỏi giờ máy chủ. <paramref name="done"/>(true) khi đã ghi vào ShopClock; false = mất mạng / máy chủ lỗi (đã log).</summary>
        public static void Sync(Action<bool> done)
        {
            waiting += done;
            if (asking) return;
            double sent = Time.realtimeSinceStartupAsDouble;
            asking = true;
            ServerHttp.GetPublic("/v1/health", (code, text) =>
            {
                asking = false;
                double got = Time.realtimeSinceStartupAsDouble;
                bool ok = Accept(code, text, (sent + got) * 0.5d);
                if (ok) EnsureRunner();
                var all = waiting;
                waiting = null;
                all?.Invoke(ok);
            });
        }

        private static bool Accept(long code, string text, double realtime)
        {
            if (code != 200)
            {
                Debug.LogWarning($"[Giờ máy chủ] GET /v1/health {(code == 0 ? "không kết nối được" : "trả mã " + code)} — {ServerConfig.Label}.");
                return false;
            }
            // Không tự đổi chữ dạng ngày giờ thành Date (rà lỗi 02/12 #33): MAINTENANCE_UNTIL ghi "2026-12-03T15:00:00" thì vẫn là
            // chữ, hộp bảo trì hiện nguyên văn — trước đây thành Date, ServerStatus đọc ra rỗng và coi như không bảo trì.
            JObject o = null;
            if (!string.IsNullOrEmpty(text))
            {
                try
                {
                    using (var reader = new Newtonsoft.Json.JsonTextReader(new System.IO.StringReader(text)) { DateParseHandling = Newtonsoft.Json.DateParseHandling.None })
                        o = JObject.Load(reader);
                }
                catch (Exception e) { Debug.LogError($"[Giờ máy chủ] /v1/health trả sai dạng: {e.Message} — {text}"); }
            }
            var t = o?["time"];
            if (t == null || (t.Type != JTokenType.Integer && t.Type != JTokenType.Float))
            {
                Debug.LogError($"[Giờ máy chủ] /v1/health không có trường 'time' (máy chủ cũ?): {text}");
                return false;
            }
            ShopClock.SetServerTime((long)t, realtime);
            ServerStatus.Accept(o as JObject, realtime);
            return true;
        }

        private static void EnsureRunner()
        {
            if (instance != null || !Application.isPlaying) return;
            var go = new GameObject("[ServerClock]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<ServerClock>();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused || asking) return;
            Sync(ok => { if (!ok) Debug.LogWarning("[Giờ máy chủ] Quay lại game: hỏi lại giờ máy chủ chưa được — giữ mốc giờ cũ."); });
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }
    }
}
