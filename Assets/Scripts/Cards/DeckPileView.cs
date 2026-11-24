using UnityEngine;
using Coinpybara.Enums;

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

        [Tooltip("Het bai thi an tam mat tren di")]
        [SerializeField] private bool hideWhenEmpty = true;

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
            if (DeckManager.Instance == null) return;

            DeckManager.Instance.OnCardDrawn -= HandleCardChanged;
            DeckManager.Instance.OnCardDrawn += HandleCardChanged;

            DeckManager.Instance.OnCardDiscarded -= HandleCardChanged;
            DeckManager.Instance.OnCardDiscarded += HandleCardChanged;

            DeckManager.Instance.OnDeckReshuffled -= Refresh;
            DeckManager.Instance.OnDeckReshuffled += Refresh;
        }

        private void Unsubscribe()
        {
            if (DeckManager.Instance == null) return;

            DeckManager.Instance.OnCardDrawn -= HandleCardChanged;
            DeckManager.Instance.OnCardDiscarded -= HandleCardChanged;
            DeckManager.Instance.OnDeckReshuffled -= Refresh;
        }

        // OnCardDrawn bắn SAU khi lá đã rời chồng, nên PeekNext lúc này đã là lá kế tiếp thật.
        private void HandleCardChanged(CardData _) => Refresh();

        public void Refresh()
        {
            if (topFace == null) return;

            var next = (DeckManager.Instance != null) ? DeckManager.Instance.PeekNext() : null;

            if (hideWhenEmpty) topFace.enabled = (next != null);
            if (next == null) return;

            bool mystery = !alwaysShowNormalBack && next.cardType == CardType.Mystery;
            var tex = mystery ? backMystery : backNormal;
            if (tex == null) return;

            // _BaseMap cho URP, _MainTex cho Built-in — đặt cả hai cho chắc.
            if (runtimeMat == null) runtimeMat = topFace.material;
            if (runtimeMat.HasProperty("_BaseMap")) runtimeMat.SetTexture("_BaseMap", tex);
            if (runtimeMat.HasProperty("_MainTex")) runtimeMat.SetTexture("_MainTex", tex);
        }
    }
}
