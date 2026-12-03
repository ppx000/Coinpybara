using System;
using UnityEngine;
using Coinpybara.Net;
using Coinpybara.Online;

namespace Coinpybara.Account
{
    /// <summary>
    /// Mỗi tài khoản chỉ chơi trên MỘT máy (HANDOFF Đăng nhập: "Đăng nhập ở máy thứ hai → đẩy máy cũ ra"; user chốt
    /// 01/12/2026 báo máy cũ NGAY). Máy chủ: Server/worker/src/game/session.ts.
    ///
    /// Màn Loading (sau đăng nhập, trước khi tải hồ sơ) gọi <see cref="Claim"/>: tạo mã phiên mới, mở WebSocket
    /// /v1/session?claim=1 — máy chủ ghi máy này là máy dùng tài khoản và đẩy máy khác ra. Kết nối giữ suốt lần chơi (rảnh thì
    /// không tốn lượt gói miễn phí: ping do Cloudflare tự trả lời). Rớt mạng thì tự nối lại (claim=0, 1 → 2 → 4 … 30 s).
    /// Mã phiên gửi kèm mọi yêu cầu (<see cref="ServerConfig.SessionId"/>), máy chủ chặn yêu cầu từ phiên cũ.
    ///
    /// Bị đẩy ra (tin 'kicked' / đóng 4409 / lệnh nào đó trả 403 'kicked'): bỏ bản chụp state (<see cref="ServerState.Clear"/>), về
    /// thẳng màn Loading và hiện hộp ĐĂNG NHẬP Ở MÁY KHÁC ở đó (<see cref="SessionLostWatcher.Kicked"/> — rà lỗi 02/12 #4–#6);
    /// bấm ĐĂNG NHẬP LẠI thì đăng xuất (user chốt 01/12/2026 — phải đăng nhập lại từ đầu) → màn Đăng nhập. Đăng nhập xong thì
    /// nhận phiên lại → máy kia bị đẩy ra.
    /// </summary>
    public static class SessionLink
    {
        private const int CloseKicked = 4409;

        private static ServerSocket socket;
        /// <summary>Tài khoản (PlayerId) đang giữ phiên.</summary>
        private static string owner;
        private static string sid;
        private static bool ready;
        private static float retry = 1f;
        /// <summary>Lần nhận phiên đang chờ máy chủ trả lời.</summary>
        private static Action<bool> pending;

        /// <summary>Máy này đang giữ phiên của tài khoản <paramref name="playerId"/> (màn Loading lần sau khỏi nhận lại).</summary>
        public static bool ReadyFor(string playerId) => ready && socket != null && owner == playerId;

        /// <summary>
        /// Nhận phiên cho tài khoản đang đăng nhập. done(true) = máy chủ đã nhận; done(false) = không nối được (đã log) —
        /// màn Loading hiện hộp MẤT KẾT NỐI, THỬ LẠI gọi lại.
        /// </summary>
        public static void Claim(Action<bool> done)
        {
            Stop();
            owner = GameServices.Account.PlayerId;
            sid = Guid.NewGuid().ToString("N");
            pending = done;
            retry = 1f;
            Connect(true);
        }

        /// <summary>Đăng xuất / xoá tài khoản: đóng kết nối phiên, thôi gửi mã phiên.</summary>
        public static void Stop()
        {
            var s = socket;
            socket = null;
            s?.Dispose();
            ready = false;
            owner = null;
            sid = null;
            ServerConfig.SessionId = null;
            var p = pending;
            pending = null;
            p?.Invoke(false);
        }

        private static void Connect(bool claim)
        {
            socket?.Dispose();
            var s = new ServerSocket();
            socket = s;
            s.Message += text => { if (s == socket) OnMessage(text); };
            s.Closed += (code, reason) => { if (s == socket) OnClosed(code, reason); };
            s.Opened += () => { if (s == socket) retry = 1f; };
            s.Open($"/v1/session?sid={sid}&claim={(claim ? 1 : 0)}");
        }

        private static void OnMessage(string text)
        {
            var m = NetJson.Parse(text);
            switch ((string)m?["t"])
            {
                case "session":
                    ready = true;
                    ServerConfig.SessionId = sid;
                    Debug.Log("[Phiên] Máy này đang giữ phiên tài khoản.");
                    var p = pending;
                    pending = null;
                    p?.Invoke(true);
                    return;
                case "kicked":
                    Kicked();
                    return;
            }
        }

        private static void OnClosed(int code, string reason)
        {
            if (code == CloseKicked) { Kicked(); return; }
            if (pending != null)
            {
                // Chưa nhận được phiên lần đầu: báo màn Loading (hộp MẤT KẾT NỐI), không tự nối lại.
                Debug.LogWarning($"[Phiên] Không nối được kết nối phiên: {code} {reason} — {ServerConfig.Label}");
                var p = pending;
                pending = null;
                var s = socket;
                socket = null;
                s?.Dispose();
                p.Invoke(false);
                return;
            }
            if (!ready) return;
            float wait = retry;
            retry = Mathf.Min(30f, retry * 2f);
            Debug.LogWarning($"[Phiên] Mất kết nối phiên ({code} {reason}) — nối lại sau {wait:0} s.");
            string mine = sid;
            OnlineRunner.After(wait, () => { if (ready && sid == mine) Connect(false); });
        }

        /// <summary>Máy chủ từ chối một yêu cầu vì máy này không còn giữ phiên (403 'kicked') — như nhận tin đẩy ra.</summary>
        public static void KickedByServer()
        {
            if (sid == null && !ready) return;   // đã xử lý (đã đẩy ra / đã đăng xuất)
            Kicked();
        }

        private static void Kicked()
        {
            Debug.LogWarning("[Phiên] Tài khoản vừa vào game trên máy khác — máy này bị đẩy ra.");
            // Bị đẩy ngay lúc đang nhận phiên (hiếm): không báo "mất kết nối" cho màn Loading — hộp dưới đây đưa về Loading.
            pending = null;
            Stop();
            ServerState.Clear();
            // Về thẳng màn Loading, hộp ĐĂNG NHẬP Ở MÁY KHÁC hiện ở đó (rà lỗi 02/12 #4–#6). Chưa đăng xuất ngay: gỡ Phòng chờ /
            // màn ghép còn phải gửi lệnh rời phòng / huỷ ghép (cần vé); bấm ĐĂNG NHẬP LẠI mới đăng xuất (vẫn phải đăng nhập lại
            // từ đầu — user chốt 01/12/2026).
            SessionLostWatcher.Kicked();
        }
    }
}
