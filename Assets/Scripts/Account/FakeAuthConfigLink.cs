using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>Assets/Resources/FakeAuthConfigLink.asset → FakeAuthConfig (cùng kiểu QuestCatalogLink).</summary>
    public class FakeAuthConfigLink : ScriptableObject
    {
        public const string ResourcePath = "FakeAuthConfigLink";

        public FakeAuthConfig config;

        private static FakeAuthConfigLink cached;

        /// <summary>Null nếu chưa dựng (đã báo lỗi).</summary>
        public static FakeAuthConfig Config
        {
            get
            {
                if (cached == null) cached = Resources.Load<FakeAuthConfigLink>(ResourcePath);
                if (cached == null || cached.config == null)
                {
                    Debug.LogError("[FakeAuth] Chưa có Resources/FakeAuthConfigLink.asset trỏ tới Assets/Data/FakeAuthConfig.asset — " +
                                   "chạy Coinpybara ▸ Dựng màn Loading + Đăng nhập.");
                    return null;
                }
                return cached.config;
            }
        }
    }
}
