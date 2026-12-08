using System;
using System.Threading.Tasks;
using FB = Firebase.Auth;

namespace Coinpybara.Account
{
    /// <summary>
    /// Vé lấy được từ Google / Facebook, trước khi đưa cho Firebase. status: Ok, Cancelled, Offline, Failed, NotSupported.
    /// name / email: tên và email bên Google / Facebook (điền sẵn ô tên; ghi vào hộp TÀI KHOẢN BỊ KHOÁ khi đăng nhập hỏng).
    /// </summary>
    public struct ProviderToken
    {
        public AuthStatus status;
        public AuthProvider provider;
        /// <summary>Google.</summary>
        public string idToken;
        /// <summary>Facebook; Google trên máy tính cũng có.</summary>
        public string accessToken;
        public string email;
        public string name;

        public static ProviderToken Of(AuthStatus s) => new ProviderToken { status = s };

        public FB.Credential ToCredential()
        {
            switch (provider)
            {
                case AuthProvider.Google: return FB.GoogleAuthProvider.GetCredential(idToken, accessToken);
                case AuthProvider.Facebook: return FB.FacebookAuthProvider.GetCredential(accessToken);
                default: throw new InvalidOperationException($"ProviderToken không dùng cho {provider}.");
            }
        }
    }

    /// <summary>
    /// Lấy vé Google / Facebook theo nền tảng (đợt 2):
    /// <list type="bullet">
    /// <item>Editor + bản Windows: mở trình duyệt, nhận kết quả qua cổng trên máy (<see cref="DesktopOAuth"/>).</item>
    /// <item>Android: Google qua Credential Manager (<see cref="AndroidGoogleLogin"/>), Facebook qua Facebook SDK for Unity (<see cref="FacebookSdkLogin"/>).</item>
    /// <item>Nền tảng khác: NotSupported.</item>
    /// </list>
    /// </summary>
    public static class ProviderLogin
    {
        public static Task<ProviderToken> Get(AuthProvider p)
        {
#if UNITY_EDITOR || UNITY_STANDALONE
            if (p == AuthProvider.Google) return DesktopOAuth.Google();
            if (p == AuthProvider.Facebook) return DesktopOAuth.Facebook();
#elif UNITY_ANDROID
            if (p == AuthProvider.Google) return AndroidGoogleLogin.Get();
            if (p == AuthProvider.Facebook) return FacebookSdkLogin.Get();
#endif
            return Task.FromResult(ProviderToken.Of(AuthStatus.NotSupported));
        }

        /// <summary>Đăng xuất / xoá tài khoản: thoát luôn phiên Facebook trên máy để lần sau được chọn tài khoản khác.</summary>
        public static void SignOut()
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            FacebookSdkLogin.LogOut();
#endif
        }
    }
}
