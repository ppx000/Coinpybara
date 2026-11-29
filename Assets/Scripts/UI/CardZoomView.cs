using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using TMPro;
using Coinpybara.Core;
using Coinpybara.Rules;
using Coinpybara.Cards;
using Coinpybara.Enums;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bấm vào lá bài 3D đang nằm giữa bàn -> phóng to thẻ lên màn hình để đọc rõ.
    /// Bấm ra ngoài (hoặc Esc) -> trở về như cũ.
    ///
    /// Thẻ nằm phẳng trên bàn chỉ chiếm khoảng 146x269px trên màn hình 1920x1080,
    /// đủ thấy loại thẻ và tên nhưng không đọc nổi phần mô tả hiệu ứng — nên mới cần bảng này.
    ///
    /// Script đặt trên [Canvas_TabletopUI], KHÔNG đặt trên panel mà nó bật/tắt.
    /// Lá bài 3D chỉ cần có Collider (Cube của Unity đã sẵn BoxCollider) — không cần script riêng.
    /// </summary>
    public class CardZoomView : MonoBehaviour
    {
        public static CardZoomView Instance { get; private set; }

        [Header("Panel phong to")]
        [Tooltip("GameObject cha cua ca bang phong to - se duoc bat/tat tu dong")]
        [SerializeField] private GameObject panel;

        [Tooltip("Nut trong suot phu kin man hinh, nam DUOI la bai phong to -> bam ra ngoai de dong")]
        [SerializeField] private Button dismissButton;

        [Header("Mat the bang anh")]
        [Tooltip("Image hien anh the phong to. Anchor Middle-Center, Pivot (0.5, 0.5).")]
        [SerializeField] private Image cardFaceImage;

        [Tooltip("Assets/Sprites/Cards/BACK_Mystery.png - hien khi The Huyen Bi con up mat")]
        [SerializeField] private Sprite backMysterySprite;

        [Tooltip("Kich thuoc anh the khi phong to, theo chieu DOC. Anh goc 1620x2700 nen ty le phai la 0.6.")]
        [SerializeField] private Vector2 portraitSize = new Vector2(540f, 900f);

        [Tooltip("Bong do duoi la bai (ZoomCardGroup/Shadow, neo gian theo cum). The Minigame xoay ngang thi " +
                 "bong doi khung sang ngang theo, do lech bong van huong xuong.")]
        [SerializeField] private RectTransform cardShadow;

        [Header("Noi dung the (du phong khi the chua co anh)")]
        [Tooltip("GameObject cha cua ca the ve bang chu (ZoomCard). The nao co anh thi ca cum nay tu tat di.")]
        [SerializeField] private GameObject textCardRoot;

        [SerializeField] private Image headerBackground;
        [SerializeField] private TextMeshProUGUI cardTypeText;
        [SerializeField] private TextMeshProUGUI cardNameText;
        [SerializeField] private TextMeshProUGUI cardDescText;
        [SerializeField] private TextMeshProUGUI cardPriceText;

        [Tooltip("Lop phu mat lung [?] - hien khi The Huyen Bi chua lat")]
        [SerializeField] private GameObject mysteryBack;

        [Header("Bat click vao the 3D")]
        [Tooltip("De trong = dung Camera.main")]
        [SerializeField] private Camera raycastCamera;
        [SerializeField] private float maxRayDistance = 100f;

        [Header("Tuy chon")]
        [Tooltip("Lon hon 0 = the vua lat ngua thi tu phong to bay nhieu giay roi tu thu ve. 0 = tat. Bam ra ngoai van dong som duoc.")]
        [SerializeField] private float autoPeekSeconds = 3f;

        [Tooltip("Cho bao lau cho the bay ra giua san va lat xong roi moi phong to")]
        [SerializeField] private float autoPeekWarmup = 1.1f;

        [Tooltip("Cho phep dong bang phim Esc")]
        [SerializeField] private bool closeOnEscape = true;

        [Header("Hieu ung phong to / thu nho")]
        [Tooltip("Cum can phong to — thuong la ZoomCardGroup (chua ca anh the va lop chu). " +
                 "De trong thi phong to ca panel, keo theo ca nut bam-ra-ngoai va dong chu goi y.")]
        [SerializeField] private RectTransform popTarget;

        [Tooltip("Bung ra trong bao nhieu giay")]
        [SerializeField] private float popInDuration = 0.22f;

        [Tooltip("Thu ve trong bao nhieu giay — nhanh hon luc bung ra, vi khong ai muon cho the bien mat")]
        [SerializeField] private float popOutDuration = 0.14f;

        [Tooltip("Bat dau tu co bao nhieu, va thu ve con bao nhieu")]
        [SerializeField] private float popFromScale = 0.6f;

        [Tooltip("Do vot qua khi bung ra. 0 = khong nay, 1 = nay ro")]
        [Range(0f, 2f)][SerializeField] private float popOvershoot = 0.7f;

        /// <summary>Bảng phóng to vừa mở ra (người chơi chạm vào thẻ, hoặc thẻ tự phóng to).</summary>
        public event System.Action OnOpened;

        private CardData currentCard;
        private Coroutine autoPeekRoutine;
        private Coroutine popRoutine;
        private bool isClosing;

        /// <summary>
        /// Đang mở và KHÔNG đang thu về. Lúc thu về vẫn coi là đã đóng — AutoPeekRoutine dò
        /// cờ này để biết người chơi đã bấm ra ngoài chưa, để nó khỏi đợi hết 3 giây.
        /// </summary>
        public bool IsOpen => panel != null && panel.activeSelf && !isClosing;

        private RectTransform PopTarget => (popTarget != null)
            ? popTarget
            : ((panel != null) ? panel.transform as RectTransform : null);

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else { Destroy(this); return; }

            // Lưng Huyền Bí của bộ lưng người chơi đang trang bị (màn Kho đồ).
            if (Coinpybara.Shop.EquippedCosmetics.TryCardBacks(out _, out var mystery)) backMysterySprite = mystery;

            if (panel != null) panel.SetActive(false);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            UnsubscribeEvents();
        }

        private void Start()
        {
            if (dismissButton != null)
            {
                dismissButton.onClick.RemoveAllListeners();
                dismissButton.onClick.AddListener(Hide);
            }
            SubscribeEvents();
        }

        private void SubscribeEvents()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
        }

        private void HandleEvent(MatchEvent e)
        {
            switch (e)
            {
                case CardDrawn d: HandleCardDrawn(MatchFeed.Card(d.cardId)); break;
                // Lá Chợ đen trả về IM LẶNG — không tắt phần phóng to của chính lá đang giải.
                case CardDiscarded d: if (!d.silent) HandleCardDiscarded(MatchFeed.Card(d.cardId)); break;
                // Thẻ Huyền Bí giữ úp mặt suốt phiên đấu giá, chỉ lật ngửa khi có người thắng — đó mới là lúc phóng to.
                case AuctionWon w: HandleAuctionEnded(MatchFeed.Player(w.player), MatchFeed.Card(w.cardId), w.price); break;
            }
        }

        private void HandleAuctionEnded(PlayerController winner, CardData card, int price)
        {
            if (autoPeekSeconds <= 0f || card == null || card.cardType != CardType.Mystery) return;
            if (Tutorial.TutorialManager.SuppressAutoPeek) return;
            if (autoPeekRoutine != null) StopCoroutine(autoPeekRoutine);
            autoPeekRoutine = StartCoroutine(AutoPeekRoutine());
        }

        private void UnsubscribeEvents() => MatchFeed.OnEvent -= HandleEvent;

        private void HandleCardDrawn(CardData card)
        {
            currentCard = card;

            // Màn hướng dẫn có dắt tay: bước "chạm vào lá để phóng to" là việc của người chơi —
            // thẻ tự phóng to thì bước đó tự xong mà người chơi chưa làm gì.
            if (Tutorial.TutorialManager.SuppressAutoPeek) return;

            if (autoPeekSeconds > 0f && card != null && card.cardType != CardType.Mystery)
            {
                if (autoPeekRoutine != null) StopCoroutine(autoPeekRoutine);
                autoPeekRoutine = StartCoroutine(AutoPeekRoutine());
            }
        }

        private void HandleCardDiscarded(CardData card)
        {
            currentCard = null;
            Hide();
        }

        private IEnumerator AutoPeekRoutine()
        {
            // Giu chot de van dau khong sang luot khi the con dang phong to giua man hinh.
            Coinpybara.Core.PresentationGate.Acquire();
            try { yield return PeekBody(); }
            finally { Coinpybara.Core.PresentationGate.Release(); autoPeekRoutine = null; }
        }

        private IEnumerator PeekBody()
        {
            // Cho la bai bay ra giua san va lat xong roi moi phong to
            yield return new WaitForSeconds(autoPeekWarmup);
            if (currentCard == null) yield break;

            Show();

            // Dem tay thay vi WaitForSeconds: nguoi choi bam ra ngoai la dong ngay,
            // khong phai doi het 3 giay roi panel moi chiu tat.
            float t = 0f;
            while (t < autoPeekSeconds)
            {
                if (!IsOpen) yield break;   // nguoi choi da bam ra ngoai -> dong som
                t += Time.deltaTime;
                yield return null;
            }

            Hide();

            // Giữ chốt cho tới khi thẻ thu về xong hẳn, nếu không thì lá bài có thể bay đi
            // ngay trong lúc bản phóng to còn đang co lại giữa màn hình.
            while (panel != null && panel.activeSelf) yield return null;
        }

        private void Update()
        {
            // Dùng activeSelf chứ không dùng IsOpen: trong lúc thẻ đang thu về thì IsOpen đã là
            // false, mà panel vẫn còn trên màn hình — để lọt xuống dưới là người chơi bấm được
            // mở lại ngay giữa cú thu, thẻ giật nảy lên.
            if (panel != null && panel.activeSelf)
            {
                if (closeOnEscape && Input.GetKeyDown(KeyCode.Escape)) Hide();
                if (Card3DView.Instance != null) Card3DView.Instance.SetHovered(false);
                return; // dang mo -> dismissButton lo click dong
            }

            bool overCard = IsPointerOverCard();

            // Bao cho Card3DView de the nhac len mot chut -> nguoi choi biet la bam duoc
            if (Card3DView.Instance != null) Card3DView.Instance.SetHovered(overCard);

            if (overCard && Input.GetMouseButtonDown(0)) Show();
        }

        private bool IsPointerOverCard()
        {
            if (currentCard == null) return false;

            // Con tro dang o tren mot phan tu UI khac (nut Dat gia, Bo cuoc, lop toi Huong dan...) -> khong tinh.
            // Cu cham phai hoi dung ngon do: khong truyen id thi Unity chi kiem con tro chuot, cham luon ra
            // "khong tren UI" -> bam nut Dat gia de len la bai la the phong to che mat thanh (29/11/2026).
            var es = EventSystem.current;
            if (es != null && (Input.touchCount > 0 ? es.IsPointerOverGameObject(Input.GetTouch(0).fingerId)
                                                    : es.IsPointerOverGameObject())) return false;

            var view = Card3DView.Instance;
            if (view == null || !view.IsInteractable) return false;

            var cardRoot = view.CardRootTransform;
            if (cardRoot == null) return false;

            var cam = (raycastCamera != null) ? raycastCamera : Camera.main;
            if (cam == null) return false;

            if (!Physics.Raycast(cam.ScreenPointToRay(Input.mousePosition), out RaycastHit hit, maxRayDistance))
                return false;

            return hit.transform != null && hit.transform.IsChildOf(cardRoot);
        }

        public void Show()
        {
            if (panel == null || currentCard == null) return;

            // The Huyen Bi con up mat -> chi cho xem mat lung, khong lo noi dung
            bool hidden = (currentCard.cardType == CardType.Mystery)
                          && (Card3DView.Instance == null || !Card3DView.Instance.IsFaceUp);

            bool useSprite = ApplySpriteFace(hidden);

            if (mysteryBack != null) mysteryBack.SetActive(hidden && !useSprite);
            if (textCardRoot != null) textCardRoot.SetActive(!useSprite);

            if (useSprite)
            {
                ClearTextLayer();
                OpenPanel();
                return;
            }

            if (!hidden)
            {
                if (cardTypeText != null) cardTypeText.text = GetCardTypeTitle(currentCard.cardType);
                if (cardNameText != null) cardNameText.text = currentCard.cardName;
                if (cardDescText != null) cardDescText.text = currentCard.description;
                if (cardPriceText != null)
                {
                    cardPriceText.text = (currentCard.cardType == CardType.Minigame)
                        ? "KÍCH HOẠT NGAY"
                        : $"Giá sàn: {currentCard.basePrice} xu";
                }
                if (headerBackground != null)
                {
                    headerBackground.enabled = true;
                    headerBackground.color = currentCard.themeColor;
                }
            }

            OpenPanel();
        }

        /// <summary>
        /// Gán ảnh thẻ vào ô phóng to. Trả về false nếu thẻ chưa có ảnh -> quay về vẽ bằng chữ.
        ///
        /// Ảnh thẻ Minigame được vẽ nằm ngang nhưng lưu trong khung dọc 1620×2700 (nội dung xoay sẵn),
        /// nên ở đây chỉ cần xoay cả ô Image -90° là chữ đọc xuôi, không phải xuất lại ảnh.
        /// </summary>
        private bool ApplySpriteFace(bool hidden)
        {
            if (cardFaceImage == null) return false;

            Sprite sprite = hidden ? backMysterySprite : currentCard.cardFace;
            if (sprite == null)
            {
                cardFaceImage.enabled = false;
                FitShadow(false);   // thẻ vẽ bằng chữ luôn dọc
                return false;
            }

            cardFaceImage.enabled = true;
            cardFaceImage.sprite = sprite;

            var rt = cardFaceImage.rectTransform;
            rt.sizeDelta = portraitSize;

            // Mặt lưng luôn dọc; chỉ mặt trước của thẻ Minigame mới nằm ngang.
            bool landscape = !hidden && currentCard.cardType == CardType.Minigame;
            rt.localRotation = landscape ? Quaternion.Euler(0f, 0f, -90f) : Quaternion.identity;
            FitShadow(landscape);

            return true;
        }

        private bool shadowCached;
        private Vector2 shadowOffsetMin, shadowOffsetMax;

        /// <summary>
        /// Bóng dựng theo khung dọc (cụm ZoomCardGroup 540×900, lề bóng nằm trong offset). Thẻ nằm ngang thì
        /// nới ngang + thu dọc mỗi phía (cao − rộng)/2 để thành khung 900×540 cùng tâm. Không xoay bóng,
        /// để bóng vẫn đổ xuống dưới như Figma.
        /// </summary>
        private void FitShadow(bool landscape)
        {
            if (cardShadow == null) return;
            if (!shadowCached)
            {
                shadowOffsetMin = cardShadow.offsetMin;
                shadowOffsetMax = cardShadow.offsetMax;
                shadowCached = true;
            }
            float d = landscape ? (portraitSize.y - portraitSize.x) * 0.5f : 0f;
            cardShadow.offsetMin = shadowOffsetMin + new Vector2(-d, d);
            cardShadow.offsetMax = shadowOffsetMax + new Vector2(d, -d);
        }

        private void ClearTextLayer()
        {
            if (cardTypeText != null) cardTypeText.text = string.Empty;
            if (cardNameText != null) cardNameText.text = string.Empty;
            if (cardDescText != null) cardDescText.text = string.Empty;
            if (cardPriceText != null) cardPriceText.text = string.Empty;
            if (headerBackground != null) headerBackground.enabled = false;
        }

        public void Hide()
        {
            if (panel == null || !panel.activeSelf || isClosing) return;

            // Không chạy được coroutine (object đang tắt, đang thoát Play) thì tắt thẳng —
            // thà mất hoạt ảnh còn hơn để tấm thẻ dính lại giữa màn hình.
            if (!isActiveAndEnabled) { ForceClose(); return; }

            StartPop(opening: false);
        }

        // ============================================================
        //  BUNG RA / THU VE
        // ============================================================

        private void OpenPanel()
        {
            panel.SetActive(true);
            OnOpened?.Invoke();

            if (!isActiveAndEnabled)
            {
                var t = PopTarget;
                if (t != null) t.localScale = Vector3.one;
                isClosing = false;
                return;
            }

            StartPop(opening: true);
        }

        private void StartPop(bool opening)
        {
            isClosing = !opening;
            if (popRoutine != null) StopCoroutine(popRoutine);
            popRoutine = StartCoroutine(PopRoutine(opening));
        }

        private IEnumerator PopRoutine(bool opening)
        {
            var target = PopTarget;
            float dur = opening ? popInDuration : popOutDuration;

            if (target == null || dur <= 0f)
            {
                if (target != null) target.localScale = Vector3.one * (opening ? 1f : popFromScale);
                if (!opening) ForceClose(); else isClosing = false;
                popRoutine = null;
                yield break;
            }

            // Bung ra thì luôn bắt đầu từ nhỏ; thu về thì bắt đầu từ ĐÚNG cỡ hiện tại, để
            // bấm đóng ngay giữa lúc đang bung ra cũng không bị nhảy cỡ một phát.
            float from = opening ? popFromScale : target.localScale.x;
            float to = opening ? 1f : popFromScale;

            float elapsed = 0f;
            while (elapsed < dur)
            {
                elapsed += Time.deltaTime;
                float k = Mathf.Clamp01(elapsed / dur);
                float eased = opening ? EaseOutBack(k) : (k * k);   // thu về thì tăng tốc dần, dứt khoát
                target.localScale = Vector3.one * Mathf.LerpUnclamped(from, to, eased);
                yield return null;
            }

            target.localScale = Vector3.one * to;

            if (opening) isClosing = false;
            else ForceClose();

            popRoutine = null;
        }

        private void ForceClose()
        {
            if (panel != null) panel.SetActive(false);
            var t = PopTarget;
            if (t != null) t.localScale = Vector3.one;
            isClosing = false;
        }

        /// <summary>
        /// Vọt quá 1 rồi lắng về — cú nảy nhẹ khiến thẻ có cảm giác "bật" ra thay vì
        /// trượt đến nơi rồi đứng khựng. popOvershoot = 0 thì thành ease-out thường.
        /// </summary>
        private float EaseOutBack(float k)
        {
            float c1 = 1.70158f * popOvershoot;
            float c3 = c1 + 1f;
            float u = k - 1f;
            return 1f + c3 * u * u * u + c1 * u * u;
        }

        private string GetCardTypeTitle(CardType type)
        {
            switch (type)
            {
                case CardType.Artifact: return "THẺ BẢO VẬT";
                case CardType.Opportunity: return "THẺ CƠ HỘI";
                case CardType.Mystery: return "THẺ HUYỀN BÍ";
                case CardType.Minigame: return "THẺ MINIGAME";
                default: return "THẺ BÀI";
            }
        }
    }
}
