#if UNITY_ANDROID
using System.Threading.Tasks;
using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// Google trên Android: gọi <c>Assets/Plugins/Android/GoogleLoginBridge.java</c> (Credential Manager, nút "Sign in with
    /// Google"). Web client ID là chuỗi <c>default_web_client_id</c> do Firebase sinh từ google-services.json — chỉ có sau khi
    /// thêm SHA-1 vào Firebase console rồi tải lại file.
    /// </summary>
    public static class AndroidGoogleLogin
    {
        private const string Bridge = "com.ppxstudio.coinpybara.GoogleLoginBridge";
        /// <summary>Giữ proxy tới khi Java gọi lại (không để bị thu gom).</summary>
        private static Callback current;

        public static Task<ProviderToken> Get()
        {
            var tcs = new TaskCompletionSource<ProviderToken>();
            current = new Callback(tcs);
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var bridge = new AndroidJavaClass(Bridge))
                bridge.CallStatic("signIn", activity, current);
            return tcs.Task;
        }

        /// <summary>Java gọi trên luồng của nó: chỉ hoàn tất Task, người gọi tự về luồng chính.</summary>
        private sealed class Callback : AndroidJavaProxy
        {
            private readonly TaskCompletionSource<ProviderToken> tcs;

            public Callback(TaskCompletionSource<ProviderToken> tcs) : base(Bridge + "$Callback") => this.tcs = tcs;

            // ReSharper disable InconsistentNaming — tên phải khớp interface Java.
            public void onSuccess(string idToken, string email, string displayName)
            {
                tcs.TrySetResult(new ProviderToken
                {
                    status = AuthStatus.Ok, provider = AuthProvider.Google,
                    idToken = idToken, email = email, name = displayName,
                });
                current = null;
            }

            /// <param name="kind">cancelled · config · failed</param>
            public void onError(string kind, string message)
            {
                if (kind == "cancelled") Debug.Log($"[Google] Người chơi huỷ: {message}");
                else Debug.LogError($"[Google] Đăng nhập lỗi ({kind}): {message}");
                tcs.TrySetResult(ProviderToken.Of(kind == "cancelled" ? AuthStatus.Cancelled : AuthStatus.Failed));
                current = null;
            }
            // ReSharper restore InconsistentNaming
        }
    }
}
#endif
