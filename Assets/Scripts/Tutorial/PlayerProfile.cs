using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Tiến trình người chơi, lưu bằng PlayerPrefs: số Quýt, màn đã xong, số lần thua từng màn,
    /// vật phẩm và tính năng đã mở khoá. Chỉ lưu ID — Cửa hàng chưa có.
    ///
    /// Danh sách lưu thành chuỗi ngăn bằng dấu phẩy, vì PlayerPrefs chỉ có int/float/string.
    /// </summary>
    public static class PlayerProfile
    {
        private const string Prefix        = "coinpybara.";
        private const string KeyQuyt       = Prefix + "quyt";
        private const string KeyCompleted  = Prefix + "levelsCompleted";
        private const string KeyItems      = Prefix + "unlockedItems";
        private const string KeyFeatures   = Prefix + "unlockedFeatures";
        private const string KeyLossPrefix = Prefix + "losses.level";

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

        /// <summary>true = vừa mở khoá lần đầu.</summary>
        public static bool UnlockItem(string itemId) => !string.IsNullOrEmpty(itemId) && AddToSet(KeyItems, itemId);

        /// <summary>Số vật phẩm hiện ở Kho đồ — không tính danh hiệu (id bắt đầu bằng "title_").</summary>
        public static int CollectibleItemCount()
        {
            int n = 0;
            foreach (var id in ReadSet(KeyItems)) if (!id.StartsWith("title_")) n++;
            return n;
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
            PlayerPrefs.DeleteKey(KeyCompleted);
            PlayerPrefs.DeleteKey(KeyItems);
            PlayerPrefs.DeleteKey(KeyFeatures);
            for (int i = 1; i <= maxLevel; i++) PlayerPrefs.DeleteKey(KeyLossPrefix + i);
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
