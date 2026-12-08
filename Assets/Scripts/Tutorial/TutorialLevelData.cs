using System;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Enums;

namespace Coinpybara.Tutorial
{
    /// <summary>Guided = dắt tay từng bước · Explore = chỉ xếp sẵn bài · Graduation = ván thật.</summary>
    public enum TutorialLevelType { Guided, Explore, Graduation }

    public enum TutorialWinCondition
    {
        AllStepsDone,           // làm hết các bước hướng dẫn
        ScriptedDeckExhausted,  // lá cuối của chồng kịch bản đã xử lý xong
        FinishFirst             // người chơi là người đầu tiên đủ bảo vật
    }

    /// <summary>Bước hướng dẫn chờ cái gì thì mới qua bước sau.</summary>
    public enum TutorialWaitFor
    {
        NextButton,      // bấm nút Tiếp — trong lúc này ván đấu đứng yên
        CardZoomOpened,  // chạm lá bài để phóng to
        BidPlaced,       // đặt giá, ít nhất `amount` xu
        Passed,          // bấm Bỏ cuộc
        AuctionWon,      // thắng đấu giá lá `cardId` (trống = lá nào cũng được)
        DiceRolled,      // tung xong `amount` lượt xúc xắc (mặc định 1)
        RelicAcquired,   // nhận thêm `amount` bảo vật (mặc định 1)
        CardResolved     // lá `cardId` giải xong hiệu ứng
    }

    /// <summary>
    /// Bước chỉ HIỆN RA sau khi chuyện này xảy ra, tính từ lúc bước LIỀN TRƯỚC BẮT ĐẦU (kể cả lúc bước đó còn chờ đối
    /// tượng khoanh hiện ra). Mỗi lần xảy ra chỉ mở một bước: hai bước liền nhau cùng chờ "rút bài" thì bước sau chờ
    /// lá rút kế. Cần cho lời thoại kiểu "Vòng 2 rồi!" — nếu hiện ngay thì nói trước khi vòng 2 bắt đầu.
    /// Lưu ý waitFor: sự kiện của bước chỉ được tính khi bước đó đang chạy (sự kiện tới trước khi bước bắt đầu thì mất).
    /// </summary>
    public enum TutorialTrigger { None, RoundStarted, CardDrawn, AuctionOpened, AuctionClosed }

    /// <summary>
    /// Đối tượng cần khoét sáng. Không trỏ thẳng được vào object trong scene vì ScriptableObject
    /// là asset — nên đặt tên theo vai trò, <see cref="TutorialTargetResolver"/> đi tìm lúc chạy.
    /// </summary>
    public enum TutorialTarget
    {
        None,
        Arena, MyCapybara, MyRelicTray, DrawPile, CurrentCard, BotCapybara, BotRelicTray,
        MyPlayerPanel, MyCoins, BotPlayerPanel, Announcements, ChatLog,
        BidTimer, AuctionBar, BidControls, BidSlider, BidButton, PassButton, RollButton,
        Anchor,  // tìm TutorialAnchor có id = anchorId
        // Thêm mới luôn đặt SAU CÙNG: asset màn lưu số thứ tự, chèn giữa là lệch hết các màn đã lưu.
        BotCoins // ô số xu trên bảng người chơi của bot
    }

    public enum BotAction { Pass, BidMin, BidUpTo }

    public enum CardRole
    {
        PlayerMustBuy,  // người chơi phải đặt giá, bấm Bỏ cuộc bị chặn; bot bỏ qua
        BotBuys         // người chơi phải bỏ cuộc; bot đặt giá sàn
    }

    [Serializable]
    public class TutorialStep
    {
        [Tooltip("Loi thoai. {me} = ten nguoi choi, {bot} = ten bot")]
        [TextArea(2, 6)] public string text;

        public TutorialTarget highlightTarget = TutorialTarget.None;

        [Tooltip("Chi dung khi Highlight Target = Anchor")]
        public string anchorId;

        public bool showHandPointer;

        public TutorialWaitFor waitFor = TutorialWaitFor.NextButton;

        [Tooltip("BidPlaced: gia toi thieu. DiceRolled / RelicAcquired: so lan (0 = 1)")]
        public int amount;

        [Tooltip("AuctionWon / CardResolved: ma the, vd ART_02. De trong = la nao cung duoc")]
        public string cardId;

        [Tooltip("Chi hien buoc nay sau khi chuyen nay xay ra, tinh tu luc buoc LIEN TRUOC bat dau. Moi lan xay ra chi mo mot buoc.")]
        public TutorialTrigger showAfter = TutorialTrigger.None;

        [Tooltip("Đẩy dòng này vào Bảng tin đúng lúc hiện bước (vd màn 1 khoanh Bảng tin khi chưa có tin nào). Để trống = không đẩy.")]
        public string announcement;

        [Tooltip("Bước chờ không khoanh gì: bong bóng nằm DƯỚI màn hình (trên bảng tung / thanh đấu giá) thay vì sát mép trên — " +
                 "dùng khi chuyện cần xem xảy ra ở nửa trên (vd bot tung xúc xắc, khay bảo vật của bot).")]
        public bool bubbleAtBottom;
    }

    [Serializable]
    public class BotScriptEntry
    {
        public string cardId;
        public BotAction action = BotAction.Pass;
        [Tooltip("BidUpTo: tra toi da bao nhieu xu")]
        public int upTo;
    }

    [Serializable]
    public class CardRoleEntry
    {
        public string cardId;
        public CardRole role;
    }

    [Serializable]
    public class TutorialReward
    {
        public int quyt;
        [Tooltip("ID vat pham mo khoa, vd dice_wood. De trong = khong co")]
        public string unlockItemId;
    }

    /// <summary>Một trong hai ý của bảng mở đầu màn (bàn giao Màn chọn màn mục 10.5 + 11): icon 40×40 + câu ngắn.</summary>
    [Serializable]
    public class LevelIntroPoint
    {
        public Sprite icon;
        [Tooltip("Icon nam trong vien tron vang vien trang (man 10, dong 18 giay)")]
        public bool iconInGoldCircle;
        [Tooltip("Cau ngan, tu khoa boc <color=#FFE36A>…</color>")]
        public string text;
    }

    /// <summary>Một mục trong huy hiệu phần thưởng (mục 10.7 + 12): icon + chữ. "{quyt}" = số Quýt thưởng màn này, lấy từ cấu hình máy chủ.</summary>
    [Serializable]
    public class LevelIntroReward
    {
        public Sprite icon;
        [Tooltip("Vd \"+{quyt} Quýt\", \"Xúc xắc Gỗ Sồi\", \"Mở Cửa hàng\"")]
        public string text;
    }

    /// <summary>Cách xếp ảnh thẻ trong khung kính: Fan = xoè đè nhau; Reveal = mặt lưng Huyền Bí → mũi tên → mặt thẻ (màn 6, 7).</summary>
    public enum LevelIntroCardLayout { Fan, Reveal }

    /// <summary>
    /// Nội dung bảng mở đầu màn (Phần B của HANDOFF_Coinpybara_ManChonMan) — thẻ ở màn chọn màn cũng dùng <see cref="cards"/>
    /// (thẻ nhỏ / vừa: lá đầu; thẻ đang chọn: xoè cả bộ) và mục đầu của <see cref="rewards"/> (huy hiệu thưởng).
    /// </summary>
    [Serializable]
    public class LevelIntroInfo
    {
        [Tooltip("Thẻ mục tiêu (chữ sẫm trên nền trắng)")]
        public string goal;
        public List<LevelIntroPoint> points = new List<LevelIntroPoint>();
        [Tooltip("Mã ảnh trong Resources/CardsRounded (ART_01, OPP_08, BACK_Mystery…), theo thứ tự hiện")]
        public List<string> cards = new List<string>();
        public LevelIntroCardLayout cardLayout = LevelIntroCardLayout.Fan;
        public List<LevelIntroReward> rewards = new List<LevelIntroReward>();

        public const string QuytToken = "{quyt}";

        /// <summary>Thư mục (trong Resources) chứa bản sao nhỏ của ảnh lá bài cho màn chọn màn + bảng mở đầu — builder chép từ CardsRounded.</summary>
        public const string CardResourceDir = "TutorialCards/";

        /// <summary>Ảnh lá bài <paramref name="id"/> (bản sao nhỏ, không mipmap). Thiếu → LogError, trả null.</summary>
        public static Sprite CardSprite(string id)
        {
            var s = Resources.Load<Sprite>(CardResourceDir + id);
            if (s == null)
                Debug.LogError($"[Hướng dẫn] Không có ảnh {CardResourceDir}{id} — chạy Coinpybara ▸ Dựng dữ liệu Hướng dẫn (chép ảnh lá bài).");
            return s;
        }

        /// <summary>Thay "{quyt}" bằng số Quýt thưởng màn <paramref name="levelIndex"/> trong cấu hình máy chủ (tutorialQuyt).</summary>
        public static string Resolve(string text, int levelIndex)
        {
            if (string.IsNullOrEmpty(text) || !text.Contains(QuytToken)) return text;
            if (Coinpybara.Net.GameConfig.Data.tutorialQuyt.TryGetValue(levelIndex, out int quyt))
                return text.Replace(QuytToken, quyt.ToString());
            Debug.LogError($"[Hướng dẫn] Cấu hình máy chủ không có thưởng Quýt cho màn {levelIndex} — huy hiệu hiện \"?\".");
            return text.Replace(QuytToken, "?");
        }
    }

    /// <summary>
    /// Dữ liệu của MỘT màn hướng dẫn. Tạo/cập nhật bằng menu Coinpybara ▸ Dựng dữ liệu Hướng dẫn,
    /// sau đó chỉnh thẳng trong Inspector — không cần sửa code.
    /// </summary>
    [CreateAssetMenu(fileName = "Level_00", menuName = "Coinpybara/Tutorial Level")]
    public class TutorialLevelData : ScriptableObject
    {
        [Header("Thong tin")]
        public int levelIndex = 1;
        public string clusterName;
        public string title;
        public TutorialLevelType levelType = TutorialLevelType.Guided;

        [Header("Bang mo dau man (HANDOFF Man chon man, phan B)")]
        public LevelIntroInfo intro = new LevelIntroInfo();

        [Header("Nguoi choi")]
        [Range(1, 3)] public int botCount = 1;
        [Tooltip("So xu khoi dau — dung chung cho nguoi choi va bot")]
        public int startCoins;
        [Tooltip("Bao vat co san tu dau (so 1-6), ai cung co — de the cuop/huy bao vat co cai ma tac dung")]
        public List<int> startRelics = new List<int>();

        [Header("Bo bai")]
        [Tooltip("Ma the theo DUNG thu tu rut, khong xao. De trong = bo 88 la co xao")]
        public List<string> scriptedDeck = new List<string>();

        [Header("Chi dung cho man Guided")]
        public bool skipBotTurns;
        [Tooltip("Ket qua xuc xac lan luot, het thi quay ve ngau nhien")]
        public List<int> scriptedDice = new List<int>();
        public List<CoinSide> scriptedCoins = new List<CoinSide>();
        public List<BotScriptEntry> botScript = new List<BotScriptEntry>();
        public List<CardRoleEntry> cardRoles = new List<CardRoleEntry>();
        public List<TutorialStep> steps = new List<TutorialStep>();

        [Header("Thang")]
        public TutorialWinCondition winCondition = TutorialWinCondition.AllStepsDone;
        public int winRelicCount = 6;
        [Tooltip("Tat han dong ho dau gia. Man Guided khong tat thi dong ho van hien nhung dung yen")]
        public bool disableBidTimer;

        [Header("Phan thuong (chi phat lan hoan thanh dau tien)")]
        public TutorialReward reward = new TutorialReward();
        [Tooltip("Tinh nang mo khoa khi thang, vd XepHang, CuaHang")]
        public List<string> unlocksOnWin = new List<string>();
        [Tooltip("Thua bao nhieu lan thi du thua van mo khoa cac tinh nang o Unlocks On Win (phan thuong van chi nhan khi thang). 0 = khong bao gio")]
        public int unlockFeaturesAfterLosses;

        public bool IsGuided => levelType == TutorialLevelType.Guided;
        public bool HasScriptedDeck => scriptedDeck != null && scriptedDeck.Count > 0;

        public BotScriptEntry FindBotScript(string cardId)
            => botScript?.Find(e => e != null && e.cardId == cardId);

        public CardRoleEntry FindRole(string cardId)
            => cardRoles?.Find(e => e != null && e.cardId == cardId);
    }
}
