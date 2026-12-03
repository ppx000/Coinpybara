using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Profile
{
    /// <summary>
    /// Pop-up Lịch sử đấu (K33, 03/12/2026) — mở từ nút LỊCH SỬ ĐẤU trong Hồ sơ của chính mình (<see cref="ProfilePopup"/>).
    /// Liệt kê tối đa 20 ván gần nhất (mới → cũ) lấy từ máy chủ: ngày giờ, chế độ, hạng của mình và 2–4 người chơi (hạng, tên, xu;
    /// dòng của mình được tô nổi). Rỗng thì "Chưa có ván nào."; lỗi thì báo kèm nút THỬ LẠI — không lưu trên máy, không số liệu bịa.
    /// Giao diện tạm (user sẽ thay ảnh sau). Prefab Resources/Online/MatchHistoryPopup, dựng bằng Coinpybara ▸ Dựng giao diện online.
    /// </summary>
    public class MatchHistoryPopup : MonoBehaviour
    {
        public const string ResourcePath = "Online/MatchHistoryPopup";

        public GameObject root;
        public Button closeButton;
        public Button outsideButton;
        public ScrollRect scroll;
        public RectTransform content;
        public MatchHistoryRow rowTemplate;
        [Tooltip("Dòng giữa khung: Đang tải… / Chưa có ván nào. / lỗi")]
        public TextMeshProUGUI statusText;
        public Button retryButton;

        private static MatchHistoryPopup instance;
        private readonly List<GameObject> rows = new List<GameObject>();
        private int request;

        public static void Open()
        {
            if (instance == null)
            {
                var prefab = Resources.Load<MatchHistoryPopup>(ResourcePath);
                if (prefab == null)
                {
                    Debug.LogError($"[MatchHistoryPopup] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                    return;
                }
                instance = Instantiate(prefab);
                instance.name = prefab.name;
            }
            instance.Show();
        }

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            retryButton.onClick.AddListener(Load);
            rowTemplate.gameObject.SetActive(false);
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            if (instance == this) instance = null;
        }

        private void Show()
        {
            gameObject.SetActive(true);
            root.SetActive(true);
            Load();
        }

        public void Close()
        {
            request++;   // bỏ kết quả đang chờ
            root.SetActive(false);
        }

        private void Clear()
        {
            foreach (var r in rows) Destroy(r);
            rows.Clear();
        }

        private void SetStatus(string text, bool retry)
        {
            statusText.gameObject.SetActive(text != null);
            statusText.text = text ?? string.Empty;
            retryButton.gameObject.SetActive(retry);
        }

        private void Load()
        {
            int my = ++request;
            Clear();
            SetStatus("Đang tải…", false);
            MatchHistoryService.Fetch(list =>
            {
                if (this == null || my != request || !root.activeSelf) return;   // đã đóng / đã tải lại / đổi scene
                if (list == null) { SetStatus("Không tải được lịch sử đấu.", true); return; }
                if (list.Count == 0) { SetStatus("Chưa có ván nào.", false); return; }
                SetStatus(null, false);
                foreach (var e in list)
                {
                    var row = Instantiate(rowTemplate, content);
                    row.gameObject.SetActive(true);
                    row.Bind(e);
                    rows.Add(row.gameObject);
                }
                scroll.verticalNormalizedPosition = 1f;
            });
        }
    }

    /// <summary>Một dòng của Lịch sử đấu: ngày giờ + chế độ + hạng của mình + tối đa 4 ô người chơi.</summary>
    public class MatchHistoryRow : MonoBehaviour
    {
        [Serializable]
        public class PlayerCell
        {
            public GameObject root;
            public Image background;
            public Image badge;
            public TextMeshProUGUI rank;
            public TextMeshProUGUI playerName;
            public TextMeshProUGUI coins;
        }

        public TextMeshProUGUI timeText;
        public TextMeshProUGUI modeText;
        public TextMeshProUGUI myRankText;
        public PlayerCell[] cells = new PlayerCell[4];
        [Tooltip("Nền ô người chơi: thường, của mình")]
        public Sprite cellNormal;
        public Sprite cellMine;
        [Tooltip("Huy hiệu hạng 1..4: vàng, bạc, đồng, xám (như phong độ trong Hồ sơ)")]
        public Sprite[] rankSprites = new Sprite[4];
        public Color rankInkTop = Color.white;
        public Color rankInkLast = new Color32(0x7A, 0x8B, 0xA3, 0xFF);

        public void Bind(MatchHistoryEntry e)
        {
            timeText.text = e.LocalTime.ToString("dd/MM HH:mm");
            modeText.text = e.solo ? "Chơi với máy" : "Online";
            myRankText.text = $"Hạng {e.MyRank}/{e.players.Count}";
            for (int i = 0; i < cells.Length; i++)
            {
                var c = cells[i];
                bool has = i < e.players.Count;
                c.root.SetActive(has);
                if (!has) continue;
                var p = e.players[i];
                bool mine = p.seat == e.you;
                int r = Mathf.Clamp(p.rank, 1, 4);
                c.background.sprite = mine ? cellMine : cellNormal;
                c.badge.sprite = rankSprites[r - 1];
                c.rank.text = p.rank.ToString();
                c.rank.color = r == 4 ? rankInkLast : rankInkTop;
                c.playerName.text = p.name;
                c.coins.text = $"{p.coins} xu";
            }
        }
    }
}
