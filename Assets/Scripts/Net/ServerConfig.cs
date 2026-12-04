using System;
using Coinpybara.Account;
using Coinpybara.Shop;

namespace Coinpybara.Net
{
    /// <summary>
    /// Máy chủ đang dùng (HANDOFF_Coinpybara_LuatChayMayChu, user chốt 29/11/2026): mặc định máy chủ THẬT.
    /// Trong Editor đổi bằng menu Coinpybara ▸ Máy chủ ▸ Thật / Trên máy (npm run dev). Bản build luôn dùng máy chủ thật,
    /// trừ khi mở với <c>-serverUrl &lt;địa chỉ&gt;</c> (bản build test tự động trỏ vào wrangler dev).
    /// Máy chủ trên máy nhận vé chạy thử "dev:&lt;PlayerId&gt;" (Server/worker/.dev.vars có DEV_AUTH=1), không cần Firebase.
    /// </summary>
    public static class ServerConfig
    {
        public const string RealUrl = "https://coinpybara.coinpybara.workers.dev";
        public const string LocalUrl = "http://127.0.0.1:8787";
        /// <summary>EditorPrefs: true = máy chủ trên máy.</summary>
        public const string EditorPrefKey = "Coinpybara.Server.Local";

        private static readonly string overrideUrl = Arg("-serverUrl");

        /// <summary>Đang dùng máy chủ trên máy (npm run dev).</summary>
        public static bool UseLocal
        {
            get
            {
                if (!string.IsNullOrEmpty(overrideUrl)) return overrideUrl.Contains("127.0.0.1") || overrideUrl.Contains("localhost");
#if UNITY_EDITOR
                return UnityEditor.EditorPrefs.GetBool(EditorPrefKey, false);
#else
                return false;
#endif
            }
        }

        public static string BaseUrl => !string.IsNullOrEmpty(overrideUrl) ? overrideUrl.TrimEnd('/') : UseLocal ? LocalUrl : RealUrl;
        public static string WsBase => BaseUrl.Replace("https://", "wss://").Replace("http://", "ws://");

        /// <summary>Tên máy chủ để báo lỗi cho người làm game ("máy chủ trên máy" → nhớ npm run dev).</summary>
        public static string Label => UseLocal ? $"máy chủ trên máy ({BaseUrl}) — đã chạy `npm run dev` trong Server/worker chưa?" : $"máy chủ thật ({BaseUrl})";

        /// <summary>
        /// Mã của mình bên máy chủ (id trong phòng, ghế, chat…): máy chủ trên máy dùng vé dev nên là PlayerId đã làm sạch;
        /// máy chủ thật là Firebase uid.
        /// </summary>
        public static string MyUid
        {
            get
            {
                var acc = GameServices.Account;
                if (UseLocal) return string.IsNullOrEmpty(acc.PlayerId) ? "me" : Clean(acc.PlayerId);
                return string.IsNullOrEmpty(acc.AuthUid) ? "me" : acc.AuthUid;
            }
        }

        /// <summary>Vé đăng nhập gửi máy chủ. null = chưa đăng nhập / không lấy được vé.</summary>
        public static void Token(Action<string> done)
        {
            var acc = GameServices.Account;
            if (UseLocal)
            {
                done(string.IsNullOrEmpty(acc.PlayerId) ? null : "dev:" + Clean(acc.PlayerId));
                return;
            }
            acc.GetIdToken(done);
        }

        /// <summary>
        /// Phần truy vấn hồ sơ: tên + nhân vật đang diện (máy chủ tự làm sạch). Vé KHÔNG nằm ở đây mà ở header
        /// <see cref="AuthHeader"/> (lỗi 6.6, 30/11/2026: vé trong địa chỉ dễ lọt vào nhật ký máy chủ / proxy).
        /// </summary>
        public static string ProfileQuery()
        {
            string name = $"name={Uri.EscapeDataString(GameServices.Account.DisplayName ?? "")}";
            // Chưa có bản chụp state (các lệnh gọi lúc Loading: nhận phiên, GET /v1/state…): bỏ phần nhân vật — máy chủ tự lấy từ state của
            // tài khoản; đọc EquippedCharacter lúc này chỉ ra bản trống và ghi lỗi giả "Chưa tải state".
            if (!ServerState.Has) return name;
            string ch = EquippedCharacter.CurrentId;
            if (string.IsNullOrEmpty(ch)) ch = ShopIds.CapyCa;
            return $"{name}&char={Uri.EscapeDataString(ch)}";
        }

        /// <summary>
        /// Header mang phiên bản app (Application.version) — máy chủ so với MIN_APP_VERSION, cũ hơn thì từ chối 426 'update'
        /// (rà lỗi 02/12 #34, Server/worker/src/game/gate.ts). Gửi kèm mọi yêu cầu HTTP / WebSocket.
        /// </summary>
        public const string VersionHeader = "X-Coinpybara-Version";

        /// <summary>
        /// Header mang tên nền tảng (<see cref="PlatformName"/>) — máy chủ gắn nhãn THỬ cho số liệu thống kê khi là "Editor" / "Windows"
        /// (Docs/KeHoach_ThongKe.md, Đợt 6). Gửi kèm mọi yêu cầu HTTP / WebSocket cùng <see cref="VersionHeader"/>.
        /// </summary>
        public const string PlatformHeader = "X-Coinpybara-Platform";

        /// <summary>Tên nền tảng gửi máy chủ. "Editor" và "Windows" đúng từng chữ: máy chủ coi là máy thử.</summary>
        public static string PlatformName
        {
            get
            {
#if UNITY_EDITOR
                return "Editor";
#else
                switch (UnityEngine.Application.platform)
                {
                    case UnityEngine.RuntimePlatform.WindowsPlayer: return "Windows";
                    case UnityEngine.RuntimePlatform.Android: return "Android";
                    case UnityEngine.RuntimePlatform.IPhonePlayer: return "iOS";
                    case UnityEngine.RuntimePlatform.OSXPlayer: return "Mac";
                    case UnityEngine.RuntimePlatform.LinuxPlayer: return "Linux";
                    default: return UnityEngine.Application.platform.ToString();
                }
#endif
            }
        }

        /// <summary>Header mang mã phiên máy (mỗi tài khoản một máy — Coinpybara.Account.SessionLink, 01/12/2026).</summary>
        public const string SessionHeader = "X-Coinpybara-Session";

        /// <summary>
        /// Mã phiên máy hiện hành (SessionLink đặt khi nhận phiên). Có thì gửi kèm mọi yêu cầu HTTP / WebSocket ở header
        /// <see cref="SessionHeader"/>: máy chủ từ chối (403 'kicked') nếu máy khác đã nhận phiên sau.
        /// </summary>
        public static string SessionId { get; set; }

        /// <summary>Giá trị header <c>Authorization</c> mang vé (HTTP lẫn WebSocket — máy chủ đọc header trước ?token=).</summary>
        public static string AuthHeader(string token) => "Bearer " + token;

        /// <summary>Địa chỉ đầy đủ: <paramref name="baseUrl"/> + <paramref name="path"/> + phần hồ sơ.</summary>
        public static string Url(string baseUrl, string path) => $"{baseUrl}{path}{(path.Contains("?") ? "&" : "?")}{ProfileQuery()}";

        /// <summary>Vé dev: chỉ chữ, số, gạch dưới (máy chủ kiểm định dạng uid).</summary>
        private static string Clean(string id)
        {
            var sb = new System.Text.StringBuilder();
            foreach (char c in id) sb.Append(char.IsLetterOrDigit(c) && c < 128 ? c : '_');
            return sb.ToString();
        }

        private static string Arg(string key)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (a[i] == key) return a[i + 1];
            return null;
        }
    }
}
