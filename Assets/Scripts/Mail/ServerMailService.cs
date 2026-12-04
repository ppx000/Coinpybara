using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Net;

namespace Coinpybara.Mail
{
    /// <summary>
    /// Hộp thư do MÁY CHỦ giữ (Đợt 6, user chốt 03/12/2026: chữ thư nằm ở máy chủ — Server/worker/src/game/economy/mail.ts; app chỉ vẽ).
    /// Danh sách tải ở màn Loading (GET /v1/mail, sau state) và cập nhật theo trường <c>mail</c> trong trả lời mỗi lệnh thư.
    /// Quà (mailClaim) và xoá (mailDelete) đi qua <see cref="CommandRunner"/> (vòng chờ); đánh dấu đã đọc / đã báo pop-up quà là
    /// cập nhật trước + gửi lặng lẽ (lỗi chỉ ghi log). Quà tặng do máy chủ tạo (chào mừng, liên kết) — app không tự thêm thư.
    /// </summary>
    public sealed class ServerMailService : IMailService
    {
        /// <summary>Tên người gửi của thư máy chủ (MAIL_SENDER ở economy/mail.ts) — chỉ để dựng mockup Hộp thư; thư thật mang tên người gửi riêng.</summary>
        public const string DefaultSender = "Nhóm Coinpybara";

        private readonly List<MailItem> items = new List<MailItem>();
        private readonly HashSet<string> pendingRead = new HashSet<string>();
        private readonly HashSet<string> pendingShown = new HashSet<string>();
        /// <summary>rev của state lúc máy chủ trả danh sách đang giữ — trả lời lệnh cũ về muộn (rev nhỏ hơn) thì không áp.</summary>
        private int mailRev = -1;

        public event Action Changed;

        public IReadOnlyList<MailItem> Mails => items;

        public int BadgeCount
        {
            get
            {
                int n = 0;
                foreach (var m in items) if (!m.read || (m.HasGift && !m.claimed)) n++;
                return n;
            }
        }

        public MailItem PendingGiftPopup
        {
            get
            {
                foreach (var m in items) if (m.HasGift && !m.giftPopupShown) return m;
                return null;
            }
        }

        // ============================================================
        //  TẢI / ÁP
        // ============================================================

        /// <summary>GET /v1/mail (màn Loading). done(true) = có danh sách; done(false) = chưa tải được (hộp MẤT KẾT NỐI).</summary>
        public void Load(Action<bool> done)
        {
            GameApi.GetMail(r =>
            {
                if (r.Stale || r.Global) return;   // đã đổi tài khoản / đang về màn Loading
                if (r.Ok && r.Mail != null)
                {
                    if (Apply(r.Mail, ServerState.Read.rev, force: true)) { done(true); return; }
                    done(false);
                    return;
                }
                if (r.Http == 401 && r.Code == "deleted") { ServerState.Gone(); return; }   // 401 khác (vé / khoá Google lỗi tạm) = lỗi thường, THỬ LẠI được
                Debug.LogWarning($"[Mail] Chưa tải được hộp thư: HTTP {r.Http} {r.Code} — {ServerConfig.Label}");
                done(false);
            });
        }

        /// <summary>
        /// Áp danh sách thư máy chủ trả. <paramref name="stateRev"/> là rev của state cùng trả lời: nhỏ hơn bản đang giữ thì bỏ (trả lời
        /// muộn của lệnh cũ). false = danh sách sai dạng (đã log).
        /// </summary>
        public bool Apply(JArray list, int stateRev, bool force = false)
        {
            if (!force && stateRev < mailRev) return true;
            var parsed = new List<MailItem>();
            try { foreach (var t in list) parsed.Add(Parse(t)); }
            catch (Exception e)
            {
                Debug.LogError($"[Mail] Hộp thư máy chủ sai dạng: {e.Message}");
                return false;
            }
            foreach (var m in parsed)
            {
                if (pendingRead.Contains(m.id)) m.read = true;
                if (pendingShown.Contains(m.id)) m.giftPopupShown = true;
            }
            mailRev = stateRev;
            items.Clear();
            items.AddRange(parsed);
            Changed?.Invoke();
            return true;
        }

        /// <summary>Đăng xuất / đổi tài khoản: bỏ thư của tài khoản cũ.</summary>
        public void Clear()
        {
            items.Clear();
            pendingRead.Clear();
            pendingShown.Clear();
            mailRev = -1;   // không phát Changed: xem ServerState.Clear
        }

        private static MailItem Parse(JToken t)
        {
            var paras = new List<string>();
            foreach (var p in (JArray)t["paragraphs"]) paras.Add((string)p);
            return new MailItem
            {
                id = (string)t["id"], kind = (string)t["kind"], subject = (string)t["subject"], sender = (string)t["sender"],
                date = (string)t["date"], paragraphs = paras.ToArray(), ngoc = (int)t["ngoc"],
                provider = (AuthProvider)Enum.Parse(typeof(AuthProvider), (string)t["provider"]),
                read = (bool)t["read"], claimed = (bool)t["claimed"], giftPopupShown = (bool)t["popupShown"],
            };
        }

        // ============================================================
        //  THAO TÁC
        // ============================================================

        public void MarkRead(string id)
        {
            var m = Find(id);
            if (m == null || m.read) return;
            m.read = true;
            pendingRead.Add(id);
            Changed?.Invoke();
            CommandRunner.RunQuiet("mailRead", new JObject { ["id"] = id }, ok => { if (ok) pendingRead.Remove(id); });   // lỗi thì giữ cờ (đã log) — bỏ cờ sẽ làm thư hiện lại là chưa đọc khi thư tải lại (04/12)
        }

        public void MarkGiftPopupShown(string id)
        {
            var m = Find(id);
            if (m == null || m.giftPopupShown) return;
            m.giftPopupShown = true;
            pendingShown.Add(id);
            Changed?.Invoke();
            CommandRunner.RunQuiet("mailPopupShown", new JObject { ["id"] = id }, ok => { if (ok) pendingShown.Remove(id); });   // lỗi thì giữ cờ (đã log) — bỏ cờ sẽ làm pop-up quà hiện lại khi thư tải lại
        }

        public void Claim(string id, Action<bool> done)
        {
            var m = Find(id);
            if (m == null || !m.HasGift || m.claimed) { done?.Invoke(false); return; }
            CommandRunner.Run("mailClaim", new JObject { ["id"] = id }, r => { ReloadAfterFail(r); done?.Invoke(r.Ok); });
        }

        public void Delete(string id, Action<bool> done)
        {
            if (Find(id) == null) { done?.Invoke(false); return; }
            CommandRunner.Run("mailDelete", new JObject { ["id"] = id }, r => { ReloadAfterFail(r); done?.Invoke(r.Ok); });
        }

        /// <summary>
        /// Lệnh thư bị từ chối vì nghiệp vụ (alreadyClaimed, invalid mailId, locked…): CommandRunner chỉ tải lại STATE, còn danh sách
        /// thư trên máy đã lệch với máy chủ → tải lại luôn hộp thư (Changed làm màn Hộp thư vẽ lại). "busy" = lệnh chưa được gửi, bỏ qua.
        /// </summary>
        private void ReloadAfterFail(CmdResult r)
        {
            if (r.Ok || r.Code == "busy") return;
            Load(ok => { if (!ok) Debug.LogWarning("[Mail] Không tải lại được hộp thư sau lệnh bị từ chối."); });
        }

        private MailItem Find(string id)
        {
            foreach (var m in items) if (m.id == id) return m;
            return null;
        }
    }
}
