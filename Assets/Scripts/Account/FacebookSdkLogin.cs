#if UNITY_ANDROID
using System.Threading.Tasks;
using Facebook.Unity;
using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// Facebook trên Android qua Facebook SDK for Unity (App ID + Client Token điền ở menu Facebook ▸ Edit Settings).
    /// Xin quyền public_profile + email; đọc tên / email bằng Graph API /me (điền sẵn ô tên, hộp email trùng).
    /// Mọi callback của SDK chạy trên luồng chính.
    /// </summary>
    public static class FacebookSdkLogin
    {
        private static readonly string[] Permissions = { "public_profile", "email" };

        public static Task<ProviderToken> Get()
        {
            var tcs = new TaskCompletionSource<ProviderToken>();
            if (FB.IsInitialized) LogIn(tcs);
            else
                FB.Init(() =>
                {
                    if (!FB.IsInitialized)
                    {
                        Debug.LogError("[Facebook] FB.Init không thành công — kiểm App ID / Client Token ở Facebook ▸ Edit Settings.");
                        tcs.TrySetResult(ProviderToken.Of(AuthStatus.Failed));
                        return;
                    }
                    FB.ActivateApp();
                    LogIn(tcs);
                });
            return tcs.Task;
        }

        public static void LogOut()
        {
            if (FB.IsInitialized && FB.IsLoggedIn) FB.LogOut();
        }

        private static void LogIn(TaskCompletionSource<ProviderToken> tcs)
        {
            FB.LogInWithReadPermissions(Permissions, r =>
            {
                if (r != null && r.Cancelled)
                {
                    tcs.TrySetResult(ProviderToken.Of(AuthStatus.Cancelled));
                    return;
                }
                if (r == null || !string.IsNullOrEmpty(r.Error) || r.AccessToken == null)
                {
                    Debug.LogError($"[Facebook] Đăng nhập lỗi: {(r == null ? "không có kết quả" : r.Error)}");
                    tcs.TrySetResult(ProviderToken.Of(AuthStatus.Failed));
                    return;
                }
                string token = r.AccessToken.TokenString;
                FB.API("/me?fields=name,email", HttpMethod.GET, g =>
                {
                    string name = null, email = null;
                    if (g == null || !string.IsNullOrEmpty(g.Error) || g.ResultDictionary == null)
                        Debug.LogWarning($"[Facebook] Không đọc được tên / email: {g?.Error}");
                    else
                    {
                        if (g.ResultDictionary.TryGetValue("name", out object n)) name = n as string;
                        if (g.ResultDictionary.TryGetValue("email", out object e)) email = e as string;
                    }
                    tcs.TrySetResult(new ProviderToken
                    {
                        status = AuthStatus.Ok, provider = AuthProvider.Facebook,
                        accessToken = token, name = name, email = email,
                    });
                });
            });
        }
    }
}
#endif
