// Firebase Analytics + Crashlytics của app (Docs/KeHoach_ThongKe.md, Đợt 5).
// Chỉ chạy trên Android / iOS; Editor và bản Windows: mọi hàm ở đây không làm gì (kế hoạch: Firebase tắt ở Editor / Windows).
// Không bao giờ ném lỗi vào code game: mọi lời gọi Firebase bọc try/catch, lỗi chỉ ghi cảnh báo.
#if !UNITY_EDITOR && (UNITY_ANDROID || UNITY_IOS)
#define COINPYBARA_ANALYTICS
#endif

using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Analytics
{
    /// <summary>
    /// Chỗ duy nhất app gọi Firebase Analytics / Crashlytics.
    /// <see cref="Start"/> được FirebaseAccountService gọi sau lần kiểm tra phụ thuộc Firebase (đã có sẵn) báo Available;
    /// các lời gọi tới sớm hơn (màn Loading) được xếp hàng rồi chạy ngay khi Firebase sẵn sàng.
    /// </summary>
    public static class GameAnalytics
    {
#if COINPYBARA_ANALYTICS
        /// <summary>Hàng đợi tối đa bao nhiêu lời gọi trước khi Firebase sẵn sàng (quá thì bỏ cái cũ nhất).</summary>
        private const int MaxQueued = 32;

        private static bool ready;
        private static readonly Queue<Action> queue = new Queue<Action>();

        private static void Run(string what, Action call)
        {
            if (!ready)
            {
                if (queue.Count >= MaxQueued) queue.Dequeue();
                queue.Enqueue(() => Safe(what, call));
                return;
            }
            Safe(what, call);
        }

        private static void Safe(string what, Action call)
        {
            try { call(); }
            catch (Exception e) { Debug.LogWarning($"[Analytics] {what} lỗi: {e.Message}"); }
        }
#endif

        /// <summary>Bật Analytics + Crashlytics. Gọi một lần sau khi Firebase đã có đủ phụ thuộc (gọi lại thì bỏ qua).</summary>
        public static void Start()
        {
#if COINPYBARA_ANALYTICS
            if (ready) return;
            try
            {
                global::Firebase.Analytics.FirebaseAnalytics.SetAnalyticsCollectionEnabled(true);
                global::Firebase.Crashlytics.Crashlytics.ReportUncaughtExceptionsAsFatal = true;
                ready = true;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"[Analytics] Không bật được Analytics / Crashlytics: {e.Message}");
                return;
            }
            while (queue.Count > 0) queue.Dequeue()();
#endif
        }

        /// <summary>
        /// Gắn người chơi đang đăng nhập: uid Firebase cho Analytics + Crashlytics, ID hiển thị "1234-5678" (Cài đặt) làm
        /// khoá tuỳ chỉnh <c>player_id</c> của Crashlytics — để biết ai bị văng.
        /// </summary>
        public static void SetUser(string uid, string playerId)
        {
#if COINPYBARA_ANALYTICS
            if (string.IsNullOrEmpty(uid)) { ClearUser(); return; }
            Run("SetUser", () =>
            {
                global::Firebase.Analytics.FirebaseAnalytics.SetUserId(uid);
                global::Firebase.Crashlytics.Crashlytics.SetUserId(uid);
                global::Firebase.Crashlytics.Crashlytics.SetCustomKey("player_id", playerId ?? string.Empty);
            });
#endif
        }

        /// <summary>Đăng xuất / xoá tài khoản: bỏ gắn người chơi.</summary>
        public static void ClearUser()
        {
#if COINPYBARA_ANALYTICS
            Run("ClearUser", () =>
            {
                global::Firebase.Analytics.FirebaseAnalytics.SetUserId(null);
                global::Firebase.Crashlytics.Crashlytics.SetUserId(string.Empty);
                global::Firebase.Crashlytics.Crashlytics.SetCustomKey("player_id", string.Empty);
            });
#endif
        }

        /// <summary>
        /// Một màn / pop-up vừa hiện: sự kiện <c>screen_view</c>. <paramref name="name"/> viết thường kiểu snake_case, ổn định
        /// (vd. "main_menu", "shop", "settings"); screen_class là tên scene đang chạy.
        /// </summary>
        public static void Screen(string name)
        {
#if COINPYBARA_ANALYTICS
            if (string.IsNullOrEmpty(name)) return;
            Run("Screen " + name, () =>
            {
                string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().name;
                global::Firebase.Analytics.FirebaseAnalytics.LogEvent(
                    global::Firebase.Analytics.FirebaseAnalytics.EventScreenView,
                    new global::Firebase.Analytics.Parameter(global::Firebase.Analytics.FirebaseAnalytics.ParameterScreenName, name),
                    new global::Firebase.Analytics.Parameter(global::Firebase.Analytics.FirebaseAnalytics.ParameterScreenClass, scene));
                global::Firebase.Crashlytics.Crashlytics.Log("screen: " + name);
            });
#endif
        }

        /// <summary>Một bước Hướng dẫn vừa bắt đầu (sự kiện <c>tutorial_step</c>, tham số số nguyên <c>level</c> và <c>step</c>, đếm từ 1).</summary>
        public static void TutorialStep(int level, int step)
        {
#if COINPYBARA_ANALYTICS
            Run("TutorialStep", () =>
                global::Firebase.Analytics.FirebaseAnalytics.LogEvent("tutorial_step",
                    new global::Firebase.Analytics.Parameter("level", (long)level),
                    new global::Firebase.Analytics.Parameter("step", (long)step)));
#endif
        }
    }
}
