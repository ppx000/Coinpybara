using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Hộp hỏi 720×340 (HANDOFF Cài đặt mục 3.6 d): tiêu đề, nội dung, nút trái xanh (không làm) và nút phải đỏ (làm).
    /// Dùng cho Rời trận, Đăng xuất, Xoá tài khoản, Đã có tài khoản khác. Chế độ một nút (<see cref="ShowSingle"/>,
    /// HANDOFF Đăng nhập mục 8.4): chỉ nút xanh, nằm giữa.
    /// </summary>
    public class ConfirmDialog : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI title;
        public TextMeshProUGUI body;
        public Button noButton;
        public TextMeshProUGUI noLabel;
        public Button yesButton;
        public TextMeshProUGUI yesLabel;

        private Action onYes;
        private Action onNo;
        private Vector2 noHome;
        private bool homeSaved;

        private void Awake()
        {
            SaveHome();
            noButton.onClick.AddListener(() =>
            {
                var act = onNo;
                Hide();
                act?.Invoke();
            });
            yesButton.onClick.AddListener(() =>
            {
                var act = onYes;
                Hide();
                act?.Invoke();
            });
        }

        private void SaveHome()
        {
            if (homeSaved) return;
            homeSaved = true;
            noHome = ((RectTransform)noButton.transform).anchoredPosition;
        }

        public bool IsOpen => root.activeSelf;

        public void Show(string titleText, string bodyText, string no, string yes, Action confirmed)
        {
            SaveHome();
            title.text = titleText;
            body.text = bodyText;
            noLabel.text = no;
            yesLabel.text = yes;
            onYes = confirmed;
            onNo = null;
            yesButton.gameObject.SetActive(true);
            ((RectTransform)noButton.transform).anchoredPosition = noHome;
            root.SetActive(true);
        }

        /// <summary>Một nút xanh ở giữa (vd. "Không liên kết được" · ĐÃ HIỂU).</summary>
        public void ShowSingle(string titleText, string bodyText, string ok, Action done = null)
        {
            SaveHome();
            title.text = titleText;
            body.text = bodyText;
            noLabel.text = ok;
            onYes = null;
            onNo = done;
            yesButton.gameObject.SetActive(false);
            // Hai nút 260 cách 28 → nút trái dời sang phải nửa khoảng (260 + 28) / 2 để nằm giữa.
            ((RectTransform)noButton.transform).anchoredPosition = noHome + new Vector2(144f, 0f);
            root.SetActive(true);
        }

        public void Hide()
        {
            onYes = null;
            onNo = null;
            root.SetActive(false);
        }
    }
}
