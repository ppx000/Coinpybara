using System;
using System.Collections.Generic;
using System.Globalization;
using Newtonsoft.Json.Linq;
using Coinpybara.Account;
using Coinpybara.Net;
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
    /// hạn sự kiện, lịch sử quay. Việc QUAY chạy trên máy chủ (RNG thật — lệnh spin); app đọc số liệu từ ShopCatalog, tiến trình từ bản chụp
    /// state (PlayerProfile), giờ từ ShopClock, và chạy hiệu ứng theo kết quả máy chủ trả.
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
        //  QUAY — lệnh spin: máy chủ quay (RNG thật), trừ Ngọc, cộng thưởng, ghi lịch sử. App chỉ gửi và chạy hiệu ứng theo kết quả.
        // ============================================================

        /// <summary>
        /// Quay <paramref name="count"/> lượt (1 hoặc 10). done(kết quả, mã lỗi): kết quả null khi không quay được; mã lỗi
        /// <c>insufficient</c> (thiếu Ngọc) / <c>notActive</c> (hết hạn sự kiện) để màn tự báo (hộp THIẾU NGỌC / "sắp ra mắt") — các lỗi
        /// khác CommandRunner đã báo. Ngọc đã trừ và thưởng đã cộng ở máy chủ khi kết quả có (bản chụp là state mới).
        /// </summary>
        public static void Spin(ShopCatalog catalog, int count, Action<List<GachaResult>, string> done)
        {
            if (count <= 0 || !IsActive(catalog)) { done?.Invoke(null, "notActive"); return; }
            var args = new JObject
            {
                ["count"] = count,
                ["expect"] = new JObject { ["price"] = Cost(catalog, count) },
            };
            CommandRunner.Run("spin", args, r =>
            {
                if (!r.Ok) { done?.Invoke(null, r.Code); return; }
                var list = new List<GachaResult>();
                try { foreach (var t in (JArray)r.Result["results"]) list.Add(FromEntry(GachaEntry.Parse(t))); }
                catch (Exception e)
                {
                    Debug.LogError($"[Shop] Kết quả Rung Cây sai dạng: {e.Message} — {r.Result}");
                    done?.Invoke(null, "badReply");
                    return;
                }
                done?.Invoke(list, null);
            }, silentCodes: new[] { "insufficient", "notActive" });
        }

        // ============================================================
        //  LỊCH SỬ (state.gacha.history, mới nhất ở đầu)
        // ============================================================

        public static List<GachaResult> History()
        {
            var list = new List<GachaResult>();
            foreach (var e in PlayerProfile.GachaHistory)
            {
                try { list.Add(FromEntry(e)); }
                catch (FormatException ex)
                {
                    // Dòng lạ (máy chủ có loại quay mới mà app cũ chưa biết…): báo lỗi rõ, bỏ riêng dòng đó — không đoán loại.
                    Debug.LogError($"[Shop] Lịch sử Rung Cây lượt {e.n}: {ex.Message} — không hiện dòng này.");
                }
            }
            return list;
        }

        /// <summary>Dòng của máy chủ → GachaResult (giờ máy chủ → giờ Việt Nam, như ShopClock).</summary>
        private static GachaResult FromEntry(GachaEntry e)
        {
            // IsDefined: TryParse nhận cả chuỗi số ("99") thành giá trị ngoài enum.
            if (!Enum.TryParse(e.kind, out GachaKind kind) || !Enum.IsDefined(typeof(GachaKind), kind))
                throw new FormatException($"Loại lượt quay lạ \"{e.kind}\".");
            var vn = DateTimeOffset.FromUnixTimeMilliseconds(e.at).UtcDateTime + ShopClock.VietnamOffset;
            return new GachaResult
            {
                number = e.n, kind = kind, itemId = e.itemId ?? string.Empty, quyt = e.quyt, tier = e.tier,
                time = DateTime.SpecifyKind(vn, DateTimeKind.Unspecified),
            };
        }
    }

    /// <summary>
    /// Nạp Ngọc. CHƯA CÓ IAP thật (K40 làm sau): bấm gói là gửi lệnh <c>topup</c> — máy chủ tặng miễn phí khi bật cờ thử TOPUP_FREE,
    /// phát hành thì tắt (trả <c>disabled</c> → "Nạp Ngọc — sắp ra mắt!"). Khi làm thanh toán thật, chỉ thay thân <see cref="Purchase"/>.
    /// </summary>
    public static class TopUpService
    {
        public static bool FirstBonusAvailable(TopUpPack pack)
            => pack != null && pack.firstTimeDouble && !PlayerProfile.HasToppedUp(pack.Id);

        /// <summary>Số Ngọc nhận được nếu mua bây giờ (gấp đôi ở lần đầu nếu gói có ưu đãi đó).</summary>
        public static int Amount(TopUpPack pack) => pack == null ? 0 : FirstBonusAvailable(pack) ? pack.ngoc * 2 : pack.ngoc;

        /// <summary>done(số Ngọc đã cộng) — 0 nếu không nạp được (lỗi đã báo); bản chụp luôn là state mới nhất khi gọi.</summary>
        public static void Purchase(TopUpPack pack, Action<int> done)
        {
            if (pack == null) return;
            CommandRunner.Run("topup", new JObject { ["packId"] = pack.Id }, r =>
                done?.Invoke(r.Ok && r.Result != null ? (int)r.Result["ngoc"] : 0));
        }
    }
}
