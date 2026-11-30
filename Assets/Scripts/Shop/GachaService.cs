using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using Coinpybara.Tutorial;
using UnityEngine;

namespace Coinpybara.Shop
{
    /// <summary>Loại kết quả một lượt Rung Cây.</summary>
    public enum GachaKind
    {
        /// <summary>Nhân vật giới hạn, chưa có → vào kho.</summary>
        LimitedNew,
        /// <summary>Nhân vật giới hạn, đã có → đổi thành gachaLimitedOwnedQuyt.</summary>
        LimitedConverted,
        /// <summary>Nhân vật thường, chưa có → vào kho.</summary>
        CharacterNew,
        /// <summary>Nhân vật thường, đã có → đổi thành gachaDuplicateQuyt.</summary>
        CharacterConverted,
        /// <summary>Một mức Quýt (+50 / +100 / +300).</summary>
        Quyt,
    }

    public struct GachaResult
    {
        /// <summary>Số thứ tự lượt (#N), đếm từ lượt đầu tiên của người chơi.</summary>
        public int number;
        public GachaKind kind;
        /// <summary>ID nhân vật (rỗng khi ra Quýt).</summary>
        public string itemId;
        /// <summary>Số Quýt đã cộng (mức Quýt hoặc tiền quy đổi). 0 khi ra nhân vật mới.</summary>
        public int quyt;
        /// <summary>Chỉ số mức Quýt trong catalog.gachaQuyt (−1 nếu không phải mức Quýt).</summary>
        public int tier;
        public DateTime time;

        public bool IsLimited => kind == GachaKind.LimitedNew || kind == GachaKind.LimitedConverted;
    }

    /// <summary>
    /// Luật gacha "Rung Cây Quýt" (HANDOFF mục 3.2, 4): tỉ lệ, bảo hiểm lượt thứ N, quy đổi nhân vật trùng,
    /// hạn sự kiện, lịch sử quay. Số liệu đọc từ ShopCatalog, tiến trình lưu qua PlayerProfile, giờ lấy ở ShopClock.
    /// </summary>
    public static class GachaService
    {
        // ============================================================
        //  HẠN SỰ KIỆN
        // ============================================================

        /// <summary>Khung giờ sự kiện [bắt đầu, kết thúc). false khi ngày bắt đầu trong danh mục sai dạng.</summary>
        public static bool TryGetWindow(ShopCatalog catalog, out DateTime start, out DateTime end)
        {
            end = DateTime.MinValue;
            if (!ShopClock.TryParseDay(catalog.gachaStart, out start))
            {
                Debug.LogError($"[Shop] gachaStart \"{catalog.gachaStart}\" sai dạng yyyy-MM-dd — sửa trong ShopCatalog.");
                return false;
            }
            end = start.AddDays(Math.Max(0, catalog.gachaDays));
            return true;
        }

        /// <summary>
        /// Sự kiện đang mở. Ngày bắt đầu / kết thúc hiểu là 0 giờ giờ Việt Nam, so với giờ máy chủ (ShopClock — Đợt 5). Chưa có
        /// giờ máy chủ → coi như chưa mở (ShopClock đã log).
        /// </summary>
        public static bool IsActive(ShopCatalog catalog)
        {
            if (!TryGetWindow(catalog, out var start, out var end) || !ShopClock.TryNow(out var now)) return false;
            return now >= start && now < end;
        }

        /// <summary>Số ngày còn lại, làm tròn lên (còn 3 tiếng vẫn là "CÒN 1 NGÀY"). Hết hạn / chưa có giờ máy chủ → 0.</summary>
        public static int DaysLeft(ShopCatalog catalog)
        {
            if (!TryGetWindow(catalog, out _, out var end) || !ShopClock.TryNow(out var now)) return 0;
            double left = (end - now).TotalDays;
            return left <= 0 ? 0 : (int)Math.Ceiling(left);
        }

        // ============================================================
        //  GIÁ + BẢO HIỂM
        // ============================================================

        public static int Cost(ShopCatalog catalog, int count) => count >= 10 ? catalog.gachaCostTen : catalog.gachaCostOne * count;

        /// <summary>Còn bao nhiêu lượt nữa thì chắc chắn ra nhân vật giới hạn (lượt đó tính luôn).</summary>
        public static int PityLeft(ShopCatalog catalog) => Math.Max(1, catalog.gachaPity - PlayerProfile.GachaPity);

        /// <summary>Phần đã đầy của thanh bảo hiểm, 0..1.</summary>
        public static float PityProgress(ShopCatalog catalog)
            => catalog.gachaPity > 0 ? Mathf.Clamp01((float)PlayerProfile.GachaPity / catalog.gachaPity) : 0f;

        public static float TotalWeight(ShopCatalog catalog)
        {
            float w = catalog.gachaLimitedWeight + catalog.gachaCommonWeight;
            if (catalog.gachaQuyt != null) foreach (var t in catalog.gachaQuyt) w += t.weight;
            return w;
        }

        /// <summary>Tỉ lệ dạng chữ "2%", "6,5%".</summary>
        public static string Percent(ShopCatalog catalog, float weight)
        {
            float total = TotalWeight(catalog);
            float p = total > 0f ? weight / total * 100f : 0f;
            return p.ToString("0.##", CultureInfo.InvariantCulture).Replace('.', ',') + "%";
        }

        // ============================================================
        //  QUAY
        // ============================================================

        /// <summary>
        /// Trừ Ngọc rồi quay <paramref name="count"/> lượt; phần thưởng vào kho / ví ngay. Trả null khi sự kiện
        /// không mở, thiếu Ngọc, hoặc danh mục thiếu món (đã báo lỗi).
        /// </summary>
        public static List<GachaResult> Spin(ShopCatalog catalog, int count)
        {
            if (count <= 0 || !IsActive(catalog) || !ShopClock.TryNow(out var now)) return null;
            if (!Validate(catalog)) return null;
            if (!PlayerProfile.TrySpendNgoc(Cost(catalog, count))) return null;

            int pity = PlayerProfile.GachaPity;
            int spins = PlayerProfile.GachaSpins;
            var results = new List<GachaResult>(count);
            for (int i = 0; i < count; i++)
            {
                pity++;
                spins++;
                var r = Roll(catalog, pity >= catalog.gachaPity);
                if (r.IsLimited) pity = 0;
                r.number = spins;
                r.time = now;
                Grant(catalog, ref r);
                results.Add(r);
            }

            var history = new List<string>();
            for (int i = results.Count - 1; i >= 0; i--) history.Add(Encode(results[i]));   // mới nhất ở đầu
            foreach (var line in PlayerProfile.GachaHistory.Split('\n'))
            {
                if (history.Count >= Math.Max(1, catalog.gachaHistoryMax)) break;
                if (!string.IsNullOrEmpty(line)) history.Add(line);
            }
            PlayerProfile.SetGachaState(pity, spins, string.Join("\n", history));
            return results;
        }

        private static bool Validate(ShopCatalog catalog)
        {
            bool ok = true;
            if (catalog.Find(catalog.gachaLimitedId) == null)
            {
                Debug.LogError($"[Shop] gachaLimitedId \"{catalog.gachaLimitedId}\" không có trong danh mục.");
                ok = false;
            }
            if (catalog.gachaCommonIds == null || catalog.gachaCommonIds.Length == 0)
            {
                Debug.LogError("[Shop] gachaCommonIds trống — cần ít nhất một nhân vật thường.");
                ok = false;
            }
            else
                foreach (var id in catalog.gachaCommonIds)
                    if (catalog.Find(id) == null)
                    {
                        Debug.LogError($"[Shop] gachaCommonIds: \"{id}\" không có trong danh mục.");
                        ok = false;
                    }
            if (TotalWeight(catalog) <= 0f)
            {
                Debug.LogError("[Shop] Tổng trọng số gacha bằng 0.");
                ok = false;
            }
            return ok;
        }

        /// <summary>Chọn phần thưởng thô (chưa xét đã có hay chưa).</summary>
        private static GachaResult Roll(ShopCatalog catalog, bool forceLimited)
        {
            if (forceLimited) return new GachaResult { kind = GachaKind.LimitedNew, itemId = catalog.gachaLimitedId, tier = -1 };

            float r = UnityEngine.Random.value * TotalWeight(catalog);
            if ((r -= catalog.gachaLimitedWeight) < 0f)
                return new GachaResult { kind = GachaKind.LimitedNew, itemId = catalog.gachaLimitedId, tier = -1 };
            if ((r -= catalog.gachaCommonWeight) < 0f)
            {
                var ids = catalog.gachaCommonIds;
                return new GachaResult { kind = GachaKind.CharacterNew, itemId = ids[UnityEngine.Random.Range(0, ids.Length)], tier = -1 };
            }
            var tiers = catalog.gachaQuyt;
            for (int i = 0; i < tiers.Length; i++)
                if ((r -= tiers[i].weight) < 0f || i == tiers.Length - 1)
                    return new GachaResult { kind = GachaKind.Quyt, itemId = string.Empty, quyt = tiers[i].amount, tier = i };
            return new GachaResult { kind = GachaKind.Quyt, itemId = string.Empty, tier = -1 };
        }

        /// <summary>Cộng phần thưởng; nhân vật đã có thì đổi ra Quýt.</summary>
        private static void Grant(ShopCatalog catalog, ref GachaResult r)
        {
            switch (r.kind)
            {
                case GachaKind.Quyt:
                    PlayerProfile.AddQuyt(r.quyt);
                    return;
                case GachaKind.LimitedNew:
                case GachaKind.CharacterNew:
                    bool limited = r.kind == GachaKind.LimitedNew;
                    if (ShopService.Owns(catalog.Find(r.itemId)))
                    {
                        r.kind = limited ? GachaKind.LimitedConverted : GachaKind.CharacterConverted;
                        r.quyt = limited ? catalog.gachaLimitedOwnedQuyt : catalog.gachaDuplicateQuyt;
                        PlayerProfile.AddQuyt(r.quyt);
                    }
                    else
                        PlayerProfile.UnlockItem(r.itemId);
                    return;
            }
        }

        // ============================================================
        //  LỊCH SỬ (dòng: số|loại|id|quýt|mức|ticks)
        // ============================================================

        public static List<GachaResult> History()
        {
            var list = new List<GachaResult>();
            foreach (var line in PlayerProfile.GachaHistory.Split('\n'))
                if (TryDecode(line, out var r)) list.Add(r);
            return list;
        }

        private static string Encode(GachaResult r)
        {
            var sb = new StringBuilder();
            sb.Append(r.number).Append('|').Append((int)r.kind).Append('|').Append(r.itemId).Append('|')
              .Append(r.quyt).Append('|').Append(r.tier).Append('|').Append(r.time.Ticks);
            return sb.ToString();
        }

        private static bool TryDecode(string line, out GachaResult r)
        {
            r = default;
            if (string.IsNullOrEmpty(line)) return false;
            var f = line.Split('|');
            if (f.Length != 6) return false;
            if (!int.TryParse(f[0], out r.number) || !int.TryParse(f[1], out int kind) || !int.TryParse(f[3], out r.quyt)
                || !int.TryParse(f[4], out r.tier) || !long.TryParse(f[5], out long ticks))
                return false;
            if (!Enum.IsDefined(typeof(GachaKind), kind)) return false;
            r.kind = (GachaKind)kind;
            r.itemId = f[2];
            r.time = new DateTime(ticks);
            return true;
        }
    }

    /// <summary>
    /// Nạp Ngọc. CHƯA CÓ IAP (user chốt 11/11/2026): bấm gói là cộng Ngọc thẳng để chơi thử gacha.
    /// Khi làm thanh toán thật, chỉ thay thân <see cref="Purchase"/> bằng lời gọi cổng thanh toán của nền tảng
    /// và gọi <c>done</c> khi giao dịch thành công.
    /// </summary>
    public static class TopUpService
    {
        public static bool FirstBonusAvailable(TopUpPack pack)
            => pack != null && pack.firstTimeDouble && !PlayerProfile.HasToppedUp(pack.Id);

        /// <summary>Số Ngọc nhận được nếu mua bây giờ (gấp đôi ở lần đầu nếu gói có ưu đãi đó).</summary>
        public static int Amount(TopUpPack pack) => pack == null ? 0 : FirstBonusAvailable(pack) ? pack.ngoc * 2 : pack.ngoc;

        public static void Purchase(TopUpPack pack, Action<int> done)
        {
            if (pack == null) return;
            int amount = Amount(pack);
            PlayerProfile.AddNgoc(amount);
            PlayerProfile.MarkToppedUp(pack.Id);
            done?.Invoke(amount);
        }
    }
}
