using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Một kết nối WebSocket tới máy chủ (System.Net.WebSockets — chạy được trên Android / iOS / máy tính).
    /// Nhận ở luồng nền, mọi sự kiện (<see cref="Opened"/>, <see cref="Message"/>, <see cref="Closed"/>,
    /// <see cref="PingChanged"/>) bắn ở LUỒNG CHÍNH của Unity qua <see cref="OnlineRunner"/>.
    /// Ping: cứ <see cref="PingSeconds"/> gửi chuỗi trần "ping" — Cloudflare tự trả "pong" không đánh thức máy chủ.
    /// Quá <see cref="StallSeconds"/> không có pong (mạng lag làm kết nối "chết" mà không báo) → tự đóng và báo
    /// <see cref="Closed"/> như rớt mạng, để bên dùng nối lại thay vì chờ mãi. Không tính lúc app bị dừng (chuyển app,
    /// máy treo tiến trình, đứng hình): hai nhịp cách nhau quá <see cref="PingSeconds"/> mà đang có ping chờ thì đếm lại
    /// <see cref="StallSeconds"/> từ lúc chạy lại và gửi ngay một ping mới (user chốt 30/11/2026 — trước đây quay lại app
    /// là bị ngắt oan khi pong chưa kịp về).
    /// Không tự nối lại: dịch vụ dùng nó (ván, phòng, ghép bàn) tự quyết vì mỗi nơi xử lý khác nhau.
    /// </summary>
    public sealed class ServerSocket : IDisposable
    {
        public const float PingSeconds = 4f;
        public const float StallSeconds = 10f;

        public event Action Opened;
        public event Action<string> Message;
        /// <summary>(mã đóng — 1006 = rớt mạng / không kết nối được, lý do).</summary>
        public event Action<int, string> Closed;
        public event Action<int> PingChanged;

        public bool IsOpen => ws != null && ws.State == WebSocketState.Open;
        /// <summary>Ping gần nhất (ms), −1 = chưa đo.</summary>
        public int PingMs { get; private set; } = -1;

        private readonly ConcurrentQueue<Action> inbox = new ConcurrentQueue<Action>();
        private ClientWebSocket ws;
        private CancellationTokenSource cts;
        private Task sendChain = Task.CompletedTask;
        private readonly Stopwatch pingWatch = new Stopwatch();
        private float nextPingAt;
        /// <summary>Lúc gửi ping đầu tiên chưa có pong (OnlineRunner.Now); &lt; 0 = không có ping nào đang chờ.</summary>
        private float pingOutAt = -1f;
        /// <summary>Lúc chạy nhịp <see cref="Pump"/> trước (OnlineRunner.Now); &lt; 0 = chưa chạy nhịp nào.</summary>
        private float lastPumpAt = -1f;
        private bool disposed;

        public ServerSocket()
        {
            OnlineRunner.AddTick(Pump);
        }

        /// <summary>
        /// Mở kết nối tới đường dẫn (vd "/v1/matches/m_x"), kèm vé (header Authorization) + tên + nhân vật (địa chỉ). Đang mở
        /// thì đóng cái cũ.
        /// </summary>
        public void Open(string path)
        {
            Close();
            ServerConfig.Token(token =>
            {
                if (disposed) return;
                if (string.IsNullOrEmpty(token)) { Closed?.Invoke(4401, "Chưa đăng nhập — không có vé gửi máy chủ."); return; }
                string url = ServerConfig.Url(ServerConfig.WsBase, path);
                cts = new CancellationTokenSource();
                var socket = new ClientWebSocket();
                // Vé ở header của lần bắt tay, không ở địa chỉ (lỗi 6.6).
                socket.Options.SetRequestHeader("Authorization", ServerConfig.AuthHeader(token));
                socket.Options.SetRequestHeader(ServerConfig.VersionHeader, UnityEngine.Application.version);
                socket.Options.SetRequestHeader(ServerConfig.PlatformHeader, ServerConfig.PlatformName);
                string sid = ServerConfig.SessionId;
                if (!string.IsNullOrEmpty(sid)) socket.Options.SetRequestHeader(ServerConfig.SessionHeader, sid);
                ws = socket;
                _ = Run(url, socket, cts.Token);
            });
        }

        private async Task Run(string url, ClientWebSocket s, CancellationToken ct)
        {
            int code = 1006;
            string reason = "mất kết nối";
            try
            {
                await s.ConnectAsync(new Uri(url), ct);
                inbox.Enqueue(() => { if (s == ws) { nextPingAt = 0f; pingOutAt = -1f; Opened?.Invoke(); } });
                var buf = new byte[32 * 1024];
                var acc = new MemoryStream();
                while (s.State == WebSocketState.Open && !ct.IsCancellationRequested)
                {
                    var r = await s.ReceiveAsync(new ArraySegment<byte>(buf), ct);
                    if (r.MessageType == WebSocketMessageType.Close) break;
                    acc.Write(buf, 0, r.Count);
                    if (!r.EndOfMessage) continue;
                    string text = Encoding.UTF8.GetString(acc.ToArray());
                    acc.SetLength(0);
                    if (text == "pong")
                    {
                        int ms = (int)pingWatch.ElapsedMilliseconds;
                        inbox.Enqueue(() => { if (s != ws) return; pingOutAt = -1f; PingMs = ms; PingChanged?.Invoke(ms); });
                    }
                    else inbox.Enqueue(() => { if (s == ws) Message?.Invoke(text); });
                }
                if (s.CloseStatus.HasValue) { code = (int)s.CloseStatus.Value; reason = s.CloseStatusDescription; }
            }
            catch (OperationCanceledException) { return; }   // mình tự đóng
            catch (Exception e) { reason = e.GetBaseException().Message; }
            inbox.Enqueue(() =>
            {
                if (s != ws) return;
                ws = null;
                // Máy chủ đóng vì lý do chung (bị đẩy ra 4409, bị khoá 4423, bảo trì 4503, bắt cập nhật 4426 — rà lỗi 02/12):
                // xử lý một chỗ (về màn Loading…), rồi vẫn báo bên dùng như thường.
                Coinpybara.Account.ServerRefusal.FromClose(code);
                Closed?.Invoke(code, reason);
            });
        }

        /// <summary>Gửi một chuỗi (JSON hoặc "ping"). Chưa mở thì bỏ qua.</summary>
        public void SendText(string text)
        {
            var s = ws;
            if (s == null) return;
            var bytes = new ArraySegment<byte>(Encoding.UTF8.GetBytes(text));
            // Gửi lần lượt: ClientWebSocket không cho hai lần gửi chồng nhau.
            sendChain = sendChain.ContinueWith(async _ =>
            {
                try { if (s.State == WebSocketState.Open) await s.SendAsync(bytes, WebSocketMessageType.Text, true, CancellationToken.None); }
                catch { /* đang đóng — Run sẽ báo Closed */ }
            }, TaskScheduler.Default).Unwrap();
        }

        public void Send(object msg) => SendText(NetJson.Write(msg));

        private void Pump()
        {
            while (inbox.TryDequeue(out var a))
            {
                try { a(); }
                catch (Exception e) { UnityEngine.Debug.LogException(e); }
            }
            float now = OnlineRunner.Now;
            // Hai nhịp cách nhau quá PingSeconds = app vừa bị dừng / đứng hình. Ngưỡng chỉ cần nhỏ hơn hẳn StallSeconds; đổi
            // chu kỳ ping thì xem lại ngưỡng này.
            bool resumed = lastPumpAt >= 0f && now - lastPumpAt > PingSeconds;
            lastPumpAt = now;
            if (!IsOpen) return;
            // Pong đã về (kể cả lúc app bị dừng) thì nằm trong hộp thư, được xử lý ở trên trước khi kiểm.
            if (resumed && pingOutAt >= 0f)
            {
                // Không tính thời gian app bị dừng: đếm lại từ bây giờ và gửi ngay một ping mới. Pong của ping cũ về muộn
                // thì PingMs hiện số nhỏ hơn thật đúng một lần — chấp nhận.
                pingOutAt = now;
                pingWatch.Restart();
                nextPingAt = now;
            }
            if (pingOutAt >= 0f && now - pingOutAt > StallSeconds)
            {
                Stall();
                return;
            }
            if (OnlineRunner.Now >= nextPingAt)
            {
                nextPingAt = OnlineRunner.Now + PingSeconds;
                // Đo ping từ lần gửi đầu tiên chưa có pong.
                if (pingOutAt < 0f) { pingOutAt = OnlineRunner.Now; pingWatch.Restart(); }
                SendText("ping");
            }
        }

        /// <summary>Kết nối không còn trả lời: đóng hẳn rồi báo Closed như rớt mạng.</summary>
        private void Stall()
        {
            UnityEngine.Debug.LogWarning($"[Mạng] {StallSeconds:0} s không nhận được pong — coi như rớt mạng, đóng kết nối.");
            // ws = null trước: Run có báo gì thêm cũng bị bỏ qua. Bỏ ngang (Abort), không chờ bắt tay đóng trên đường đã chết.
            var s = ws;
            ws = null;
            try { cts?.Cancel(); } catch { /* đã huỷ */ }
            cts = null;
            try { s?.Abort(); } catch { /* bỏ qua */ }
            pingOutAt = -1f;
            Closed?.Invoke(1006, "không có phản hồi");
        }

        public void Close()
        {
            var s = ws;
            ws = null;
            try { cts?.Cancel(); } catch { /* đã huỷ */ }
            cts = null;
            if (s == null) return;
            try
            {
                if (s.State == WebSocketState.Open)
                    _ = s.CloseOutputAsync(WebSocketCloseStatus.NormalClosure, "bye", CancellationToken.None);
                else s.Abort();
            }
            catch { /* bỏ qua */ }
        }

        public void Dispose()
        {
            disposed = true;
            Close();
            OnlineRunner.RemoveTick(Pump);
        }
    }
}
