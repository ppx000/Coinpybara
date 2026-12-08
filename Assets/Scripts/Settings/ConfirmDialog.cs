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
        private Vector2 noHome, yesHome, panelPos, panelSize;
        private RectTransform panel;
        private const float NoBodyShrink = 100f;   // không có câu thân: nút lên 100 (tiêu đề cách nút 41, nút vẫn cách mép dưới 34), hộp thấp đi 100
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
            yesHome = ((RectTransform)yesButton.transform).anchoredPosition;
            panel = (RectTransform)noButton.transform.parent;
            panelPos = panel.anchoredPosition;
            panelSize = panel.sizeDelta;
        }

        public bool IsOpen => root.activeSelf;

        public void Show(string titleText, string bodyText, string no, string yes, Action confirmed)
        {
            SaveHome();
            title.text = titleText;
            ShowBody(bodyText);
            noLabel.text = no;
            yesLabel.text = yes;
            onYes = confirmed;
            onNo = null;
            yesButton.gameObject.SetActive(true);
            ((RectTransform)noButton.transform).anchoredPosition = noHome + BodyShift();
            root.SetActive(true);
        }

        /// <summary>Một nút xanh ở giữa (vd. "Liên kết thất bại" · ĐÃ HIỂU).</summary>
        public void ShowSingle(string titleText, string bodyText, string ok, Action done = null)
        {
            SaveHome();
            title.text = titleText;
            ShowBody(bodyText);
            noLabel.text = ok;
            onYes = null;
            onNo = done;
            yesButton.gameObject.SetActive(false);
            // Nút còn lại đứng giữa hai chỗ nút (nút "có" bên trái, "không" bên phải — user chốt 06/12/2026: lựa chọn tiêu cực bên trái).
            var mid = new Vector2((noHome.x + yesHome.x) * 0.5f, noHome.y);
            ((RectTransform)noButton.transform).anchoredPosition = mid + BodyShift();
            root.SetActive(true);
        }

        private bool noBody;

        /// <summary>Câu thân rỗng (user chốt 06/12/2026) thì ẩn ô thân và thu hộp lại cho khỏi hở; có câu thì về cỡ gốc.</summary>
        private void ShowBody(string bodyText)
        {
            noBody = string.IsNullOrEmpty(bodyText);
            body.text = bodyText;
            body.gameObject.SetActive(!noBody);
            panel.sizeDelta = panelSize - new Vector2(0f, noBody ? NoBodyShrink : 0f);
            panel.anchoredPosition = panelPos - new Vector2(0f, noBody ? NoBodyShrink * 0.5f : 0f);
            ((RectTransform)yesButton.transform).anchoredPosition = yesHome + BodyShift();
        }

        private Vector2 BodyShift() => noBody ? new Vector2(0f, NoBodyShrink) : Vector2.zero;

        public void Hide()
        {
            onYes = null;
            onNo = null;
            root.SetActive(false);
        }
    }
}
