using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Mail
{
    /// <summary>
    /// Pop-up QUÀ LIÊN KẾT (HANDOFF Đăng nhập mục 9.1): 300 Ngọc đã nằm trong Hộp thư. ĐỂ SAU → báo nhanh
    /// "Quà vẫn nằm trong Hộp thư"; MỞ HỘP THƯ → mở Hộp thư, chọn sẵn thư quà (từ Cài đặt thì đóng Cài đặt trước).
    /// Hiện xong gọi MarkGiftPopupShown — mỗi thư quà chỉ báo một lần. Canvas riêng sort cao (đè lên Cài đặt).
    /// </summary>
    public class GiftPopup : MonoBehaviour
    {
        public GameObject root;
        public RectTransform panel;
        public TextMeshProUGUI body;
        public Button laterButton;
        public Button openButton;

        /// <summary>ĐỂ SAU.</summary>
        public event Action Later;
        /// <summary>MỞ HỘP THƯ (id thư quà).</summary>
        public event Action<string> OpenMail;

        private string mailId;

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            laterButton.onClick.AddListener(() => { root.SetActive(false); Later?.Invoke(); });
            openButton.onClick.AddListener(() => { root.SetActive(false); OpenMail?.Invoke(mailId); });
        }

        public void Show(MailItem m)
        {
            mailId = m.id;
            string x = AuthText.Name(m.provider);
            body.text = m.kind == MailKinds.LinkGift
                ? "Tài khoản đã liên kết với " + x + ": đổi máy hay cài lại game cũng không mất dữ liệu. Nhóm gửi bạn 300 Ngọc, quà đang chờ trong Hộp thư."
                : "Cảm ơn bạn đã tạo tài khoản bằng " + x + ". Nhóm gửi bạn 300 Ngọc, quà đang chờ trong Hộp thư.";
            root.SetActive(true);
            LayoutRebuilder.ForceRebuildLayoutImmediate(panel);
            GameServices.Mail.MarkGiftPopupShown(m.id);
        }
    }
}
