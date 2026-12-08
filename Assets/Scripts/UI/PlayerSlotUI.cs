using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng người chơi ở góc màn hình (Figma component PlayerPanel, 6 trạng thái):
    ///   Normal      — nền theo màu ghế (đổi avatar vẫn nhận ra ai), avatar, tên, chip xu;
    ///   Spotlight   — vòng sáng màu ghế bao quanh, khi người này đang được chiếu đèn (TurnSpotlight);
    ///   Timed       — vạch thời gian giảm dần quanh bảng khi đồng hồ của người này chạy (PanelTimer),
    ///   TimedUrgent — vạch vàng trên rãnh đỏ khi sắp hết giờ;
    ///   Warning     — viền sọc cam/navy + biểu tượng cảnh báo khi sắp đi tù;
    ///   Jail        — nền xám, avatar và chữ mờ, không bao giờ có viền sáng; chuyển qua lại từ từ.
    /// Thêm một nhãn trạng thái gắn với bảng (ở tù, sắp đi tù, đóng băng lương, cộng lương).
    ///
    /// Đang bị đếm giờ thì bảng nhấc lên trên lớp phủ tối của các bảng bật lên (Chợ đen...), để người chơi
    /// thấy thời gian còn lại — như frame Gameplay_BlackMarket.
    /// </summary>
    public class PlayerSlotUI : MonoBehaviour
    {
        [Header("Player Details")]
        [SerializeField] private TextMeshProUGUI playerNameText;
        [Tooltip("Nen avatar (anh trang) — nhuom mau ghe")]
        [SerializeField] private Image playerAvatarBg;
        [Tooltip("Vong vien trang quanh avatar")]
        [SerializeField] private Image avatarRing;
        [Tooltip("Anh mat capy, nam de len playerAvatarBg. De trong thi tu tao luc gan nguoi choi.")]
        [SerializeField] private Image playerAvatar;
        [SerializeField] private TextMeshProUGUI coinCountText;
        [Tooltip("Vien thuoc nen cua so xu + icon dong xu")]
        [SerializeField] private Image coinChip;
        [SerializeField] private Image coinIcon;

        [Header("Relics Display (6 Slots)")]
        [SerializeField] private List<Image> relicSlotImages; // 6 slots
        [SerializeField] private Color acquiredRelicColor = new Color(1.0f, 0.85f, 0.15f, 1.0f); // Bright Gold
        [SerializeField] private Color missingRelicColor = new Color(0.25f, 0.28f, 0.35f, 0.5f);  // Dimmed

        [Header("Nen bang")]
        [Tooltip("Nen theo mau ghe (Normal)")]
        [SerializeField] private Image slotBackground;
        [Tooltip("Nen xam khi o tu — nam de len slotBackground, hien dan ra")]
        [SerializeField] private Image jailBackground;

        [Header("Nhan trang thai")]
        [SerializeField] private GameObject statusRoot;
        [SerializeField] private Image statusPill;
        [SerializeField] private Image statusIcon;
        [SerializeField] private TextMeshProUGUI statusBadgeText;
        [Tooltip("Thu tu: O tu, Sap di tu, Dong bang luong, Cong luong")]
        [SerializeField] private Sprite[] statusPills = new Sprite[4];
        [SerializeField] private Sprite[] statusIcons = new Sprite[4];

        [Header("Dang o tu")]
        [SerializeField] private Color jailAvatarColor = new Color32(0x6E, 0x74, 0x7E, 255);
        [SerializeField] private Color jailRingColor = new Color32(0x9A, 0xA0, 0xA9, 255);
        [Tooltip("Nhuom anh mat capy khi o tu")]
        [SerializeField] private Color jailPortraitTint = new Color(0.62f, 0.63f, 0.66f, 0.75f);
        [Tooltip("Mau chu khi o tu")]
        [SerializeField] private Color jailNameColor = new Color(0.78f, 0.80f, 0.82f, 0.7f);
        [SerializeField] private Color jailCoinColor = new Color(0.78f, 0.80f, 0.82f, 0.65f);
        [Tooltip("Do mo cua chip xu khi o tu")]
        [Range(0f, 1f)] [SerializeField] private float jailChipAlpha = 0.65f;
        [Tooltip("Vat lieu chu khi o tu (vien xam than #23262B thay cho navy)")]
        [SerializeField] private Material jailTextMaterial;

        [Tooltip("Bang chuyen sang mau tu (va nguoc lai) trong bao lau")]
        [SerializeField] private float jailFadeSeconds = 0.45f;

        [Header("Toi luot nguoi nay (Spotlight)")]
        [Tooltip("Vong sang mau ghe quanh bang, bat/tat theo luot. De trong cung duoc.")]
        [SerializeField] private GameObject turnHighlight;

        [Header("Dong ho (Timed / TimedUrgent)")]
        [SerializeField] private GameObject timedRoot;
        [SerializeField] private PerimeterBar timedTrack;
        [SerializeField] private PerimeterBar timedBar;
        [SerializeField] private Color timedTrackColor = new Color32(0x14, 0x20, 0x3E, 153);
        [SerializeField] private Color urgentTrackColor = new Color32(0xB3, 0x12, 0x2A, 255);
        [SerializeField] private Color urgentTrackGlow = new Color32(0xFF, 0x2D, 0x3D, 200);
        [SerializeField] private Color urgentBarColor = new Color32(0xFF, 0xE2, 0x7A, 255);
        [SerializeField] private Color urgentBarGlow = new Color32(0xFF, 0xD4, 0x5E, 200);
        [Tooltip("Canvas tren chinh bang nay: dang bi dem gio thi nhac len tren lop phu toi")]
        [SerializeField] private Canvas liftCanvas;
        [SerializeField] private int liftSortingOrder = 5;

        [Header("Sap di tu (Warning)")]
        [SerializeField] private GameObject warningRoot;

        [Header("Dai cap bao vat")]
        [Tooltip("Dai 3 cap canh khung (PairStripView) — Bind goi theo nguoi choi. De trong cung duoc.")]
        [SerializeField] private PairStripView pairStrip;

        [Header("Hoat anh so xu")]
        [Tooltip("So xu chay tu so cu toi so moi trong bao lau")]
        [SerializeField] private float coinCountSeconds = 0.45f;

        [Tooltip("Chu +N / -N bay len canh chip xu")]
        [SerializeField] private RectTransform deltaAnchor;
        [SerializeField] private float deltaFontSize = 40f;
        [SerializeField] private Color coinGainColor = new Color32(0x8E, 0xF0, 0xB0, 255);
        [SerializeField] private Color coinLossColor = new Color32(0xFF, 0x9A, 0xA8, 255);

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

        // Màu và vật liệu gốc của chữ, chụp lại lúc khởi động để còn đường quay về sau khi ra tù.
        private Color normalNameColor = Color.white;
        private Color normalCoinColor = Color.white;
        private Material normalTextMaterial;
        private bool isJailed;
        private bool isTimed;
        private Color timedBarColor, timedBarGlow;

        private void Awake()
        {
            if (playerNameText != null)
            {
                normalNameColor = playerNameText.color;
                normalTextMaterial = playerNameText.fontSharedMaterial;
            }
            if (coinCountText != null) normalCoinColor = coinCountText.color;
            if (timedBar != null)
            {
                timedBarColor = timedBar.color;
                timedBarGlow = timedBar.GlowColor;
            }
            if (timedRoot != null) timedRoot.SetActive(false);
            if (warningRoot != null) warningRoot.SetActive(false);
            if (statusRoot != null) statusRoot.SetActive(false);
            // Chưa gắn người chơi (đang chờ máy chủ trả danh sách): ẩn tên, mặt, viên xu — không lộ chữ / số dựng sẵn trong
            // scene ("Capy Xù", 0 xu) vài frame đầu ván (user báo 30/11/2026). Bind() hiện lại.
            if (boundPlayer == null) SetContentVisible(false);
        }

        private void SetContentVisible(bool on)
        {
            if (playerNameText != null) playerNameText.gameObject.SetActive(on);
            if (coinChip != null && coinChip.transform.parent != null && coinChip.transform.parent != transform)
                coinChip.transform.parent.gameObject.SetActive(on);
            else if (coinCountText != null) coinCountText.gameObject.SetActive(on);
            if (playerAvatar != null) playerAvatar.gameObject.SetActive(on);
        }

        /// <summary>Bật/tắt viền sáng báo "đang tới lượt người này".</summary>
        public void SetActiveTurn(bool active)
        {
            if (turnHighlight != null) turnHighlight.SetActive(active);
        }

        private void ApplySpotlight()
        {
            // Ở tù thì không đi lượt, không đấu giá — viền sáng không bao giờ được bật. Đang bị đếm giờ
            // thì vạch thời gian thay chỗ vòng sáng.
            if (isJailed || isTimed) { SetActiveTurn(false); return; }

            int lit = TurnSpotlight.HasFocus ? TurnSpotlight.CurrentId : baseTurnId;
            SetActiveTurn(boundPlayer != null && lit == boundPlayer.playerId);
        }

        /// <summary>Id người chơi mà bảng này đang gắn — để TabletopUIManager biết bật viền cho ai.</summary>
        public int BoundPlayerId => (boundPlayer != null) ? boundPlayer.playerId : -1;

        /// <summary>Ô số xu — cho màn hướng dẫn khoanh sáng.</summary>
        public RectTransform CoinTextRect => (coinChip != null) ? coinChip.rectTransform
                                           : (coinCountText != null) ? coinCountText.rectTransform : null;

        public void Bind(PlayerController player)
        {
            if (boundPlayer != null)
            {
                boundPlayer.OnCoinsChanged -= UpdateCoins;
                boundPlayer.OnRelicChanged -= UpdateRelic;
                boundPlayer.OnPlayerStatusChanged -= UpdateStatus;
            }

            boundPlayer = player;
            SetContentVisible(true);
            coinsKnown = false;    // gắn người mới: số xu và màu bảng hiện thẳng, không chạy hoạt ảnh
            statusKnown = false;

            if (playerNameText != null) NameFit.Set(playerNameText, player.playerName);
            if (playerAvatarBg != null) playerAvatarBg.color = player.playerColor;
            ShowPortrait(PlayerPalette.GetAvatar(player.playerId));
            if (pairStrip != null) pairStrip.Bind(player);

            boundPlayer.OnCoinsChanged += UpdateCoins;
            boundPlayer.OnRelicChanged += UpdateRelic;
            boundPlayer.OnPlayerStatusChanged += UpdateStatus;

            RefreshAll();
            ApplyTimer();
            ApplySpotlight();   // gắn muộn thì vẫn phải bắt kịp viền sáng đang bật cho ai
        }

        private void Start()
        {
            // Tự bắt lượt, không cần TabletopUIManager làm trung gian — giống hệt cách
            // Player3DStation làm sáng mô hình 3D, để hai chỗ luôn sáng cùng nhau.
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;

            TurnSpotlight.OnChanged -= ApplySpotlight;
            TurnSpotlight.OnChanged += ApplySpotlight;
            PanelTimer.OnChanged -= ApplyTimer;
            PanelTimer.OnChanged += ApplyTimer;

            SetActiveTurn(false);
        }

        private void HandleEvent(Coinpybara.Rules.MatchEvent e)
        {
            switch (e)
            {
                case Coinpybara.Rules.TurnStarted t: baseTurnId = t.player; ApplySpotlight(); break;
                case Coinpybara.Rules.BidderTurn b: baseTurnId = b.player; ApplySpotlight(); break;
                case Coinpybara.Rules.AuctionWon _:
                case Coinpybara.Rules.AuctionCancelled _:
                    RestoreTurn();
                    break;
            }
        }

        private static int Id(PlayerController p) => (p != null) ? p.playerId : -1;

        private void RestoreTurn()
        {
            baseTurnId = Id((GameManager.Instance != null) ? GameManager.Instance.CurrentPlayer : null);
            ApplySpotlight();
        }

        private void OnDestroy()
        {
            TurnSpotlight.OnChanged -= ApplySpotlight;
            PanelTimer.OnChanged -= ApplyTimer;
            MatchFeed.OnEvent -= HandleEvent;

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

        // ============================================================
        //  ĐỒNG HỒ (Timed / TimedUrgent)
        // ============================================================

        private void ApplyTimer()
        {
            bool timed = boundPlayer != null && !isJailed && PanelTimer.PlayerId == boundPlayer.playerId;
            if (timed != isTimed)
            {
                isTimed = timed;
                if (timedRoot != null) timedRoot.SetActive(timed);
                if (liftCanvas != null)
                {
                    liftCanvas.overrideSorting = timed;
                    liftCanvas.sortingOrder = timed ? liftSortingOrder : 0;
                }
                ApplySpotlight();
            }
            if (!timed) return;

            bool urgent = PanelTimer.Urgent;
            if (timedBar != null)
            {
                timedBar.Fill = PanelTimer.Fraction;
                timedBar.color = urgent ? urgentBarColor : timedBarColor;
            }
            if (timedTrack != null) timedTrack.color = urgent ? urgentTrackColor : timedTrackColor;
            if (!urgent)
            {
                if (timedTrack != null) timedTrack.GlowColor = Color.clear;
                if (timedBar != null) timedBar.GlowColor = timedBarGlow;
            }
        }

        private void Update()
        {
            // Sắp hết giờ: quầng đỏ đập nhịp.
            if (!isTimed || !PanelTimer.Urgent) return;
            float k = 0.55f + 0.45f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * Mathf.PI * 2f));
            if (timedTrack != null) { var g = urgentTrackGlow; g.a *= k; timedTrack.GlowColor = g; }
            if (timedBar != null) { var g = urgentBarGlow; g.a *= k; timedBar.GlowColor = g; }
        }

        // ============================================================
        //  SỐ XU
        // ============================================================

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

        /// <summary>Chữ +N xanh / −N đỏ bật ra cạnh chip xu, bay lên rồi mờ dần.</summary>
        private void SpawnDeltaText(int delta)
        {
            var src = (deltaAnchor != null) ? deltaAnchor : coinCountText.rectTransform;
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
            txt.fontSharedMaterial = normalTextMaterial != null ? normalTextMaterial : coinCountText.fontSharedMaterial;
            txt.fontSize = deltaFontSize;
            txt.fontStyle = FontStyles.Bold;
            txt.alignment = TextAlignmentOptions.Center;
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

        // ============================================================
        //  TRẠNG THÁI: Ở TÙ / SẮP ĐI TÙ / NHÃN
        // ============================================================

        private void UpdateStatus(PlayerController player)
        {
            if (player == null) return;

            // Đang ở tù là trạng thái NẶNG nhất: cả bảng chuyển xám, avatar mất màu riêng,
            // chữ mờ đi — liếc qua là biết ngay người này vòng này coi như không tồn tại.
            bool jailed = player.IsInJail;

            // Lần đầu gắn người chơi thì hiện thẳng; về sau đổi trạng thái thì chuyển màu từ từ.
            bool instant = !statusKnown || !isActiveAndEnabled;
            statusKnown = true;
            SetJailedLook(jailed, player, instant);

            if (warningRoot != null) warningRoot.SetActive(!jailed && player.willBeInJailNextRound);

            // Mỗi lúc một nhãn, theo thứ tự ưu tiên: ở tù, sắp đi tù, đóng băng lương, cộng lương.
            if (jailed)
                ShowStatus(0, (player.JailRoundsLeft > 1) ? $"Ở TÙ — CÒN {player.JailRoundsLeft} VÒNG" : "ĐANG Ở TÙ — 0 XU");
            else if (player.willBeInJailNextRound)
                ShowStatus(1, (player.PendingJailRounds > 1) ? $"SẼ ĐI TÙ {player.PendingJailRounds} VÒNG" : "SẼ ĐI TÙ VÒNG SAU");
            else if (player.isIncomeFrozenNextRound)
                ShowStatus(2, "ĐÓNG BĂNG LƯƠNG");
            else if (player.activeIncomeBuffs.Count > 0)
            {
                var b = player.activeIncomeBuffs[0];
                ShowStatus(3, $"+{b.coinsPerRound} xu ({b.roundsRemaining} vòng)");
            }
            else ShowStatus(-1, null);
        }

        private void ShowStatus(int kind, string text)
        {
            bool show = kind >= 0;
            if (statusRoot != null) statusRoot.SetActive(show);
            else if (statusBadgeText != null) statusBadgeText.gameObject.SetActive(show);
            if (!show) return;

            if (statusBadgeText != null) statusBadgeText.text = text;
            if (statusPill != null && kind < statusPills.Length && statusPills[kind] != null) statusPill.sprite = statusPills[kind];
            if (statusIcon != null && kind < statusIcons.Length && statusIcons[kind] != null) statusIcon.sprite = statusIcons[kind];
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

        private void SetJailedLook(bool jailed, PlayerController player, bool instant)
        {
            bool changed = jailed != isJailed;
            isJailed = jailed;

            // Cùng thứ tự với GraphicsForLook(): nền tù, avatar, vòng avatar, ảnh mặt, tên, số xu, chip, icon xu.
            var to = new[]
            {
                jailed ? Color.white : new Color(1f, 1f, 1f, 0f),
                jailed ? jailAvatarColor : player.playerColor,
                jailed ? jailRingColor : Color.white,
                jailed ? jailPortraitTint : Color.white,
                jailed ? jailNameColor : normalNameColor,
                jailed ? jailCoinColor : normalCoinColor,
                new Color(1f, 1f, 1f, jailed ? jailChipAlpha : 1f),
                new Color(1f, 1f, 1f, jailed ? jailChipAlpha : 1f),
            };

            // Viền chữ đổi navy ↔ xám than ngay, màu thì chuyển dần.
            if (jailTextMaterial != null && normalTextMaterial != null)
            {
                var m = jailed ? jailTextMaterial : normalTextMaterial;
                if (playerNameText != null) playerNameText.fontSharedMaterial = m;
                if (coinCountText != null) coinCountText.fontSharedMaterial = m;
            }

            if (jailFadeRoutine != null) { StopCoroutine(jailFadeRoutine); jailFadeRoutine = null; }
            if (instant || jailFadeSeconds <= 0f) ApplyLook(to, 1f, null);
            else jailFadeRoutine = StartCoroutine(FadeLookRoutine(to));

            if (changed) ApplyTimer();
            ApplySpotlight();
        }

        private Graphic[] GraphicsForLook() =>
            new Graphic[] { jailBackground, playerAvatarBg, avatarRing, playerAvatar, playerNameText, coinCountText, coinChip, coinIcon };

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
