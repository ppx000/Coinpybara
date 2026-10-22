using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    public class PlayerSlotUI : MonoBehaviour
    {
        [Header("Player Details")]
        [SerializeField] private TextMeshProUGUI playerNameText;
        [SerializeField] private Image playerAvatarBg;
        [Tooltip("Anh mat capy, nam de len playerAvatarBg. De trong thi tu tao luc gan nguoi choi.")]
        [SerializeField] private Image playerAvatar;
        [SerializeField] private TextMeshProUGUI coinCountText;

        [Header("Relics Display (6 Slots)")]
        [SerializeField] private List<Image> relicSlotImages; // 6 slots
        [SerializeField] private Color acquiredRelicColor = new Color(1.0f, 0.85f, 0.15f, 1.0f); // Bright Gold
        [SerializeField] private Color missingRelicColor = new Color(0.25f, 0.28f, 0.35f, 0.5f);  // Dimmed

        [Header("Status Indicators")]
        [SerializeField] private TextMeshProUGUI statusBadgeText;
        [Tooltip("Nen cua bang — doi mau theo trang thai tu/buff. KHONG phai vien sang toi luot.")]
        [SerializeField] private Image slotBackground;

        [Header("Dang o tu")]
        [Tooltip("Nen bang khi nguoi nay dang o tu — xam den cho nhin phat ra ngay")]
        [SerializeField] private Color jailPanelColor = new Color(0.10f, 0.10f, 0.11f, 0.95f);

        [Tooltip("Mau avatar khi o tu — mau rieng cua nguoi choi bi rut het thanh xam")]
        [SerializeField] private Color jailAvatarColor = new Color(0.30f, 0.30f, 0.32f, 1f);

        [Tooltip("Nhuom anh mat capy khi o tu")]
        [SerializeField] private Color jailPortraitTint = new Color(0.45f, 0.45f, 0.47f, 1f);

        [Tooltip("Mau chu khi o tu")]
        [SerializeField] private Color jailTextColor = new Color(0.52f, 0.52f, 0.55f);

        [Header("Toi luot nguoi nay")]
        [Tooltip("Vien sang quanh bang, bat/tat theo luot. De trong cung duoc.")]
        [SerializeField] private GameObject turnHighlight;

        private PlayerController boundPlayer;

        // Ai đang tới lượt theo nhịp đi bình thường. Tiêu điểm tạm (tung xúc xắc, hỏi mua...)
        // nằm ở TurnSpotlight và được ưu tiên hơn giá trị này.
        private int baseTurnId = -1;

        // Màu gốc của chữ, chụp lại lúc khởi động để còn đường quay về sau khi ra tù.
        private Color normalNameColor = Color.white;
        private Color normalCoinColor = Color.white;
        private bool isJailed;

        private void Awake()
        {
            if (playerNameText != null) normalNameColor = playerNameText.color;
            if (coinCountText != null) normalCoinColor = coinCountText.color;
        }

        /// <summary>Bật/tắt viền sáng báo "đang tới lượt người này".</summary>
        public void SetActiveTurn(bool active)
        {
            if (turnHighlight != null) turnHighlight.SetActive(active);
        }

        private void ApplySpotlight()
        {
            // Ở tù thì không đi lượt, không đấu giá — viền sáng không bao giờ được bật.
            if (isJailed) { SetActiveTurn(false); return; }

            int lit = TurnSpotlight.HasFocus ? TurnSpotlight.CurrentId : baseTurnId;
            SetActiveTurn(boundPlayer != null && lit == boundPlayer.playerId);
        }

        /// <summary>Id người chơi mà bảng này đang gắn — để TabletopUIManager biết bật viền cho ai.</summary>
        public int BoundPlayerId => (boundPlayer != null) ? boundPlayer.playerId : -1;

        /// <summary>Ô số xu — cho màn hướng dẫn khoanh sáng.</summary>
        public RectTransform CoinTextRect => (coinCountText != null) ? coinCountText.rectTransform : null;

        public void Bind(PlayerController player)
        {
            if (boundPlayer != null)
            {
                boundPlayer.OnCoinsChanged -= UpdateCoins;
                boundPlayer.OnRelicChanged -= UpdateRelic;
                boundPlayer.OnPlayerStatusChanged -= UpdateStatus;
            }

            boundPlayer = player;

            if (playerNameText != null) playerNameText.text = player.playerName;
            if (playerAvatarBg != null) playerAvatarBg.color = player.playerColor;
            ShowPortrait(PlayerPalette.GetAvatar(player.playerId));

            boundPlayer.OnCoinsChanged += UpdateCoins;
            boundPlayer.OnRelicChanged += UpdateRelic;
            boundPlayer.OnPlayerStatusChanged += UpdateStatus;

            RefreshAll();
            ApplySpotlight();   // gắn muộn thì vẫn phải bắt kịp viền sáng đang bật cho ai
        }

        private void Start()
        {
            // Tự bắt lượt, không cần TabletopUIManager làm trung gian — giống hệt cách
            // Player3DStation làm sáng mô hình 3D, để hai chỗ luôn sáng cùng nhau.
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnTurnStarted -= HandleTurnStarted;
                TurnManager.Instance.OnTurnStarted += HandleTurnStarted;
            }
            if (Auction.AuctionManager.Instance != null)
            {
                Auction.AuctionManager.Instance.OnNextBidderTurn -= HandleBidderTurn;
                Auction.AuctionManager.Instance.OnNextBidderTurn += HandleBidderTurn;

                Auction.AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                Auction.AuctionManager.Instance.OnAuctionEnded += HandleAuctionEnded;

                Auction.AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
                Auction.AuctionManager.Instance.OnAuctionCancelled += HandleAuctionCancelled;
            }

            TurnSpotlight.OnChanged -= ApplySpotlight;
            TurnSpotlight.OnChanged += ApplySpotlight;

            SetActiveTurn(false);
        }

        private void HandleTurnStarted(PlayerController p) { baseTurnId = Id(p); ApplySpotlight(); }
        private void HandleBidderTurn(PlayerController p) { baseTurnId = Id(p); ApplySpotlight(); }
        private void HandleAuctionEnded(PlayerController w, Cards.CardData c, int price) => RestoreTurn();
        private void HandleAuctionCancelled(Cards.CardData c) => RestoreTurn();

        private static int Id(PlayerController p) => (p != null) ? p.playerId : -1;

        private void RestoreTurn()
        {
            baseTurnId = Id((TurnManager.Instance != null) ? TurnManager.Instance.CurrentPlayer : null);
            ApplySpotlight();
        }

        private void OnDestroy()
        {
            TurnSpotlight.OnChanged -= ApplySpotlight;

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnTurnStarted -= HandleTurnStarted;
            }
            if (Auction.AuctionManager.Instance != null)
            {
                Auction.AuctionManager.Instance.OnNextBidderTurn -= HandleBidderTurn;
                Auction.AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                Auction.AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
            }

            if (boundPlayer != null)
            {
                boundPlayer.OnCoinsChanged -= UpdateCoins;
                boundPlayer.OnRelicChanged -= UpdateRelic;
                boundPlayer.OnPlayerStatusChanged -= UpdateStatus;
            }
        }

        public void RefreshAll()
        {
            if (boundPlayer == null) return;
            UpdateCoins(boundPlayer.Coins);
            for (int i = 1; i <= 6; i++)
            {
                UpdateRelic(i, boundPlayer.HasRelic(i));
            }
            UpdateStatus(boundPlayer);
        }

        private void UpdateCoins(int coins)
        {
            if (coinCountText != null)
            {
                coinCountText.text = $"{coins} xu";
            }
        }

        private void UpdateRelic(int relicNumber1To6, bool isAcquired)
        {
            int index = relicNumber1To6 - 1;
            if (relicSlotImages != null && index >= 0 && index < relicSlotImages.Count)
            {
                if (relicSlotImages[index] != null)
                {
                    relicSlotImages[index].color = isAcquired ? acquiredRelicColor : missingRelicColor;
                }
            }
        }

        private static readonly Color NormalPanel  = new Color(0.14f, 0.16f, 0.21f, 0.95f);
        private static readonly Color WarningPanel = new Color(0.22f, 0.18f, 0.12f, 0.95f);

        // Nền có sprite khung thì màu là tint NHÂN vào ảnh: trắng = giữ nguyên khung nâu–vàng.
        // Dùng màu phẳng ở trên cho khung thì cả viền vàng bị nhuộm thành xanh than.
        private static readonly Color FrameWarningTint = new Color(1.00f, 0.78f, 0.55f, 1f);
        private bool HasFrame => slotBackground != null && slotBackground.sprite != null;
        private Color NormalPanelColor  => HasFrame ? Color.white : NormalPanel;
        private Color WarningPanelColor => HasFrame ? FrameWarningTint : WarningPanel;

        private void UpdateStatus(PlayerController player)
        {
            if (player == null) return;

            // Đang ở tù là trạng thái NẶNG nhất: cả bảng chuyển xám đen, avatar mất màu riêng,
            // chữ mờ đi — liếc qua là biết ngay người này vòng này coi như không tồn tại.
            bool jailed = player.IsInJail;
            SetJailedLook(jailed, player);

            if (statusBadgeText == null) return;

            if (jailed)
            {
                statusBadgeText.gameObject.SetActive(true);
                statusBadgeText.text = (player.JailRoundsLeft > 1)
                    ? $"<color=#FF5555>[Ở TÙ — CÒN {player.JailRoundsLeft} VÒNG]</color>"
                    : "<color=#FF5555>[ĐANG Ở TÙ — 0 XU]</color>";
            }
            else if (player.willBeInJailNextRound)
            {
                statusBadgeText.gameObject.SetActive(true);
                statusBadgeText.text = (player.PendingJailRounds > 1)
                    ? $"<color=#FFA500>[SẼ ĐI TÙ {player.PendingJailRounds} VÒNG]</color>"
                    : "<color=#FFA500>[SẼ ĐI TÙ VÒNG SAU]</color>";
                if (slotBackground != null) slotBackground.color = WarningPanelColor;
            }
            else if (player.isIncomeFrozenNextRound)
            {
                statusBadgeText.gameObject.SetActive(true);
                statusBadgeText.text = "<color=#00BFFF>[ĐÓNG BĂNG LƯƠNG]</color>";
            }
            else if (player.activeIncomeBuffs.Count > 0)
            {
                var b = player.activeIncomeBuffs[0];
                statusBadgeText.gameObject.SetActive(true);
                statusBadgeText.text = $"<color=#00FF7F>[+{b.coinsPerRound} xu ({b.roundsRemaining} vòng)]</color>";
            }
            else
            {
                statusBadgeText.gameObject.SetActive(false);
            }
        }

        /// <summary>
        /// Đặt ảnh mặt capy lên ô avatar. Canvas dựng từ bản builder cũ chưa có ô ảnh thì tạo luôn
        /// một con của playerAvatarBg, phủ kín nó — khỏi phải dựng lại cả Canvas.
        /// </summary>
        private void ShowPortrait(Sprite sprite)
        {
            if (playerAvatar == null && playerAvatarBg != null && sprite != null)
            {
                var go = new GameObject("Portrait", typeof(RectTransform), typeof(Image));
                var rt = (RectTransform)go.transform;
                rt.SetParent(playerAvatarBg.transform, false);
                rt.anchorMin = Vector2.zero;
                rt.anchorMax = Vector2.one;
                rt.offsetMin = rt.offsetMax = Vector2.zero;
                playerAvatar = go.GetComponent<Image>();
                playerAvatar.raycastTarget = false;
                playerAvatar.preserveAspect = true;
            }
            if (playerAvatar == null) return;
            playerAvatar.sprite = sprite;
            playerAvatar.enabled = sprite != null;
        }

        private void SetJailedLook(bool jailed, PlayerController player)
        {
            isJailed = jailed;

            if (slotBackground != null) slotBackground.color = jailed ? jailPanelColor : NormalPanelColor;
            if (playerAvatarBg != null) playerAvatarBg.color = jailed ? jailAvatarColor : player.playerColor;
            if (playerAvatar != null) playerAvatar.color = jailed ? jailPortraitTint : Color.white;
            if (playerNameText != null) playerNameText.color = jailed ? jailTextColor : normalNameColor;
            if (coinCountText != null) coinCountText.color = jailed ? jailTextColor : normalCoinColor;

            ApplySpotlight();
        }
    }
}
