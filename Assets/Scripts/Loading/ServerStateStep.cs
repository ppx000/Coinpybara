using System.Collections;
using UnityEngine;
using Coinpybara.Account;
using Coinpybara.Mail;
using Coinpybara.Net;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước BẮT BUỘC của màn Loading sau khi có phiên đăng nhập (máy chủ giữ dữ liệu — Đợt 5–6): nhận phiên máy
    /// (<see cref="SessionLink"/> — mỗi tài khoản một máy, đẩy máy khác ra), rồi tải state (<see cref="ServerState.Load"/>: GET /v1/state,
    /// chưa có thì POST /v1/account/init) và hộp thư (GET /v1/mail) TRƯỚC khi chọn scene đích — còn phải Hướng dẫn hay không đọc từ state.
    /// Chạy MỖI lần vào Loading (vào ván, về menu sau ván…): ván làm đổi state phía máy chủ, và lần tải đầu mỗi ngày giờ Việt Nam là
    /// lúc máy chủ ghi ngày ghé. <see cref="Failed"/> → hộp MẤT KẾT NỐI (chung với giờ máy chủ / đăng nhập), THỬ LẠI gọi <see cref="Retry"/>.
    /// Tài khoản đã bị xoá / vé hỏng: <see cref="ServerState"/> đăng xuất rồi nạp lại Loading (màn Đăng nhập); lời từ chối chung
    /// (bị đẩy ra, bảo trì…): ServerRefusal đã đưa về Loading — bước chỉ dừng im.
    /// init chỉ chạy được ở đây vì tới bước này tài khoản đã xong màn Đặt tên (LoadingScreenController chỉ tạo bước khi
    /// <c>!needsProfile</c>, hoặc sau màn Đăng nhập — LoginScreen kết thúc sau màn Đặt tên).
    /// </summary>
    public class ServerStateStep : ILoadStep
    {
        public float Progress { get; private set; }
        public bool Done { get; private set; }
        /// <summary>Lần tải vừa rồi hỏng (mất mạng / máy chủ lỗi) — chờ THỬ LẠI.</summary>
        public bool Failed { get; private set; }

        public IEnumerator Run()
        {
            Ask();
            while (!Done) yield return null;
        }

        public void Retry()
        {
            if (Done || !Failed) return;
            Ask();
        }

        private void Ask()
        {
            Failed = false;
            // Nhận phiên máy TRƯỚC (mỗi tài khoản một máy — SessionLink): máy khác đang dùng tài khoản bị đẩy ra.
            if (SessionLink.ReadyFor(GameServices.Account.PlayerId)) LoadState();
            else SessionLink.Claim(ok =>
            {
                if (!ok) { Failed = true; return; }
                LoadState();
            });
        }

        private void LoadState()
        {
            ServerState.Load(status =>
            {
                switch (status)
                {
                    case ServerState.LoadStatus.Ok: LoadMail(); break;
                    case ServerState.LoadStatus.Failed: Failed = true; break;
                    // Gone / Refused / Stale: scene đang được nạp lại — dừng im.
                }
            });
        }

        private void LoadMail()
        {
            (GameServices.Mail as ServerMailService)?.Load(ok =>
            {
                if (!ok) { Failed = true; return; }
                CatchUpLinkGift();
                Progress = 1f;
                Done = true;
            });
        }

        /// <summary>
        /// Quà liên kết có thể mất nếu lần POST /v1/account/linked lúc liên kết bị hỏng (FirebaseAccountService.NotifyLinked chỉ ghi log):
        /// tài khoản KHÔNG phải khách mà state còn <c>giftGiven == false</c> → gọi lại MỘT lần (máy chủ chỉ tặng một lần trong đời).
        /// Không chờ trả lời (Loading không bị giữ); trả lời tới sau thì áp state + hộp thư như lúc liên kết.
        /// </summary>
        private void CatchUpLinkGift()
        {
            if (linkGiftAsked || GameServices.Account.IsGuest || ServerState.Read.giftGiven) return;
            linkGiftAsked = true;
            GameApi.Linked(r =>
            {
                if (r.Ok && !r.Stale && r.State != null)
                {
                    ServerState.ApplyCommand(r);
                    if (r.Mail != null) (GameServices.Mail as ServerMailService)?.Apply(r.Mail, (int)r.State["rev"]);
                }
                else if (!r.Stale && !r.Global)
                    Debug.LogWarning($"[ServerState] Quà liên kết bù: POST /v1/account/linked chưa được ({r.Http} {r.Code}) — {ServerConfig.Label}.");
            });
        }

        private bool linkGiftAsked;
    }
}
