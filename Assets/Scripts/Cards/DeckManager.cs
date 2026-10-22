using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Cards
{
    public class DeckManager : MonoBehaviour
    {
        public static DeckManager Instance { get; private set; }

        [Header("Deck Configuration")]
        [SerializeField] private List<CardData> customInitialCards;
        [SerializeField] private bool useDefault88Deck = true;

        private List<CardData> drawPile = new List<CardData>();
        private List<CardData> discardPile = new List<CardData>();

        // Bộ bài kịch bản của màn hướng dẫn: rút đúng thứ tự, hết là hết, không xáo lại chồng bỏ.
        private bool isScripted;
        public bool IsScripted => isScripted;

        public int DrawPileCount => drawPile.Count;
        public int DiscardPileCount => discardPile.Count;
        public int TotalCardsCount => drawPile.Count + discardPile.Count;

        public event Action<CardData> OnCardDrawn;
        public event Action<CardData> OnCardDiscarded;
        public event Action OnDeckReshuffled;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void InitializeDeck()
        {
            drawPile.Clear();
            discardPile.Clear();
            isScripted = false;

            if (useDefault88Deck || customInitialCards == null || customInitialCards.Count == 0)
            {
                drawPile.AddRange(CardDatabase.CreateStandard88Deck());
            }
            else
            {
                drawPile.AddRange(customInitialCards);
            }

            Shuffle();
            Debug.Log($"[DeckManager] Deck initialized with {drawPile.Count} cards.");
        }

        /// <summary>
        /// Xếp sẵn bài theo đúng thứ tự cho màn hướng dẫn — lá đầu danh sách được rút trước.
        /// Không xáo, và khi hết thì <see cref="DrawCard(bool)"/> trả null thay vì xáo lại chồng bỏ
        /// (kể cả Chợ đen bốc thêm cũng vậy).
        /// </summary>
        public void InitializeScriptedDeck(List<CardData> cards)
        {
            drawPile.Clear();
            discardPile.Clear();
            drawPile.AddRange(cards);
            isScripted = true;

            // Không bắn OnDeckReshuffled như InitializeDeck: bảng tin sẽ hô "Hết bài — xáo lại",
            // sai hoàn toàn. Chỉ cần chồng bài 3D vẽ lại mặt lưng của lá đầu tiên.
            var pile = FindObjectOfType<DeckPileView>();
            if (pile != null) pile.Refresh();

            Debug.Log($"[DeckManager] Bo bai kich ban {drawPile.Count} la, khong xao: " +
                      string.Join(", ", drawPile.ConvertAll(c => c.cardId)));
        }

        public void Shuffle()
        {
            // Fisher-Yates shuffle
            for (int i = drawPile.Count - 1; i > 0; i--)
            {
                int rnd = UnityEngine.Random.Range(0, i + 1);
                CardData temp = drawPile[i];
                drawPile[i] = drawPile[rnd];
                drawPile[rnd] = temp;
            }
            OnDeckReshuffled?.Invoke();
        }

        /// <summary>
        /// Lá nằm trên cùng chồng rút — CHƯA rút, chỉ nhìn. Dùng để chồng bài 3D biết phải
        /// khoe mặt lưng nào: thẻ thường và Thẻ Huyền Bí có hai mặt lưng khác nhau.
        /// </summary>
        public CardData PeekNext() => (drawPile.Count > 0) ? drawPile[0] : null;

        public CardData DrawCard() => DrawCard(true);

        /// <summary>
        /// announce = false: rút thẻ mà KHÔNG bắn OnCardDrawn.
        ///
        /// Chợ đen cần đúng cái này. Lá bài chính giữa sân được gắn vào CardRoot theo sự kiện
        /// OnCardDrawn; bốc thêm một lá nữa mà vẫn bắn sự kiện thì thẻ Chợ đen bị giật đi để
        /// nhường chỗ — người chơi chỉ thấy "đang giải thẻ này thì tự nhiên hiện thẻ khác".
        /// Thẻ phụ được trình bày riêng trong bảng chào mua, không đụng vào lá bài giữa sân.
        /// </summary>
        public CardData DrawCard(bool announce)
        {
            if (drawPile.Count == 0)
            {
                if (isScripted)
                {
                    Debug.Log("[DeckManager] Chong bai kich ban da het — khong xao lai chong bo.");
                    return null;
                }

                if (discardPile.Count == 0)
                {
                    Debug.LogWarning("[DeckManager] Both draw pile and discard pile are empty!");
                    return null;
                }

                // Reshuffle discard pile into draw pile
                drawPile.AddRange(discardPile);
                discardPile.Clear();
                Shuffle();
                Debug.Log("[DeckManager] Discard pile reshuffled into draw pile.");
            }

            CardData drawn = drawPile[0];
            drawPile.RemoveAt(0);
            if (announce) OnCardDrawn?.Invoke(drawn);
            return drawn;
        }

        public void Discard(CardData card) => Discard(card, true);

        /// <summary>
        /// announce = false: trả thẻ về chồng bỏ mà không bắn OnCardDiscarded — đi kèm với
        /// <see cref="DrawCard(bool)"/> im lặng, vì sự kiện bỏ thẻ sẽ tắt luôn phần phóng to
        /// của chính lá bài đang giải dở.
        /// </summary>
        public void Discard(CardData card, bool announce)
        {
            if (card != null)
            {
                discardPile.Add(card);
                if (announce) OnCardDiscarded?.Invoke(card);
            }
        }
    }
}
