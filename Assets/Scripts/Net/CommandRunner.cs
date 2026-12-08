using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Mail;
using Coinpybara.UI;

namespace Coinpybara.Net
{
    /// <summary>Kết quả một lệnh đã xử lý xong. Lỗi nghiệp vụ đã được <see cref="CommandRunner"/> báo (hoặc nằm trong <c>silentCodes</c> của người gọi).</summary>
    public sealed class CmdResult
    {
        public bool Ok;
        /// <summary>Mã lỗi (insufficient, owned, notActive…) khi không Ok.</summary>
        public string Code = string.Empty;
        /// <summary>Phần <c>result</c> của lệnh (Rung Cây: danh sách lượt quay…); null nếu không có.</summary>
        public JToken Result;
    }

    /// <summary>
    /// Chạy một lệnh gửi máy chủ (POST /v1/cmd/&lt;lệnh&gt;) kèm giao diện chờ — nơi DUY NHẤT mua / nhận / quay / trang bị đi qua:
    ///   • Khoá cả app (<see cref="Busy"/>) + <see cref="WaitCover"/> (mờ + vòng xoay sau 0,4 s) tới khi có trả lời; KHÔNG cập nhật trước.
    ///   • Mất mạng / máy chủ lỗi: hộp MẤT KẾT NỐI, THỬ LẠI gửi lại đúng lệnh với CÙNG reqId (máy chủ trả kết quả cũ nếu lần trước đã
    ///     làm, nên không bị tính hai lần). Thử lại mà vẫn hỏng thì báo nhanh "Vẫn chưa có mạng" (như màn Đăng nhập).
    ///   • Thành công: áp state (và hộp thư nếu có) rồi gọi <c>done</c>. Lỗi nghiệp vụ: tải lại state cho khớp (priceChanged / notActive: tải lại cả cấu hình máy chủ) rồi báo nhanh (chữ ở
    ///     <see cref="MessageFor"/>), rồi vẫn gọi <c>done</c> với Ok = false để màn vẽ lại. Lời từ chối chung (bị đẩy ra, bảo trì…) và
    ///     đổi tài khoản giữa chừng: dừng im lặng, không gọi <c>done</c> (app đang về màn Loading).
    /// </summary>
    public static class CommandRunner
    {
        public const string OfflineAgainText = "Vẫn chưa có mạng";
        public const string OwnedText = "Bạn đã có món này rồi";
        public const string PriceChangedText = "Giá món này vừa đổi";
        public const string LimitText = "Số dư đã đầy, chưa nhận thêm được";
        public const string TooManyText = "Thao tác quá nhanh, vui lòng thử lại sau ít phút";
        public const string TopUpDisabledText = "Nạp Ngọc — sắp ra mắt!";
        public const string NoQuytText = "Không đủ Quýt";
        public const string TutorialRequiredText = "Hãy hoàn thành Hướng dẫn trước khi chơi online nhé";

        /// <summary><c>notReady</c> của tutorialComplete: thử lại sau ngần này giây…</summary>
        private const float NotReadyEvery = 0.3f;
        /// <summary>… tối đa ngần này giây rồi coi như mất mạng.</summary>
        private const float NotReadyMax = 5f;

        /// <summary>Lệnh đang giữ khoá (chờ trả lời, hoặc chờ người chơi bấm THỬ LẠI). null = rảnh.</summary>
        private static Call active;

        /// <summary>Đang có một lệnh chờ trả lời — mọi nút gửi lệnh khác không được nhận bấm.</summary>
        public static bool Busy => active != null;

        /// <summary>
        /// Gửi lệnh có vòng chờ. <paramref name="silentCodes"/>: mã lỗi người gọi tự báo (vd spin: insufficient, notActive) — không
        /// hiện báo nhanh chung. <paramref name="retryNotReady"/>: tutorialComplete — máy chủ chưa có kết quả ván thì hỏi lại.
        /// </summary>
        public static void Run(string op, JObject args, Action<CmdResult> done, string[] silentCodes = null, bool retryNotReady = false)
        {
            if (active != null)
            {
                if (!Abandoned(active))
                {
                    // Chỉ xảy ra khi hai chỗ cùng gửi lệnh (nút bị bấm đôi qua lớp chặn bấm hở): lệnh thứ hai không gửi, báo "không xong" để màn vẽ lại.
                    Debug.LogWarning($"[Lệnh] {op}: đang chờ một lệnh khác — bỏ lệnh này.");
                    done?.Invoke(new CmdResult { Ok = false, Code = "busy" });
                    return;
                }
                Debug.LogWarning($"[Lệnh] {active.op} bị bỏ dở (đổi lượt đăng nhập / hộp MẤT KẾT NỐI đã mất cùng màn cũ) — gỡ khoá để gửi {op}.");
                Finish(active);
            }
            var call = new Call
            {
                op = op, args = args, reqId = GameApi.NewReqId(), done = done, silent = silentCodes,
                retryNotReady = retryNotReady, startedAt = Time.realtimeSinceStartup, epoch = ServerState.Epoch,
            };
            active = call;
            Hold(call);
            Send(call);
        }

        /// <summary>
        /// Lệnh đang giữ khoá không còn ai chờ nó (rà 04/12 lỗi 4): đã đổi lượt đăng nhập (bị đẩy ra, đăng xuất — mọi trả lời của nó
        /// thành "muộn"), hoặc hộp MẤT KẾT NỐI của nó đã mất (scene bị thay — về màn Loading vì bảo trì…) nên không ai bấm THỬ LẠI được.
        /// </summary>
        private static bool Abandoned(Call c)
            => c.epoch != ServerState.Epoch || (c.offered && (c.offerBox == null || !c.offerBox.IsOpen));

        /// <summary>
        /// Lệnh lặng lẽ (không vòng chờ, không khoá): seen, mailRead, mailPopupShown. Lỗi chỉ ghi log. <paramref name="done"/>(ok).
        /// </summary>
        public static void RunQuiet(string op, JObject args, Action<bool> done)
        {
            GameApi.Command(op, args, GameApi.NewReqId(), r =>
            {
                if (r.Stale || r.Global) return;
                if (r.Ok) { Apply(r); done?.Invoke(true); return; }
                Debug.LogWarning($"[Lệnh] {op} chưa gửi được: HTTP {r.Http} {r.Code} {r.Reason}");
                done?.Invoke(false);
            });
        }

        // ============================================================

        private sealed class Call
        {
            public string op, reqId;
            public JObject args;
            public Action<CmdResult> done;
            public string[] silent;
            public bool retryNotReady, retried;
            public float startedAt;
            /// <summary><see cref="ServerState.Epoch"/> lúc bấm.</summary>
            public int epoch;
            /// <summary>Đang giữ một lần <see cref="WaitCover.Hold"/>.</summary>
            public bool holding;
            /// <summary>Đang chờ người chơi bấm THỬ LẠI trên hộp <see cref="offerBox"/>.</summary>
            public bool offered;
            public NoticeDialog offerBox;
        }

        private static void Hold(Call c)
        {
            if (c.holding) return;
            c.holding = true;
            WaitCover.Hold();
        }

        private static void Unhold(Call c)
        {
            if (!c.holding) return;
            c.holding = false;
            WaitCover.Release();
        }

        private static void Send(Call c)
        {
            GameApi.Command(c.op, c.args, c.reqId, r =>
            {
                // Lệnh đã bị gỡ khoá (Abandoned) rồi trả lời mới về: không ai chờ nữa, bỏ.
                if (c != active) { Debug.LogWarning($"[Lệnh] {c.op}: trả lời về sau khi lệnh đã bị bỏ dở — bỏ qua."); return; }
                if (r.Stale || r.Global) { Finish(c); return; }
                if (r.Offline) { Offer(c); return; }
                if (c.retryNotReady && r.Code == "notReady")
                {
                    if (Time.realtimeSinceStartup - c.startedAt < NotReadyMax)
                    {
                        ServiceRunner.After(NotReadyEvery, () => { if (c == active) Send(c); });
                        return;
                    }
                    Debug.LogWarning($"[Lệnh] {c.op}: máy chủ vẫn chưa có kết quả sau {NotReadyMax:0} s — coi như mất mạng.");
                    Offer(c);
                    return;
                }
                if (r.Ok)
                {
                    // Apply ném lỗi (state sai dạng…) vẫn phải gỡ khoá, không thì cả app kẹt (rà 04/12 lỗi 7).
                    try { Apply(r); }
                    finally { Finish(c); }
                    c.done?.Invoke(new CmdResult { Ok = true, Result = r.Result });
                    return;
                }
                Fail(c, r);
            });
        }

        /// <summary>Mất mạng: hộp MẤT KẾT NỐI, THỬ LẠI gửi lại cùng reqId.</summary>
        private static void Offer(Call c)
        {
            Unhold(c);
            var box = NoticeDialog.Instance;
            if (box == null)
            {
                Debug.LogError($"[Lệnh] {c.op}: mất mạng nhưng không có NoticeDialog để báo.");
                Finish(c);
                return;
            }
            if (c.retried) box.Toast(OfflineAgainText);
            c.offered = true;
            c.offerBox = box;
            box.ShowOffline(() =>
            {
                c.offered = false;
                c.offerBox = null;
                if (c != active) return;   // đã bị gỡ khoá trong lúc hộp mở
                c.retried = true;
                c.startedAt = Time.realtimeSinceStartup;
                Hold(c);
                Send(c);
            });
        }

        private static void Fail(Call c, ApiReply r)
        {
            string code = r.Code;
            if (r.Http == 404 && code == "noState")
            {
                Debug.LogWarning($"[Lệnh] {c.op}: máy chủ chưa có state của tài khoản — về màn Loading để tạo.");
                Finish(c);
                SessionLostWatcher.BackToLoading();
                return;
            }
            // 401 khác 'deleted' đã là Offline (hộp MẤT KẾT NỐI) — tới đây chỉ còn tài khoản đã bị xoá (rà 04/12 lỗi 2).
            if (r.Deleted)
            {
                Debug.LogWarning($"[Lệnh] {c.op}: tài khoản đã bị xoá trên máy chủ — đăng xuất, về màn Loading.");
                Finish(c);
                ServerState.Gone();
                return;
            }

            bool silent = c.silent != null && Array.IndexOf(c.silent, code) >= 0;
            string message = silent ? null : MessageFor(c.op, code, r.Reason);
            // State trên máy lệch với máy chủ (đã có món, quà đã nhận, hết sự kiện…): tải lại cho khớp trước khi vẽ lại.
            if (Stale(code))
            {
                // Giá vừa đổi / món ẩn / sự kiện hết: cấu hình trên máy cũng đã cũ — tải lại luôn (Changed vẽ lại các màn đang mở), rồi mới báo.
                bool configStale = code == "priceChanged" || code == "notActive";
                ServerState.RefreshQuiet(() =>
                {
                    if (configStale) GameConfig.Refresh(_ => End(c, code, message));
                    else End(c, code, message);
                });
                return;
            }
            End(c, code, message);
        }

        private static void End(Call c, string code, string message)
        {
            if (c != active) return;   // bị gỡ khoá trong lúc tải lại state
            Finish(c);
            if (!string.IsNullOrEmpty(message)) NoticeDialog.Instance?.Toast(message);
            c.done?.Invoke(new CmdResult { Ok = false, Code = code });
        }

        private static bool Stale(string code)
            => code == "owned" || code == "alreadyClaimed" || code == "notReady" || code == "locked" || code == "notActive"
               || code == "insufficient" || code == "priceChanged" || code == "limit";

        /// <summary>Câu báo nhanh cho một mã lỗi. null = không báo gì (màn tự vẽ lại). Lỗi lạ: ghi log lỗi + câu chung có sẵn.</summary>
        private static string MessageFor(string op, string code, string reason)
        {
            switch (code)
            {
                case "insufficient": return op == "buy" ? NoQuytText : null;   // spin: hộp THIẾU NGỌC của màn Rung Cây
                case "owned": return OwnedText;
                case "priceChanged":
                    // Giá đổi trên trang quản trị đúng lúc bấm mua: chuyện bình thường (không phải lỗi). Đã tải lại cấu hình — màn vẽ lại với giá mới.
                    Debug.LogWarning($"[Lệnh] {op}: giá vừa đổi trên máy chủ ({reason}) — đã tải lại cấu hình.");
                    return PriceChangedText;
                case "limit": return LimitText;
                case "tooMany": return TooManyText;
                case "disabled": return TopUpDisabledText;
                case "alreadyClaimed":
                case "notReady":
                case "notActive":
                    Debug.LogWarning($"[Lệnh] {op}: máy chủ báo {code} — state trên máy đã lệch, đã tải lại.");
                    return null;
                default:
                    Debug.LogError($"[Lệnh] {op}: lỗi {code} {reason}.");
                    return AuthText.FailedText;
            }
        }

        /// <summary>Gỡ khoá của <paramref name="c"/> (không làm gì nếu nó không còn là lệnh đang giữ khoá).</summary>
        private static void Finish(Call c)
        {
            if (c != active) return;
            Unhold(c);
            c.offered = false;
            c.offerBox = null;
            active = null;
        }

        /// <summary>Áp state + hộp thư của một trả lời thành công.</summary>
        private static void Apply(ApiReply r)
        {
            ServerState.ApplyCommand(r);
            if (r.Mail != null) (GameServices.Mail as ServerMailService)?.Apply(r.Mail, r.State != null ? (int)r.State["rev"] : 0);
        }
    }
}
