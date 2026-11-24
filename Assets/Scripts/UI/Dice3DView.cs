using UnityEngine;
using Coinpybara.Dice;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Ném xúc xắc: tới lượt ai tung thì cục xúc xắc bay ra từ sau bảng góc của người đó, nảy, lăn 0–2 lần
    /// rồi nằm yên với MẶT KẾT QUẢ NGỬA LÊN TRÊN. Phần ném chung nằm ở TableThrowView.
    ///
    /// Lịch sử:
    ///   • 28/10/2026: vật lý ném mạnh → văng; vẽ sẵn lật 90° → "giả trân"; chốt vật lý thật, bake sẵn.
    ///   • 03/11/2026: xúc xắc bo góc (cả hình lẫn khối vật lý), bỏ đường vẽ sẵn — chỉ phát cú bake.
    ///
    /// Mô hình lấy từ DiceCube dưới Main Camera (ArenaBuilder dựng) làm khuôn. Script đặt trên
    /// [Canvas_TabletopUI] (CanvasBuilder gắn sẵn).
    /// </summary>
    public class Dice3DView : TableThrowView
    {
        [Header("Cuc xuc xac")]
        [Tooltip("Khuon xuc xac — DiceCube con cua Main Camera. Duoc nhan ban ra san, ban goc luon tat.")]
        [SerializeField] private GameObject diceCube;

        [Tooltip("Canh xuc xac tren san, don vi world. San 10x10, capy cao 2.5")]
        [SerializeField] private float diceSize = 1.2f;

        [Header("Tha xuong ban (vat ly)")]
        [Tooltip("Bo so vat ly (dung luc bake). Chot 03/11/2026 bang thong ke chay PhysX that — sua thi chay lai " +
                 "thong ke va bake lai.")]
        // Tên mới mỗi lần đổi bộ số (throwPhysics → diceToss → diceThrow → diceCornerThrow): giá trị đã lưu trong
        // scene luôn thắng mặc định.
        [SerializeField] private DiceThrowPlanner.Settings diceCornerThrow = DiceThrowPlanner.Settings.DiceDefaults();

        protected override GameObject Template => diceCube;
        protected override float VisualScale => diceSize;
        protected override DiceThrowPlanner.Settings Physics => diceCornerThrow;

        protected override void PrepareSettings(DiceThrowPlanner.Settings s)
        {
            s.shape = DiceThrowPlanner.Shape.Cube;
            s.diceSize = diceSize;
        }

        protected override Quaternion ModelRotation(int value, int landedFace) =>
            DiceThrowPlanner.CubeRotationMapping(FaceNormal(value), FaceNormal(landedFace));

        public override string LibraryName => "Dice";
        protected override Core.ThrowSync.Kind Kind => Core.ThrowSync.Kind.Dice;

        private static Vector3 FaceNormal(int v) => DiceThrowPlanner.FaceNormal(v);

        /// <summary>
        /// Đọc số ngay lúc xúc xắc nằm yên — MỌI lần tung (tìm bảo vật, thẻ Cơ hội, Minigame) đều đi qua đây,
        /// user chốt 24/11/2026: "bất cứ lần tung xúc xắc nào xong cũng phải có sound đọc kết quả".
        /// </summary>
        protected override void OnSettled(PlayerController player, int value) => Coinpybara.Audio.MatchAudio.ReadDice(player, value);

        private Renderer modelRenderer;
        private Material defaultMaterial;

        /// <summary>
        /// Ghế 0 (người chơi) tung → xúc xắc đang trang bị ở Kho đồ; ba ghế còn lại → Capy Cam (khuôn dựng sẵn).
        /// Xúc xắc chưa có atlas 3D thì EquippedCosmetics trả null → cũng Capy Cam.
        /// </summary>
        protected override void BeforeThrow(PlayerController player)
        {
            if (modelRenderer == null)
            {
                modelRenderer = model != null ? model.GetComponentInChildren<Renderer>(true) : null;
                if (modelRenderer == null) return;
                defaultMaterial = modelRenderer.sharedMaterial;
            }
            Material skin = (player != null && player.playerId == 0) ? Coinpybara.Shop.EquippedCosmetics.DiceMaterial() : null;
            modelRenderer.sharedMaterial = skin != null ? skin : defaultMaterial;
        }

        // ============================================================
        //  SU KIEN
        // ============================================================

        private void Start()
        {
            if (DiceManager.Instance == null) return;

            // Ném theo sự kiện BẮT ĐẦU, không phải sự kiện kết quả — kết quả chỉ được
            // lộ ra (tượng nảy, ô khay loé) sau khi cục xúc xắc này đã nằm yên.
            DiceManager.Instance.OnDiceRollStarted -= HandleRelicDice;
            DiceManager.Instance.OnDiceRollStarted += HandleRelicDice;

            DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
            DiceManager.Instance.OnUtilityDiceRolled += HandleUtilityDice;
        }

        protected override void OnDestroy()
        {
            base.OnDestroy();
            if (DiceManager.Instance == null) return;
            DiceManager.Instance.OnDiceRollStarted -= HandleRelicDice;
            DiceManager.Instance.OnUtilityDiceRolled -= HandleUtilityDice;
        }

        private void HandleRelicDice(PlayerController player, int value) => Show(player, value);
        private void HandleUtilityDice(PlayerController player, int value, string context) => Show(player, value);

        public void Show(PlayerController player, int value)
        {
            if (value < 1 || value > 6) return;
            Enqueue(player, value);
        }
    }
}
