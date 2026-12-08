using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Core;
using Coinpybara.Player;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng chi tiết khi chạm dải cặp (HANDOFF 3.4, board 03): 580 rộng, mép ngoài trùng mép ngoài khung người chơi, cách đỉnh / đáy
    /// khung 60. 3 dòng là nút; chạm một dòng → dòng đó sáng viền. Đã BỎ 6 số trên khay 3D của bàn giao 3.4 (user chốt 06/12/2026).
    /// Không chặn ván (không có nền bắt chạm): chạm lại dải, nút đóng, hoặc sự kiện cặp mới thì đóng.
    /// </summary>
    public class PairDetailView : MonoBehaviour
    {
        public static PairDetailView Instance { get; private set; }

        [Serializable]
        public class Row
        {
            public Button button;
            public Image fill;
            public Image ring;
            public Image disc;
            public TextMeshProUGUI symbol;
            public GameObject jailIcon;
            public TextMeshProUGUI title;
            public TextMeshProUGUI status;
            public PairToken tokenA;
            public PairToken tokenB;
        }

        [SerializeField] private GameObject panel;
        [SerializeField] private RectTransform box;
        [SerializeField] private Image avatarBg;
        [SerializeField] private Image avatarPortrait;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private Button closeButton;
        [SerializeField] private Row[] rows = new Row[3];

        [Header("Cỡ (HANDOFF 3.4)")]
        [Tooltip("Mép trên / dưới bảng cách khung người chơi bấy nhiêu (chừa nhãn trạng thái 42 + 8, thêm 10)")]
        [SerializeField] private float gapToFrame = 64f;   // 60 theo bàn giao + 4: thanh đấu giá đáy 26 cao 186 → đỉnh 212 (user chốt 06/12/2026 các bảng đáy ngang đáy khung)
        [SerializeField] private float sideMargin = 26f;
        [SerializeField] private float frameHeight = 125f;

        private PlayerController player;
        private int focus = -1;

        private void Awake()
        {
            if (Instance == null) Instance = this;
            else if (Instance != this) { Destroy(this); return; }
            if (panel != null) panel.SetActive(false);
        }

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            if (closeButton != null) { closeButton.onClick.RemoveAllListeners(); closeButton.onClick.AddListener(Hide); }
            for (int i = 0; i < rows.Length; i++)
            {
                int k = i;
                if (rows[i] == null || rows[i].button == null) continue;
                rows[i].button.onClick.RemoveAllListeners();
                rows[i].button.onClick.AddListener(() => SetFocus(focus == k ? -1 : k));
            }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
            MatchFeed.OnEvent -= HandleEvent;
            Unbind();
        }

        private void HandleEvent(MatchEvent e)
        {
            // Đầu ván / có người kích hoạt thì bảng khác sắp hiện: đóng bảng chi tiết cho khỏi chồng.
            if (e is PairsDealt || (e is PairTriggered t && MatchFeed.Player(t.player) is PlayerController p && !p.isAI)) Hide();
        }

        public bool IsOpen => panel != null && panel.activeSelf;

        /// <summary>Chạm dải: đang mở đúng người này thì đóng, không thì mở.</summary>
        public void Toggle(PlayerController p)
        {
            if (IsOpen && player == p) Hide(); else Show(p);
        }

        public void Show(PlayerController p)
        {
            if (p == null || p.Pairs.Count != 3 || panel == null) return;
            Unbind();
            player = p;
            player.OnRelicChanged += OnRelic;
            player.OnPairsChanged += OnPairs;
            focus = -1;
            PlaceBox(p.playerId);
            panel.SetActive(true);
            Refresh();
        }

        public void Hide()
        {
            Unbind();
            player = null;
            if (panel != null) panel.SetActive(false);
        }

        private void Unbind()
        {
            if (player == null) return;
            player.OnRelicChanged -= OnRelic;
            player.OnPairsChanged -= OnPairs;
        }

        private void OnRelic(int relic, bool gained) => Refresh();
        private void OnPairs(PlayerController p) { if (p.Pairs.Count != 3) Hide(); else Refresh(); }

        private void SetFocus(int k)
        {
            focus = k;
            Refresh();
        }

        private void PlaceBox(int seat)
        {
            if (box == null) return;
            bool right = PairStyle.IsRight(seat), bottom = PairStyle.IsBottom(seat);
            float y = frameHeight + 26f + gapToFrame;   // = 215: lề 26 + khung 125 + 64 (trên đỉnh thanh đấu giá 212)
            box.anchorMin = box.anchorMax = new Vector2(right ? 1f : 0f, bottom ? 0f : 1f);
            box.pivot = box.anchorMin;
            box.anchoredPosition = new Vector2(right ? -sideMargin : sideMargin, bottom ? y : -y);
        }

        private void Refresh()
        {
            if (player == null) return;
            if (avatarBg != null) avatarBg.color = player.playerColor;
            if (avatarPortrait != null)
            {
                var s = PlayerPalette.GetAvatar(player.playerId);
                avatarPortrait.sprite = s;
                avatarPortrait.enabled = s != null;
            }
            // User chốt 06/12/2026: "Cặp của {tên}", không thêm "(Bạn)".
            if (titleText != null) NameFit.Set(titleText, "Cặp của {0}", player.playerName);

            bool mine = !player.isAI;
            for (int i = 0; i < 3 && i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null) continue;
                var pair = player.Pairs[i];
                int ki = (int)pair.kind;
                bool a = player.HasRelic(pair.a), b = player.HasRelic(pair.b), full = a && b;
                bool conflict = pair.kind != PairKind.Resonance;

                if (r.disc != null) r.disc.color = PairStyle.Main[ki];
                if (r.symbol != null)
                {
                    string s = PairStyle.Symbol(pair.kind);
                    r.symbol.gameObject.SetActive(s != null);
                    if (s != null) r.symbol.text = s;
                }
                if (r.jailIcon != null) r.jailIcon.SetActive(pair.kind == PairKind.ConflictJail);
                if (r.title != null) { r.title.text = PairStyle.Label(pair.kind); r.title.color = PairStyle.Light[ki]; }
                if (r.status != null)
                    r.status.text = full ? "Đã kích hoạt" : a ? $"Thiếu #{pair.b}" : b ? $"Thiếu #{pair.a}" : "Chưa có";
                if (r.tokenA != null) r.tokenA.Set(pair.a, Tok(a, full, conflict && mine && b), pair.kind, false);
                if (r.tokenB != null) r.tokenB.Set(pair.b, Tok(b, full, conflict && mine && a), pair.kind, false);

                bool on = focus == i;
                if (r.fill != null) r.fill.color = new Color(1f, 1f, 1f, on ? 0.2f : 0.07f);
                if (r.ring != null) { r.ring.enabled = on; r.ring.color = PairStyle.Main[ki]; }
            }
        }

        private static PairTokenState Tok(bool has, bool full, bool warnMissing)
            => full ? PairTokenState.Full : has ? PairTokenState.Have : warnMissing ? PairTokenState.Warn : PairTokenState.Empty;

        private int IndexOf(int relic)
        {
            for (int i = 0; i < player.Pairs.Count; i++) if (player.Pairs[i].Has(relic)) return i;
            return -1;
        }
    }
}
