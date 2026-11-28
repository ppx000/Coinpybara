using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Online
{
    /// <summary>
    /// Nhịp chạy cho các dịch vụ online giả (không phải MonoBehaviour): GameObject ẩn sống qua mọi scene, mỗi frame
    /// gọi các hàm đã đăng ký. Giờ giả lập dùng <see cref="Now"/> (giờ thực, không theo timeScale).
    /// </summary>
    public class OnlineRunner : MonoBehaviour
    {
        private static OnlineRunner instance;
        private static readonly List<Action> ticks = new List<Action>();
        private static readonly List<(float at, Action action)> timers = new List<(float, Action)>();

        public static float Now => Time.realtimeSinceStartup;

        private static void Ensure()
        {
            if (instance != null || !Application.isPlaying) return;
            var go = new GameObject("[OnlineRunner]") { hideFlags = HideFlags.HideInHierarchy };
            DontDestroyOnLoad(go);
            instance = go.AddComponent<OnlineRunner>();
        }

        public static void AddTick(Action tick)
        {
            Ensure();
            if (!ticks.Contains(tick)) ticks.Add(tick);
        }

        public static void RemoveTick(Action tick) => ticks.Remove(tick);

        /// <summary>Gọi <paramref name="action"/> sau <paramref name="seconds"/> giây thực.</summary>
        public static void After(float seconds, Action action)
        {
            if (action == null) return;
            Ensure();
            timers.Add((Now + seconds, action));
        }

        private void Update()
        {
            for (int i = ticks.Count - 1; i >= 0; i--)
                if (i < ticks.Count) ticks[i]?.Invoke();

            float now = Now;
            for (int i = timers.Count - 1; i >= 0; i--)
            {
                if (i >= timers.Count || timers[i].at > now) continue;
                var act = timers[i].action;
                timers.RemoveAt(i);
                act?.Invoke();
            }
        }
    }
}
