using UnityEngine;
using Coinpybara.Core;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Rung nhẹ (HANDOFF Cài đặt mục 5.1), chỉ khi bật Rung trong Cài đặt.
    /// Android: VibrationEffect một nhịp ~20 ms (API 26+), máy cũ vibrate(ms); lỗi thì Handheld.Vibrate.
    /// iOS: Handheld.Vibrate (Unity không có kiểu rung nhẹ sẵn). Editor / PC: bỏ qua.
    /// </summary>
    public static class Haptics
    {
        private const long LightMillis = 20;
        private const int HumanSeat = 0;

        public static void Light()
        {
            if (!SettingsService.Vibrate) return;
#if UNITY_ANDROID && !UNITY_EDITOR
            if (!AndroidPulse(LightMillis)) Handheld.Vibrate();
#elif UNITY_IOS && !UNITY_EDITOR
            Handheld.Vibrate();
#endif
        }

#if UNITY_ANDROID && !UNITY_EDITOR
        private static AndroidJavaObject vibrator;
        private static int sdk = -1;

        private static bool AndroidPulse(long ms)
        {
            try
            {
                if (vibrator == null)
                {
                    using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
                    using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
                        vibrator = activity.Call<AndroidJavaObject>("getSystemService", "vibrator");
                    using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
                        sdk = version.GetStatic<int>("SDK_INT");
                }
                if (vibrator == null) return false;
                if (sdk >= 26)
                {
                    using (var effectClass = new AndroidJavaClass("android.os.VibrationEffect"))
                    using (var effect = effectClass.CallStatic<AndroidJavaObject>("createOneShot", ms, -1))   // -1 = DEFAULT_AMPLITUDE
                        vibrator.Call("vibrate", effect);
                }
                else vibrator.Call("vibrate", ms);
                return true;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[Haptics] Rung Android lỗi, dùng Handheld.Vibrate: {e.Message}");
                vibrator = null;
                return false;
            }
        }
#endif

        // ============================================================
        //  TRONG VÁN — ghế 0 (người chơi)
        // ============================================================

        /// <summary>
        /// Gắn rung vào ba thời điểm của ghế 0 (mục 5.1): tung xúc xắc (tìm bảo vật và xúc xắc thẻ/minigame),
        /// thắng đấu giá, bắt đầu lượt. GameManager.Start gọi một lần mỗi ván; MatchFeed tự xoá người nghe khi rời scene ván đấu.
        /// </summary>
        public static void AttachToMatch()
        {
            Coinpybara.Core.MatchFeed.OnEvent -= HandleMatch;
            Coinpybara.Core.MatchFeed.OnEvent += HandleMatch;
        }

        private static void HandleMatch(Coinpybara.Rules.MatchEvent e)
        {
            switch (e)
            {
                case Coinpybara.Rules.DiceRolled d: if (d.player == HumanSeat) Light(); break;
                case Coinpybara.Rules.AuctionWon w: if (w.player == HumanSeat) Light(); break;
                case Coinpybara.Rules.TurnStarted t: if (t.player == HumanSeat) Light(); break;
            }
        }
    }
}
