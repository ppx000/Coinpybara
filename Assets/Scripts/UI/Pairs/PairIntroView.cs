using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Core;
using Coinpybara.Player;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng công bố cặp đầu ván "CẶP BẢO VẬT" (HANDOFF 3.3, board 01; chữ ngắn theo user 06/12/2026). Mở khi nghe PairsDealt,
    /// không thanh thời gian / nút / tự đóng: CHẠM BẤT KỲ ĐÂU là đóng (ván vẫn chạy sau 5 s do GameManager chờ, không phụ thuộc bảng).
    /// Cột thẳng hàng nhờ toạ độ cố định: cột tên 380, 3 cột cặp 340, hở 14. Hàng của mình đứng đầu (nhãn BẠN).
    /// Script đặt trên Canvas ván; bảng nằm trong một Canvas con sort 605 (dưới pop-up Cài đặt 610).
    /// </summary>
    public class PairIntroView : MonoBehaviour
    {
        [Serializable]
        public class Cell
        {
            public Image fill;
            public Image ring;
            public RectTransform tokenA;
            public RectTransform plus;
            public RectTransform tokenB;
            public TextMeshProUGUI numberA;
            public TextMeshProUGUI numberB;
        }

        [Serializable]
        public class PlayerRow
        {
            public GameObject root;
            public Image nameFill;
            public Image nameRing;
            public Image avatarBg;
            public Image portrait;
            public TextMeshProUGUI nameText;
            public RectTransform youBadge;
            public TextMeshProUGUI youText;
            public Cell[] cells = new Cell[3];
        }

        [SerializeField] private GameObject panel;
        [SerializeField] private Button tapButton;
        [SerializeField] private RectTransform column;
        [SerializeField] private TextMeshProUGUI[] headerLabels = new TextMeshProUGUI[3];
        [SerializeField] private RectTransform hint;
        [SerializeField] private PlayerRow[] rows = new PlayerRow[4];

        [Header("Toạ độ trong cột (đơn vị Canvas)")]
        [SerializeField] private float tableY = 146f;
        [SerializeField] private float headerH = 58f;
        [SerializeField] private float rowH = 88f;
        [SerializeField] private float rowGap = 10f;
        [SerializeField] private float hintGap = 34f;
        [SerializeField] private float hintH = 44f;
        [SerializeField] private float nameColW = 380f;
        [SerializeField] private float cellW = 340f;
        [SerializeField] private float colGap = 14f;

        private static readonly Color Orange = new Color32(0xFF, 0x9F, 0x2E, 255);

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            if (tapButton != null) { tapButton.onClick.RemoveAllListeners(); tapButton.onClick.AddListener(Hide); }
        }

        private void OnDestroy() => MatchFeed.OnEvent -= HandleEvent;

        private void HandleEvent(MatchEvent e)
        {
            if (e is PairsDealt d) Show(d);
        }

        public void Hide()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Show(PairsDealt d)
        {
            if (panel == null || d.pairs == null) return;

            // Hàng của mình trước, còn lại theo ghế.
            var ids = d.pairs.Select(x => x.player).Distinct().ToList();
            ids.Sort((x, y) =>
            {
                var px = MatchFeed.Player(x); var py = MatchFeed.Player(y);
                int mx = (px != null && !px.isAI) ? 0 : 1, my = (py != null && !py.isAI) ? 0 : 1;
                return mx != my ? mx.CompareTo(my) : x.CompareTo(y);
            });

            for (int k = 0; k < headerLabels.Length; k++)
                if (headerLabels[k] != null) headerLabels[k].text = PairStyle.Label((PairKind)k);

            int n = Mathf.Min(ids.Count, rows.Length);
            for (int i = 0; i < rows.Length; i++)
            {
                var r = rows[i];
                if (r == null || r.root == null) continue;
                r.root.SetActive(i < n);
                if (i < n) Fill(r, MatchFeed.Player(ids[i]), d.pairs.Where(x => x.player == ids[i]).OrderBy(x => (int)x.kind).ToList());
            }

            // Cột căn giữa theo chiều dọc: tổng cao = bảng + dòng đóng.
            float tableH = headerH + n * (rowGap + rowH);
            float hintY = tableY + tableH + hintGap;
            if (hint != null) hint.anchoredPosition = new Vector2(0f, -hintY);
            float total = hintY + hintH;
            if (column != null) column.anchoredPosition = new Vector2(0f, total * 0.5f);

            panel.SetActive(true);
        }

        private void Fill(PlayerRow r, PlayerController p, List<PairInfo> pairs)
        {
            bool mine = p != null && !p.isAI;
            string name = p != null ? p.playerName : "";
            if (r.avatarBg != null) r.avatarBg.color = p != null ? p.playerColor : Color.gray;
            if (r.portrait != null && p != null)
            {
                var s = PlayerPalette.GetAvatar(p.playerId);
                r.portrait.sprite = s;
                r.portrait.enabled = s != null;
            }

            // Ô tên: tên cắt "…" nếu dài; nhãn BẠN đứng ngay sau tên.
            const float nameX = 97f, pad = 19f, badgeGap = 14f;
            float badgeW = 0f;
            if (r.youBadge != null)
            {
                r.youBadge.gameObject.SetActive(mine);
                if (mine && r.youText != null)
                {
                    badgeW = r.youText.GetPreferredValues("BẠN").x + 28f;
                    r.youBadge.sizeDelta = new Vector2(badgeW, r.youBadge.sizeDelta.y);
                }
            }
            if (r.nameText != null)
            {
                float maxW = nameColW - nameX - pad - (mine ? badgeW + badgeGap : 0f);
                r.nameText.rectTransform.sizeDelta = new Vector2(maxW, r.nameText.rectTransform.sizeDelta.y);
                NameFit.Set(r.nameText, name);
                if (mine && r.youBadge != null)
                {
                    float w = Mathf.Min(maxW, r.nameText.GetPreferredValues(r.nameText.text).x);
                    r.youBadge.anchoredPosition = new Vector2(nameX + w + badgeGap, r.youBadge.anchoredPosition.y);
                }
            }
            if (r.nameFill != null) r.nameFill.color = mine ? new Color(Orange.r, Orange.g, Orange.b, 0.24f) : new Color(1f, 1f, 1f, 0.1f);
            if (r.nameRing != null) { r.nameRing.enabled = mine; r.nameRing.color = Orange; }

            for (int k = 0; k < 3 && k < r.cells.Length; k++)
            {
                var c = r.cells[k];
                if (c == null) continue;
                var pr = pairs.FirstOrDefault(x => (int)x.kind == k);
                if (pr == null) continue;
                if (c.fill != null) c.fill.color = mine ? new Color(Orange.r, Orange.g, Orange.b, 0.24f) : new Color(1f, 1f, 1f, 0.1f);
                if (c.ring != null) { c.ring.enabled = mine; c.ring.color = Orange; }
                if (c.numberA != null) c.numberA.text = pr.a.ToString();
                if (c.numberB != null) c.numberB.text = pr.b.ToString();

                // Cả 3 cột nối 2 số bằng dấu "+" (mockup B01).
                const float tok = 60f, gap = 16f, plusW = 19f;
                float x0 = (cellW - (tok * 2f + gap * 2f + plusW)) * 0.5f;
                Place(c.tokenA, x0);
                if (c.plus != null) { c.plus.gameObject.SetActive(true); Place(c.plus, x0 + tok + gap); }
                Place(c.tokenB, x0 + tok + gap + plusW + gap);
            }
        }

        private static void Place(RectTransform rt, float x)
        {
            if (rt != null) rt.anchoredPosition = new Vector2(x, rt.anchoredPosition.y);
        }
    }
}
