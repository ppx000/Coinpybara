using System;
using System.Collections.Generic;
using System.Linq;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Mail;

namespace Coinpybara.Tutorial
{
    /// <summary>
    /// Hồ sơ lưu hộ trên máy chủ (user chốt 01/12/2026, mức "Lưu hộ"): đóng gói toàn bộ tiến trình đang ở PlayerPrefs thành
    /// MỘT JSON để gửi lên (<see cref="ExportCloud"/>), và ghi đè PlayerPrefs bằng bản máy chủ (<see cref="ImportCloud"/>).
    /// Máy vẫn đọc / ghi PlayerPrefs như cũ — Coinpybara.Account.CloudSave lo việc gửi / nhận.
    ///
    /// Dạng JSON phải khớp máy chủ Server/worker/src/game/profile.ts (máy chủ kiểm mức 1 rồi mới cất) — đổi một bên phải đổi
    /// bên kia. Cài đặt máy, lời nhắc liên kết, tên hiển thị, phiên đăng nhập KHÔNG nằm trong hồ sơ.
    /// </summary>
    public static partial class PlayerProfile
    {
        /// <summary>Số màn quét để lấy số lần thua (như <see cref="ResetAll"/>).</summary>
        private const int CloudMaxLevel = 20;

        /// <summary>Hồ sơ hiện tại trên máy. Thứ tự trường + phần tử cố định, nên so chuỗi được để biết có đổi không.</summary>
        public static JObject ExportCloud()
        {
            var items = Sorted(ReadSet(KeyItems));
            var owned = new HashSet<string>(items);
            var losses = new JObject();
            for (int i = 1; i <= CloudMaxLevel; i++)
            {
                int n = GetLosses(i);
                if (n > 0) losses[i.ToString()] = n;
            }
            var equipped = new JObject();
            foreach (var slot in EquipSlots)
            {
                string id = GetEquipped(slot);
                if (!string.IsNullOrEmpty(id)) equipped[slot] = id;
            }
            return new JObject
            {
                ["quyt"] = Quyt,
                ["ngoc"] = Ngoc,
                ["items"] = new JArray(items),
                // "MỚI" chỉ có nghĩa với món đang có.
                ["unseen"] = new JArray(Sorted(ReadSet(KeyUnseen)).Where(owned.Contains)),
                ["features"] = new JArray(Sorted(ReadSet(KeyFeatures))),
                ["completed"] = new JArray(ReadSet(KeyCompleted).Select(s => int.TryParse(s, out int v) ? v : -1).OrderBy(v => v)),
                ["losses"] = losses,
                ["equipped"] = equipped,
                ["daily"] = new JObject { ["count"] = DailyCount, ["last"] = DailyLastClaim },
                ["offerStart"] = OfferStart,
                ["gacha"] = new JObject { ["pity"] = GachaPity, ["spins"] = GachaSpins, ["history"] = GachaHistory },
                ["topUps"] = new JArray(Sorted(ReadSet(KeyTopUpDone))),
                ["quest"] = Fields(KeyQuestPrefix, QuestFields),
                ["ach"] = Fields(KeyAchPrefix, AchFields),
                ["recentRanks"] = new JArray(RecentRanks),
                ["mail"] = new JObject
                {
                    ["items"] = PlayerPrefs.GetString(LocalMailService.KItems, string.Empty),
                    ["giftSent"] = PlayerPrefs.GetInt(LocalMailService.KGiftSent, 0) == 1,
                },
            };
        }

        /// <summary>Chuỗi so sánh của một hồ sơ (JSON một dòng).</summary>
        public static string CloudText(JObject profile) => profile.ToString(Formatting.None);

        /// <summary>
        /// Ghi đè tiến trình trên máy bằng hồ sơ máy chủ: trường nào hồ sơ không có thì xoá khoá đó. Hộp thư nạp lại.
        /// Sai dạng (máy chủ đã kiểm nên không nên xảy ra) → ném lỗi, người gọi báo lỗi, không ghi gì.
        /// </summary>
        public static void ImportCloud(JObject p)
        {
            if (p == null) throw new ArgumentNullException(nameof(p));
            // Đọc hết trước, lỗi dạng thì ném ra trước khi đụng PlayerPrefs.
            int quyt = (int)p["quyt"], ngoc = (int)p["ngoc"];
            var items = Strings(p["items"]);
            var unseen = Strings(p["unseen"]);
            var features = Strings(p["features"]);
            var completed = ((JArray)p["completed"]).Select(t => ((int)t).ToString()).ToList();
            var losses = (JObject)p["losses"];
            var equipped = (JObject)p["equipped"];
            var daily = (JObject)p["daily"];
            string offerStart = (string)p["offerStart"];
            var gacha = (JObject)p["gacha"];
            var topUps = Strings(p["topUps"]);
            var quest = (JObject)p["quest"];
            var ach = (JObject)p["ach"];
            var ranks = ((JArray)p["recentRanks"]).Select(t => (int)t).ToList();
            var mail = (JObject)p["mail"];
            if (losses == null || equipped == null || daily == null || gacha == null || quest == null || ach == null || mail == null || offerStart == null)
                throw new FormatException("Hồ sơ máy chủ thiếu trường.");

            PlayerPrefs.SetInt(KeyQuyt, quyt);
            PlayerPrefs.SetInt(KeyNgoc, ngoc);
            PlayerPrefs.SetString(KeyItems, string.Join(",", items));
            PlayerPrefs.SetString(KeyUnseen, string.Join(",", unseen));
            PlayerPrefs.SetString(KeyFeatures, string.Join(",", features));
            PlayerPrefs.SetString(KeyCompleted, string.Join(",", completed));
            for (int i = 1; i <= CloudMaxLevel; i++)
            {
                var n = losses[i.ToString()];
                if (n != null) PlayerPrefs.SetInt(KeyLossPrefix + i, (int)n);
                else PlayerPrefs.DeleteKey(KeyLossPrefix + i);
            }
            foreach (var slot in EquipSlots)
            {
                var id = (string)equipped[slot];
                if (!string.IsNullOrEmpty(id)) PlayerPrefs.SetString(KeyEquipPrefix + slot, id);
                else PlayerPrefs.DeleteKey(KeyEquipPrefix + slot);
            }
            PlayerPrefs.SetInt(KeyDailyCount, (int)daily["count"]);
            PlayerPrefs.SetString(KeyDailyLast, (string)daily["last"] ?? string.Empty);
            PlayerPrefs.SetString(KeyOfferStart, offerStart);
            PlayerPrefs.SetInt(KeyGachaPity, (int)gacha["pity"]);
            PlayerPrefs.SetInt(KeyGachaSpins, (int)gacha["spins"]);
            PlayerPrefs.SetString(KeyGachaHistory, (string)gacha["history"] ?? string.Empty);
            PlayerPrefs.SetString(KeyTopUpDone, string.Join(",", topUps));
            SetFields(KeyQuestPrefix, QuestFields, quest);
            SetFields(KeyAchPrefix, AchFields, ach);
            PlayerPrefs.SetString(KeyRecentRanks, string.Join(",", ranks));
            string mailItems = (string)mail["items"];
            if (string.IsNullOrEmpty(mailItems)) PlayerPrefs.DeleteKey(LocalMailService.KItems);
            else PlayerPrefs.SetString(LocalMailService.KItems, mailItems);
            if ((bool)mail["giftSent"]) PlayerPrefs.SetInt(LocalMailService.KGiftSent, 1);
            else PlayerPrefs.DeleteKey(LocalMailService.KGiftSent);
            PlayerPrefs.Save();
            (Coinpybara.Account.GameServices.Mail as LocalMailService)?.Reload();
        }

        private static List<string> Sorted(IEnumerable<string> set) => set.OrderBy(s => s, StringComparer.Ordinal).ToList();

        private static List<string> Strings(JToken t) => ((JArray)t).Select(x => (string)x).ToList();

        private static JObject Fields(string prefix, string[] fields)
        {
            var o = new JObject();
            foreach (var f in fields)
            {
                string v = PlayerPrefs.GetString(prefix + f, string.Empty);
                if (!string.IsNullOrEmpty(v)) o[f] = v;
            }
            return o;
        }

        private static void SetFields(string prefix, string[] fields, JObject o)
        {
            foreach (var f in fields)
            {
                var v = (string)o[f];
                if (!string.IsNullOrEmpty(v)) PlayerPrefs.SetString(prefix + f, v);
                else PlayerPrefs.DeleteKey(prefix + f);
            }
        }
    }
}
