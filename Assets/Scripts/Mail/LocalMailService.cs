using System;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Tutorial;

namespace Coinpybara.Mail
{
    /// <summary>
    /// Hộp thư trên máy (HANDOFF Đăng nhập mục 3.5): JSON ở PlayerPrefs <see cref="KItems"/>. Hồ sơ lưu hộ
    /// (PlayerProfile.Cloud, CloudSave) đưa cả hộp thư lên máy chủ. Quà chỉ phát MỘT lần mỗi tài khoản, chặn bằng cờ <see cref="KGiftSent"/>. Chữ thư để trong code (mục 9.3).
    /// </summary>
    public class LocalMailService : IMailService
    {
        public const string KItems = "coinpybara.mail.items";
        public const string KGiftSent = "coinpybara.mail.giftSent";
        public const int GiftNgoc = 300;
        public const string Sender = "Nhóm Coinpybara";

        [Serializable]
        private class Store { public List<MailItem> items = new List<MailItem>(); }

        private Store store;

        public event Action Changed;

        private Store Data
        {
            get
            {
                if (store != null) return store;
                string json = PlayerPrefs.GetString(KItems, string.Empty);
                try { store = string.IsNullOrEmpty(json) ? new Store() : JsonUtility.FromJson<Store>(json); }
                catch (Exception e) { Debug.LogError($"[Mail] Dữ liệu thư hỏng, bỏ qua: {e.Message}"); }
                if (store == null) store = new Store();
                if (store.items == null) store.items = new List<MailItem>();
                return store;
            }
        }

        public IReadOnlyList<MailItem> Mails => Data.items;

        public int BadgeCount
        {
            get
            {
                int n = 0;
                foreach (var m in Data.items) if (!m.read || (m.HasGift && !m.claimed)) n++;
                return n;
            }
        }

        public MailItem PendingGiftPopup
        {
            get
            {
                foreach (var m in Data.items) if (m.HasGift && !m.giftPopupShown) return m;
                return null;
            }
        }

        public void MarkRead(string id)
        {
            var m = Find(id);
            if (m == null || m.read) return;
            m.read = true;
            SaveAndNotify();
        }

        public void Claim(string id, Action<bool> done)
        {
            var m = Find(id);
            if (m == null || !m.HasGift || m.claimed) { done?.Invoke(false); return; }
            m.claimed = true;
            m.read = true;
            PlayerProfile.AddNgoc(m.ngoc);
            SaveAndNotify();
            done?.Invoke(true);
        }

        public void MarkGiftPopupShown(string id)
        {
            var m = Find(id);
            if (m == null || m.giftPopupShown) return;
            m.giftPopupShown = true;
            SaveAndNotify();
        }

        /// <summary>Gửi thư quà 300 Ngọc (một lần mỗi tài khoản). FirebaseAccountService gọi.</summary>
        public void AddGift(string kind, AuthProvider provider)
        {
            if (PlayerPrefs.GetInt(KGiftSent, 0) == 1) return;
            PlayerPrefs.SetInt(KGiftSent, 1);
            string x = AuthText.Name(provider);
            bool link = kind == MailKinds.LinkGift;
            var m = new MailItem
            {
                id = Guid.NewGuid().ToString("N"),
                kind = kind,
                subject = link ? "Quà liên kết tài khoản" : "Quà chào mừng",
                sender = Sender,
                date = DateTime.Now.ToString("yyyy-MM-dd"),
                paragraphs = link
                    ? new[]
                    {
                        $"Cảm ơn bạn đã liên kết tài khoản với {x}. Từ giờ Quýt, Ngọc và vật phẩm của bạn được giữ an toàn: đổi máy hay cài lại game, chỉ cần đăng nhập bằng {x} là vào lại đúng tài khoản này.",
                        "Nhóm gửi bạn 300 Ngọc làm quà. Chúc bạn đấu giá thật vui!",
                    }
                    : new[]
                    {
                        $"Chào mừng bạn tới Coinpybara! Tài khoản của bạn đã gắn với {x}, nên đổi máy hay cài lại game, chỉ cần đăng nhập bằng {x} là vào lại đúng tài khoản này.",
                        "Nhóm gửi bạn 300 Ngọc làm quà khởi đầu. Chúc bạn đấu giá thật vui!",
                    },
                ngoc = GiftNgoc,
                provider = provider,
            };
            Data.items.Insert(0, m);
            SaveAndNotify();
        }

        /// <summary>Xoá tài khoản / Xoá tiến trình: xoá thư và cờ quà.</summary>
        public void ClearAll()
        {
            store = new Store();
            PlayerPrefs.DeleteKey(KItems);
            PlayerPrefs.DeleteKey(KGiftSent);
            PlayerPrefs.Save();
            Changed?.Invoke();
        }

        /// <summary>PlayerProfile.ResetAll đã xoá khoá trên đĩa — bỏ bản đang giữ trong bộ nhớ.</summary>
        public void Reload()
        {
            store = null;
            Changed?.Invoke();
        }

        private MailItem Find(string id)
        {
            foreach (var m in Data.items) if (m.id == id) return m;
            return null;
        }

        private void SaveAndNotify()
        {
            PlayerPrefs.SetString(KItems, JsonUtility.ToJson(Data));
            PlayerPrefs.Save();
            Changed?.Invoke();
        }
    }
}
