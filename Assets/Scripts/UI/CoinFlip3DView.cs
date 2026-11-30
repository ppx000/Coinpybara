using UnityEngine;
using Coinpybara.Enums;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Tung đồng xu xuống bàn — anh em của Dice3DView (phần ném chung nằm ở TableThrowView). Tới lượt ai
    /// tung thì đồng xu bay ra từ sau bảng góc của người đó, lật nhanh nhiều vòng trên không, rơi xuống nảy,
    /// lắc lư rồi nằm phẳng với đúng mặt SẤP / NGỬA ngửa lên. Chỉ phát cú bake (DiceThrowPlanner.Settings.CoinDefaults).
    ///
    /// Khuôn là FlipCoin dưới Main Camera (menu Coinpybara ▸ Dựng hiệu ứng ván đấu): đường kính 1, dày 0.12,
    /// mặt SẤP (quả quýt) ở −Z, NGỬA (capy) ở +Z. Script đặt trên [GameFX].
    /// </summary>
    public class CoinFlip3DView : TableThrowView
    {
        [Header("Dong xu")]
        [Tooltip("Khuon dong xu — FlipCoin con cua Main Camera. Duoc nhan ban ra san, ban goc luon tat.")]
        [SerializeField] private GameObject coin;

        [Tooltip("Phong khuon (duong kinh 1) bao nhieu lan khi nam tren ban")]
        [SerializeField] private float coinScale = 1.4f;

        [Header("Tung len ban (vat ly)")]
        [Tooltip("Bo so vat ly (dung luc bake). Chot 03/11/2026 bang thong ke chay PhysX that — sua thi chay lai " +
                 "thong ke va bake lai.")]
        // Tên mới mỗi lần đổi bộ số (coinPhysics → coinThrow → coinCornerThrow): giá trị cũ trong scene sẽ thắng mặc định.
        [SerializeField] private DiceThrowPlanner.Settings coinCornerThrow = DiceThrowPlanner.Settings.CoinDefaults();

        // Kích thước khuôn FlipCoin (GameFxBuilder.CoinDiameter / CoinThickness).
        private const float TemplateDiameter = 1f;
        private const float TemplateThickness = 0.12f;

        private float Diameter => TemplateDiameter * coinScale;
        private float Thickness => TemplateThickness * coinScale;

        protected override GameObject Template => coin;
        protected override float VisualScale => coinScale;
        protected override DiceThrowPlanner.Settings Physics => coinCornerThrow;

        protected override void PrepareSettings(DiceThrowPlanner.Settings s)
        {
            s.shape = DiceThrowPlanner.Shape.Coin;
            s.diceSize = Diameter;
            s.coinThickness = Thickness;
        }

        /// <summary>Mặt đã ngửa đúng thì giữ nguyên; sai thì lật ruột 180° quanh trục ngang — hai mặt đổi chỗ.</summary>
        protected override Quaternion ModelRotation(int value, int landedFace) =>
            (value == landedFace) ? Quaternion.identity : Quaternion.Euler(180f, 0f, 0f);

        public override string LibraryName => "Coin";
        protected override Core.ThrowSync.Kind Kind => Core.ThrowSync.Kind.Coin;

        /// <summary>SẤP = mặt 1 (−Z), NGỬA = mặt 2 (+Z).</summary>
        private static int FaceOf(CoinSide side) => (side == CoinSide.Heads) ? 1 : 2;

        /// <summary>Tiếng xu bật lên (coin_flip) đúng khung đồng xu rời tay.</summary>
        protected override void BeforeThrow(PlayerController player) => Coinpybara.Audio.MatchAudio.Thrown(player, true);

        // ============================================================
        //  SU KIEN
        // ============================================================

        private void Start()
        {
            Coinpybara.Core.MatchFeed.OnEvent -= HandleEvent;
            Coinpybara.Core.MatchFeed.OnEvent += HandleEvent;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            Coinpybara.Core.MatchFeed.OnEvent -= HandleEvent;
        }

        // Đồng xu BẮT ĐẦU bay — kết quả đã định, chỉ lộ ra khi nằm yên (GameManager phát CoinRevealed).
        private void HandleEvent(Coinpybara.Rules.MatchEvent e)
        {
            if (e is Coinpybara.Rules.CoinFlipped c) Enqueue(Coinpybara.Core.MatchFeed.Player(c.player), FaceOf(c.side));
        }
    }
}
