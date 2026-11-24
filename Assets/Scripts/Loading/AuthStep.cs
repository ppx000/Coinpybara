using System.Collections;
using Coinpybara.Account;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Bước xác thực của màn Loading (HANDOFF Đăng nhập mục 3.1): hỏi <see cref="IAccountService.ResumeSession"/>.
    /// Chạy ngầm từ đầu; LoadingScreenController đọc <see cref="Result"/> khi thanh tới mốc đăng nhập.
    /// Mất mạng / bảo trì: THỬ LẠI gọi <see cref="Retry"/>.
    /// </summary>
    public class AuthStep : ILoadStep
    {
        public float Progress { get; private set; }
        public bool Done { get; private set; }
        public AuthResult Result { get; private set; }

        public IEnumerator Run()
        {
            Start();
            while (!Done) yield return null;
        }

        public void Retry()
        {
            Done = false;
            Progress = 0f;
            Start();
        }

        private void Start()
        {
            GameServices.Account.ResumeSession(r =>
            {
                Result = r;
                Progress = 1f;
                Done = true;
            });
        }
    }
}
