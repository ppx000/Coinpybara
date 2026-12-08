using Coinpybara.Enums;
using Coinpybara.Rules;

namespace Coinpybara.Core
{
    /// <summary>
    /// Câu tiếng Việt cho bảng tin và các bảng hỏi, ghép từ mã sự kiện của lõi luật.
    /// Chép từ CardResolver / MinigameManager cũ (câu Tự huỷ, Gán nợ đã viết lại có dấu 06/12/2026 — lỗi L4;
    /// thêm câu Cặp bảo vật).
    /// </summary>
    public static class MatchText
    {
        private static string N(int id)
        {
            var p = MatchFeed.Player(id);
            return p != null ? p.playerName : $"Ghế {id}";
        }

        private static string CardName(string id)
        {
            var d = CardCatalog.Get(id);
            return d != null ? d.name : id;
        }

        public static string Notice(Notice n)
        {
            string w = n.actor >= 0 ? N(n.actor) : null;
            string t = n.target >= 0 ? N(n.target) : null;
            int a = n.a, b = n.b;
            switch (n.code)
            {
                // ----- Thẻ -----
                case NoticeCode.Police: return $"[CẢNH SÁT] {w} đã bỏ tù {t} ở vòng sau!";
                case NoticeCode.Penalty: return $"[MÃI LÀ BẠN TỐT] {w} đã trừ {a}/{b} xu của {t}!";
                case NoticeCode.GainDice: return $"[LIỀU ĂN NHIỀU] {w} đổ xúc xắc được {a} → nhận +{a} xu!";
                case NoticeCode.IncomeBuff: return $"[BUFF THU NHẬP] {w} nhận +{a} xu/vòng trong {b} vòng!";
                case NoticeCode.BlackMarketMinigame: return $"[CHỢ ĐEN] {w} rút phải thẻ Minigame '{CardName(n.cardId)}' → cả bàn cùng chơi!";
                case NoticeCode.BlackMarketDrew: return $"[CHỢ ĐEN] {w} rút được: {CardName(n.cardId)} (giá sàn {a} xu).";
                case NoticeCode.BlackMarketSkip: return $"[CHỢ ĐEN] {w} bỏ qua thẻ {CardName(n.cardId)}.";
                case NoticeCode.BlackMarketBroke: return $"[CHỢ ĐEN] {w} không đủ {a} xu để mua thẻ!";
                case NoticeCode.BlackMarketEmpty: return $"[CHỢ ĐEN] Chồng bài đã hết — {w} không rút được thẻ nào.";
                case NoticeCode.SafeBreakHit: return $"[PHÁ KÉT] {w} đổ được {a} → đã huỷ Bảo Vật #{a} của {t}!";
                case NoticeCode.SafeBreakMiss: return $"[PHÁ KÉT] {w} đổ được {a} → {t} không có Bảo Vật #{a}.";
                case NoticeCode.StealHit: return $"[CƯỚP KHO BẠC] {w} đổ được {a} → cướp thành công Bảo Vật #{a} từ {t}!";
                case NoticeCode.StealMiss: return $"[CƯỚP KHO BẠC] {w} đổ được {a} → {t} không có Bảo Vật #{a}.";
                case NoticeCode.CapitalRaise: return $"[GỌI VỐN] {w} thu được +{a} xu từ đối thủ và +2 xu từ ngân hàng!";
                case NoticeCode.CancelDealNone: return $"[HUỶ GIAO DỊCH] {t} chưa có bảo vật nào để huỷ!";
                case NoticeCode.CancelDealDone: return $"[HUỶ GIAO DỊCH] {w} đã huỷ Bảo Vật #{a} của {t}!";
                case NoticeCode.FreezeOne: return $"[ĐÓNG BĂNG] {t} bị đóng băng tài khoản ở vòng sau!";
                case NoticeCode.FreezeAll: return "[BÙNG LƯƠNG] Tất cả đối thủ sẽ không được phát tiền ở vòng sau!";
                case NoticeCode.FortuneHeads: return $"[VẬN MỆNH] Tung xu ra SẤP! {w} cướp được tổng cộng +{a} xu từ tất cả đối thủ!";
                case NoticeCode.FortuneTails: return $"[VẬN MỆNH] Tung xu ra NGỬA! {w} phải đi tù ở vòng sau!";
                case NoticeCode.Invest: return $"[ĐẦU TƯ] {w} đầu tư {a} xu → nhận {b} lượt tung xúc xắc!";
                case NoticeCode.SelfJail: return $"[NGHỈ DƯỠNG] {w} tự đi 'nghỉ dưỡng' trong tù ở vòng sau!";
                case NoticeCode.Charity: return $"[TỪ THIỆN] {w} chia đều toàn bộ {a} xu cho mọi người!";
                case NoticeCode.Donation: return $"[ỦNG HỘ] {w} nhận được +{a} xu từ mọi người!";
                case NoticeCode.SelfDestructHit: return $"[TỰ HUỶ] Đổ trúng {a} → {w} tự huỷ Bảo Vật #{a} của mình!";
                case NoticeCode.SelfDestructMiss: return $"[TỰ HUỶ] Đổ trúng {a} → may mắn, {w} không có Bảo Vật #{a}.";
                case NoticeCode.ClawHit: return $"[MAY GẶP BẢO VẬT] {w} nhận ngay Bảo Vật #{a}!";
                case NoticeCode.ClawFull: return $"[MAY GẶP BẢO VẬT] {w} đã có đủ 6 bảo vật!";
                case NoticeCode.DebtFull: return $"[GÁN NỢ] {w} ép {t} trả {a} xu thay mình!";
                case NoticeCode.DebtPartial: return $"[GÁN NỢ] {t} chỉ trả được {a}/{b} xu cho {w}!";
                case NoticeCode.MoneyRain: return $"[MƯA TIỀN] {w} nhận ngay +{a} xu từ ngân hàng!";
                case NoticeCode.Manipulate: return "[THAO TÚNG THỊ TRƯỜNG] Mỗi đối thủ đều bị huỷ 1 bảo vật!";

                // ----- Minigame -----
                case NoticeCode.MiniJailOut: return $"[Ở TÙ] {w} đang ở tù → không tham gia minigame.";
                case NoticeCode.MiniAllJailed: return $"[{CardName(n.cardId)}] Cả bàn đều đang ở tù → minigame bị bỏ qua.";
                case NoticeCode.SoGiDayLess: return $"[SỐ GÌ ĐÂY] {w} đổ được {a} (< {b} xu) → xu giảm về {a} xu.";
                case NoticeCode.SoGiDayMore: return $"[SỐ GÌ ĐÂY] {w} đổ được {a} (> {b} xu) → được cộng thêm +{a} xu.";
                case NoticeCode.SoGiDayEqual: return $"[SỐ GÌ ĐÂY] {w} đổ được {a} (= {b} xu) → giữ nguyên số xu.";
                case NoticeCode.SoBeRoll: return $"[ĐỔ XÚC XẮC] {w} đổ được: {a}";
                case NoticeCode.SoBeWin: return $"[THẮNG CUỘC] {w} đổ số nhỏ nhất ({a}) → nhận +{b} xu từ mọi người!";
                case NoticeCode.TaiPhu: return $"[TÀI PHÚ] {w} đổ được {a} → nhận +{a} xu từ ngân hàng!";
                case NoticeCode.SapHayNguaHeads: return $"[TUNG XU] {w} tung được SẤP → nhận +3 xu từ ngân hàng!";
                case NoticeCode.SapHayNguaTails: return $"[TUNG XU] {w} tung được NGỬA → nhận 1 lượt đổ xúc xắc tìm bảo vật!";
                case NoticeCode.SaoKeHeads: return $"[SAO KÊ] {w} tung được SẤP → đi tù ('nghỉ dưỡng') ở vòng sau!";
                case NoticeCode.SaoKeTails: return $"[SAO KÊ] {w} tung được NGỬA → mất toàn bộ số xu hiện có!";
                case NoticeCode.ConSoHit: return $"[MAY MẮN] {w} đổ trúng {a} → nhận 3 lượt đổ xúc xắc tìm bảo vật!";
                case NoticeCode.ConSoMiss: return $"[CON SỐ MAY MẮN] {w} đổ trúng {a} → mất toàn bộ số xu hiện có!";
                case NoticeCode.RanhGioiLow: return $"[ĐỊNH MỆNH] {w} đổ được {a} (≤ 3) → nhận {a} lượt đổ xúc xắc!";
                case NoticeCode.RanhGioiHigh: return $"[ĐỊNH MỆNH] {w} đổ được {a} (> 3) → đi tù ('nghỉ dưỡng') ở vòng sau!";
            }
            return string.Empty;
        }

        /// <summary>Notice đến từ minigame (bảng tin cũ tách hai nguồn: hiệu ứng thẻ và minigame).</summary>
        public static bool IsMinigame(NoticeCode c) => c >= NoticeCode.MiniJailOut;

        /// <summary>Câu hỏi chọn đối thủ: dòng đầu là tiêu đề lớn, phần sau là câu yêu cầu.</summary>
        public static void TargetPrompt(CardActionType action, int amount, out string title, out string request)
        {
            string s;
            switch (action)
            {
                case CardActionType.SendTargetToJail: s = "CẢNH SÁT ĐÂY!\nChọn 1 đối thủ để bỏ tù ở vòng sau:"; break;
                case CardActionType.PenaltyCoinsPaidPlusExtra: s = $"MÃI LÀ BẠN \"TỐT\"\nChọn 1 đối thủ để trừ {amount} xu:"; break;
                case CardActionType.DestroyTargetRelicByDice: s = "PHÁ KÉT!\nChọn đối thủ để phá két (sau đó đổ xúc xắc):"; break;
                case CardActionType.StealTargetRelicByDice: s = "CƯỚP KHO BẠC!\nChọn đối thủ để cướp (sau đó đổ xúc xắc):"; break;
                case CardActionType.DestroyTargetRelicAny: s = "HUỶ GIAO DỊCH!\nChọn đối thủ bị huỷ bảo vật"; break;
                case CardActionType.FreezeIncomeNextRound: s = "ĐÓNG BĂNG TÀI KHOẢN!\nChọn đối thủ bị chặn phát tiền vòng sau:"; break;
                case CardActionType.TransferAuctionCostToTarget: s = $"GÁN NỢ!\nChọn đối thủ phải trả {amount} xu thay bạn:"; break;
                default: s = "CHỌN ĐỐI THỦ"; break;
            }
            int nl = s.IndexOf('\n');
            title = nl >= 0 ? s.Substring(0, nl) : s;
            request = nl >= 0 ? s.Substring(nl + 1) : string.Empty;
        }

        /// <summary>Gợi ý trên khay khi chọn bảo vật (Huỷ giao dịch / Máy gắp bảo vật).</summary>
        /// <summary>
        /// Bảng tin khi gom đủ một cặp — câu NGẮN (user chốt 06/12/2026: chữ ít như các game khác; số cặp đã thấy trên dải nên bỏ "#a + #b").
        /// Xung khắc mất xu LUÔN ghi mức phạt của ván (user chốt 06/12/2026), kể cả khi người chơi không đủ xu — giống bảng giữa sân.
        /// Lần lặp lại dùng đúng câu này; đã có án tù vòng sau vẫn ghi câu thường.
        /// </summary>
        public static string Pair(PairTriggered t)
        {
            string w = N(t.player);
            switch (t.kind)
            {
                case PairKind.Resonance: return $"[CỘNG HƯỞNG] {w} +{t.coins} xu";
                case PairKind.ConflictCoins: return $"[XUNG KHẮC] {w} −{GameManager.Instance.PairConflictCoins} xu";
                default: return $"[XUNG KHẮC] {w} đi tù vòng sau";
            }
        }

        public static string RelicHint(bool destroy, int trayOwner)
            => destroy ? $"Chọn 1 bảo vật của {N(trayOwner)} để huỷ" : "Chọn 1 bảo vật chưa có để nhận ngay";
    }
}
