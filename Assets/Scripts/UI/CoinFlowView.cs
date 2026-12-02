using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Core;
using Coinpybara.Player;

namespace Coinpybara.UI
{
    /// <summary>
    /// Đồng xu bay giữa các bảng góc mỗi khi xu đổi chủ — để người chơi thấy TIỀN ĐI TỪ AI SANG AI,
    /// thay vì chỉ thấy con số ở hai bảng tự nhảy.
    ///
    /// Không cần logic báo "ai trả cho ai": mọi hiệu ứng chuyển xu (Ủng hộ, Gọi vốn, Gán nợ, Từ thiện,
    /// minigame...) đều trừ người này và cộng người kia trong CÙNG MỘT FRAME. Nên script gom mọi thay đổi
    /// xu của một frame lại rồi ghép: người mất → người được. Phần dư thì đi từ / về ngân hàng (giữa sân):
    /// lương đầu vòng, Mưa tiền, trả tiền đấu giá.
    ///
    /// Đặt trên [GameFX]. Đồng xu được vẽ trên Canvas của các bảng góc.
    /// </summary>
    public class CoinFlowView : MonoBehaviour
    {
        public static CoinFlowView Instance { get; private set; }

        [Header("Dong xu")]
        [Tooltip("Anh dong xu. De trong thi lay Resources/UI/Icon_Coin")]
        [SerializeField] private Sprite coinSprite;

        [Tooltip("Canh dong xu, don vi Canvas")]
        [SerializeField] private float coinSize = 56f;

        [Tooltip("Mot luong xu ve nhieu nhat bao nhieu dong — 10 xu khong can ve 10 dong")]
        [SerializeField] private int maxCoinsPerFlow = 6;

        [Header("Nhip")]
        [Tooltip("Mot dong xu bay mat bao lau. Bang nhan xu bat dau dem len dung luc dong dau tien toi.")]
        [SerializeField] private float flightSeconds = 0.55f;

        [Tooltip("Cac dong trong cung mot luong cach nhau bao lau")]
        [SerializeField] private float stagger = 0.07f;

        [Tooltip("Duong bay vong len cao bao nhieu, don vi Canvas")]
        [SerializeField] private float arcHeight = 170f;

        [Header("Ngan hang")]
        [Tooltip("Xu tu ngan hang bay ra / bay ve diem 3D nay. De trong = tam san (0,0,0).")]
        [SerializeField] private Transform bankAnchor;

        /// <summary>
        /// Bảng góc nhận xu nên chờ bấy nhiêu giây rồi mới đếm lên — khớp lúc đồng đầu tiên bay tới.
        /// Không có CoinFlowView trong scene thì bằng 0: bảng đếm ngay như cũ.
        /// </summary>
        public static float ArrivalDelay =>
            (Instance != null && Instance.isActiveAndEnabled) ? Instance.flightSeconds : 0f;

        private const int Bank = -1;

        private struct Flow
        {
            public int from, to, amount;
        }

        private readonly Dictionary<PlayerController, int> lastCoins = new Dictionary<PlayerController, int>();
        private readonly Dictionary<PlayerController, System.Action<int>> handlers =
            new Dictionary<PlayerController, System.Action<int>>();
        private readonly Dictionary<PlayerController, int> pending = new Dictionary<PlayerController, int>();
        private Coroutine flushRoutine;
        private RectTransform layer;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }

            if (coinSprite == null) coinSprite = Resources.Load<Sprite>("UI/Icon_Coin");
        }

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            if (GameManager.Instance != null && GameManager.Instance.Players.Count > 0) Track(GameManager.Instance.Players);
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            MatchFeed.OnEvent -= HandleEvent;
            Untrack();
        }

        private void HandleEvent(Coinpybara.Rules.MatchEvent e)
        {
            if (e is PlayersReady r) Track(r.players);
        }

        // ============================================================
        //  THEO DOI XU
        // ============================================================

        private void Track(List<PlayerController> players)
        {
            Untrack();
            if (players == null) return;

            foreach (var p in players)
            {
                if (p == null) continue;
                var player = p;
                System.Action<int> h = coins => HandleCoins(player, coins);
                handlers[player] = h;
                lastCoins[player] = player.Coins;   // mốc: xu khởi đầu không bay
                player.OnCoinsChanged += h;
            }
        }

        private void Untrack()
        {
            foreach (var kv in handlers)
            {
                if (kv.Key != null) kv.Key.OnCoinsChanged -= kv.Value;
            }
            handlers.Clear();
            lastCoins.Clear();
            pending.Clear();
        }

        private void HandleCoins(PlayerController p, int coins)
        {
            int before = lastCoins.TryGetValue(p, out var c) ? c : coins;
            lastCoins[p] = coins;

            int delta = coins - before;
            if (delta == 0) return;

            pending[p] = (pending.TryGetValue(p, out var d) ? d : 0) + delta;
            if (flushRoutine == null && isActiveAndEnabled) flushRoutine = StartCoroutine(FlushNextFrame());
        }

        /// <summary>Đợi hết frame để gom đủ cả hai vế "trừ người này, cộng người kia".</summary>
        private IEnumerator FlushNextFrame()
        {
            yield return null;
            flushRoutine = null;

            var flows = MatchFlows();
            pending.Clear();
            if (flows.Count > 0) StartCoroutine(PlayFlows(flows));
        }

        /// <summary>
        /// Ghép người mất với người được theo thứ tự, phần thiếu lấy từ ngân hàng, phần thừa trả về ngân hàng.
        /// Gọi vốn chẳng hạn: 3 đối thủ mất 1 → người mua được 5, nên ra 3 luồng từ đối thủ + 1 luồng 2 xu từ ngân hàng.
        /// </summary>
        private List<Flow> MatchFlows()
        {
            var losers = new List<Flow>();
            var gainers = new List<Flow>();
            foreach (var kv in pending)
            {
                if (kv.Value < 0) losers.Add(new Flow { from = kv.Key.playerId, amount = -kv.Value });
                else if (kv.Value > 0) gainers.Add(new Flow { to = kv.Key.playerId, amount = kv.Value });
            }

            var flows = new List<Flow>();
            int li = 0;
            foreach (var g in gainers)
            {
                int need = g.amount;
                while (need > 0 && li < losers.Count)
                {
                    var l = losers[li];
                    int take = Mathf.Min(need, l.amount);
                    flows.Add(new Flow { from = l.from, to = g.to, amount = take });
                    need -= take;
                    l.amount -= take;
                    losers[li] = l;
                    if (l.amount == 0) li++;
                }
                if (need > 0) flows.Add(new Flow { from = Bank, to = g.to, amount = need });
            }
            for (; li < losers.Count; li++)
            {
                if (losers[li].amount > 0)
                    flows.Add(new Flow { from = losers[li].from, to = Bank, amount = losers[li].amount });
            }
            return flows;
        }

        // ============================================================
        //  HOAT ANH
        // ============================================================

        private IEnumerator PlayFlows(List<Flow> flows)
        {
            if (!EnsureLayer() || coinSprite == null) yield break;

            // Xu đổi chủ là thông tin người chơi phải thấy — giữ chốt để lượt sau không chen vào.
            PresentationGate.Acquire();
            try
            {
                float longest = 0f;
                foreach (var f in flows)
                {
                    int count = Mathf.Clamp(f.amount, 1, Mathf.Max(1, maxCoinsPerFlow));
                    Vector2 from = PointFor(f.from);
                    Vector2 to = PointFor(f.to);
                    // Âm (user chọn 30/11/2026): xu rời bảng góc → coin_lose một tiếng; mỗi đồng tới bảng góc → coin_gain.
                    // Xu từ / về ngân hàng giữa sân thì phía ngân hàng không kêu.
                    if (f.from != Bank) Coinpybara.Audio.MatchAudio.CoinsLeft(f.from);
                    for (int i = 0; i < count; i++)
                        StartCoroutine(FlyCoin(from, to, i * stagger, f.to, i));
                    longest = Mathf.Max(longest, (count - 1) * stagger + flightSeconds);
                }
                yield return new WaitForSeconds(longest);
            }
            finally
            {
                PresentationGate.Release();
            }
        }

        /// <param name="index">Đồng thứ mấy trong luồng (0…) — đồng sau kêu cao hơn (rà lỗi 02/12 K14).</param>
        private IEnumerator FlyCoin(Vector2 from, Vector2 to, float delay, int toSeat, int index)
        {
            if (delay > 0f) yield return new WaitForSeconds(delay);

            var go = new GameObject("FlyingCoin", typeof(RectTransform), typeof(Image));
            var rt = (RectTransform)go.transform;
            rt.SetParent(layer, false);
            rt.sizeDelta = Vector2.one * coinSize;
            var img = go.GetComponent<Image>();
            img.sprite = coinSprite;
            img.preserveAspect = true;
            img.raycastTarget = false;

            // Lệch nhẹ từng đồng để cả luồng không chồng khít lên nhau thành một đồng.
            Vector2 jitter = Random.insideUnitCircle * coinSize * 0.35f;
            Vector2 a = from + jitter;
            Vector2 b = to + jitter * 0.3f;
            Vector2 ctrl = (a + b) * 0.5f + Vector2.up * arcHeight;
            float spin = Random.Range(-540f, 540f);

            float t = 0f;
            while (t < flightSeconds)
            {
                t += Time.deltaTime;
                float k = Mathf.Clamp01(t / flightSeconds);
                float e = k * k * (3f - 2f * k);   // chậm ở hai đầu

                float u = 1f - e;
                rt.anchoredPosition = u * u * a + 2f * u * e * ctrl + e * e * b;
                rt.localRotation = Quaternion.Euler(0f, 0f, spin * e);

                // Bật ra, bay, rồi thu nhỏ lại lúc chui vào bảng.
                float s = (k < 0.2f) ? Mathf.Lerp(0.4f, 1.15f, k / 0.2f) : Mathf.Lerp(1.15f, 0.75f, (k - 0.2f) / 0.8f);
                rt.localScale = Vector3.one * s;
                yield return null;
            }

            Destroy(go);
            if (toSeat != Bank) Coinpybara.Audio.MatchAudio.CoinArrived(toSeat, index);
        }

        private bool EnsureLayer()
        {
            if (layer != null) return true;

            var ui = TabletopUIManager.Instance;
            var canvas = (ui != null) ? ui.GetComponentInParent<Canvas>() : null;
            if (canvas == null) return false;
            canvas = canvas.rootCanvas;

            var go = new GameObject("CoinFlowLayer", typeof(RectTransform));
            layer = (RectTransform)go.transform;
            layer.SetParent(canvas.transform, false);
            layer.anchorMin = Vector2.zero;
            layer.anchorMax = Vector2.one;
            layer.offsetMin = layer.offsetMax = Vector2.zero;
            layer.SetAsLastSibling();   // bay trên mọi bảng
            return true;
        }

        /// <summary>Toạ độ trong layer: ô số xu của bảng góc, hoặc ngân hàng giữa sân.</summary>
        private Vector2 PointFor(int playerId)
        {
            if (playerId != Bank && TabletopUIManager.Instance != null)
            {
                var slot = TabletopUIManager.Instance.GetSlotFor(playerId);
                var rect = (slot != null) ? slot.CoinTextRect : null;
                if (rect != null)
                    return layer.InverseTransformPoint(rect.TransformPoint(rect.rect.center));
            }

            // Ngân hàng: chiếu tâm sân lên màn hình. Canvas là Overlay nên camera UI = null.
            var cam = Camera.main;
            if (cam != null)
            {
                Vector3 world = (bankAnchor != null) ? bankAnchor.position : Vector3.zero;
                Vector3 screen = cam.WorldToScreenPoint(world);
                if (screen.z > 0f &&
                    RectTransformUtility.ScreenPointToLocalPointInRectangle(layer, screen, null, out var local))
                    return local;
            }
            return Vector2.zero;
        }
    }
}
