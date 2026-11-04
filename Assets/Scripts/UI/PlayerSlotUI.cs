using System.Collections;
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

        [Tooltip("Bang chuyen sang mau tu (va nguoc lai) trong bao lau")]
        [SerializeField] private float jailFadeSeconds = 0.45f;

        [Header("Toi luot nguoi nay")]
        [Tooltip("Vien sang quanh bang, bat/tat theo luot. De trong cung duoc.")]
        [SerializeField] private GameObject turnHighlight;

        [Header("Hoat anh so xu")]
        [Tooltip("So xu chay tu so cu toi so moi trong bao lau")]
        [SerializeField] private float coinCountSeconds = 0.45f;

        [Tooltip("Chu +N / -N bay len tu o so xu")]
        [SerializeField] private Color coinGainColor = new Color(0.30f, 0.85f, 0.35f);
        [SerializeField] private Color coinLossColor = new Color(0.95f, 0.30f, 0.25f);

        [Tooltip("Chu +N / -N bay len bao xa (don vi Canvas) va trong bao lau")]
        [SerializeField] private float deltaRise = 56f;
        [SerializeField] private float deltaSeconds = 1.0f;

        private PlayerController boundPlayer;

        // Số đang HIỆN trên bảng (chạy dần) và số THẬT của người chơi. Hai số lệch nhau trong lúc
        // xu còn đang bay tới.
        private int shownCoins;
        private int targetCoins;
        private bool coinsKnown;
        private Coroutine coinRoutine;

        private bool statusKnown;
        private Coroutine jailFadeRoutine;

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
            coinsKnown = false;    // gắn người mới: số xu và màu bảng hiện thẳng, không chạy hoạt ảnh
            statusKnown = false;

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
            if (coinCountText == null) return;

            if (!coinsKnown || !isActiveAndEnabled)
            {
                coinsKnown = true;
                if (coinRoutine != null) { StopCoroutine(coinRoutine); coinRoutine = null; }
                shownCoins = targetCoins = coins;
                SetCoinText(coins);
                coinCountText.rectTransform.localScale = Vector3.one;
                return;
            }

            if (coins == targetCoins) return;
            bool gain = coins > targetCoins;
            targetCoins = coins;

            // Xu được cộng thì đợi đồng xu bay tới rồi mới đếm; bị trừ thì đếm ngay lúc xu rời bảng.
            if (coinRoutine != null) StopCoroutine(coinRoutine);
            coinRoutine = StartCoroutine(CountCoinsRoutine(gain ? CoinFlowView.ArrivalDelay : 0f));
        }

        private void SetCoinText(int coins) => coinCountText.text = $"{coins} xu";

        private IEnumerator CountCoinsRoutine(float delay)
        {
            // Đợi hết frame: một lá bài hay trừ rồi cộng cùng một người nhiều lần liền (Từ thiện),
            // gom lại thành một lần đếm và một dòng +N.
            yield return null;
            if (delay > 0f) yield return new WaitForSeconds(delay);

            int from = shownCoins;
            int delta = targetCoins - from;
            if (delta != 0) SpawnDeltaText(delta);

            var rt = coinCountText.rectTransform;
            float t = 0f;
            while (t < coinCountSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / coinCountSeconds);
                shownCoins = Mathf.RoundToInt(Mathf.Lerp(from, targetCoins, k));
                SetCoinText(shownCoins);
                // Nảy một nhịp: phồng lên rồi về cỡ cũ.
                rt.localScale = Vector3.one * (1f + 0.25f * Mathf.Sin(k * Mathf.PI));
                yield return null;
            }

            shownCoins = targetCoins;
            SetCoinText(shownCoins);
            rt.localScale = Vector3.one;
            coinRoutine = null;
        }

        /// <summary>Chữ +N xanh / −N đỏ bật ra cạnh ô số xu, bay lên rồi mờ dần.</summary>
        private void SpawnDeltaText(int delta)
        {
            var src = coinCountText.rectTransform;
            var go = new GameObject("CoinDelta", typeof(RectTransform));
            var rt = (RectTransform)go.transform;
            rt.SetParent(src.parent, false);
            rt.anchorMin = src.anchorMin;
            rt.anchorMax = src.anchorMax;
            rt.pivot = src.pivot;
            rt.sizeDelta = src.sizeDelta;
            rt.anchoredPosition = src.anchoredPosition;

            // Bảng góc có thể nằm trong layout group — chữ bay không được chen vào hàng.
            go.AddComponent<LayoutElement>().ignoreLayout = true;

            var txt = go.AddComponent<TextMeshProUGUI>();
            txt.font = coinCountText.font;
            txt.fontSharedMaterial = coinCountText.fontSharedMaterial;
            txt.fontSize = coinCountText.fontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = coinCountText.alignment;
            txt.raycastTarget = false;
            txt.enableWordWrapping = false;
            txt.text = (delta > 0) ? $"+{delta}" : $"-{-delta}";   // gạch ASCII: atlas font đã bake không có dấu trừ U+2212
            txt.color = (delta > 0) ? coinGainColor : coinLossColor;

            StartCoroutine(FloatAway(rt, txt));
        }

        private IEnumerator FloatAway(RectTransform rt, TextMeshProUGUI txt)
        {
            Vector2 start = rt.anchoredPosition;
            Color c = txt.color;
            float t = 0f;
            while (t < deltaSeconds && rt != null)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / deltaSeconds);
                rt.anchoredPosition = start + Vector2.up * deltaRise * (1f - (1f - k) * (1f - k));
                c.a = (k < 0.6f) ? 1f : 1f - (k - 0.6f) / 0.4f;
                txt.color = c;
                yield return null;
            }
            if (rt != null) Destroy(rt.gameObject);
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
            Color panel = jailed ? jailPanelColor
                        : player.willBeInJailNextRound ? WarningPanelColor
                        : NormalPanelColor;

            // Lần đầu gắn người chơi thì hiện thẳng; về sau đổi trạng thái thì chuyển màu từ từ.
            bool instant = !statusKnown || !isActiveAndEnabled;
            statusKnown = true;
            SetJailedLook(jailed, player, panel, instant);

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

        private void SetJailedLook(bool jailed, PlayerController player, Color panelColor, bool instant)
        {
            isJailed = jailed;

            // Cùng thứ tự với GraphicsForLook(): nền, avatar, ảnh mặt, tên, số xu.
            var to = new[]
            {
                panelColor,
                jailed ? jailAvatarColor : player.playerColor,
                jailed ? jailPortraitTint : Color.white,
                jailed ? jailTextColor : normalNameColor,
                jailed ? jailTextColor : normalCoinColor,
            };

            if (jailFadeRoutine != null) { StopCoroutine(jailFadeRoutine); jailFadeRoutine = null; }
            if (instant || jailFadeSeconds <= 0f) ApplyLook(to, 1f, null);
            else jailFadeRoutine = StartCoroutine(FadeLookRoutine(to));

            ApplySpotlight();
        }

        private Graphic[] GraphicsForLook() =>
            new Graphic[] { slotBackground, playerAvatarBg, playerAvatar, playerNameText, coinCountText };

        private IEnumerator FadeLookRoutine(Color[] to)
        {
            var g = GraphicsForLook();
            var from = new Color[g.Length];
            for (int i = 0; i < g.Length; i++) from[i] = (g[i] != null) ? g[i].color : to[i];

            float t = 0f;
            while (t < jailFadeSeconds)
            {
                t += Time.deltaTime;
                ApplyLook(to, Mathf.SmoothStep(0f, 1f, t / jailFadeSeconds), from);
                yield return null;
            }
            ApplyLook(to, 1f, null);
            jailFadeRoutine = null;
        }

        private void ApplyLook(Color[] to, float k, Color[] from)
        {
            var g = GraphicsForLook();
            for (int i = 0; i < g.Length; i++)
            {
                if (g[i] == null) continue;
                g[i].color = (from == null) ? to[i] : Color.Lerp(from[i], to[i], k);
            }
        }
    }
}
