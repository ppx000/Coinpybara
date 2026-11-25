using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Enums;
using Coinpybara.Auction;
using Coinpybara.Player;

namespace Coinpybara.Cards
{
    /// <summary>
    /// Điều khiển lá bài 3D trên bàn cờ:
    /// - Bay từ chồng bài (Draw Deck) ra giữa bàn cờ
    /// - Hiệu ứng lật thẻ 3D 180 độ mượt mà
    /// - Hỗ trợ Thẻ Huyền Bí (giữ úp bài trong lúc đấu giá, lật ngửa mở thưởng khi có người thắng)
    /// - Hiển thị chữ TextMeshPro sắc nét trên World Space Canvas
    /// </summary>
    public class Card3DView : MonoBehaviour
    {
        public static Card3DView Instance { get; private set; }

        [Header("Transform Positions")]
        [Tooltip("Vị trí chồng bài rút 3D (DrawDeckPile)")]
        public Transform deckPosition;

        [Tooltip("Vị trí nổi bật ở trung tâm bàn khi lật bài")]
        public Transform centerPosition;

        [Header("Card 3D Visual Object")]
        [Tooltip("GameObject gốc của lá bài 3D cần bay và xoay lật")]
        public GameObject cardRoot;

        [Header("Card Faces (Mặt Trước & Mặt Sau)")]
        public GameObject frontFace;
        public GameObject backFace;

        [Header("Mặt thẻ bằng ảnh (bộ ảnh 1620×2700)")]
        [Tooltip("Image phu kin FrontFace - se nhan sprite tu CardData.cardFace")]
        public Image cardFaceImage;

        [Tooltip("Image phu kin BackFace - se nhan BACK_Normal hoac BACK_Mystery")]
        public Image cardBackImage;

        [Tooltip("Assets/Sprites/Cards/BACK_Normal.png")]
        public Sprite backNormalSprite;

        [Tooltip("Assets/Sprites/Cards/BACK_Mystery.png - mat sau rieng cua The Huyen Bi")]
        public Sprite backMysterySprite;

        [Header("Card Content UI (dự phòng khi thẻ chưa có ảnh)")]
        [Tooltip("Cac o duoi day chi dung khi CardData.cardFace de trong. Co anh roi thi chung tu dong bi xoa trang.")]
        public Image headerBackground;
        public TextMeshProUGUI cardTypeText;
        public TextMeshProUGUI cardNameText;
        public TextMeshProUGUI cardDescText;
        public TextMeshProUGUI cardPriceText;

        [Header("Animation Settings")]
        public float flyDuration = 0.5f;
        public float flipDuration = 0.4f;
        [Tooltip("Nhấc thẻ lên cao từng này lúc đang dựng đứng 90 độ để mép dưới không chìm xuống mặt bàn. " +
                 "Lật ngang (flipSideways) thì cần ≥ nửa bề ngang lá: 1,92 / 2 = 0,96, cộng khe hở ~0,09. " +
                 "Lật dọc thì phải ≥ nửa bề dài: 3,2 / 2 = 1,6.")]
        public float flipLiftHeight = 1.05f;
        [Tooltip("Goc nghieng cua the khi nam ngua giua ban. (0,0,0) = nam phang han tren mat ban.")]
        public Vector3 normalCenterRotation = Vector3.zero;

        [Header("Thẻ Minigame xoay ngang")]
        [Tooltip("Thẻ Minigame được vẽ nằm ngang. Lật ngửa xong, thẻ xoay thêm ngần này độ quanh trục dọc để chữ đọc xuôi. Chữ ra ngược thì đổi thành -90.")]
        public float minigameYawDegrees = 90f;

        [Tooltip("Thoi gian cu xoay ngang, tinh bang giay")]
        public float minigameYawDuration = 0.25f;

        [Header("The bay ve tay nguoi mua")]
        [Tooltip("Bay bao lau ve phia nguoi mua. Xa hon nhieu so voi kieu bay vut len nen can lau hon.")]
        public float discardFlyDuration = 0.65f;

        [Tooltip("Do cao vong cung khi bay ve nguoi mua")]
        public float discardArcHeight = 1.4f;

        [Tooltip("Dung lai cao hon mo hinh nhan vat bao nhieu")]
        public float discardArriveHeight = 1.0f;

        [Tooltip("Xoay bao nhieu do quanh truc dung tren duong bay — cho co dong")]
        public float discardSpinDegrees = 360f;

        [Tooltip("Khong xac dinh duoc nguoi mua (khong ai dau gia, minigame...) thi the bay vut len va tan di")]
        public float discardFadeDuration = 0.35f;

        [Header("Hieu ung ro chuot (hover)")]
        [Tooltip("The nhac len bao nhieu don vi khi ro chuot vao - bao hieu 'bam duoc'")]
        public float hoverLift = 0.07f;
        [Tooltip("The phong to bao nhieu lan khi ro chuot vao")]
        public float hoverScale = 1.05f;
        public float hoverSpeed = 8f;

        private CardData currentCard;
        private bool isFaceUp = false;
        private Coroutine activeAnimRoutine;

        // Ai vừa mua lá bài này — để lúc bỏ thẻ nó bay về đúng phía người đó thay vì
        // bay vút lên trời. Reset mỗi khi rút lá mới, và khi không ai mua.
        private int buyerId = -1;
        private bool holdingFlyGate;

        private bool isAnimating;
        private bool isHovered;
        private float hoverT;
        private Vector3 restPosition;
        private bool hasRestPosition;

        /// <summary>Thẻ đang nằm yên giữa bàn (không bay, không lật) -> cho phép rê chuột / bấm.</summary>
        public bool IsInteractable => cardRoot != null && cardRoot.activeSelf && !isAnimating;

        /// <summary>Thẻ đang ngửa mặt hay còn úp (Thẻ Huyền Bí chưa đấu giá xong).</summary>
        public bool IsFaceUp => isFaceUp;

        /// <summary>Lá bài đang nằm giữa bàn, hoặc null nếu chưa có thẻ nào.</summary>
        public CardData CurrentCard => currentCard;

        /// <summary>Transform của lá bài 3D — dùng để bắt click phóng to (CardZoomView).</summary>
        public Transform CardRootTransform => (cardRoot != null) ? cardRoot.transform : null;

        [Header("Hướng lật thẻ")]
        [Tooltip("BẬT = lật NGANG: mép trái hất lên, vòng qua phải (xoay quanh trục Z — cạnh dài của thẻ).\n" +
                 "TẮT = lật DỌC: mép xa hất lên, vòng về phía người chơi (xoay quanh trục X).\n" +
                 "Xoay quanh trục Y thì chỉ quay thẻ tại chỗ, không lật được mặt nào lên.")]
        public bool flipSideways = true;

        // Thẻ nằm phẳng nên chỉ có hai trục lật thật: X (dọc) và Z (ngang).
        private Quaternion FaceDownRotation => flipSideways
            ? Quaternion.Euler(normalCenterRotation.x, normalCenterRotation.y, normalCenterRotation.z + 180f)
            : Quaternion.Euler(180f, normalCenterRotation.y, normalCenterRotation.z);

        private Quaternion HalfFlipRotation => flipSideways
            ? Quaternion.Euler(normalCenterRotation.x, normalCenterRotation.y, normalCenterRotation.z + 90f)
            : Quaternion.Euler(90f, normalCenterRotation.y, normalCenterRotation.z);

        private Quaternion FaceUpRotation => Quaternion.Euler(normalCenterRotation);

        /// <summary>
        /// Thẻ Minigame nằm ngang nên sau khi lật ngửa phải xoay thêm quanh trục dọc.
        /// Quaternion.Euler áp dụng Y sau cùng, tức là xoay quanh trục thẳng đứng của thế giới —
        /// đúng kiểu xoay lá bài tại chỗ trên mặt bàn, không làm nó nghiêng đi.
        /// </summary>
        private bool NeedsYaw => currentCard != null && currentCard.cardType == CardType.Minigame
                                 && !Mathf.Approximately(minigameYawDegrees, 0f);

        private Quaternion FaceUpRotationYawed => Quaternion.Euler(
            normalCenterRotation.x,
            normalCenterRotation.y + (NeedsYaw ? minigameYawDegrees : 0f),
            normalCenterRotation.z);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else Destroy(gameObject);

            // Bộ lưng người chơi đang trang bị (màn Kho đồ) — cả bàn dùng chung, chỉ trên máy người chơi.
            if (Coinpybara.Shop.EquippedCosmetics.TryCardBacks(out var normal, out var mystery))
            {
                backNormalSprite = normal;
                backMysterySprite = mystery;
            }

            if (cardRoot != null)
            {
                cardRoot.SetActive(false);
            }
        }

        private void Start()
        {
            SubscribeEvents();
        }

        /// <summary>CardZoomView gọi mỗi frame để báo con trỏ đang ở trên thẻ hay không.</summary>
        public void SetHovered(bool hovered)
        {
            isHovered = hovered;
        }

        private void LateUpdate()
        {
            if (cardRoot == null || !cardRoot.activeSelf) return;

            // Dang bay ra hoac dang lat -> khong cho hover chen vao animation
            if (isAnimating)
            {
                hoverT = 0f;
                hasRestPosition = false;
                return;
            }

            if (!hasRestPosition)
            {
                restPosition = cardRoot.transform.position;
                hasRestPosition = true;
            }

            float target = isHovered ? 1f : 0f;
            hoverT = Mathf.MoveTowards(hoverT, target, Time.deltaTime * hoverSpeed);

            cardRoot.transform.position = restPosition + Vector3.up * (hoverLift * hoverT);
            cardRoot.transform.localScale = Vector3.one * Mathf.Lerp(1f, hoverScale, hoverT);
        }

        private void OnDestroy()
        {
            UnsubscribeEvents();
        }

        private void SubscribeEvents()
        {
            if (DeckManager.Instance != null)
            {
                DeckManager.Instance.OnCardDrawn -= HandleCardDrawn;
                DeckManager.Instance.OnCardDrawn += HandleCardDrawn;

                DeckManager.Instance.OnCardDiscarded -= HandleCardDiscarded;
                DeckManager.Instance.OnCardDiscarded += HandleCardDiscarded;
            }

            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                AuctionManager.Instance.OnAuctionEnded += HandleAuctionEnded;

                AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
                AuctionManager.Instance.OnAuctionCancelled += HandleAuctionCancelled;
            }
        }

        private void UnsubscribeEvents()
        {
            if (DeckManager.Instance != null)
            {
                DeckManager.Instance.OnCardDrawn -= HandleCardDrawn;
                DeckManager.Instance.OnCardDiscarded -= HandleCardDiscarded;
            }

            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
            }
        }

        private void HandleCardDrawn(CardData card)
        {
            if (card == null) return;
            currentCard = card;
            buyerId = -1;   // lá mới, chưa ai mua

            PopulateCardData(card);

            StopActiveAnim();
            activeAnimRoutine = StartCoroutine(DrawAndAnimateRoutine(card.cardType == CardType.Mystery));
        }

        private void HandleAuctionEnded(PlayerController winner, CardData card, int finalPrice)
        {
            buyerId = (winner != null) ? winner.playerId : -1;

            if (card != null && card.cardType == CardType.Mystery && !isFaceUp)
            {
                // Thẻ Huyền Bí: Lật bài 3D ngoạn mục mở ra hiệu ứng cho người thắng!
                StopActiveAnim();
                activeAnimRoutine = StartCoroutine(RevealMysteryRoutine());
            }
        }

        // Không ai đấu giá -> thẻ bị bỏ chứ không thuộc về ai, nên không bay về phía nào cả.
        private void HandleAuctionCancelled(CardData card) => buyerId = -1;

        private void HandleCardDiscarded(CardData card) => FlyAway();

        /// <summary>
        /// Cho lá bài rời sân ngay, không đợi tới lúc thẻ bị bỏ khỏi bộ bài.
        ///
        /// Dùng khi vừa có người mua: thẻ phải bay về tay họ XONG rồi hiệu ứng mới được nổ.
        /// Bay sau thì xúc xắc lăn trong lúc lá bài vẫn nằm chình ình giữa sân, chẳng ai hiểu
        /// thẻ đó rốt cuộc về tay ai.
        /// </summary>
        public void FlyAway()
        {
            if (cardRoot == null || !cardRoot.activeSelf) return;
            StopActiveAnim();
            activeAnimRoutine = StartCoroutine(GatedDiscardRoutine());
        }

        private IEnumerator GatedDiscardRoutine()
        {
            // Giữ chốt để GameManager đợi bay xong rồi mới giải hiệu ứng.
            holdingFlyGate = true;
            Coinpybara.Core.PresentationGate.Acquire();
            try { yield return DiscardRoutine(); }
            finally { ReleaseFlyGate(); activeAnimRoutine = null; }
        }

        /// <summary>
        /// Dừng hoạt ảnh đang chạy, nhả chốt nếu đang cầm.
        ///
        /// StopCoroutine không bảo đảm chạy khối finally, nên cắt ngang cú bay mà không nhả tay
        /// là chốt kẹt vĩnh viễn — mọi lượt sau đều phải chờ hết maxPresentationWait rồi mới đi
        /// tiếp. Tự nhả ở đây thì không phụ thuộc vào chuyện đó nữa.
        /// </summary>
        private void StopActiveAnim()
        {
            if (activeAnimRoutine != null) StopCoroutine(activeAnimRoutine);
            activeAnimRoutine = null;
            ReleaseFlyGate();
        }

        private void ReleaseFlyGate()
        {
            if (!holdingFlyGate) return;
            holdingFlyGate = false;
            Coinpybara.Core.PresentationGate.Release();
        }

        private void PopulateCardData(CardData card)
        {
            PopulateBackFace(card);

            // Có ảnh mặt thẻ -> dùng ảnh, xoá trắng lớp chữ để không hiện đè lên.
            bool useSprite = (cardFaceImage != null) && (card.cardFace != null);

            if (cardFaceImage != null)
            {
                cardFaceImage.enabled = useSprite;
                if (useSprite) cardFaceImage.sprite = card.cardFace;
            }

            if (useSprite)
            {
                ClearTextLayer();
                return;
            }

            // Dự phòng: thẻ chưa có ảnh (ví dụ MINI_07) thì vẫn vẽ bằng chữ như cũ,
            // chứ không để lá bài trống trơn.
            if (cardNameText != null) cardNameText.text = card.cardName;
            if (cardTypeText != null) cardTypeText.text = GetCardTypeTitle(card.cardType);
            if (cardDescText != null) cardDescText.text = card.description;
            if (cardPriceText != null)
            {
                cardPriceText.text = (card.cardType == CardType.Minigame) ? "KÍCH HOẠT NGAY" : $"Giá sàn: {card.basePrice} xu";
            }

            if (headerBackground != null)
            {
                headerBackground.enabled = true;
                headerBackground.color = card.themeColor;
            }
        }

        private void ClearTextLayer()
        {
            if (cardNameText != null) cardNameText.text = string.Empty;
            if (cardTypeText != null) cardTypeText.text = string.Empty;
            if (cardDescText != null) cardDescText.text = string.Empty;
            if (cardPriceText != null) cardPriceText.text = string.Empty;
            if (headerBackground != null) headerBackground.enabled = false;
        }

        private void PopulateBackFace(CardData card)
        {
            if (cardBackImage == null) return;

            var back = (card.cardType == CardType.Mystery && backMysterySprite != null)
                ? backMysterySprite
                : backNormalSprite;

            cardBackImage.enabled = (back != null);
            if (back != null) cardBackImage.sprite = back;
        }

        private IEnumerator DrawAndAnimateRoutine(bool isMysteryCard)
        {
            if (cardRoot == null) yield break;

            cardRoot.SetActive(true);

            isAnimating = true;
            hasRestPosition = false;

            // Bắt đầu từ vị trí chồng bài (Úp mặt: Rotation Y = 180 hoặc Z = 180)
            Vector3 startPos = (deckPosition != null) ? deckPosition.position + Vector3.up * 0.2f : new Vector3(-2.5f, 0.4f, 0.5f);
            Vector3 targetPos = (centerPosition != null) ? centerPosition.position : new Vector3(0f, 1.2f, 0f);

            // Ban đầu thẻ bài úp mặt
            SetFaceState(faceUp: false);
            isFaceUp = false;

            cardRoot.transform.position = startPos;
            cardRoot.transform.localScale = Vector3.one * 0.6f;
            cardRoot.transform.rotation = FaceDownRotation; // Úp mặt (lật quanh trục X)

            // 1. Bay từ Chồng bài ra giữa bàn
            float elapsed = 0f;
            while (elapsed < flyDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / flyDuration);

                // Bay theo đường cong Parabol nhô lên cao
                Vector3 currentPos = Vector3.Lerp(startPos, targetPos, t);
                currentPos.y += Mathf.Sin(t * Mathf.PI) * 0.8f;

                cardRoot.transform.position = currentPos;
                cardRoot.transform.localScale = Vector3.Lerp(Vector3.one * 0.6f, Vector3.one, t);
                yield return null;
            }

            cardRoot.transform.position = targetPos;
            cardRoot.transform.localScale = Vector3.one;

            // 2. Nếu không phải Thẻ Huyền Bí -> Lật bài 180 độ sang mặt ngửa
            if (!isMysteryCard)
            {
                yield return StartCoroutine(FlipToFrontRoutine());
            }
            else
            {
                // Thẻ Huyền Bí: giữ nguyên mặt úp cho tới khi đấu giá xong
                cardRoot.transform.rotation = FaceDownRotation;
            }

            isAnimating = false;
        }

        private IEnumerator FlipToFrontRoutine()
        {
            float halfDur = Mathf.Max(0.01f, flipDuration * 0.5f);
            float elapsed = 0f;
            Vector3 basePos = cardRoot.transform.position;
            Quaternion startRot = cardRoot.transform.rotation;
            // 180 (úp) -> 90 (dựng nghiêng, gần như mất hút) -> 0 (ngửa)
            Quaternion halfRot = HalfFlipRotation;
            Quaternion endRot = FaceUpRotation;

            // Xoay 0 -> 90 độ (Mặt sau mờ dần), nhấc lên theo vòng cung để nửa lá không chìm xuống bàn
            while (elapsed < halfDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / halfDur));
                float arc = Mathf.Sin(t * 0.5f * Mathf.PI) * flipLiftHeight;
                cardRoot.transform.position = basePos + Vector3.up * arc;
                cardRoot.transform.rotation = Quaternion.Slerp(startRot, halfRot, t);
                yield return null;
            }

            // Đổi hiển thị sang mặt trước ở góc 90 độ
            SetFaceState(faceUp: true);
            isFaceUp = true;

            // Xoay 90 -> 180 (về 0) độ (Mặt trước hiện ra) và hạ về mặt bàn
            elapsed = 0f;
            while (elapsed < halfDur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / halfDur));
                float arc = Mathf.Sin((0.5f + t * 0.5f) * Mathf.PI) * flipLiftHeight;
                cardRoot.transform.position = basePos + Vector3.up * arc;
                cardRoot.transform.rotation = Quaternion.Slerp(halfRot, endRot, t);
                yield return null;
            }

            cardRoot.transform.position = basePos;
            cardRoot.transform.rotation = endRot;

            // Lật xong mới xoay ngang — để người chơi thấy rõ "thẻ Minigame quay ngang ra",
            // thay vì gộp vào cú lật thành một vòng lộn khó đọc.
            if (NeedsYaw) yield return StartCoroutine(YawToLandscapeRoutine());
        }

        private IEnumerator YawToLandscapeRoutine()
        {
            Quaternion startRot = cardRoot.transform.rotation;
            Quaternion endRot = FaceUpRotationYawed;

            if (minigameYawDuration <= 0f)
            {
                cardRoot.transform.rotation = endRot;
                yield break;
            }

            float elapsed = 0f;
            while (elapsed < minigameYawDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.SmoothStep(0f, 1f, elapsed / minigameYawDuration);
                cardRoot.transform.rotation = Quaternion.Slerp(startRot, endRot, t);
                yield return null;
            }

            cardRoot.transform.rotation = endRot;
        }

        private IEnumerator RevealMysteryRoutine()
        {
            // Giữ chốt: đây là khoảnh khắc lộ mặt của đấu giá mù, không được để hiệu ứng
            // nổ ra hay thẻ bị bỏ đi trước khi người chơi kịp nhìn thấy mình mua phải gì.
            Coinpybara.Core.PresentationGate.Acquire();
            try { yield return RevealMysteryBody(); }
            finally { Coinpybara.Core.PresentationGate.Release(); }
        }

        private IEnumerator RevealMysteryBody()
        {
            isAnimating = true;
            hasRestPosition = false;
            // Hiệu ứng nhấc bổng lên và lật bài mở thưởng
            Vector3 centerPos = (centerPosition != null) ? centerPosition.position : new Vector3(0f, 1.2f, 0f);
            Vector3 peakPos = centerPos + Vector3.up * 0.6f;

            float elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                cardRoot.transform.position = Vector3.Lerp(centerPos, peakPos, elapsed / 0.2f);
                yield return null;
            }

            yield return StartCoroutine(FlipToFrontRoutine());

            elapsed = 0f;
            while (elapsed < 0.2f)
            {
                elapsed += Time.deltaTime;
                cardRoot.transform.position = Vector3.Lerp(peakPos, centerPos, elapsed / 0.2f);
                yield return null;
            }
            cardRoot.transform.position = centerPos;
            isAnimating = false;
        }

        /// <summary>
        /// Lá bài rời sân. Có người mua thì bay rút về phía người đó — cú bay này chính là
        /// câu trả lời cho "thẻ về tay ai", đắt hơn nhiều so với việc bay vút lên trời rồi tan.
        /// Không ai mua (đấu giá huỷ, minigame) thì mới dùng kiểu bay lên cũ.
        /// </summary>
        private IEnumerator DiscardRoutine()
        {
            if (cardRoot == null || !cardRoot.activeSelf) yield break;

            isAnimating = true;

            Vector3 curPos = cardRoot.transform.position;
            Vector3 curScale = cardRoot.transform.localScale;
            Quaternion curRot = cardRoot.transform.rotation;

            Transform home = ResolveBuyerAnchor();
            bool toBuyer = (home != null);

            Vector3 targetPos = toBuyer
                ? home.position + Vector3.up * discardArriveHeight
                : curPos + Vector3.up * 1.5f + Vector3.forward * 2f;

            float dur = toBuyer ? discardFlyDuration : discardFadeDuration;
            float arc = toBuyer ? discardArcHeight : 0f;
            float spin = toBuyer ? discardSpinDegrees : 0f;

            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / dur);
                float ease = Mathf.SmoothStep(0f, 1f, t);

                Vector3 pos = Vector3.Lerp(curPos, targetPos, ease);
                pos.y += Mathf.Sin(ease * Mathf.PI) * arc;
                cardRoot.transform.position = pos;

                // Nhỏ dần nhưng giữ lại một chút tới cuối, để mắt bám được đường bay
                // thay vì mất dấu thẻ ngay giữa đường.
                cardRoot.transform.localScale = Vector3.Lerp(curScale, Vector3.zero, ease * ease);

                if (spin != 0f)
                {
                    cardRoot.transform.rotation = curRot * Quaternion.Euler(0f, spin * ease, 0f);
                }

                yield return null;
            }

            cardRoot.SetActive(false);
            cardRoot.transform.localScale = Vector3.one;
            cardRoot.transform.rotation = curRot;
            isAnimating = false;
            hasRestPosition = false;
            isHovered = false;
            hoverT = 0f;
            buyerId = -1;
        }

        private Transform ResolveBuyerAnchor()
        {
            if (buyerId < 0) return null;
            var station = Player3DStation.Find(buyerId);
            return (station != null) ? station.HomeAnchor : null;
        }

        private void SetFaceState(bool faceUp)
        {
            if (frontFace != null) frontFace.SetActive(faceUp);
            if (backFace != null) backFace.SetActive(!faceUp);
        }

        private string GetCardTypeTitle(CardType type)
        {
            switch (type)
            {
                case CardType.Artifact: return "THẺ BẢO VẬT";
                case CardType.Opportunity: return "THẺ CƠ HỘI";
                case CardType.Mystery: return "THẺ HUYỀN BÍ";
                case CardType.Minigame: return "MINIGAME";
                default: return "THẺ BÀI";
            }
        }
    }
}
