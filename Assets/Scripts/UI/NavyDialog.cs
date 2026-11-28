using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Hộp thông báo / xác nhận xanh đậm (HANDOFF Chơi online bản 2 mục 4): nền #24477A → #1E3A5F, viền 5 #6EC6FF, bo 40,
    /// tiêu đề vàng, cao vừa nội dung, giữa màn hình. Chữ và nút do builder đặt sẵn cho từng hộp:
    /// Phòng đã đóng (OK), Mời ra (THÔI · MỜI RA), Rời ván (Ở LẠI · RỜI VÁN), Đang kết nối lại (vòng xoay, không nút).
    /// Bấm nút nào cũng đóng hộp rồi mới gọi việc của nút đó.
    /// </summary>
    public class NavyDialog : MonoBehaviour
    {
        public GameObject root;
        public TextMeshProUGUI title;
        public TextMeshProUGUI body;
        public Button leftButton;
        public Button rightButton;

        private Action onLeft, onRight;
        private bool wired;

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake() => Wire();

        private void Wire()
        {
            if (wired) return;
            wired = true;
            if (leftButton != null) leftButton.onClick.AddListener(() => { var a = onLeft; Hide(); a?.Invoke(); });
            if (rightButton != null) rightButton.onClick.AddListener(() => { var a = onRight; Hide(); a?.Invoke(); });
        }

        /// <summary><paramref name="titleText"/> null = giữ tiêu đề builder đặt.</summary>
        public void Show(string titleText = null, Action left = null, Action right = null)
        {
            Wire();
            if (titleText != null && title != null) title.text = titleText;
            onLeft = left;
            onRight = right;
            root.SetActive(true);
            root.transform.SetAsLastSibling();
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }
    }
}
