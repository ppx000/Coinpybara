using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Core;
using Coinpybara.Profile;
using Coinpybara.Tutorial;
using Coinpybara.UI;

namespace Coinpybara.Online
{
    /// <summary>
    /// Lớp giao diện riêng của ván online (HANDOFF Chơi online bản 2 mục 5.7, mockup TrongVan). Ván offline không có lớp này.
    ///   • Chỉ báo mạng của mình: nằm TRONG bảng góc của mình, bên phải viên số xu (thu còn cao 38 — 30/11/2026; trước gắn
    ///     ngoài bảng thì đè thanh đặt giá). Cũ: gắn sát bên phải, đáy thẳng đáy bảng góc của mình (không che viền
    ///     sáng đếm giờ).
    ///   • Người khác rớt mạng / vào lại: viên xanh đậm giữa trên "Capy Xù mất kết nối…" / "Capy Xù đã vào lại" (tên vàng),
    ///     hiện 3 giây rồi tự ẩn. Bảng người đó không đổi gì.
    ///   • Mình rớt mạng: lớp tối + hộp "Đang kết nối lại…" có vòng xoay, không nút.
    ///   • Rời ván: hộp "Rời ván?" (Ở LẠI · RỜI VÁN) thay hộp hỏi của pop-up Cài đặt. Rời là rời hẳn, máy chơi thay tới hết ván.
    ///   • Chạm bảng người chơi → Hồ sơ người đó (của mình: hồ sơ của mình, không có ĐỔI ĐỒ).
    /// Prefab Resources/Online/OnlineMatchHud (Canvas riêng), dựng bằng Coinpybara ▸ Dựng giao diện online. GameManager tạo lúc
    /// mở ván online.
    /// Ván một người (Hướng dẫn, Chơi với máy — <see cref="SpawnSolo"/>): chỉ dùng viên giữa trên để báo "Đang kết nối lại…"
    /// lúc mình rớt mạng (user chốt 29/11/2026), nối được thì tắt. Không chỉ báo mạng, không hộp Rời ván, không Hồ sơ.
    /// </summary>
    public class OnlineMatchHud : MonoBehaviour
    {
        public const string ResourcePath = "Online/OnlineMatchHud";

        public static OnlineMatchHud Instance { get; private set; }

        public NetStatusView net;
        [Tooltip("Khoang cach tu mep phai bang goc cua minh toi chi bao mang")]
        public float netGap = 32f;   // (cũ — chỉ báo giờ nằm trong bảng góc)
        [Tooltip("Chi bao mang nam trong bang goc: cach mep phai bang")]
        public float netInset = 12f;
        [Tooltip("Chi bao mang thu con cao bao nhieu (cao goc 52)")]
        public float netHeight = 38f;
        public GameObject otherPill;
        public TextMeshProUGUI otherText;
        public NavyDialog reconnect;
        public NavyDialog leaveDialog;

        private MatchInfo match;
        private List<int> seats;
        private readonly List<string> offline = new List<string>();
        private IMatchService service;
        /// <summary>Ván một người: phiên ván để nghe rớt mạng (null = ván online).</summary>
        private Coinpybara.Net.MatchSession solo;

        public static void Spawn(MatchInfo match, List<int> seats)
        {
            var hud = Create();
            if (hud == null) return;
            hud.match = match;
            hud.seats = seats;
        }

        /// <summary>Ván một người: chỉ báo "Đang kết nối lại…" lúc phiên ván rớt mạng.</summary>
        public static void SpawnSolo(Coinpybara.Net.MatchSession session)
        {
            var hud = Create();
            if (hud != null) hud.solo = session;
        }

        private static OnlineMatchHud Create()
        {
            var prefab = Resources.Load<OnlineMatchHud>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[OnlineMatchHud] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                return null;
            }
            var hud = Instantiate(prefab);
            hud.name = prefab.name;
            return hud;
        }

        private void Awake()
        {
            otherPill.SetActive(false);
            reconnect.Hide();
            leaveDialog.Hide();
            // Chỉ báo mạng ẩn tới lúc gắn vào bảng góc của mình (sau PlayersReady) — trước đó nó nằm ở chỗ dựng sẵn trong prefab
            // với nền cũ, hiện vài frame lúc vừa vào ván (user báo 30/11/2026).
            if (net != null) net.gameObject.SetActive(false);
        }

        private void Start()
        {
            if (solo != null)
            {
                net.gameObject.SetActive(false);
                solo.ConnectionChanged += OnSoloConnection;
                // Lần nối đầu hỏng trước lúc HUD đăng ký (ván Hướng dẫn mở sẵn ở Loading): đọc ngay, kẻo sân trống không chữ.
                OnSoloConnection(!solo.Lost);
                return;
            }
            // Đặt ở Start (không phải Awake): lúc Awake chưa biết là ván online hay ván một người. Pop-up Cài đặt hỏi
            // Instance để mở hộp Rời ván online — ván một người không được có.
            Instance = this;
            service = GameServices.Matches;
            service.ConnectionChanged += OnConnection;
            service.PingChanged += OnPing;
            service.PlayerConnectionChanged += OnOtherConnection;
            MatchFeed.OnEvent += OnMatchEvent;
            net.Show(service.Connected, service.PingMs);
            // Phiên đã mất kết nối trước lúc HUD đăng ký (dựng lại bàn: phiên mới hỏng lần đầu lúc nạp scene).
            if (service.Lost) reconnect.Show();
            // Bảng góc chỉ có người sau khi máy chủ trả danh sách người chơi (PlayersReady) — gắn lúc đó (30/11/2026: trước gắn
            // ngay ở đây, bảng chưa có người → chỉ báo mạng nằm lại lớp HUD 620, đè thanh đặt giá và pop-up Cài đặt).
            if (!AttachToPanels()) waitingPanels = true;
        }

        private bool waitingPanels;

        private void OnDestroy()
        {
            if (solo != null)
            {
                solo.ConnectionChanged -= OnSoloConnection;
                return;
            }
            if (Instance == this) Instance = null;
            // Rời scene ván mà không qua Rời ván / hết ván (mất phiên, đổi tài khoản…): ván vẫn dở dang, giữ bản ghi để vào lại.
            // Đang dựng lại bàn (nạp lại scene ván) thì giữ phiên — scene mới dùng tiếp.
            if (service is Coinpybara.Net.NetMatchService netService && !MatchRebuild.InProgress) netService.Suspend();
            if (service != null)
            {
                service.ConnectionChanged -= OnConnection;
                service.PingChanged -= OnPing;
                service.PlayerConnectionChanged -= OnOtherConnection;
            }
            MatchFeed.OnEvent -= OnMatchEvent;
        }

        /// <summary>Chỉ báo mạng vào bảng góc của mình; mỗi bảng thành nút mở Hồ sơ.</summary>
        /// <summary>false = bảng góc của mình chưa có người (chờ PlayersReady rồi gắn lại).</summary>
        private bool AttachToPanels()
        {
            var ui = TabletopUIManager.Instance;
            if (ui == null)
            {
                Debug.LogError("[OnlineMatchHud] Không có TabletopUIManager trong scene — chỉ báo mạng không gắn được vào bảng của mình.");
                return true;
            }
            var mine = ui.GetSlotFor(0);
            if (mine == null) return false;
            if (mine != null)
            {
                var panel = (RectTransform)mine.transform;
                var chip = (RectTransform)net.transform;
                chip.SetParent(panel, false);
                // TRONG bảng góc, bên phải viên số xu, ngang hàng viên xu, thu còn cao 38 (user chốt 30/11/2026: gắn bên ngoài
                // bảng thì đè mép trái thanh đặt giá rộng 900 lúc tới lượt mình).
                chip.localScale = Vector3.one * (netHeight / Mathf.Max(1f, chip.rect.height));
                chip.anchorMin = chip.anchorMax = new Vector2(1f, 0f);
                chip.pivot = new Vector2(1f, 0.5f);
                float y = panel.rect.height * 0.33f;
                var coin = mine.CoinTextRect;
                if (coin != null) y = panel.InverseTransformPoint(coin.TransformPoint(coin.rect.center)).y - panel.rect.yMin;
                chip.anchoredPosition = new Vector2(-netInset, y);

                // Nền giống hệt viên số xu bên cạnh (user chốt 30/11/2026 — nền viền trắng cũ trông lạc quẻ trong bảng góc):
                // chép ảnh, màu, kiểu, khung của nền viên xu; chỉ báo đang co theo localScale nên bù độ bo góc cho bằng viên xu.
                var coinBg = coin != null ? coin.GetComponent<Image>() : null;
                var pingBg = chip.Find("Bg") != null ? chip.Find("Bg").GetComponent<Image>() : null;
                if (coinBg != null && pingBg != null)
                {
                    float s = Mathf.Max(0.01f, chip.localScale.y);
                    pingBg.sprite = coinBg.sprite;
                    pingBg.type = coinBg.type;
                    pingBg.color = coinBg.color;
                    pingBg.pixelsPerUnitMultiplier = coinBg.pixelsPerUnitMultiplier * s;
                    var src = coinBg.rectTransform;
                    var dst = pingBg.rectTransform;
                    dst.anchorMin = src.anchorMin;
                    dst.anchorMax = src.anchorMax;
                    dst.offsetMin = src.offsetMin / s;
                    dst.offsetMax = src.offsetMax / s;
                }
                else Debug.LogError("[OnlineMatchHud] Không thấy nền viên xu / nền chỉ báo mạng — chỉ báo giữ nền cũ.");
                chip.gameObject.SetActive(true);   // gắn xong mới hiện
            }


            if (match == null || seats == null) return true;
            for (int i = 0; i < seats.Count && i < match.players.Count; i++)
            {
                var slot = ui.GetSlotFor(seats[i]);
                if (slot == null) continue;
                var who = match.players[i];
                bool self = i == 0;
                var go = slot.gameObject;
                var hit = go.GetComponent<Graphic>();
                if (hit == null)
                {
                    var img = go.AddComponent<Image>();
                    img.color = new Color(1f, 1f, 1f, 0f);
                    hit = img;
                }
                hit.raycastTarget = true;
                // Bảng góc có Canvas lồng riêng (nhấc bảng khi bị đếm giờ) — thiếu GraphicRaycaster thì chạm không tới.
                if (go.GetComponent<Canvas>() != null && go.GetComponent<GraphicRaycaster>() == null) go.AddComponent<GraphicRaycaster>();
                var btn = go.GetComponent<Button>();
                if (btn == null) btn = go.AddComponent<Button>();
                btn.targetGraphic = hit;
                btn.transition = Selectable.Transition.None;
                btn.onClick.AddListener(() => ProfilePopup.Open(self ? null : who));
            }
            return true;
        }

        // ============================================================

        private void OnPing(int ms) => net.Show(service.Connected, ms);

        private void OnConnection(bool connected)
        {
            net.Show(connected, service.PingMs);
            if (connected) reconnect.Hide();
            else reconnect.Show();
            ApplyResyncCover();
        }

        private GameObject resyncCover;
        /// <summary>Lớp "đang bày lại bàn" đang được bật (Rời ván đang chờ máy chủ xác nhận).</summary>
        private bool resyncOn;

        /// <summary>
        /// Bật / tắt lớp mờ theo <see cref="resyncOn"/>. Hộp "Đang kết nối lại…" đang hiện thì TẠM TẮT lớp mờ (lỗi soát Đợt 1, A3:
        /// lớp mờ nằm trên cùng che mất hộp) — hộp cũng có lớp tối chặn bấm và vòng xoay riêng. Nối lại được (hộp ẩn) thì bật lại
        /// lớp mờ trên cùng như cũ.
        /// </summary>
        private void ApplyResyncCover()
        {
            if (resyncCover == null) return;
            bool show = resyncOn && !reconnect.IsOpen;
            if (show) resyncCover.transform.SetAsLastSibling();
            resyncCover.SetActive(show);
        }

        /// <summary>
        /// Lớp "đang bày lại bàn" (user chốt 29/11/2026): làm mờ cả màn hình, chặn bấm, vòng xoay giữa màn hình, KHÔNG chữ.
        /// Dựng lúc chạy từ hộp "Đang kết nối lại…" (lấy lớp mờ + vòng xoay, bỏ khung chữ) nên không phải dựng lại prefab.
        /// MatchRebuild lấy bản sao qua <see cref="CloneResyncCover"/> để giữ qua lúc nạp lại scene.
        /// </summary>
        private void SetResyncing(bool on)
        {
            resyncOn = on;
            if (resyncCover == null)
            {
                if (!on || reconnect == null || reconnect.root == null) return;
                var src = reconnect.root;
                resyncCover = Instantiate(src, src.transform.parent);
                resyncCover.name = "BayLaiBan";
                // Gỡ NGAY (DestroyImmediate), không đợi cuối khung hình: CloneResyncCover nhân bản lớp này trong cùng khung hình —
                // Destroy thường thì bản sao còn nguyên hộp "Đang kết nối lại…" kèm chữ (rà lỗi 02/12 #14).
                var dialog = resyncCover.GetComponent<NavyDialog>();
                if (dialog != null) DestroyImmediate(dialog);
                var spin = resyncCover.GetComponentInChildren<SpinIcon>(true);
                if (spin != null)
                {
                    var rt = (RectTransform)spin.transform;
                    rt.SetParent(resyncCover.transform, false);
                    rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 0.5f);
                    rt.anchoredPosition = Vector2.zero;
                    spin.gameObject.SetActive(true);
                }
                var panel = resyncCover.transform.Find("Panel");
                if (panel != null) DestroyImmediate(panel.gameObject);
                // Chặn mọi cú bấm xuống bàn: tấm trong suốt phủ kín (lớp mờ có thể không nhận chạm).
                var block = resyncCover.GetComponent<Image>();
                if (block == null) { block = resyncCover.AddComponent<Image>(); block.color = Color.clear; }
                block.raycastTarget = true;
            }
            ApplyResyncCover();
        }

        /// <summary>Bản sao lớp mờ + vòng xoay đặt dưới <paramref name="parent"/>, phủ kín (MatchRebuild giữ qua lúc nạp scene).</summary>
        public GameObject CloneResyncCover(Transform parent)
        {
            bool wasOn = resyncOn;
            SetResyncing(true);
            if (resyncCover == null) return null;
            var copy = Instantiate(resyncCover, parent);
            var rt = (RectTransform)copy.transform;
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = rt.offsetMax = Vector2.zero;
            copy.SetActive(true);
            SetResyncing(wasOn);
            return copy;
        }

        private void OnSoloConnection(bool connected)
        {
            otherPill.SetActive(!connected);
            if (!connected) otherText.text = "Đang kết nối lại…";
        }

        /// <summary>
        /// Người khác rớt mạng / vào lại: viên giữa trên hiện <see cref="otherPillSeconds"/> giây rồi tự ẩn, như một thông báo
        /// nhỏ (user chốt 29/11/2026 — trước đây hiện suốt tới khi người đó vào lại). "đã vào lại" chỉ báo cho người
        /// trước đó đã báo rớt (lúc mở ván ai cũng "vào" — không báo).
        /// </summary>
        private void OnOtherConnection(string who, bool connected)
        {
            bool wasOffline = offline.Remove(who);
            if (!connected) offline.Add(who);
            else if (!wasOffline) return;
            string name = who.Replace("<", string.Empty).Replace(">", string.Empty);
            otherText.text = connected
                ? $"<color=#FFD54A><b>{name}</b></color> đã vào lại"
                : $"<color=#FFD54A><b>{name}</b></color> mất kết nối…";
            if (pillRoutine != null) StopCoroutine(pillRoutine);
            pillRoutine = StartCoroutine(ShowPillBriefly());
        }

        [Tooltip("Viên \"… mất kết nối\" / \"… đã vào lại\" hiện bao nhiêu giây rồi tự ẩn")]
        public float otherPillSeconds = 3f;

        private Coroutine pillRoutine;

        private System.Collections.IEnumerator ShowPillBriefly()
        {
            otherPill.SetActive(true);
            yield return new WaitForSecondsRealtime(otherPillSeconds);
            otherPill.SetActive(false);
            pillRoutine = null;
        }

        private void OnMatchEvent(Coinpybara.Rules.MatchEvent e)
        {
            if (e is Coinpybara.Rules.GameWon) service?.Finish();
            if (e is Coinpybara.Core.PlayersReady && waitingPanels)
            {
                // Một frame cho TabletopUIManager gắn người vào bảng góc (nó cũng nghe PlayersReady).
                StartCoroutine(AttachNextFrame());
            }
        }

        private System.Collections.IEnumerator AttachNextFrame()
        {
            yield return null;
            if (!waitingPanels) yield break;
            if (AttachToPanels()) waitingPanels = false;
            else Debug.LogError("[OnlineMatchHud] Không thấy bảng góc của ghế 0 kể cả sau khi có người chơi.");
        }

        /// <summary>
        /// Bấm RỜI TRẬN ở pop-up Cài đặt trong ván online. Luôn true (hộp này lo phần hỏi).
        /// RỜI VÁN: lớp mờ + vòng xoay chặn bấm, chờ máy chủ xác nhận đã rời rồi mới về màn hình chính (user chốt 30/11/2026 —
        /// trước đây gửi xong về ngay, kết nối đang chết ngầm thì lệnh rời mất, lần mở game sau bị kéo về ván). Mất mạng thì
        /// hộp "Đang kết nối lại…" hiện như thường, có mạng lại thì tự gửi lại.
        /// </summary>
        public bool AskLeave()
        {
            leaveDialog.Show(null, () =>   // RỜI VÁN bên trái, Ở LẠI bên phải (user chốt 06/12/2026)
            {
                SetResyncing(true);
                service.Leave(() =>
                {
                    if (this == null) return;   // đã bị đẩy sang scene khác (đăng nhập máy khác…)
                    if (TutorialManager.Instance != null) TutorialManager.Instance.GoToMenu();
                    else Debug.LogError("[OnlineMatchHud] Không có TutorialManager — không về được màn hình chính.");
                });
            });
            return true;
        }
    }
}
