using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Net;

namespace Coinpybara.Account
{
    /// <summary>
    /// Góp ý gửi lên máy chủ (K20, 03/12/2026 — thay LocalFeedbackService chỉ ghi file trên máy). POST /v1/feedback kèm vé đăng nhập
    /// (Server/worker/src/game/feedback.ts): máy chủ cất vào hộp góp ý, mỗi tài khoản tối đa 1 góp ý / 60 giây và 5 / ngày
    /// (429 'too_many'). Chỉ báo <see cref="FeedbackResult.Ok"/> khi máy chủ đã cất — lỗi thì không ghi gì trên máy.
    /// </summary>
    public class ServerFeedbackService : IFeedbackService
    {
        private const string Path = "/v1/feedback";
        /// <summary>Thông tin máy dài nhất máy chủ nhận (FEEDBACK_DEVICE_MAX).</summary>
        private const int DeviceMax = 120;

        public void Send(FeedbackType type, string text, bool attachDeviceInfo, Action<FeedbackResult> done)
        {
            var body = new JObject { ["type"] = TypeName(type), ["text"] = text };
            if (attachDeviceInfo)
            {
                string device = SystemInfo.deviceModel + " · " + SystemInfo.operatingSystem;
                body["device"] = device.Length > DeviceMax ? device.Substring(0, DeviceMax) : device;
            }
            ServerHttp.Post(Path, body.ToString(Newtonsoft.Json.Formatting.None), (code, reply) => done?.Invoke(Map(code, reply)));
        }

        private static string TypeName(FeedbackType type)
        {
            switch (type)
            {
                case FeedbackType.Bug: return "bug";
                case FeedbackType.Idea: return "idea";
                default: return "other";
            }
        }

        private static FeedbackResult Map(long code, string reply)
        {
            if (code == 0)
            {
                Debug.LogWarning($"[Góp ý] Không kết nối được {ServerConfig.Label}.");
                return FeedbackResult.Offline;
            }
            JObject o = null;
            try { if (!string.IsNullOrEmpty(reply)) o = JObject.Parse(reply); }
            catch (Exception) { o = null; }
            var okToken = o?["ok"];
            if (code == 200 && okToken != null && okToken.Type == JTokenType.Boolean && (bool)okToken) return FeedbackResult.Ok;
            string why = (string)o?["code"] ?? (string)o?["error"];
            if (code == 429 && why == "too_many") return FeedbackResult.TooMany;
            if (code == ServerHttp.NoToken) Debug.LogError("[Góp ý] Chưa đăng nhập nên không có vé gửi góp ý.");
            else if (code == 404) Debug.LogError($"[Góp ý] Máy chủ chưa có lệnh POST {Path} (404) — chưa deploy? {ServerConfig.Label}.");
            else Debug.LogError($"[Góp ý] Máy chủ trả HTTP {code} {why} — {reply}");
            return FeedbackResult.Failed;
        }
    }
}
