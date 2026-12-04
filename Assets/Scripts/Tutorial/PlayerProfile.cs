using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Account;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Tiến trình người chơi — CHỈ ĐỌC. Từ Đợt 5–6 (máy chủ giữ dữ liệu, Docs/KeHoach_MayChuGiuDuLieu.md) mọi thứ nằm ở state trên máy
    /// chủ: Quýt, Ngọc, đồ, trang bị, quà ngày, Rung Cây, nạp, màn Hướng dẫn đã xong, tính năng đã mở, nhiệm vụ, thành tựu, hạng gần đây.
    /// Lớp này chỉ đọc bản chụp <see cref="ServerState"/> (đã tải ở màn Loading). Muốn ĐỔI thì gửi lệnh (<c>CommandRunner</c>):
    /// mua / trang bị / quà ngày / Rung Cây / nạp ở Coinpybara.Shop.ShopService, nhận nhiệm vụ ở QuestService, nhận thành tựu ở
    /// AchievementService, thư ở ServerMailService, Hướng dẫn ở TutorialManager. Máy không còn ghi PlayerPrefs nào của dữ liệu này.
    /// Chỉ lưu ID — danh mục hàng (giá, ảnh) nằm ở Coinpybara.Shop.ShopCatalog.
    /// </summary>
    public static class PlayerProfile
    {
        public const string FeatureRanking = "XepHang";
        public const string FeatureShop    = "CuaHang";
        public const string TitleGraduate  = "title_graduate";

        private static PlayerState S => ServerState.Read;

        // ============================================================
        //  QUÝT, NGỌC
        // ============================================================

        public static int Quyt => S.quyt;

        /// <summary>Ngọc — tiền cao cấp (nạp ở màn Nạp Ngọc, tiêu ở Rung Cây).</summary>
        public static int Ngoc => S.ngoc;

        // ============================================================
        //  MÓN ĐANG DÙNG (theo loại: Character, Dice, CardBack, CardFace, Outfit)
        // ============================================================

        /// <summary>ID món đang dùng của loại <paramref name="slot"/>. Ô chưa có món (Outfit) thì chuỗi rỗng.</summary>
        public static string GetEquipped(string slot) => S.equipped.TryGetValue(slot, out var id) ? id : string.Empty;

        // ============================================================
        //  QUÀ MỖI NGÀY (ngày giờ Việt Nam, dạng yyyy-MM-dd)
        // ============================================================

        /// <summary>Số ngày đã nhận trong chuỗi hiện tại (1..7) tính tới lần nhận gần nhất.</summary>
        public static int DailyCount => S.dailyCount;

        /// <summary>Ngày nhận quà gần nhất, rỗng nếu chưa nhận bao giờ.</summary>
        public static string DailyLastClaim => S.dailyLast;

        // ============================================================
        //  RUNG CÂY + NẠP NGỌC (luật ở máy chủ; Coinpybara.Shop.GachaService / TopUpService gửi lệnh)
        // ============================================================

        /// <summary>Số lượt từ lần ra nhân vật giới hạn gần nhất (bộ đếm bảo hiểm).</summary>
        public static int GachaPity => S.gachaPity;

        /// <summary>Tổng số lượt đã quay — số thứ tự #N ở Lịch sử quay.</summary>
        public static int GachaSpins => S.gachaSpins;

        /// <summary>Lịch sử quay (mới nhất ở đầu).</summary>
        public static IReadOnlyList<GachaEntry> GachaHistory => S.gachaHistory;

        /// <summary>Gói Nạp Ngọc này đã mua lần nào chưa (cho nhãn "LẦN ĐẦU ×2").</summary>
        public static bool HasToppedUp(string packId) => S.topUps.Contains(packId);

        /// <summary>Đã nạp Ngọc ít nhất một lần (nhắc khách liên kết trước lần nạp đầu).</summary>
        public static bool HasAnyTopUp => S.topUps.Count > 0;

        // ============================================================
        //  MÀN HƯỚNG DẪN
        // ============================================================

        public static bool IsLevelCompleted(int levelIndex) => S.completedLevels.Contains(levelIndex);

        /// <summary>Màn 1 luôn mở; màn sau mở khi màn trước đã xong.</summary>
        public static bool IsLevelUnlocked(int levelIndex) =>
            levelIndex <= 1 || IsLevelCompleted(levelIndex - 1) || EditorUnlockAll;

#if UNITY_EDITOR
        private const string KeyEditorUnlockAll = "coinpybara.editor.unlockAllLevels";

        /// <summary>
        /// Chỉ có trong Editor (menu Coinpybara ▸ Công cụ lẻ ▸ Mở khoá mọi màn Hướng dẫn): mở mọi màn để chơi thử mà KHÔNG
        /// đánh dấu màn nào đã xong, nên thưởng lần đầu vẫn phát như thường. Cờ của máy làm việc, không thuộc tài khoản.
        /// </summary>
        public static bool EditorUnlockAll
        {
            get => PlayerPrefs.GetInt(KeyEditorUnlockAll, 0) == 1;
            set { PlayerPrefs.SetInt(KeyEditorUnlockAll, value ? 1 : 0); PlayerPrefs.Save(); }
        }
#else
        private const bool EditorUnlockAll = false;
#endif

        /// <summary>Phải thắng hết ngần này màn Hướng dẫn đầu mới được vào màn hình chính (user chốt 25/11/2026; máy chủ cũng chặn online — quyết định 13).</summary>
        public const int OnboardingLevels = 3;

        /// <summary>
        /// Đã đăng nhập (<paramref name="playerId"/> khác rỗng) mà chưa thắng ĐỦ các màn 1..<see cref="OnboardingLevels"/>
        /// (khớp onboardingDone ở máy chủ — tutorialProgress.ts): không vào được màn hình chính. Áp cho MỌI tài khoản (user chốt 25/11/2026).
        /// Đọc từ state máy chủ nên đăng nhập máy khác vẫn có tiến trình.
        /// </summary>
        public static bool InOnboarding(string playerId) =>
            !string.IsNullOrEmpty(playerId) && NextOnboardingLevel() != -1;

        /// <summary>Màn đầu tiên trong 1..<see cref="OnboardingLevels"/> chưa thắng; thắng hết thì -1.</summary>
        public static int NextOnboardingLevel()
        {
            for (int i = 1; i <= OnboardingLevels; i++)
                if (!IsLevelCompleted(i)) return i;
            return -1;
        }

        /// <summary>Số lần thua màn (máy chủ ghi — chỉ màn FinishFirst).</summary>
        public static int GetLosses(int levelIndex) => S.losses.TryGetValue(levelIndex, out int n) ? n : 0;

        // ============================================================
        //  VẬT PHẨM + TÍNH NĂNG
        // ============================================================

        /// <summary>Đang có món này (kể cả món mặc định — máy chủ liệt kê sẵn).</summary>
        public static bool HasItem(string itemId) => S.items.Contains(itemId);

        /// <summary>
        /// Món vừa nhận mà người chơi chưa bấm xem ở màn Nhân vật / Kho đồ (chữ MỚI, số đỏ màn chính). Bấm xem thì tắt ngay,
        /// lệnh <c>seen</c> gửi lặng lẽ sau (<see cref="ServerState.MarkSeenLocal"/>).
        /// </summary>
        public static bool IsUnseen(string itemId) => !string.IsNullOrEmpty(itemId) && ServerState.IsUnseen(itemId);

        public static void MarkSeen(string itemId) => ServerState.MarkSeenLocal(itemId);

        public static bool IsFeatureUnlocked(string feature) => S.features.Contains(feature);

        // ============================================================
        //  PHONG ĐỘ — hạng 5 ván Thường gần đây (pop-up Hồ sơ); máy chủ ghi lúc ván xong
        // ============================================================

        public const int RecentRankCount = 5;

        /// <summary>Hạng các ván gần đây, ván cũ trước, tối đa <see cref="RecentRankCount"/>.</summary>
        public static List<int> RecentRanks => new List<int>(S.recentRanks);

        /// <summary>Tên hiển thị cho ID vật phẩm / tính năng. ID lạ thì trả nguyên ID.</summary>
        public static string DisplayName(string id)
        {
            switch (id)
            {
                case "dice_wood":      return "Xúc xắc gỗ";
                case "cardback_1":     return "Mặt lưng thẻ mới";
                case "capy_new_1":     return "Nhân vật mới";
                case "title_graduate": return "Danh hiệu Tốt nghiệp";
                case FeatureRanking:   return "Xếp hạng";
                case FeatureShop:      return "Cửa hàng";
                default:               return id;
            }
        }
    }
}
