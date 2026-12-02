using System.Collections;
using Coinpybara.Account;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước BẮT BUỘC của màn Loading sau khi có phiên đăng nhập (01/12/2026): nhận phiên máy (<see cref="SessionLink"/> —
    /// mỗi tài khoản một máy, đẩy máy khác ra), rồi tải hồ sơ lưu hộ trên máy chủ
    /// (<see cref="CloudSave.Load"/>) TRƯỚC khi chọn scene đích — còn phải Hướng dẫn hay không đọc từ hồ sơ.
    /// <see cref="Failed"/> → hộp MẤT KẾT NỐI (chung với giờ máy chủ / đăng nhập), THỬ LẠI gọi <see cref="Retry"/>.
    /// </summary>
    public class CloudSaveStep : ILoadStep
    {
        private readonly bool allowMigrate;

        public float Progress { get; private set; }
        public bool Done { get; private set; }
        /// <summary>Lần tải vừa rồi hỏng (mất mạng / máy chủ lỗi) — chờ THỬ LẠI.</summary>
        public bool Failed { get; private set; }

        /// <param name="allowMigrate">Phiên đăng nhập có sẵn lúc mở game (xem <see cref="CloudSave.Load"/>).</param>
        public CloudSaveStep(bool allowMigrate) => this.allowMigrate = allowMigrate;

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
            string me = GameServices.Account.PlayerId;
            // Nhận phiên máy TRƯỚC (mỗi tài khoản một máy — SessionLink): máy khác đang dùng tài khoản bị đẩy ra, không ghi đè
            // hồ sơ trong lúc máy này tải.
            if (SessionLink.ReadyFor(me)) LoadProfile(me);
            else SessionLink.Claim(ok =>
            {
                if (!ok) { Failed = true; return; }
                LoadProfile(me);
            });
        }

        private void LoadProfile(string me)
        {
            if (CloudSave.Loaded) { Finish(); return; }
            CloudSave.Load(me, allowMigrate, ok =>
            {
                if (!ok) { Failed = true; return; }
                Finish();
            });
        }

        private void Finish()
        {
            Progress = 1f;
            Done = true;
        }
    }
}
