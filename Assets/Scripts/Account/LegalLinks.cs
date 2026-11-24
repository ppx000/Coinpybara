using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// URL dùng chung (HANDOFF Đăng nhập mục 5.6, 4.1, 6): Điều khoản, Bảo mật, trang Hỗ trợ, trang game trên cửa hàng.
    /// User điền sau — còn trống thì bấm vào chỉ log lỗi.
    /// </summary>
    public static class LegalLinks
    {
        public const string TermsUrl = "";
        public const string PrivacyUrl = "";
        public const string SupportUrl = "";
        public const string GooglePlayUrl = "";
        public const string AppStoreUrl = "";

        public static string StoreUrl => Application.platform == RuntimePlatform.IPhonePlayer ? AppStoreUrl : GooglePlayUrl;

        public static void Open(string url, string what)
        {
            if (string.IsNullOrEmpty(url))
            {
                Debug.LogError($"[LegalLinks] Chưa điền URL {what} — sửa hằng trong Assets/Scripts/Account/LegalLinks.cs.");
                return;
            }
            Application.OpenURL(url);
        }
    }
}
