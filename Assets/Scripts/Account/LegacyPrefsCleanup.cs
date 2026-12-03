using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// Dọn khoá PlayerPrefs CŨ trên máy người chơi (Đợt 7 "máy chủ giữ dữ liệu", 04/12/2026): trước đây Quýt, Ngọc, đồ, tiến độ, nhiệm vụ,
    /// thành tựu, hộp thư nằm ở PlayerPrefs (rồi "Lưu hộ" gửi bản sao lên máy chủ); nay máy chủ giữ hết (quyết định 2: dữ liệu cũ
    /// KHÔNG chuyển, xoá sạch) nên những khoá này không còn ai đọc. Chạy MỘT lần mỗi máy ở đầu màn Loading
    /// (<see cref="RunOnce"/>, cờ <see cref="KDone"/>), ghi log số khoá đã xoá.
    ///
    /// Danh sách lấy ĐÚNG từ code cũ (git a9bce86~1): Assets/Scripts/Tutorial/PlayerProfile.cs (hằng Key*, EquipSlots, QuestFields,
    /// AchFields, ResetAll), PlayerProfile.Cloud.cs (CloudMaxLevel = 20), Account/CloudSave.cs (KOwner, KRev, KSynced),
    /// Mail/LocalMailService.cs (KItems, KGiftSent).
    ///
    /// CỐ Ý KHÔNG đụng: cài đặt (coinpybara.set.*), đăng nhập / tên / hồ sơ chờ (coinpybara.account.*), nhắc liên kết và quà liên kết
    /// chờ (coinpybara.link.*), chọn số người (coinpybara.mode.*), mở khung chat (coinpybara.logOpen), cờ Editor
    /// (coinpybara.editor.unlockAllLevels) — các file đó còn tự đọc / ghi.
    /// </summary>
    public static class LegacyPrefsCleanup
    {
        /// <summary>Cờ "máy này đã dọn" (1).</summary>
        public const string KDone = "coinpybara.legacyCleanup.v1";

        private const string P = "coinpybara.";
        /// <summary>Số màn quét cho số lần thua — như PlayerProfile.ResetAll / CloudMaxLevel cũ.</summary>
        private const int MaxLevel = 20;

        /// <summary>Hậu tố động: ô trang bị (PlayerProfile.EquipSlots).</summary>
        private static readonly string[] EquipSlots = { "Character", "Dice", "CardBack", "CardFace", "Outfit" };
        /// <summary>PlayerProfile.QuestFields.</summary>
        private static readonly string[] QuestFields = { "day", "daily", "total", "chests", "dailyCounted", "claimed", "migrated" };
        /// <summary>PlayerProfile.AchFields.</summary>
        private static readonly string[] AchFields = { "tiers", "recent", "coinsMax", "streak", "streakBest", "lastDay", "fullset" };

        /// <summary>Mọi khoá dữ liệu người chơi cũ (tên đầy đủ).</summary>
        public static IEnumerable<string> LegacyKeys()
        {
            // PlayerProfile.cs
            yield return P + "quyt";
            yield return P + "ngoc";
            yield return P + "levelsCompleted";
            yield return P + "unlockedItems";
            yield return P + "unseenItems";
            yield return P + "unlockedFeatures";
            yield return P + "daily.count";
            yield return P + "daily.last";
            yield return P + "offers.start";
            yield return P + "gacha.pity";
            yield return P + "gacha.spins";
            yield return P + "gacha.history";
            yield return P + "topup.done";
            yield return P + "recentRanks";
            for (int i = 0; i <= MaxLevel; i++) yield return P + "losses.level" + i;
            foreach (var s in EquipSlots) yield return P + "equipped." + s;
            foreach (var f in QuestFields) yield return P + "quest." + f;
            foreach (var f in AchFields) yield return P + "ach." + f;
            // LocalMailService.cs
            yield return P + "mail.items";
            yield return P + "mail.giftSent";
            // CloudSave.cs ("Lưu hộ")
            yield return P + "save.owner";
            yield return P + "save.rev";
            yield return P + "save.synced";
        }

        /// <summary>Xoá các khoá cũ nếu máy này chưa dọn. Trả số khoá đã xoá (0 nếu đã dọn từ trước / không có gì).</summary>
        public static int RunOnce()
        {
            if (PlayerPrefs.GetInt(KDone, 0) == 1) return 0;
            int removed = 0;
            foreach (var key in LegacyKeys())
            {
                if (!PlayerPrefs.HasKey(key)) continue;
                PlayerPrefs.DeleteKey(key);
                removed++;
            }
            PlayerPrefs.SetInt(KDone, 1);
            PlayerPrefs.Save();
            Debug.Log($"[LegacyPrefsCleanup] Đã dọn {removed} khoá PlayerPrefs cũ (dữ liệu người chơi giờ do máy chủ giữ).");
            return removed;
        }
    }
}
