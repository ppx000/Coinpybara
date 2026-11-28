using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Rules;

namespace Coinpybara.Cards
{
    /// <summary>
    /// Mặt trên của chồng bài rút — khoe mặt lưng của lá kế tiếp, đúng như một chồng bài úp
    /// thật nằm trên bàn.
    ///
    /// Thẻ thường và Thẻ Huyền Bí có hai mặt lưng khác nhau, nên nhìn chồng bài là đoán được
    /// lá sắp rút có phải Huyền Bí không. Đó là hành vi của bài thật, và cũng là một rò rỉ
    /// thông tin thật: người chơi biết trước một lượt để mà tính tiền. Muốn bịt thì đặt
    /// <see cref="alwaysShowNormalBack"/> = true, chồng bài sẽ luôn hiện mặt lưng thường.
    ///
    /// Script đặt trên chính tấm mặt trên (DrawDeckTopFace).
    /// </summary>
    public class DeckPileView : MonoBehaviour
    {
        [Header("Mat lung")]
        [Tooltip("Renderer cua tam mat tren. De trong = lay Renderer tren chinh object nay.")]
        [SerializeField] private Renderer topFace;

        [SerializeField] private Texture backNormal;
        [SerializeField] private Texture backMystery;

        [Tooltip("BAT = luon hien mat lung thuong, khong lo la ke tiep co phai Huyen Bi khong")]
        [SerializeField] private bool alwaysShowNormalBack = false;

        private Material runtimeMat;

        private void Awake()
        {
            if (topFace == null) topFace = GetComponent<Renderer>();

            // Bộ lưng người chơi đang trang bị (màn Kho đồ) — cả bàn dùng chung, chỉ trên máy người chơi.
            if (Coinpybara.Shop.EquippedCosmetics.TryCardBacks(out var normal, out var mystery))
            {
                backNormal = normal.texture;
                backMystery = mystery.texture;
            }

            // .material tạo bản sao riêng lúc chạy — không đụng vào file material trong Assets.
            if (topFace != null) runtimeMat = topFace.material;
        }

        private void Start()
        {
            Subscribe();
            Refresh();
        }

        private void OnDestroy() => Unsubscribe();

        private void Subscribe()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
        }

        private void Unsubscribe() => MatchFeed.OnEvent -= HandleEvent;

        // Mỗi sự kiện mang sẵn mặt lưng lá trên cùng SAU khi lá đã rời / vào chồng. Lá Chợ đen bốc thêm (rút im lặng)
        // và trả về im lặng thì không vẽ lại — y như trước.
        private void HandleEvent(MatchEvent e)
        {
            switch (e)
            {
                case CardDrawn _:
                case DeckShuffled _:
                case DeckScripted _:
                    Refresh();
                    break;
                case CardDiscarded d:
                    if (!d.silent) Refresh();
                    break;
            }
        }

        public void Refresh()
        {
            if (topFace == null) return;

            var next = (GameManager.Instance != null) ? GameManager.Instance.DeckTopBack : DeckTop.Empty;

            // Hết bài thì giữ nguyên mặt lưng đang hiện (user chốt 25/11/2026). Trước đây tấm mặt trên bị ẩn,
            // chỉ còn thân chồng bài xám trơn — Hướng dẫn màn 1 (bộ bài 1 lá) rút xong là thấy ngay.
            // Ván thường: lượt sau chồng bỏ được xáo lại nên vẫn còn bài thật.
            if (next == DeckTop.Empty) return;

            bool mystery = !alwaysShowNormalBack && next == DeckTop.Mystery;
            var tex = mystery ? backMystery : backNormal;
            if (tex == null) return;

            // _BaseMap cho URP, _MainTex cho Built-in — đặt cả hai cho chắc.
            if (runtimeMat == null) runtimeMat = topFace.material;
            if (runtimeMat.HasProperty("_BaseMap")) runtimeMat.SetTexture("_BaseMap", tex);
            if (runtimeMat.HasProperty("_MainTex")) runtimeMat.SetTexture("_MainTex", tex);
        }
    }
}
