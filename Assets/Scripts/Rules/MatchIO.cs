using Coinpybara.Enums;

namespace Coinpybara.Rules
{
    public enum PendingKind
    {
        /// <summary>Đặt giá hoặc Bỏ cuộc.</summary>
        Bid,
        /// <summary>Tung xúc xắc.</summary>
        Roll,
        /// <summary>Tung đồng xu.</summary>
        Flip,
        ChooseOpponent,
        ChooseRelic,
        /// <summary>Chợ đen: mua hay bỏ lá vừa bốc.</summary>
        OfferBuy,
        /// <summary>Ván đã có người thắng.</summary>
        GameOver,
        /// <summary>Ván dừng giữa chừng (hết bộ bài kịch bản, không rút được bài).</summary>
        Halted,
    }

    /// <summary>Lõi đang chờ ai làm gì. Chỉ đúng người, đúng loại lệnh mới được nhận.</summary>
    public sealed class Pending
    {
        public PendingKind kind;
        public int player = -1;

        // Bid
        public int currentBid;
        public int minBid;
        public int highest = -1;

        // Roll / Flip
        public RollPurpose purpose;
        public string context;

        // ChooseOpponent / ChooseRelic
        public int[] options;
        /// <summary>Hiệu ứng đang hỏi (để ghép câu hỏi). </summary>
        public CardActionType action;
        /// <summary>Số đi kèm câu hỏi (số xu bị trừ / phải trả thay).</summary>
        public int amount;
        /// <summary>ChooseRelic: khay của ai (Máy gắp = mình, Huỷ giao dịch = đối thủ).</summary>
        public int trayOwner = -1;
        /// <summary>ChooseRelic: chọn để huỷ (ô đỏ) hay để nhận.</summary>
        public bool destroy;

        // OfferBuy
        public string cardId;
        public int price;

        public bool IsOver => kind == PendingKind.GameOver || kind == PendingKind.Halted;
    }

    public enum CommandKind { Bid, Pass, Roll, Flip, ChooseOpponent, ChooseRelic, OfferBuy }

    /// <summary>Một lệnh gửi vào lõi. Ván = hạt giống + chuỗi lệnh; phát lại chuỗi lệnh là ra đúng ván cũ.</summary>
    public struct Command
    {
        public CommandKind kind;
        public int player;
        public int amount;     // Bid
        public bool timeout;   // Pass: hết giờ suy nghĩ
        public int target;     // ChooseOpponent: id ghế
        public int relic;      // ChooseRelic: 1..6
        public bool buy;       // OfferBuy

        public static Command Bid(int player, int amount) => new Command { kind = CommandKind.Bid, player = player, amount = amount };
        public static Command Pass(int player, bool timeout = false) => new Command { kind = CommandKind.Pass, player = player, timeout = timeout };
        public static Command Roll(int player) => new Command { kind = CommandKind.Roll, player = player };
        public static Command Flip(int player) => new Command { kind = CommandKind.Flip, player = player };
        public static Command Opponent(int player, int target) => new Command { kind = CommandKind.ChooseOpponent, player = player, target = target };
        public static Command Relic(int player, int relic) => new Command { kind = CommandKind.ChooseRelic, player = player, relic = relic };
        public static Command Offer(int player, bool buy) => new Command { kind = CommandKind.OfferBuy, player = player, buy = buy };

        public override string ToString()
        {
            switch (kind)
            {
                case CommandKind.Bid: return $"Bid({player},{amount})";
                case CommandKind.Pass: return timeout ? $"Pass({player},timeout)" : $"Pass({player})";
                case CommandKind.ChooseOpponent: return $"Opponent({player}->{target})";
                case CommandKind.ChooseRelic: return $"Relic({player}->{relic})";
                case CommandKind.OfferBuy: return $"Offer({player},{(buy ? "buy" : "skip")})";
                default: return $"{kind}({player})";
            }
        }
    }
}
