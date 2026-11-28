using UnityEngine;

namespace Coinpybara.Online
{
    /// <summary>
    /// Cờ thử cho bản giả chơi online (HANDOFF Chơi online bản 2 mục 3.2) — sửa trong Inspector, có tác dụng ngay cả lúc đang chạy.
    /// Asset ở Assets/Data/OnlineFakeConfig.asset, tạo lần đầu bằng Coinpybara ▸ Dựng giao diện online; chạy lại menu KHÔNG ghi đè.
    /// Dịch vụ giả tìm asset qua Resources/OnlineFakeConfigLink.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Online Fake Config", fileName = "OnlineFakeConfig")]
    public class OnlineFakeConfig : ScriptableObject
    {
        public enum BanOverride { TheoMayChu, KhongKhoa, Lan1_5Phut, Lan2_10Phut, Lan3_20Phut, Lan4_30Phut }

        [Header("Ghep ban")]
        [Tooltip("Lan ghep dau: nguoi la vao sau cung KHONG bam San sang → nhung ai da san sang ghep lai")]
        public bool strangerNotReady;
        [Tooltip("Nguoi cung phong dau tien KHONG bam San sang → ca phong ve man hinh chinh")]
        public bool mateNotReady;
        [Tooltip("Muc khoa ghep tran hien tai. TheoMayChu = muc ban gia tu tinh (luu PlayerPrefs)")]
        public BanOverride ban = BanOverride.TheoMayChu;

        [Header("Phong cho")]
        [Tooltip("Ket qua khi nhap ma phong (Ok = vao phong ban be gia)")]
        public JoinResult joinResult = JoinResult.Ok;
        [Tooltip("So ban be gia vao phong minh vua mo (giay 3 / 6 / 9), roi bam San sang sau 2 giay")]
        [Range(0, 3)] public int friendsJoin = 1;
        [Tooltip("Vao phong ban be: chu phong roi phong sau ngan nay giay (0 = khong roi)")]
        public float hostLeavesAfterSeconds;
        [Tooltip("Phong chua xuat phat qua ngan nay phut thi tu dong")]
        public float roomTimeoutMinutes = 10f;

        [Header("Trong van")]
        [Tooltip("Do tre mang hien o chi bao (ms). Duoi 150 = tot, tu 150 = cham")]
        public int pingMs = 45;
        [Tooltip("Gia lap ▸ Minh rot mang: mat mang ngan nay giay roi co lai")]
        public float selfOfflineSeconds = 6f;
        [Tooltip("Gia lap ▸ Nguoi khac rot mang: nguoi do mat ket noi ngan nay giay")]
        public float otherOfflineSeconds = 8f;

        [Header("Vao lai van")]
        [Tooltip("Mo lai game khi van con do: van da ket thuc truoc khi kip vao lai")]
        public bool resumeEnded;
    }

    /// <summary>Assets/Resources/OnlineFakeConfigLink.asset → OnlineFakeConfig (cùng kiểu FakeAuthConfigLink).</summary>
    public static class OnlineFake
    {
        private static OnlineFakeConfigLink cached;
        private static OnlineFakeConfig fallback;

        /// <summary>Chưa dựng thì báo lỗi một lần và chạy bằng giá trị mặc định của class (không có cờ nào bật).</summary>
        public static OnlineFakeConfig Config
        {
            get
            {
                if (cached == null) cached = Resources.Load<OnlineFakeConfigLink>(OnlineFakeConfigLink.ResourcePath);
                if (cached != null && cached.config != null) return cached.config;
                if (fallback == null)
                {
                    Debug.LogError("[OnlineFake] Chưa có Resources/OnlineFakeConfigLink.asset trỏ tới Assets/Data/OnlineFakeConfig.asset — " +
                                   "chạy Coinpybara ▸ Dựng giao diện online.");
                    fallback = ScriptableObject.CreateInstance<OnlineFakeConfig>();
                }
                return fallback;
            }
        }
    }
}
