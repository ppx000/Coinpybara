using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Tiến trình người chơi, lưu bằng PlayerPrefs: số Quýt, Ngọc, màn đã xong, số lần thua từng màn,
    /// vật phẩm và tính năng đã mở khoá, món đang dùng, quà mỗi ngày. Chỉ lưu ID — danh mục hàng
    /// (giá, ảnh) nằm ở Coinpybara.Shop.ShopCatalog.
    ///
    /// Danh sách lưu thành chuỗi ngăn bằng dấu phẩy, vì PlayerPrefs chỉ có int/float/string.
    /// </summary>
    public static partial class PlayerProfile
    {
        private const string Prefix        = "coinpybara.";
        private const string KeyQuyt       = Prefix + "quyt";
        private const string KeyNgoc       = Prefix + "ngoc";
        private const string KeyCompleted  = Prefix + "levelsCompleted";
        private const string KeyItems      = Prefix + "unlockedItems";
        private const string KeyUnseen     = Prefix + "unseenItems";
        private const string KeyFeatures   = Prefix + "unlockedFeatures";
        private const string KeyLossPrefix = Prefix + "losses.level";
        private const string KeyEquipPrefix = Prefix + "equipped.";
        private static readonly string[] EquipSlots = { "Character", "Dice", "CardBack", "CardFace", "Outfit" };
        private const string KeyDailyCount = Prefix + "daily.count";
        private const string KeyDailyLast  = Prefix + "daily.last";
        private const string KeyOfferStart = Prefix + "offers.start";
        private const string KeyGachaPity    = Prefix + "gacha.pity";
        private const string KeyGachaSpins   = Prefix + "gacha.spins";
        private const string KeyGachaHistory = Prefix + "gacha.history";
        private const string KeyTopUpDone    = Prefix + "topup.done";

        public const string FeatureRanking = "XepHang";
        public const string FeatureShop    = "CuaHang";
        public const string TitleGraduate  = "title_graduate";

        // ============================================================
        //  QUÝT
        // ============================================================

        public static int Quyt => PlayerPrefs.GetInt(KeyQuyt, 0);

        public static void AddQuyt(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(KeyQuyt, Quyt + amount);
            PlayerPrefs.Save();
        }

        /// <summary>Trừ Quýt nếu đủ. false = không đủ, không trừ gì.</summary>
        public static bool TrySpendQuyt(int amount)
        {
            if (amount < 0 || Quyt < amount) return false;
            PlayerPrefs.SetInt(KeyQuyt, Quyt - amount);
            PlayerPrefs.Save();
            return true;
        }

        // ============================================================
        //  NGỌC (tiền cao cấp — nạp ở màn Nạp Ngọc, tiêu ở gacha Rung Cây)
        // ============================================================

        public static int Ngoc => PlayerPrefs.GetInt(KeyNgoc, 0);

        public static void AddNgoc(int amount)
        {
            if (amount <= 0) return;
            PlayerPrefs.SetInt(KeyNgoc, Ngoc + amount);
            PlayerPrefs.Save();
        }

        /// <summary>Trừ Ngọc nếu đủ. false = không đủ, không trừ gì.</summary>
        public static bool TrySpendNgoc(int amount)
        {
            if (amount < 0 || Ngoc < amount) return false;
            PlayerPrefs.SetInt(KeyNgoc, Ngoc - amount);
            PlayerPrefs.Save();
            return true;
        }

        // ============================================================
        //  MÓN ĐANG DÙNG (theo loại: Character, Dice, CardBack, CardFace, Outfit)
        // ============================================================

        /// <summary>ID món đang dùng của loại <paramref name="slot"/>. Chưa chọn bao giờ thì chuỗi rỗng (= mặc định).</summary>
        public static string GetEquipped(string slot) => PlayerPrefs.GetString(KeyEquipPrefix + slot, string.Empty);

        public static void SetEquipped(string slot, string itemId)
        {
            PlayerPrefs.SetString(KeyEquipPrefix + slot, itemId ?? string.Empty);
            PlayerPrefs.Save();
        }

        // ============================================================
        //  QUÀ MỖI NGÀY + ƯU ĐÃI (ngày giờ Việt Nam theo giờ máy chủ — ShopClock; dạng yyyy-MM-dd)
        // ============================================================

        /// <summary>Số ngày đã nhận trong chuỗi hiện tại (1..7) tính tới lần nhận gần nhất.</summary>
        public static int DailyCount => PlayerPrefs.GetInt(KeyDailyCount, 0);

        /// <summary>Ngày nhận quà gần nhất, rỗng nếu chưa nhận bao giờ.</summary>
        public static string DailyLastClaim => PlayerPrefs.GetString(KeyDailyLast, string.Empty);

        public static void SetDailyClaim(int count, string day)
        {
            PlayerPrefs.SetInt(KeyDailyCount, count);
            PlayerPrefs.SetString(KeyDailyLast, day);
            PlayerPrefs.Save();
        }

        /// <summary>Ngày bắt đầu chu kỳ ưu đãi đầu tiên — ghi lần đầu mở Cửa hàng.</summary>
        public static string OfferStart => PlayerPrefs.GetString(KeyOfferStart, string.Empty);

        public static void SetOfferStart(string day)
        {
            PlayerPrefs.SetString(KeyOfferStart, day);
            PlayerPrefs.Save();
        }

        // ============================================================
        //  GACHA RUNG CÂY + NẠP NGỌC (luật ở Coinpybara.Shop.GachaService / TopUpService)
        // ============================================================

        /// <summary>Số lượt từ lần ra nhân vật giới hạn gần nhất (bộ đếm bảo hiểm).</summary>
        public static int GachaPity => PlayerPrefs.GetInt(KeyGachaPity, 0);

        /// <summary>Tổng số lượt đã quay — số thứ tự #N ở Lịch sử quay.</summary>
        public static int GachaSpins => PlayerPrefs.GetInt(KeyGachaSpins, 0);

        /// <summary>Lịch sử quay đã mã hoá (mỗi dòng một lượt, mới nhất ở đầu).</summary>
        public static string GachaHistory => PlayerPrefs.GetString(KeyGachaHistory, string.Empty);

        public static void SetGachaState(int pity, int spins, string history)
        {
            PlayerPrefs.SetInt(KeyGachaPity, pity);
            PlayerPrefs.SetInt(KeyGachaSpins, spins);
            PlayerPrefs.SetString(KeyGachaHistory, history ?? string.Empty);
            PlayerPrefs.Save();
        }

        /// <summary>Gói Nạp Ngọc này đã mua lần nào chưa (cho nhãn "LẦN ĐẦU ×2").</summary>
        public static bool HasToppedUp(string packId) => ReadSet(KeyTopUpDone).Contains(packId);

        /// <summary>Đã nạp Ngọc ít nhất một lần (nhắc khách liên kết trước lần nạp đầu — HANDOFF Đăng nhập mục 7).</summary>
        public static bool HasAnyTopUp => ReadSet(KeyTopUpDone).Count > 0;

        public static void MarkToppedUp(string packId)
        {
            if (!string.IsNullOrEmpty(packId)) AddToSet(KeyTopUpDone, packId);
        }

        // ============================================================
        //  MÀN
        // ============================================================

        public static bool IsLevelCompleted(int levelIndex) => ReadSet(KeyCompleted).Contains(levelIndex.ToString());

        /// <summary>Màn 1 luôn mở; màn sau mở khi màn trước đã xong.</summary>
        public static bool IsLevelUnlocked(int levelIndex) =>
            levelIndex <= 1 || IsLevelCompleted(levelIndex - 1) || EditorUnlockAll;

#if UNITY_EDITOR
        private const string KeyEditorUnlockAll = Prefix + "editor.unlockAllLevels";

        /// <summary>
        /// Chỉ có trong Editor (menu Coinpybara ▸ Công cụ lẻ ▸ Mở khoá mọi màn Hướng dẫn): mở mọi màn để
        /// chơi thử mà KHÔNG đánh dấu màn nào đã xong, nên thưởng lần đầu vẫn phát như thường.
        /// </summary>
        public static bool EditorUnlockAll
        {
            get => PlayerPrefs.GetInt(KeyEditorUnlockAll, 0) == 1;
            set { PlayerPrefs.SetInt(KeyEditorUnlockAll, value ? 1 : 0); PlayerPrefs.Save(); }
        }
#else
        private const bool EditorUnlockAll = false;
#endif

        /// <summary>Đánh dấu đã xong. true = LẦN ĐẦU hoàn thành → được phát thưởng.</summary>
        public static bool MarkLevelCompleted(int levelIndex) => AddToSet(KeyCompleted, levelIndex.ToString());

        /// <summary>Phải thắng hết ngần này màn Hướng dẫn đầu mới được vào màn hình chính (user chốt 25/11/2026).</summary>
        public const int OnboardingLevels = 3;

        /// <summary>
        /// Đã đăng nhập (<paramref name="playerId"/> khác rỗng) mà chưa thắng màn <see cref="OnboardingLevels"/>:
        /// không vào được màn hình chính. Áp cho MỌI tài khoản, kể cả tài khoản tạo trước bản 25/11 (user chốt 25/11/2026).
        /// Tiến trình lưu trên máy và lưu hộ lên máy chủ theo tài khoản (CloudSave), nên đăng nhập trên máy khác vẫn có tiến trình.
        /// </summary>
        public static bool InOnboarding(string playerId) =>
            !string.IsNullOrEmpty(playerId) && !IsLevelCompleted(OnboardingLevels);

        /// <summary>Màn đầu tiên trong 1..<see cref="OnboardingLevels"/> chưa thắng; thắng hết thì -1.</summary>
        public static int NextOnboardingLevel()
        {
            for (int i = 1; i <= OnboardingLevels; i++)
                if (!IsLevelCompleted(i)) return i;
            return -1;
        }

        public static int GetLosses(int levelIndex) => PlayerPrefs.GetInt(KeyLossPrefix + levelIndex, 0);

        /// <summary>Cộng một lần thua, trả về tổng số lần thua của màn đó.</summary>
        public static int RecordLoss(int levelIndex)
        {
            int n = GetLosses(levelIndex) + 1;
            PlayerPrefs.SetInt(KeyLossPrefix + levelIndex, n);
            PlayerPrefs.Save();
            return n;
        }

        // ============================================================
        //  VẬT PHẨM + TÍNH NĂNG
        // ============================================================

        public static bool HasItem(string itemId) => ReadSet(KeyItems).Contains(itemId);

        /// <summary>
        /// true = vừa mở khoá lần đầu — món đó vào tập "chưa xem" (chữ MỚI ở màn Nhân vật / Kho đồ, số đỏ màn chính).
        /// Mua ở Cửa hàng, quay Rung Cây, thưởng Hướng dẫn đều đi qua đây. Món có từ trước bản 24/11 không bị đánh dấu.
        /// </summary>
        public static bool UnlockItem(string itemId)
        {
            if (string.IsNullOrEmpty(itemId) || !AddToSet(KeyItems, itemId)) return false;
            AddToSet(KeyUnseen, itemId);
            return true;
        }

        /// <summary>Món vừa nhận mà người chơi chưa bấm xem ở màn Nhân vật / Kho đồ.</summary>
        public static bool IsUnseen(string itemId) => !string.IsNullOrEmpty(itemId) && ReadSet(KeyUnseen).Contains(itemId);

        public static void MarkSeen(string itemId)
        {
            if (string.IsNullOrEmpty(itemId)) return;
            var set = ReadSet(KeyUnseen);
            if (!set.Remove(itemId)) return;
            PlayerPrefs.SetString(KeyUnseen, string.Join(",", set));
            PlayerPrefs.Save();
        }

        /// <summary>Đã sở hữu món không phải mặc định nào chưa (không tính danh hiệu "title_").</summary>
        public static bool HasCollectibleItem()
        {
            foreach (var id in ReadSet(KeyItems)) if (!id.StartsWith("title_")) return true;
            return false;
        }

        // ============================================================
        //  NHIỆM VỤ (luật ở Coinpybara.Quests.QuestService) — vài trường chuỗi cố định
        // ============================================================

        private const string KeyQuestPrefix = Prefix + "quest.";
        private static readonly string[] QuestFields = { "day", "daily", "total", "chests", "dailyCounted", "claimed", "migrated" };

        public static string QuestGet(string field) => PlayerPrefs.GetString(KeyQuestPrefix + field, string.Empty);

        public static void QuestSet(string field, string value)
        {
            PlayerPrefs.SetString(KeyQuestPrefix + field, value ?? string.Empty);
            PlayerPrefs.Save();
        }

        // ============================================================
        //  THÀNH TỰU (luật ở Coinpybara.Achievements.AchievementService) — vài trường chuỗi cố định
        // ============================================================

        private const string KeyAchPrefix = Prefix + "ach.";
        private static readonly string[] AchFields = { "tiers", "recent", "coinsMax", "streak", "streakBest", "lastDay", "fullset" };

        public static string AchGet(string field) => PlayerPrefs.GetString(KeyAchPrefix + field, string.Empty);

        public static void AchSet(string field, string value)
        {
            PlayerPrefs.SetString(KeyAchPrefix + field, value ?? string.Empty);
            PlayerPrefs.Save();
        }

        // ============================================================
        //  PHONG ĐỘ — hạng 5 ván Thường gần đây (pop-up Hồ sơ, HANDOFF Chơi online bản 2 mục 5.6)
        // ============================================================

        private const string KeyRecentRanks = Prefix + "recentRanks";
        public const int RecentRankCount = 5;

        /// <summary>Hạng các ván gần đây, ván cũ trước, tối đa <see cref="RecentRankCount"/>.</summary>
        public static List<int> RecentRanks
        {
            get
            {
                var list = new List<int>();
                foreach (var s in PlayerPrefs.GetString(KeyRecentRanks, string.Empty).Split(','))
                    if (int.TryParse(s, out int r) && r > 0) list.Add(r);
                return list;
            }
        }

        /// <summary>Ghi hạng một ván vừa xong (hạng theo kết quả thật, kể cả ván đã rời — 30/11/2026).</summary>
        public static void RecordRecentRank(int rank)
        {
            var list = RecentRanks;
            list.Add(rank);
            while (list.Count > RecentRankCount) list.RemoveAt(0);
            PlayerPrefs.SetString(KeyRecentRanks, string.Join(",", list));
            PlayerPrefs.Save();
        }

        public static bool IsFeatureUnlocked(string feature) => ReadSet(KeyFeatures).Contains(feature);

        /// <summary>true = vừa mở khoá lần đầu.</summary>
        public static bool UnlockFeature(string feature) => !string.IsNullOrEmpty(feature) && AddToSet(KeyFeatures, feature);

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

        /// <summary>Xoá sạch tiến trình — menu Coinpybara ▸ Xoá tiến trình người chơi.</summary>
        public static void ResetAll(int maxLevel = 20)
        {
            PlayerPrefs.DeleteKey(KeyQuyt);
            PlayerPrefs.DeleteKey(KeyNgoc);
            foreach (var slot in EquipSlots) PlayerPrefs.DeleteKey(KeyEquipPrefix + slot);
            PlayerPrefs.DeleteKey(KeyDailyCount);
            PlayerPrefs.DeleteKey(KeyDailyLast);
            PlayerPrefs.DeleteKey(KeyOfferStart);
            PlayerPrefs.DeleteKey(KeyGachaPity);
            PlayerPrefs.DeleteKey(KeyGachaSpins);
            PlayerPrefs.DeleteKey(KeyGachaHistory);
            PlayerPrefs.DeleteKey(KeyTopUpDone);
            PlayerPrefs.DeleteKey(KeyCompleted);
            PlayerPrefs.DeleteKey(KeyItems);
            PlayerPrefs.DeleteKey(KeyUnseen);
            foreach (var f in QuestFields) PlayerPrefs.DeleteKey(KeyQuestPrefix + f);
            foreach (var f in AchFields) PlayerPrefs.DeleteKey(KeyAchPrefix + f);
            PlayerPrefs.DeleteKey(KeyFeatures);
            PlayerPrefs.DeleteKey(KeyRecentRanks);
            for (int i = 1; i <= maxLevel; i++) PlayerPrefs.DeleteKey(KeyLossPrefix + i);
            // Hộp thư + nhắc liên kết (HANDOFF Đăng nhập mục 3.6). Phiên đăng nhập và cài đặt máy KHÔNG xoá ở đây.
            PlayerPrefs.DeleteKey(Prefix + "mail.items");
            PlayerPrefs.DeleteKey(Prefix + "mail.giftSent");
            PlayerPrefs.DeleteKey(Prefix + "link.remindLast");
            PlayerPrefs.DeleteKey(Prefix + "link.remindedAfterTutorial");
            PlayerPrefs.DeleteKey(Prefix + "link.pendingGift");
            (Coinpybara.Account.GameServices.Mail as Coinpybara.Mail.LocalMailService)?.Reload();
#if UNITY_EDITOR
            PlayerPrefs.DeleteKey(KeyEditorUnlockAll);
#endif
            PlayerPrefs.Save();
        }

        // ============================================================

        private static HashSet<string> ReadSet(string key)
        {
            var set = new HashSet<string>();
            foreach (var s in PlayerPrefs.GetString(key, string.Empty).Split(','))
                if (!string.IsNullOrWhiteSpace(s)) set.Add(s.Trim());
            return set;
        }

        private static bool AddToSet(string key, string value)
        {
            var set = ReadSet(key);
            if (!set.Add(value)) return false;
            PlayerPrefs.SetString(key, string.Join(",", set));
            PlayerPrefs.Save();
            return true;
        }
    }
}
