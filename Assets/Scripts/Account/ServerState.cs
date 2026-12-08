using System;
using System.Collections.Generic;
using Newtonsoft.Json.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Coinpybara.Net;

namespace Coinpybara.Account
{
    /// <summary>
    /// Bản chụp state của tài khoản đang đăng nhập — máy chủ giữ dữ liệu (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 5): Quýt, Ngọc, đồ,
    /// trang bị, nhiệm vụ, thành tựu, Hướng dẫn… Chỉ nằm trong bộ nhớ (không lưu đĩa), app chỉ ĐỌC (<see cref="Coinpybara.Tutorial.PlayerProfile"/>);
    /// muốn đổi thì gửi lệnh (<see cref="CommandRunner"/>) rồi áp state máy chủ trả về.
    ///
    /// Quy tắc áp bản chụp:
    ///   • GET /v1/state, POST /v1/account/init (<see cref="Load"/>): ghi đè.
    ///   • Trả lời lệnh: chỉ áp khi <c>state.rev</c> MỚI HƠN bản đang giữ — theo rev của state, KHÔNG theo trường rev ngoài của trả lời
    ///     (gửi lại cùng reqId thì máy chủ trả rev cũ của lệnh nhưng state HIỆN TẠI).
    ///   • Mọi trả lời gắn (lượt đăng nhập, tài khoản) lúc gửi; về muộn khi đã đổi → bỏ (<see cref="ApiReply.Stale"/>, lỗi #3).
    ///   • <see cref="Clear"/> (đăng xuất, đổi tài khoản, bị đẩy ra, xoá tài khoản): xoá bản chụp + tăng <see cref="Epoch"/>.
    /// Duy nhất "cập nhật trước" là chữ MỚI của món (<see cref="MarkSeenLocal"/>): vẽ ngay, gửi lệnh <c>seen</c> gom ~0,5 s sau.
    /// </summary>
    public static class ServerState
    {
        public enum LoadStatus
        {
            Ok,
            /// <summary>Không tới được máy chủ / máy chủ lỗi — hộp MẤT KẾT NỐI, THỬ LẠI.</summary>
            Failed,
            /// <summary>Tài khoản đã bị xoá / vé không còn hiệu lực: đã đăng xuất + về màn Loading.</summary>
            Gone,
            /// <summary>Lời từ chối chung (bị đẩy ra, bảo trì…): ServerRefusal đã đưa về màn Loading, bước dừng im.</summary>
            Refused,
            /// <summary>Đã đổi tài khoản giữa chừng — bỏ.</summary>
            Stale,
        }

        private const float SeenDelay = 0.5f;
        private const int SeenPerCommand = 64;

        private static PlayerState current;
        private static readonly PlayerState Empty = new PlayerState();
        private static bool warnedEmpty;

        /// <summary>Tăng mỗi lần <see cref="Clear"/> — một "lượt đăng nhập".</summary>
        public static int Epoch { get; private set; }

        /// <summary>Có bản chụp của tài khoản đang đăng nhập.</summary>
        public static bool Has => current != null;

        /// <summary>Mã tài khoản đang đăng nhập (Firebase uid). Rỗng = chưa đăng nhập.</summary>
        public static string CurrentUid => GameServices.Account?.AuthUid ?? GameServices.Account?.PlayerId ?? string.Empty;

        /// <summary>Bản chụp thay đổi (áp trả lời, chữ MỚI tắt). Chỉ MainMenuController nghe; Cửa hàng / Nhân vật / Kho đồ tự vẽ lại sau lệnh.</summary>
        public static event Action ProfileChanged;

        /// <summary>
        /// Bản chụp để ĐỌC. Chưa có (mở thẳng một scene trong Editor, không qua màn Loading) thì trả bản trống và báo lỗi MỘT lần —
        /// không bịa dữ liệu.
        /// </summary>
        public static PlayerState Read
        {
            get
            {
                if (current != null) return current;
                if (!warnedEmpty)
                {
                    warnedEmpty = true;
                    Debug.LogError("[ServerState] Chưa tải state từ máy chủ — Quýt, Ngọc, đồ… đọc ra trống. " +
                                   "Vào game qua scene Loading (bước tải state), đừng mở thẳng scene khác.");
                }
                return Empty;
            }
        }

        // ============================================================
        //  TẢI (màn Loading)
        // ============================================================

        /// <summary>
        /// Tải state: GET /v1/state; chưa có (404 noState) thì POST /v1/account/init tạo mới — tài khoản đến đây đã xong màn Đặt tên.
        /// Lần GET đầu mỗi ngày giờ Việt Nam máy chủ còn ghi ngày ghé + làm mới nhiệm vụ Hằng ngày.
        /// </summary>
        public static void Load(Action<LoadStatus> done)
        {
            GameApi.GetState(r =>
            {
                if (r.Ok) { var s = Take(r); freshFromLoad = s == LoadStatus.Ok; done(s); return; }
                if (r.Stale) { done(LoadStatus.Stale); return; }
                if (r.Global) { done(LoadStatus.Refused); return; }
                if (r.Http == 404 && r.Code == "noState")
                {
                    Debug.Log("[ServerState] Tài khoản chưa có state — tạo mới (POST /v1/account/init).");
                    GameApi.InitAccount(i =>
                    {
                        if (i.Ok) { var s = Take(i); freshFromLoad = s == LoadStatus.Ok; done(s); return; }
                        done(Failure(i, "init"));
                    });
                    return;
                }
                done(Failure(r, "state"));
            });
        }

        private static bool freshFromLoad;

        /// <summary>
        /// true nếu bản chụp vừa được <see cref="Load"/> (màn Loading) mà màn hình chính chưa đón — đọc xong thì hạ cờ.
        /// Màn hình chính vào sau ván (không qua Loading) thì cờ đã hạ → tự tải lại state để Hồ sơ có số ván mới (user chốt 06/12/2026, lỗi L8).
        /// </summary>
        public static bool TakeFreshFromLoad()
        {
            bool v = freshFromLoad;
            freshFromLoad = false;
            return v;
        }

        private static LoadStatus Take(ApiReply r)
        {
            if (r.Stale) return LoadStatus.Stale;
            if (r.State == null) { Debug.LogError("[ServerState] Máy chủ trả thiếu state."); return LoadStatus.Failed; }
            try { Set(PlayerState.Parse(r.State)); }
            catch (Exception e)
            {
                Debug.LogError($"[ServerState] State máy chủ sai dạng: {e.Message}");
                return LoadStatus.Failed;
            }
            return LoadStatus.Ok;
        }

        private static LoadStatus Failure(ApiReply r, string what)
        {
            if (r.Stale) return LoadStatus.Stale;
            if (r.Global) return LoadStatus.Refused;
            // Chỉ 'deleted' mới đăng xuất; 401 khác (vé hết hạn, máy chủ trục trặc) là Failed → MẤT KẾT NỐI + THỬ LẠI (rà 04/12 lỗi 2).
            if (r.Deleted)
            {
                Debug.LogWarning($"[ServerState] Tài khoản đã bị xoá trên máy chủ ({what}) — đăng xuất, về màn Loading.");
                Gone();
                return LoadStatus.Gone;
            }
            Debug.LogWarning($"[ServerState] Chưa tải được ({what}): HTTP {r.Http} {r.Code} — {ServerConfig.Label}");
            return LoadStatus.Failed;
        }

        /// <summary>Tài khoản không còn (đã xoá / vé hỏng): đăng xuất rồi nạp lại màn Loading → màn Đăng nhập.</summary>
        public static void Gone()
        {
            GameServices.Account.Logout();
            Clear();
            SceneManager.LoadScene(SessionLostWatcher.LoadingScene);
        }

        // ============================================================
        //  ÁP BẢN CHỤP
        // ============================================================

        /// <summary>Áp state của trả lời một lệnh (xem quy tắc ở đầu lớp). true = bản chụp đã đổi.</summary>
        public static bool ApplyCommand(ApiReply r)
        {
            if (r.Stale || r.State == null) return false;
            PlayerState parsed;
            try { parsed = PlayerState.Parse(r.State); }
            catch (Exception e)
            {
                Debug.LogError($"[ServerState] State trong trả lời lệnh sai dạng: {e.Message}");
                return false;
            }
            if (current != null && parsed.rev <= current.rev) return false;
            Set(parsed);
            return true;
        }

        /// <summary>
        /// Tải lại state lặng lẽ (sau lệnh bị từ chối vì state máy lệch — owned, alreadyClaimed…). Không hộp báo. Khác <see cref="Load"/>:
        /// bản về có rev CŨ HƠN bản đang giữ (một lệnh khác đã áp state mới trong lúc chờ) thì bỏ, không đè lùi (rà 04/12 nghi ngờ 1).
        /// </summary>
        public static void RefreshQuiet(Action done)
        {
            GameApi.GetState(r =>
            {
                if (r.Ok && !r.Stale && !r.Global)
                {
                    long rev = r.State?["rev"] != null && r.State["rev"].Type == JTokenType.Integer ? (long)r.State["rev"] : -1;
                    if (current != null && rev >= 0 && rev < current.rev)
                        Debug.Log($"[ServerState] Bỏ state làm mới (rev {rev}) — đang giữ bản mới hơn (rev {current.rev}).");
                    else Take(r);
                }
                else if (!r.Ok && !r.Stale && !r.Global) Debug.LogWarning($"[ServerState] Chưa làm mới được state: HTTP {r.Http} {r.Code}");
                done?.Invoke();
            });
        }

        private static void Set(PlayerState s)
        {
            current = s;
            warnedEmpty = false;
            // Máy chủ đã xác nhận các món này đã xem (hoặc không còn MỚI): bỏ khỏi tập chờ.
            pendingSeen.IntersectWith(s.unseen);
            ProfileChanged?.Invoke();
        }

        /// <summary>Đăng xuất / đổi tài khoản / bị đẩy ra / xoá tài khoản: bỏ bản chụp, mọi trả lời đang bay thành "muộn".</summary>
        public static void Clear()
        {
            Epoch++;
            current = null;
            warnedEmpty = false;
            pendingSeen.Clear();
            seenQueue.Clear();
            seenScheduled = false;
            (GameServices.Mail as Coinpybara.Mail.ServerMailService)?.Clear();
            // Không phát ProfileChanged: tài khoản đã đi, mọi màn đang hiện sắp bị thay (về Loading) — vẽ lại lúc này chỉ đọc state trống.
        }

        // ============================================================
        //  CHỮ "MỚI" — cập nhật trước, gửi sau
        // ============================================================

        private static readonly HashSet<string> pendingSeen = new HashSet<string>();
        private static readonly List<string> seenQueue = new List<string>();
        private static bool seenScheduled;

        /// <summary>Món còn nhãn MỚI (máy chủ nói chưa xem, và mình chưa bấm xem).</summary>
        public static bool IsUnseen(string id) => current != null && current.unseen.Contains(id) && !pendingSeen.Contains(id);

        /// <summary>Đã bấm xem món: tắt nhãn MỚI ngay, gom vài id rồi gửi lệnh <c>seen</c> (không vòng chờ, lỗi chỉ ghi log).</summary>
        public static void MarkSeenLocal(string id)
        {
            if (!IsUnseen(id)) return;
            pendingSeen.Add(id);
            seenQueue.Add(id);
            ProfileChanged?.Invoke();
            if (seenScheduled) return;
            seenScheduled = true;
            int epoch = Epoch;
            ServiceRunner.After(SeenDelay, () => FlushSeen(epoch));
        }

        private static void FlushSeen(int epoch)
        {
            if (epoch != Epoch) return;
            seenScheduled = false;
            if (seenQueue.Count == 0) return;
            var ids = seenQueue.ToArray();
            seenQueue.Clear();
            for (int i = 0; i < ids.Length; i += SeenPerCommand)
            {
                var chunk = new JArray();
                for (int k = i; k < Math.Min(ids.Length, i + SeenPerCommand); k++) chunk.Add(ids[k]);
                var sent = (JArray)chunk.DeepClone();
                CommandRunner.RunQuiet("seen", new JObject { ["ids"] = chunk }, ok =>
                {
                    if (epoch != Epoch) return;
                    foreach (var t in sent) pendingSeen.Remove((string)t);
                    if (!ok) ProfileChanged?.Invoke();   // máy chủ chưa nhận: nhãn MỚI hiện lại tới khi tải state lần sau
                });
            }
        }
    }
}
