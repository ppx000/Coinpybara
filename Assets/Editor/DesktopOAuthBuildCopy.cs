using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Coinpybara.Account;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Build bản Windows (Đợt 4, 30/11/2026): chép <c>Assets/Config/GoogleDesktopOAuth.json</c> (OAuth client Desktop của Google)
    /// vào thư mục dữ liệu &lt;tên exe&gt;_Data của bản build — DesktopOAuth đọc ở đó (Application.dataPath). File nằm ngoài
    /// Resources nên Unity không đóng vào bất kỳ bản build nào, APK Android không còn chứa nó. Chỉ chạy khi build Standalone
    /// Windows (32 / 64 bit); bản Mac / Linux chưa chép (bấm Google trên đó sẽ báo thiếu file). Thiếu file nguồn thì dừng build.
    /// Tự chạy khi build, không có menu.
    /// </summary>
    internal class DesktopOAuthBuildCopy : IPostprocessBuildWithReport
    {
        public int callbackOrder => 0;

        public void OnPostprocessBuild(BuildReport report)
        {
            var target = report.summary.platform;
            if (target != BuildTarget.StandaloneWindows && target != BuildTarget.StandaloneWindows64) return;

            string src = Path.Combine(Application.dataPath, DesktopOAuth.GoogleClientEditorFolder, DesktopOAuth.GoogleClientFile);
            if (!File.Exists(src))
                throw new BuildFailedException($"[DesktopOAuthBuildCopy] Thiếu {src} — tải OAuth client Desktop app từ Google Cloud, " +
                                               "đổi tên GoogleDesktopOAuth.json, đặt vào Assets/Config/ (walkthrough Phụ lục 41).");

            string exe = report.summary.outputPath;
            string dataDir = Path.Combine(Path.GetDirectoryName(exe) ?? string.Empty, Path.GetFileNameWithoutExtension(exe) + "_Data");
            if (!Directory.Exists(dataDir))
                throw new BuildFailedException($"[DesktopOAuthBuildCopy] Không thấy thư mục dữ liệu của bản build: {dataDir}");

            string dst = Path.Combine(dataDir, DesktopOAuth.GoogleClientFile);
            File.Copy(src, dst, true);
            Debug.Log($"[DesktopOAuthBuildCopy] Đã chép {DesktopOAuth.GoogleClientFile} vào {dataDir}.");
        }
    }
}
