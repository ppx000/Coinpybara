using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Networking;
using Coinpybara.Account;
using Coinpybara.Mail;
using Coinpybara.Net;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Công cụ lẻ ▸ Xoá tiến trình người chơi (Đợt 7, 04/12/2026): gọi POST /v1/dev/reset của máy chủ — xoá state + hộp thư của
    /// tài khoản đang đăng nhập rồi tạo lại như tài khoản mới (Server/worker/src/index.ts, StateService.devReset).
    /// Chỉ chạy trong Play mode, khi đã đăng nhập (cần vé của người chơi). Máy chủ chạy thử trên máy (DEV_AUTH=1) nhận luôn; máy chủ
    /// thật chỉ nhận khi có header X-Admin-Token đúng ADMIN_TOKEN — mã đọc từ Server/worker/.admin.env (file không vào git; chỉ giữ
    /// trong bộ nhớ lúc gửi, KHÔNG ghi ra Console, KHÔNG chép đi đâu). Lớp này ở thư mục Editor nên không lọt vào bản build.
    /// Xong thì áp state mới (ghi đè bản chụp ServerState), tải lại hộp thư rồi về màn Loading để mọi màn vẽ lại từ đầu.
    /// </summary>
    internal static class DevResetProgress
    {
        private const string Who = "Xoá tiến trình";
        private const string Title = "Xoá tiến trình người chơi";
        private const string AdminEnvRelPath = "Server/worker/.admin.env";

        internal static void Run()
        {
            if (!EditorApplication.isPlaying)
            {
                Fail("Menu này chạy trong Play mode: bấm Play, vào game qua màn Loading và đăng nhập tài khoản muốn xoá, rồi chọn lại menu.");
                return;
            }
            if (!ServerState.Has || string.IsNullOrEmpty(ServerState.CurrentUid))
            {
                Fail("Chưa đăng nhập / chưa tải state. Vào game qua màn Loading, đăng nhập xong rồi chọn lại menu.");
                return;
            }

            string admin = null;
            if (!ServerConfig.UseLocal)
            {
                admin = ReadAdminToken(out string why);
                if (admin == null) { Fail(why); return; }
            }

            string uid = ServerState.CurrentUid;
            if (!EditorUtility.DisplayDialog(Title,
                    $"Xoá SẠCH Quýt, Ngọc, đồ, tiến độ, nhiệm vụ, thành tựu và hộp thư của tài khoản đang đăng nhập trên {ServerConfig.Label}?\nTài khoản sẽ như mới tạo. Không hoàn lại được.",
                    "Xoá", "Huỷ")) return;

            Send(admin, uid);
        }

        /// <summary>Đọc ADMIN_TOKEN từ Server/worker/.admin.env. Không có / thiếu mã → null + lý do (không chứa mã).</summary>
        private static string ReadAdminToken(out string why)
        {
            string path = Path.GetFullPath(Path.Combine(Application.dataPath, "..", AdminEnvRelPath));
            if (!File.Exists(path))
            {
                why = $"Máy chủ thật chỉ nhận lệnh xoá khi có mã quản trị, mà chưa thấy file {AdminEnvRelPath}. Tạo file đó với một dòng ADMIN_TOKEN=<mã> " +
                      "(mã đặt bằng `npx wrangler secret put ADMIN_TOKEN`; file không vào git), hoặc bật máy chủ trên máy (npm run dev) rồi chọn lại.";
                return null;
            }
            foreach (string raw in File.ReadAllLines(path, Encoding.UTF8))
            {
                string line = raw.Trim();
                if (!line.StartsWith("ADMIN_TOKEN=", StringComparison.Ordinal)) continue;
                string v = line.Substring("ADMIN_TOKEN=".Length).Trim().Trim('"', '\'');
                if (v.Length > 0) { why = null; return v; }
            }
            why = $"File {AdminEnvRelPath} không có dòng ADMIN_TOKEN=<mã> (hoặc mã để trống).";
            return null;
        }

        private static void Send(string admin, string uid)
        {
            int epoch = ServerState.Epoch;
            ServerConfig.Token(token =>
            {
                if (string.IsNullOrEmpty(token)) { Fail("Không lấy được vé đăng nhập. Đăng nhập lại rồi thử lại."); return; }
                var req = new UnityWebRequest(ServerConfig.Url(ServerConfig.BaseUrl, "/v1/dev/reset"), "POST")
                {
                    downloadHandler = new DownloadHandlerBuffer(),
                    uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes("{}")),
                    timeout = 15,
                };
                req.SetRequestHeader("Content-Type", "application/json");
                req.SetRequestHeader("Authorization", ServerConfig.AuthHeader(token));
                req.SetRequestHeader(ServerConfig.VersionHeader, Application.version);
                if (!string.IsNullOrEmpty(ServerConfig.SessionId)) req.SetRequestHeader(ServerConfig.SessionHeader, ServerConfig.SessionId);
                if (!string.IsNullOrEmpty(admin)) req.SetRequestHeader("X-Admin-Token", admin);
                req.SendWebRequest().completed += _ =>
                {
                    long http = req.result == UnityWebRequest.Result.ConnectionError ? 0 : req.responseCode;
                    string text = req.downloadHandler?.text;
                    req.Dispose();
                    if (epoch != ServerState.Epoch || uid != ServerState.CurrentUid) { Fail("Đã đổi / đăng xuất tài khoản giữa chừng — chưa áp kết quả. Chọn lại menu."); return; }
                    if (http == 200) Applied();
                    else if (http == 404) Fail("Máy chủ trả 404: không nhận lệnh xoá — mã quản trị trong file sai, hoặc máy chủ không chạy chế độ thử.");
                    else Fail($"Máy chủ trả HTTP {http} {text}");
                };
            });
        }

        /// <summary>Máy chủ đã xoá + tạo lại: lấy state mới ghi đè bản chụp, tải lại hộp thư, rồi về màn Loading.</summary>
        private static void Applied()
        {
            ServerState.RefreshQuiet(() =>
            {
                void Finish()
                {
                    Debug.Log($"<color=#FFB347>[{Who}]</color> Đã xoá tiến trình của tài khoản trên máy chủ. Về màn Loading để vẽ lại từ đầu.");
                    SessionLostWatcher.BackToLoading();
                }
                if (GameServices.Mail is ServerMailService mail) mail.Load(_ => Finish());
                else Finish();
            });
        }

        private static void Fail(string msg)
        {
            Debug.LogError($"[{Who}] {msg}");
            EditorUtility.DisplayDialog(Title, msg, "Đã hiểu");
        }
    }
}
