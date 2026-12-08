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
}
