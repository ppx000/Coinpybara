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
    ///   • Chỉ báo mạng của mình: gắn sát bên phải, đáy thẳng đáy bảng góc của mình (cách <see cref="netGap"/>, không che viền
    ///     sáng đếm giờ).
    ///   • Người khác rớt mạng / vào lại: viên xanh đậm giữa trên "Capy Xù mất kết nối..." / "Capy Xù đã vào lại" (tên vàng),
    ///     hiện 3 giây rồi tự ẩn. Bảng người đó không đổi gì.
    ///   • Mình rớt mạng: lớp tối + hộp "Đang kết nối lại…" có vòng xoay, không nút.
    ///   • Rời ván: hộp "Rời bàn giữa chừng?" (Ở LẠI · RỜI VÁN) thay hộp hỏi của pop-up Cài đặt. Rời là rời hẳn, bị tính về chót.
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
        public float netGap = 32f;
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
        }

        private void Start()
        {
            if (solo != null)
            {
                net.gameObject.SetActive(false);
                solo.ConnectionChanged += OnSoloConnection;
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
            AttachToPanels();
        }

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
        private void AttachToPanels()
        {
            var ui = TabletopUIManager.Instance;
            if (ui == null)
            {
                Debug.LogError("[OnlineMatchHud] Không có TabletopUIManager trong scene — chỉ báo mạng không gắn được vào bảng của mình.");
                return;
            }
            var mine = ui.GetSlotFor(0);
            if (mine != null)
            {
                var panel = (RectTransform)mine.transform;
                var chip = (RectTransform)net.transform;
                chip.SetParent(panel, false);
                chip.anchorMin = chip.anchorMax = Vector2.zero;
                chip.pivot = Vector2.zero;
                chip.anchoredPosition = new Vector2(panel.rect.width + netGap, 0f);
            }
            else Debug.LogError("[OnlineMatchHud] Không thấy bảng góc của ghế 0.");

            if (match == null || seats == null) return;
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
        }

        // ============================================================

        private void OnPing(int ms) => net.Show(service.Connected, ms);

        private void OnConnection(bool connected)
        {
            net.Show(connected, service.PingMs);
            if (connected) reconnect.Hide();
            else reconnect.Show();
        }

        private GameObject resyncCover;

        /// <summary>
        /// Lớp "đang bày lại bàn" (user chốt 29/11/2026): làm mờ cả màn hình, chặn bấm, vòng xoay giữa màn hình, KHÔNG chữ.
        /// Dựng lúc chạy từ hộp "Đang kết nối lại…" (lấy lớp mờ + vòng xoay, bỏ khung chữ) nên không phải dựng lại prefab.
        /// MatchRebuild lấy bản sao qua <see cref="CloneResyncCover"/> để giữ qua lúc nạp lại scene.
        /// </summary>
        private void SetResyncing(bool on)
        {
            if (resyncCover == null)
            {
                if (!on || reconnect == null || reconnect.root == null) return;
                var src = reconnect.root;
                resyncCover = Instantiate(src, src.transform.parent);
                resyncCover.name = "BayLaiBan";
                var dialog = resyncCover.GetComponent<NavyDialog>();
                if (dialog != null) Destroy(dialog);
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
                if (panel != null) Destroy(panel.gameObject);
                // Chặn mọi cú bấm xuống bàn: tấm trong suốt phủ kín (lớp mờ có thể không nhận chạm).
                var block = resyncCover.GetComponent<Image>();
                if (block == null) { block = resyncCover.AddComponent<Image>(); block.color = Color.clear; }
                block.raycastTarget = true;
            }
            if (on) resyncCover.transform.SetAsLastSibling();
            resyncCover.SetActive(on);
        }

        /// <summary>Bản sao lớp mờ + vòng xoay đặt dưới <paramref name="parent"/>, phủ kín (MatchRebuild giữ qua lúc nạp scene).</summary>
        public GameObject CloneResyncCover(Transform parent)
        {
            bool wasOn = resyncCover != null && resyncCover.activeSelf;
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
                : $"<color=#FFD54A><b>{name}</b></color> mất kết nối...";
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
        }

        /// <summary>Bấm RỜI TRẬN ở pop-up Cài đặt trong ván online. Luôn true (hộp này lo phần hỏi).</summary>
        public bool AskLeave()
        {
            leaveDialog.Show(null, null, () =>
            {
                service.Leave();
                if (TutorialManager.Instance != null) TutorialManager.Instance.GoToMenu();
                else Debug.LogError("[OnlineMatchHud] Không có TutorialManager — không về được màn hình chính.");
            });
            return true;
        }
    }
}
