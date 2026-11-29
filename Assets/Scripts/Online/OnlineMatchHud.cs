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
    ///   • Người khác rớt mạng: viên xanh đậm giữa trên "Capy Xù mất kết nối..." (tên vàng). Bảng người đó không đổi gì.
    ///   • Mình rớt mạng: lớp tối + hộp "Đang kết nối lại…" có vòng xoay, không nút.
    ///   • Rời ván: hộp "Rời bàn giữa chừng?" (Ở LẠI · RỜI VÁN) thay hộp hỏi của pop-up Cài đặt. Rời là rời hẳn, bị tính về chót.
    ///   • Chạm bảng người chơi → Hồ sơ người đó (của mình: hồ sơ của mình, không có ĐỔI ĐỒ).
    /// Prefab Resources/Online/OnlineMatchHud (Canvas riêng), dựng bằng Coinpybara ▸ Dựng giao diện online. GameManager tạo lúc
    /// mở ván online.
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

        public static void Spawn(MatchInfo match, List<int> seats)
        {
            var prefab = Resources.Load<OnlineMatchHud>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[OnlineMatchHud] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                return;
            }
            var hud = Instantiate(prefab);
            hud.name = prefab.name;
            hud.match = match;
            hud.seats = seats;
        }

        private void Awake()
        {
            Instance = this;
            otherPill.SetActive(false);
            reconnect.Hide();
            leaveDialog.Hide();
        }

        private void Start()
        {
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
            if (Instance == this) Instance = null;
            // Rời scene ván mà không qua Rời ván / hết ván (mất phiên, đổi tài khoản…): ván vẫn dở dang, giữ bản ghi để vào lại.
            if (service is LocalMatchService local) local.Suspend();
            else if (service is Coinpybara.Net.NetMatchService netService) netService.Suspend();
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

        private void OnOtherConnection(string who, bool connected)
        {
            offline.Remove(who);
            if (!connected) offline.Add(who);
            otherPill.SetActive(offline.Count > 0);
            if (offline.Count == 0) return;
            string name = offline[offline.Count - 1].Replace("<", string.Empty).Replace(">", string.Empty);
            otherText.text = $"<color=#FFD54A><b>{name}</b></color> mất kết nối...";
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
