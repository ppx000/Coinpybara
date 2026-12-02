using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// Góp ý giả (HANDOFF Cài đặt mục 7): ghi Debug.Log và nối vào file feedback.txt trong persistentDataPath — nằm trên máy
    /// người chơi, chưa gửi đi đâu. Thông tin máy: phiên bản game, loại máy, hệ điều hành.
    /// (Tách khỏi LocalAccountService khi bỏ bản giả tài khoản, 02/12/2026.)
    /// </summary>
    public class LocalFeedbackService : IFeedbackService
    {
        public void Send(FeedbackType type, string text, bool attachDeviceInfo)
        {
            var sb = new StringBuilder();
            sb.Append('[').Append(DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")).Append("] ").Append(type).AppendLine();
            if (attachDeviceInfo)
                sb.Append("Phiên bản ").Append(Application.version)
                  .Append(" · ").Append(SystemInfo.deviceModel)
                  .Append(" · ").Append(SystemInfo.operatingSystem).AppendLine();
            sb.AppendLine(text).AppendLine();

            string path = Path.Combine(Application.persistentDataPath, "feedback.txt");
            Debug.Log($"[Feedback] {sb}(ghi vào {path})");
            try { File.AppendAllText(path, sb.ToString(), Encoding.UTF8); }
            catch (Exception e) { Debug.LogError($"[Feedback] Không ghi được {path}: {e.Message}"); }
        }
    }
}
