using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    // ============================================================
    //  SỰ KIỆN CỦA LÕI LUẬT
    //  Lõi nhả ra theo đúng thứ tự xảy ra; bên hiển thị (GameManager) phát lại lần lượt,
    //  chờ hoạt ảnh ở giữa. Người chơi = id ghế; thẻ = mã thẻ. Không có chữ hiển thị —
    //  câu tiếng Việt do MatchText ghép từ mã (máy chủ đợt 2 nhả đúng những sự kiện này).
    // ============================================================

    public abstract class MatchEvent { }

    public enum DeckTop { Empty, Normal, Mystery }

    public struct BuffInfo
    {
        public int perRound;
        public int roundsLeft;
    }

    /// <summary>Ảnh chụp trạng thái tù / lương / buff của một người.</summary>
    public struct PlayerStatus
    {
        public bool inJail;
        public int jailLeft;
        public int pendingJail;
        public bool frozenNext;
        public BuffInfo[] buffs;
    }

    // ---------- Cặp bảo vật (Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md, luật ở máy chủ — Server/worker/src/rules/pairs.ts) ----------

    /// <summary>Cộng hưởng = nhận xu; Xung khắc mất xu = mất xu (không đủ thì về 0); Xung khắc đi tù = đi tù vòng sau.</summary>
    public enum PairKind { Resonance, ConflictCoins, ConflictJail }

    /// <summary>Một cặp của một người; a &lt; b (số bảo vật 1..6).</summary>
    public struct RelicPair
    {
        public PairKind kind;
        public int a;
        public int b;
        public bool Has(int relic) => relic == a || relic == b;
        public int Partner(int relic) => relic == a ? b : a;
    }

    public sealed class PairInfo { public int player; public PairKind kind; public int a; public int b; }

    /// <summary>
    /// Đầu ván (trước DeckShuffled): 3 cặp của mọi ghế (mỗi ghế theo thứ tự Cộng hưởng → Xung khắc mất xu → Xung khắc đi tù) + số xu của
    /// ván. Ván Hướng dẫn không có sự kiện này (cơ chế tắt).
    /// </summary>
    public sealed class PairsDealt : MatchEvent { public int resonanceCoins; public int conflictCoins; public PairInfo[] pairs; }

    /// <summary>
    /// Một ghế vừa nhận món thứ hai của một cặp (kể cả gom lại sau khi mất). Đi sau sự kiện nhận bảo vật, TRƯỚC CoinsChanged / StatusChanged
    /// do cặp gây ra. coins = số xu THỰC SỰ cộng (+) / trừ (−); đi tù = 0.
    /// </summary>
    public sealed class PairTriggered : MatchEvent { public int player; public PairKind kind; public int a; public int b; public int coins; }

    // ---------- Chồng bài ----------

    /// <summary>Xáo bài. initial = lúc mở ván (không báo "hết bài"); false = hết chồng rút, xáo chồng bỏ lên.</summary>
    public sealed class DeckShuffled : MatchEvent { public bool initial; public DeckTop top; public int drawCount; }
    /// <summary>Bộ bài kịch bản của màn Hướng dẫn đã xếp sẵn (không xáo).</summary>
    public sealed class DeckScripted : MatchEvent { public DeckTop top; public int drawCount; }
    public sealed class CardDrawn : MatchEvent { public string cardId; public DeckTop top; public int drawCount; }
    /// <summary>Chợ đen bốc thêm — rút IM LẶNG, lá chính vẫn đang nằm giữa sân.</summary>
    public sealed class ExtraCardDrawn : MatchEvent { public string cardId; public DeckTop top; public int drawCount; }
    /// <summary>silent = trả lá Chợ đen bốc thêm về chồng bỏ (không tắt lá chính đang phóng to).</summary>
    public sealed class CardDiscarded : MatchEvent { public string cardId; public bool silent; public DeckTop top; public int drawCount; }
    /// <summary>Không rút được lá nào (cả hai chồng đều rỗng) — ván dừng.</summary>
    public sealed class DrawFailed : MatchEvent { }
    /// <summary>Bộ bài kịch bản đã hết sau một lượt — ván dừng, màn Hướng dẫn tự lo phần kết.</summary>
    public sealed class DeckExhausted : MatchEvent { }

    // ---------- Vòng / lượt ----------

    public sealed class RoundStarted : MatchEvent { public int round; }
    public sealed class TurnStarted : MatchEvent { public int player; public int round; }
    /// <summary>Lượt đã xử lý xong lá bài (không có ở lượt bị bỏ vì ở tù).</summary>
    public sealed class TurnEnded : MatchEvent { public int player; }
    public sealed class TurnSkippedJail : MatchEvent { public int player; }
    public sealed class GameWon : MatchEvent { public int player; }

    // ---------- Trạng thái người chơi ----------

    public sealed class CoinsChanged : MatchEvent { public int player; public int total; public int delta; }
    public sealed class RelicChanged : MatchEvent { public int player; public int relic; public bool gained; }
    public sealed class StatusChanged : MatchEvent { public int player; public PlayerStatus status; }
    public sealed class JailReleased : MatchEvent { public int player; public PlayerStatus status; }
    public sealed class IncomeFrozenApplied : MatchEvent { public int player; public PlayerStatus status; }
    public sealed class IncomeBuffExpired : MatchEvent { public int player; public int perRound; public PlayerStatus status; }
    /// <summary>Cướp kho bạc: báo TRƯỚC hai RelicChanged để tượng mang nguyên mô hình sang tay người cướp.</summary>
    public sealed class RelicStolen : MatchEvent { public int from; public int to; public int relic; }

    // ---------- Đấu giá ----------

    public sealed class AuctionStarted : MatchEvent { public string cardId; public int startBid; public int firstBidder; }
    /// <summary>Tới lượt một người đặt giá.</summary>
    public sealed class BidderTurn : MatchEvent { public int player; public int currentBid; public int minBid; public int highest; }
    public sealed class BidPlaced : MatchEvent { public int player; public int amount; }
    /// <summary>timeout = hết giờ suy nghĩ nên bị bỏ cuộc hộ, khác với tự bấm Bỏ cuộc.</summary>
    public sealed class Passed : MatchEvent { public int player; public bool timeout; }
    /// <summary>Đấu giá xong — người thắng đã trả tiền (CoinsChanged đi ngay trước).</summary>
    public sealed class AuctionWon : MatchEvent { public int player; public string cardId; public int price; }
    public sealed class AuctionCancelled : MatchEvent { public string cardId; }

    // ---------- Giải thẻ ----------

    /// <summary>nested = lá Chợ đen bốc thêm, giải lồng bên trong lá Chợ đen.</summary>
    public sealed class ResolveStarted : MatchEvent { public int player; public string cardId; public int price; public bool nested; }
    public sealed class ResolveFinished : MatchEvent { public int player; public string cardId; public bool nested; }
    public sealed class OfferAnswered : MatchEvent { public int player; public string cardId; public bool buy; }

    // ---------- Xúc xắc / đồng xu ----------

    public enum RollPurpose { Relic, Effect }

    /// <summary>Một chuỗi tung tìm bảo vật bắt đầu (đèn chiếu vào người tung suốt chuỗi).</summary>
    public sealed class RelicRollsStarted : MatchEvent { public int player; public int count; }
    public sealed class RelicRollsFinished : MatchEvent { public int player; }
    /// <summary>Xúc xắc được tung. Kết quả đã định nhưng bên hiển thị chỉ được lộ ra khi xúc xắc nằm yên.</summary>
    public sealed class DiceRolled : MatchEvent { public int player; public int value; public RollPurpose purpose; public string context; }
    /// <summary>Lượt tung tìm bảo vật: trúng bảo vật mới hay hụt (RelicChanged đi ngay trước nếu trúng).</summary>
    public sealed class RelicRollResult : MatchEvent { public int player; public int value; public bool isNew; }
    public sealed class CoinFlipped : MatchEvent { public int player; public CoinSide side; public string context; }

    // ---------- Minigame ----------

    public sealed class MinigameStarted : MatchEvent { public string cardId; public MinigameType type; }
    public sealed class MinigameFinished : MatchEvent { public string cardId; }

    // ---------- Nhịp + bảng tin ----------

    /// <summary>Nhịp nghỉ cố ý giữa các bước của một lá bài (giây) — chỉ để hiển thị.</summary>
    public sealed class Beat : MatchEvent { public float seconds; }

    /// <summary>Một dòng bảng tin. actor / target = id ghế (-1 = không có); a, b = số đi kèm; cardId = thẻ nhắc tới.</summary>
    public sealed class Notice : MatchEvent
    {
        public NoticeCode code;
        public int actor = -1;
        public int target = -1;
        public int a;
        public int b;
        public string cardId;
    }

    public enum NoticeCode
    {
        // Thẻ
        Police, Penalty, GainDice, IncomeBuff,
        BlackMarketMinigame, BlackMarketDrew, BlackMarketSkip, BlackMarketBroke, BlackMarketEmpty,
        SafeBreakHit, SafeBreakMiss, StealHit, StealMiss, CapitalRaise,
        CancelDealNone, CancelDealDone, FreezeOne, FreezeAll,
        FortuneHeads, FortuneTails, Invest, SelfJail, Charity, Donation,
        SelfDestructHit, SelfDestructMiss, ClawHit, ClawFull, DebtFull, DebtPartial,
        MoneyRain, Manipulate,
        // Minigame
        MiniJailOut, MiniAllJailed,
        SoGiDayLess, SoGiDayMore, SoGiDayEqual,
        SoBeRoll, SoBeWin,
        TaiPhu,
        SapHayNguaHeads, SapHayNguaTails,
        SaoKeHeads, SaoKeTails,
        ConSoHit, ConSoMiss,
        RanhGioiLow, RanhGioiHigh,
    }
}
