using UnityEditor;
using UnityEngine;
using Coinpybara.Net;

namespace Coinpybara.EditorTools
{
    /// <summary>
    /// Menu Coinpybara ▸ Máy chủ ▸ Thật / Trên máy (npm run dev) — chọn máy chủ khi bấm Play trong Editor
    /// (user chốt 29/11/2026: mặc định máy chủ thật). Lưu trong EditorPrefs của máy này; bản build luôn dùng máy chủ thật.
    /// "Trên máy": mở terminal ở Server/worker, chạy npm run dev (cần file .dev.vars có DEV_AUTH=1) trước khi bấm Play.
    /// </summary>
    internal static class ServerMenu
    {
        private const string Real = "Coinpybara/Máy chủ/Thật";
        private const string Local = "Coinpybara/Máy chủ/Trên máy (npm run dev)";

        [MenuItem(Real, false, 140)]
        private static void UseReal()
        {
            EditorPrefs.SetBool(ServerConfig.EditorPrefKey, false);
            Debug.Log($"<color=#FFB347>[Máy chủ]</color> Bấm Play sẽ nối {ServerConfig.Label}.");
        }

        [MenuItem(Real, true)]
        private static bool UseRealCheck()
        {
            UnityEditor.Menu.SetChecked(Real, !ServerConfig.UseLocal);
            return true;
        }

        [MenuItem(Local, false, 141)]
        private static void UseLocal()
        {
            EditorPrefs.SetBool(ServerConfig.EditorPrefKey, true);
            Debug.Log($"<color=#FFB347>[Máy chủ]</color> Bấm Play sẽ nối {ServerConfig.Label}");
        }

        [MenuItem(Local, true)]
        private static bool UseLocalCheck()
        {
            UnityEditor.Menu.SetChecked(Local, ServerConfig.UseLocal);
            return true;
        }
    }
}
