using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Auction;
using Coinpybara.Cards;
using Coinpybara.Dice;

namespace Coinpybara.Player
{
    /// <summary>
    /// Quản lý khu vực 3D của người chơi trên bàn cờ:
    /// - Khay bảo vật cong 6 ô: khi thu thập được Bảo vật 1->6, tượng Capybara hiện lên trong ô
    ///   tương ứng (kèm hiệu ứng pop nảy) và ô đó sáng màu vàng kim.
    /// - Khi tới lượt người chơi này, mô hình nhân vật và khay bảo vật của họ sáng lên.
    /// </summary>
    public class Player3DStation : MonoBehaviour
    {
        [Header("Player Configuration")]
        [Tooltip("ID của người chơi: 0 = Bạn (Capy Cam), 1 = Bot 1, 2 = Bot 2, 3 = Bot 3")]
        public int targetPlayerId = 0;

        [Tooltip("Mô hình/Token 3D đại diện cho người chơi tại trạm này (Capsule/Cylinder)")]
        public GameObject playerModel;

        [Header("6 Capybara Statues (1 to 6)")]
        [Tooltip("Kéo 6 GameObject tượng Capybara trong 6 ô khay vào danh sách này (Index 0 = Bảo vật 1, ..., Index 5 = Bảo vật 6)")]
        public List<GameObject> relicStatues = new List<GameObject>();

        [Header("6 O Khay (tuy chon)")]
        [Tooltip("Keo Renderer cua 6 o khay vao day de o sang len khi nhan bao vat. De trong cung duoc - tuong van hien binh thuong.")]
        public List<Renderer> relicCells = new List<Renderer>();

        [Tooltip("Mau o khay khi CHUA co bao vat")]
        public Color cellEmptyColor = new Color(0.20f, 0.17f, 0.13f);

        [Tooltip("Mau o khay khi DA co bao vat")]
        public Color cellFilledColor = new Color(0.94f, 0.78f, 0.34f);

        [Header("O khay nhap nhay khi tung trung so do")]
        [Tooltip("Mau loe len khi vua do trung mot bao vat MOI")]
        public Color cellHitColor = new Color(1.00f, 0.96f, 0.72f);

        [Tooltip("Mau loe len khi do trung o DA CO roi (hut)")]
        public Color cellMissColor = new Color(0.85f, 0.35f, 0.32f);

        [Tooltip("Loe bao lau")]
        public float cellFlashDuration = 0.9f;

        [Tooltip("Loe may nhip trong khoang thoi gian tren")]
        public int cellFlashPulses = 3;

        [Header("Sang len khi toi luot nguoi nay")]
        [Tooltip("Renderer cua mo hinh nhan vat. De trong = tu tim trong Player Model.")]
        public Renderer playerModelRenderer;

        [Tooltip("Renderer cua thanh khay bao vat. De trong cung duoc.")]
        public Renderer trayRenderer;

        [Tooltip("TAT CA renderer cua khay (6 de o). Chi gan mot cai vao Tray Renderer thi " +
                 "toi luot chi sang len DUNG MOT O, trong rat ky.")]
        public List<Renderer> trayRenderers = new List<Renderer>();

        [Tooltip("Mau pha vao khi toi luot nguoi nay")]
        public Color activeTurnTint = new Color(1.00f, 0.88f, 0.45f);

        [Tooltip("Pha bao nhieu phan tram mau tren (0 = tat hieu ung sang)")]
        [Range(0f, 1f)] public float activeTurnStrength = 0.55f;

        [Tooltip("Nhip tho cua anh sang, 0 = sang deu khong nhap nhay")]
        public float activeTurnPulseSpeed = 2.2f;

        [Header("Animation Settings")]
        public bool animateOnAcquire = true;
        public float popDuration = 0.35f;

        private PlayerController boundPlayer;
        private List<Vector3> originalScales = new List<Vector3>();

        private bool isActiveTurn;
        private readonly List<Renderer> highlightRenderers = new List<Renderer>();
        private readonly List<Color> highlightBaseColors = new List<Color>();

        // Ai đang tới lượt theo nhịp đi bình thường; tiêu điểm tạm nằm ở TurnSpotlight.
        private int baseTurnId = -1;
        private Coroutine cellFlashRoutine;

        /// <summary>Tất cả trạm đang sống — để lá bài biết bay về phía ai khi được mua.</summary>
        private static readonly List<Player3DStation> stations = new List<Player3DStation>();

        public static Player3DStation Find(int playerId)
        {
            for (int i = 0; i < stations.Count; i++)
            {
                if (stations[i] != null && stations[i].targetPlayerId == playerId) return stations[i];
            }
            return null;
        }

        /// <summary>Chỗ mà lá bài mua được nên bay về — mô hình nhân vật, hoặc chính trạm.</summary>
        public Transform HomeAnchor => (playerModel != null) ? playerModel.transform : transform;

        private void Awake()
        {
            if (!stations.Contains(this)) stations.Add(this);
            CacheHighlightRenderers();

            // Cache original scales
            for (int i = 0; i < relicStatues.Count; i++)
            {
                if (relicStatues[i] != null)
                {
                    originalScales.Add(relicStatues[i].transform.localScale);
                    relicStatues[i].SetActive(false); // Ban đầu ẩn tất cả các tượng
                }
                else
                {
                    originalScales.Add(Vector3.one);
                }
            }
        }

        private void Start()
        {
            SubscribeToTurnManager();

            // Nếu game đã khởi tạo sẵn player từ trước
            if (TurnManager.Instance != null && TurnManager.Instance.Players != null)
            {
                var player = TurnManager.Instance.GetPlayerById(targetPlayerId);
                if (player != null)
                {
                    Bind(player);
                }
            }
        }

        private void SubscribeToTurnManager()
        {
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPlayersSetup -= HandlePlayersSetup;
                TurnManager.Instance.OnPlayersSetup += HandlePlayersSetup;

                TurnManager.Instance.OnTurnStarted -= HandleTurnStarted;
                TurnManager.Instance.OnTurnStarted += HandleTurnStarted;
            }

            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnNextBidderTurn -= HandleBidderTurn;
                AuctionManager.Instance.OnNextBidderTurn += HandleBidderTurn;

                AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                AuctionManager.Instance.OnAuctionEnded += HandleAuctionEnded;

                AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
                AuctionManager.Instance.OnAuctionCancelled += HandleAuctionCancelled;
            }

            // Ô khay loé lên đúng con số vừa tung — kể cả khi tung hụt, để người chơi thấy
            // rõ mình vừa trượt ô nào. OnRelicChanged chỉ bắn khi TRÚNG nên không đủ.
            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult -= HandleRelicDice;
                DiceManager.Instance.OnSingleDiceResult += HandleRelicDice;
            }

            TurnSpotlight.OnChanged -= ApplySpotlight;
            TurnSpotlight.OnChanged += ApplySpotlight;
        }

        // Ngoai phien dau gia: sang theo nguoi dang toi luot rut bai.
        private void HandleTurnStarted(PlayerController p) { baseTurnId = Id(p); ApplySpotlight(); }

        // Trong phien dau gia: sang theo nguoi dang toi luot dat gia.
        private void HandleBidderTurn(PlayerController p) { baseTurnId = Id(p); ApplySpotlight(); }

        private void HandleAuctionEnded(PlayerController winner, CardData card, int price) => RestoreTurnHighlight();
        private void HandleAuctionCancelled(CardData card) => RestoreTurnHighlight();

        private static int Id(PlayerController p) => (p != null) ? p.playerId : -1;
        private bool IsMe(PlayerController p) => p != null && p.playerId == targetPlayerId;

        private void RestoreTurnHighlight()
        {
            baseTurnId = Id((TurnManager.Instance != null) ? TurnManager.Instance.CurrentPlayer : null);
            ApplySpotlight();
        }

        private void ApplySpotlight()
        {
            int lit = TurnSpotlight.HasFocus ? TurnSpotlight.CurrentId : baseTurnId;
            SetActiveTurn(lit == targetPlayerId);
        }

        private void HandleRelicDice(PlayerController player, int value, bool isNew)
        {
            if (!IsMe(player)) return;
            FlashCell(value, isNew);
        }

        private void OnDestroy()
        {
            stations.Remove(this);
            TurnSpotlight.OnChanged -= ApplySpotlight;

            if (DiceManager.Instance != null)
            {
                DiceManager.Instance.OnSingleDiceResult -= HandleRelicDice;
            }

            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPlayersSetup -= HandlePlayersSetup;
                TurnManager.Instance.OnTurnStarted -= HandleTurnStarted;
            }

            if (AuctionManager.Instance != null)
            {
                AuctionManager.Instance.OnNextBidderTurn -= HandleBidderTurn;
                AuctionManager.Instance.OnAuctionEnded -= HandleAuctionEnded;
                AuctionManager.Instance.OnAuctionCancelled -= HandleAuctionCancelled;
            }

            if (boundPlayer != null)
            {
                boundPlayer.OnRelicChanged -= HandleRelicChanged;
            }
        }

        private void HandlePlayersSetup(List<PlayerController> players)
        {
            if (players == null) return;
            var player = players.Find(p => p.playerId == targetPlayerId);
            if (player != null)
            {
                Bind(player);
            }
        }

        public void Bind(PlayerController player)
        {
            if (boundPlayer != null)
            {
                boundPlayer.OnRelicChanged -= HandleRelicChanged;
            }

            boundPlayer = player;
            boundPlayer.OnRelicChanged += HandleRelicChanged;

            // Đồng bộ trạng thái hiện tại
            for (int i = 1; i <= 6; i++)
            {
                SetStatueState(i, boundPlayer.HasRelic(i), playAnim: false);
            }
        }

        private void HandleRelicChanged(int relicNumber1To6, bool isAcquired)
        {
            SetStatueState(relicNumber1To6, isAcquired, playAnim: animateOnAcquire);
        }

        private void SetStatueState(int relicNumber1To6, bool isAcquired, bool playAnim)
        {
            int index = relicNumber1To6 - 1;
            if (index < 0) return;

            SetCellState(index, isAcquired);

            if (index >= relicStatues.Count) return;

            var statue = relicStatues[index];
            if (statue == null) return;

            if (isAcquired)
            {
                statue.SetActive(true);
                if (playAnim && gameObject.activeInHierarchy)
                {
                    StopCoroutine(PopRoutine(statue.transform, originalScales[index]));
                    StartCoroutine(PopRoutine(statue.transform, originalScales[index]));
                }
                else
                {
                    statue.transform.localScale = originalScales[index];
                }
            }
            else
            {
                statue.SetActive(false);
            }
        }

        // ============================================================
        //  O KHAY BAO VAT
        // ============================================================

        private void SetCellState(int index, bool isAcquired)
        {
            if (relicCells == null || index < 0 || index >= relicCells.Count) return;

            var cell = relicCells[index];
            if (cell == null) return;

            cell.material.color = isAcquired ? cellFilledColor : cellEmptyColor;
        }

        /// <summary>
        /// Loé ô ứng với con số vừa tung được. Gọi SAU khi cục xúc xắc đã dừng — nếu không thì
        /// ô sáng lên trước cả lúc người chơi kịp đọc mặt xúc xắc, coi như lộ kết quả trước.
        /// </summary>
        public void FlashCell(int relicNumber1To6, bool isNew)
        {
            int index = relicNumber1To6 - 1;
            if (relicCells == null || index < 0 || index >= relicCells.Count) return;
            if (relicCells[index] == null || !gameObject.activeInHierarchy) return;

            if (cellFlashRoutine != null) StopCoroutine(cellFlashRoutine);
            cellFlashRoutine = StartCoroutine(FlashCellRoutine(index, isNew));
        }

        private IEnumerator FlashCellRoutine(int index, bool isNew)
        {
            var cell = relicCells[index];
            Color flash = isNew ? cellHitColor : cellMissColor;

            float elapsed = 0f;
            while (elapsed < cellFlashDuration)
            {
                elapsed += Time.deltaTime;
                float t = Mathf.Clamp01(elapsed / cellFlashDuration);

                // Nhấp nháy rồi tắt dần, nên nhìn ra ngay ô nào vừa được gọi tên.
                float pulse = Mathf.Abs(Mathf.Sin(t * Mathf.PI * cellFlashPulses)) * (1f - t);
                cell.material.color = Color.Lerp(RestingCellColor(index), flash, pulse);
                yield return null;
            }

            cell.material.color = RestingCellColor(index);
            cellFlashRoutine = null;
        }

        private Color RestingCellColor(int index)
        {
            bool filled = boundPlayer != null && boundPlayer.HasRelic(index + 1);
            return filled ? cellFilledColor : cellEmptyColor;
        }

        // ============================================================
        //  SANG LEN KHI TOI LUOT
        // ============================================================

        private void CacheHighlightRenderers()
        {
            if (playerModelRenderer == null && playerModel != null)
            {
                playerModelRenderer = playerModel.GetComponentInChildren<Renderer>();
            }

            highlightRenderers.Clear();
            highlightBaseColors.Clear();

            if (playerModelRenderer != null)
            {
                highlightRenderers.Add(playerModelRenderer);
                highlightBaseColors.Add(playerModelRenderer.material.color);
            }
            if (trayRenderer != null)
            {
                highlightRenderers.Add(trayRenderer);
                highlightBaseColors.Add(trayRenderer.material.color);
            }

            // Cả khay cùng sáng, không phải mỗi một ô.
            if (trayRenderers != null)
            {
                foreach (var r in trayRenderers)
                {
                    if (r == null || r == trayRenderer) continue;
                    highlightRenderers.Add(r);
                    highlightBaseColors.Add(r.material.color);
                }
            }
        }

        /// <summary>Bật/tắt hiệu ứng sáng báo "đang tới lượt người này".</summary>
        public void SetActiveTurn(bool active)
        {
            isActiveTurn = active;
            if (!active) ApplyHighlight(0f);
        }

        private void Update()
        {
            if (!isActiveTurn || highlightRenderers.Count == 0) return;

            float t = activeTurnStrength;
            if (activeTurnPulseSpeed > 0f)
            {
                // Tho nhe quanh muc activeTurnStrength thay vi nhay tat/bat
                t *= 0.72f + 0.28f * Mathf.Sin(Time.time * activeTurnPulseSpeed);
            }
            ApplyHighlight(t);
        }

        private void ApplyHighlight(float t)
        {
            for (int i = 0; i < highlightRenderers.Count; i++)
            {
                var r = highlightRenderers[i];
                if (r == null) continue;
                r.material.color = Color.Lerp(highlightBaseColors[i], activeTurnTint, t);
            }
        }

        private IEnumerator PopRoutine(Transform target, Vector3 targetScale)
        {
            float elapsed = 0f;
            target.localScale = Vector3.zero;

            while (elapsed < popDuration)
            {
                elapsed += Time.deltaTime;
                float t = elapsed / popDuration;
                // Elastic bounce ease out
                float scaleMultiplier = Mathf.Sin(t * Mathf.PI * 0.5f) * 1.15f;
                if (t > 0.8f)
                {
                    scaleMultiplier = Mathf.Lerp(1.15f, 1.0f, (t - 0.8f) / 0.2f);
                }
                target.localScale = targetScale * scaleMultiplier;
                yield return null;
            }

            target.localScale = targetScale;
        }
    }
}
