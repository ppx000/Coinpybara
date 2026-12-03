using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Account;

namespace Coinpybara.Net
{
    /// <summary>Trả lời của máy chủ cho một yêu cầu state / lệnh / thư (Server/worker/src/index.ts, game/economy/).</summary>
    public sealed class ApiReply
    {
        /// <summary>HTTP 200 và { ok: true }.</summary>
        public bool Ok;
        /// <summary>Mã HTTP — 0 = không kết nối được, <see cref="ServerHttp.NoToken"/> = chưa có vé đăng nhập.</summary>
        public long Http;
        /// <summary>Mã lỗi nghiệp vụ ({ ok:false, code }) hoặc lỗi chung ({ error }) — insufficient, owned, notReady, kicked…; rỗng nếu không có.</summary>
        public string Code = string.Empty;
        public string Reason = string.Empty;
        public long RetryAfterMs;
        public JToken Result;
        /// <summary>state (PublicState) của trả lời.</summary>
        public JObject State;
        /// <summary>Hộp thư hiện tại — chỉ lệnh thư, GET /v1/mail, /v1/account/linked.</summary>
        public JArray Mail;
        public JObject Raw;
        /// <summary>Lượt đăng nhập + tài khoản lúc GỬI. Trả lời về muộn khi đã đổi lượt / tài khoản thì <see cref="Stale"/>.</summary>
        public int Epoch;
        public string Uid;

        /// <summary>Đã đổi tài khoản / đăng xuất giữa lúc gửi và lúc nhận — bỏ trả lời này (lỗi #3).</summary>
        public bool Stale => Epoch != ServerState.Epoch || Uid != ServerState.CurrentUid;

        /// <summary>Lời từ chối chung đã được <see cref="ServerRefusal"/> xử lý (về màn Loading…): bên gọi chỉ cần dừng im lặng.</summary>
        public bool Global => Http == 426 || Http == 503 || (Http == 403 && (Code == "kicked" || Code == "banned" || Code == "tutorialRequired"));

        /// <summary>Không tới được máy chủ / lỗi máy chủ không rõ: hộp MẤT KẾT NỐI + THỬ LẠI (cùng mã lệnh).</summary>
        public bool Offline => !Global && (Http == 0 || Http == ServerHttp.NoToken || (Http >= 500 && string.IsNullOrEmpty(Code)));
    }

    /// <summary>
    /// Gọi máy chủ giữ dữ liệu: GET /v1/state, POST /v1/account/init, POST /v1/cmd/&lt;lệnh&gt;, /v1/account/linked, GET /v1/mail,
    /// GET /v1/players/{id}/card. Chỉ GỬI + ĐỌC trả lời; áp state / hiện vòng chờ / báo lỗi là việc của <see cref="ServerState"/> và
    /// <see cref="CommandRunner"/>.
    /// Mỗi lần bấm sinh một reqId mới (<see cref="NewReqId"/>); gửi lại sau mất mạng dùng CÙNG mã — máy chủ trả đúng kết quả cũ,
    /// không làm lại (Rung Cây không quay lần hai).
    /// </summary>
    public static class GameApi
    {
        /// <summary>Thời gian chờ một lệnh (giây). Ngắn hơn mặc định 15 s: thử lại cùng reqId nên an toàn.</summary>
        public const int CommandTimeout = 10;

        public static string NewReqId() => Guid.NewGuid().ToString("N");

        public static void GetState(Action<ApiReply> done) => Call("GET", "/v1/state", null, done);

        public static void InitAccount(Action<ApiReply> done) => Call("POST", "/v1/account/init", "{}", done);

        public static void GetMail(Action<ApiReply> done) => Call("GET", "/v1/mail", null, done);

        /// <summary>Khách vừa liên kết Google / Facebook (hoặc gắn email xong) và đã làm mới vé: máy chủ đọc cách đăng nhập rồi tặng quà.</summary>
        public static void Linked(Action<ApiReply> done) => Call("POST", "/v1/account/linked", "{}", done);

        /// <summary>Hồ sơ công khai của người khác. <c>card</c> null (bot, chưa có state, vừa xoá) → Ok với Result = null.</summary>
        public static void GetCard(string uid, Action<ApiReply> done) => Call("GET", $"/v1/players/{Uri.EscapeDataString(uid)}/card", null, done);

        /// <summary>Một lệnh: body { reqId, ...args }.</summary>
        public static void Command(string op, JObject args, string reqId, Action<ApiReply> done)
        {
            var body = args != null ? new JObject(args) : new JObject();
            body["reqId"] = reqId;
            Call("POST", "/v1/cmd/" + op, body.ToString(Newtonsoft.Json.Formatting.None), done, CommandTimeout);
        }

        private static void Call(string method, string path, string body, Action<ApiReply> done, int timeout = 15)
        {
            int epoch = ServerState.Epoch;
            string uid = ServerState.CurrentUid;
            ServerHttp.Send(method, path, body, (http, text) =>
            {
                var r = new ApiReply { Http = http, Epoch = epoch, Uid = uid };
                try
                {
                    if (!string.IsNullOrEmpty(text) && text.TrimStart().StartsWith("{"))
                    {
                        var o = JObject.Parse(text);
                        r.Raw = o;
                        r.Code = (string)o["code"] ?? (string)o["error"] ?? string.Empty;
                        r.Reason = (string)o["reason"] ?? string.Empty;
                        r.RetryAfterMs = o["retryAfterMs"] != null ? (long)o["retryAfterMs"] : 0;
                        r.Result = o["result"];
                        r.State = o["state"] as JObject;
                        r.Mail = (o["mail"] ?? o["items"]) as JArray;
                        var ok = o["ok"];
                        r.Ok = http == 200 && ok != null && ok.Type == JTokenType.Boolean && (bool)ok;
                    }
                }
                catch (Exception e)
                {
                    Debug.LogError($"[Máy chủ] Trả lời {path} sai dạng: {e.Message} — {text}");
                    r.Ok = false;
                    r.Code = "badReply";
                }
                done?.Invoke(r);
            }, timeout);
        }
    }
}
