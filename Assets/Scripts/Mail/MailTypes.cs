using System;
using System.Collections.Generic;
using Coinpybara.Account;

namespace Coinpybara.Mail
{
    public static class MailKinds
    {
        /// <summary>Khách liên kết lần đầu.</summary>
        public const string LinkGift = "link_gift";
        /// <summary>Tạo tài khoản bằng Google / Facebook / Apple / Email ngay từ đầu.</summary>
        public const string WelcomeGift = "welcome_gift";
    }

    /// <summary>Một thư (HANDOFF Đăng nhập mục 3.5).</summary>
    [Serializable]
    public class MailItem
    {
        public string id, kind;
        public string subject, sender, date;
        public string[] paragraphs;
        /// <summary>Quà đính kèm; 0 = không có quà.</summary>
        public int ngoc;
        public bool read, claimed;
        /// <summary>Cách đăng nhập nhắc trong thư / pop-up quà.</summary>
        public AuthProvider provider;
        public bool giftPopupShown;

        public bool HasGift => ngoc > 0;
    }

    public interface IMailService
    {
        IReadOnlyList<MailItem> Mails { get; }
        /// <summary>Thư chưa đọc + thư có quà chưa nhận.</summary>
        int BadgeCount { get; }
        event Action Changed;
        void MarkRead(string id);
        /// <summary>Ok thì máy chủ đã cộng Ngọc (state đã áp).</summary>
        void Claim(string id, Action<bool> done);
        /// <summary>Thư quà chưa báo bằng pop-up, null nếu không có.</summary>
        MailItem PendingGiftPopup { get; }
        void MarkGiftPopupShown(string id);
        /// <summary>Xoá thư (K32): chỉ thư không có quà hoặc quà đã nhận. done(true) = máy chủ đã xoá.</summary>
        void Delete(string id, Action<bool> done);
    }
}
