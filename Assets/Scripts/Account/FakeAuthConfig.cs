using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// Giả lập máy chủ cho <see cref="LocalAccountService"/> (HANDOFF Đăng nhập mục 3.4) — sửa trong Inspector để thử
    /// từng tình huống. Asset ở Assets/Data/FakeAuthConfig.asset, tạo lần đầu bằng Coinpybara ▸ Dựng màn Loading + Đăng nhập;
    /// chạy lại menu KHÔNG ghi đè. Ván đấu / màn hình chính tìm asset qua Resources/FakeAuthConfigLink.
    /// </summary>
    [CreateAssetMenu(menuName = "Coinpybara/Fake Auth Config", fileName = "FakeAuthConfig")]
    public class FakeAuthConfig : ScriptableObject
    {
        public enum ServerState { Ok, Maintenance, UpdateRequired, Banned }
        public enum ProviderOutcome { NewAccount, ExistingAccount, Cancel, EmailUsedByOtherMethod, TakenByOther }

        [Tooltip("Moi lenh tra Offline (hop MAT KET NOI)")]
        public bool offline;
        [Tooltip("Ap dung o ResumeSession va lan dang nhap ke tiep")]
        public ServerState server = ServerState.Ok;
        [Tooltip("Phien luu tren may coi nhu het han (khong ap dung cho khach) — man Dang nhap hien dai vang")]
        public bool sessionExpired;
        [Tooltip("Google / Facebook / Apple — ca luc dang nhap lan luc lien ket")]
        public ProviderOutcome providerOutcome = ProviderOutcome.NewAccount;
        [Tooltip("Hien nut Apple va o Apple trong Editor / Android de xem bo cuc")]
        public bool pretendIOS;
        [Tooltip("Gia do tre may chu (giay)")]
        public float delaySeconds = 0.65f;

        [Header("Chu may chu tra ve (ban gia)")]
        public string maintenanceUntil = "[GIỜ XONG]";
        public string bannedUntil = "[NGÀY]";
        public string supportEmail = "[EMAIL HỖ TRỢ]";

        [Header("Ten nha cung cap tra ve khi tao tai khoan moi")]
        public string googleName = "Minh Anh";
        public string googleEmail = "minhanh@gmail.com";
        public string facebookName = "Ngọc Anh";
    }
}
