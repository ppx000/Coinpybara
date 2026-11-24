using System;
using System.Collections;
using UnityEngine;

namespace Coinpybara.Account
{
    /// <summary>
    /// Chỗ chạy coroutine cho các dịch vụ giả (không phải MonoBehaviour): GameObject ẩn, sống qua mọi scene.
    /// Dùng để giả độ trễ máy chủ.
    /// </summary>
    public class ServiceRunner : MonoBehaviour
    {
        private static ServiceRunner instance;

        private static ServiceRunner Instance
        {
            get
            {
                if (instance != null) return instance;
                var go = new GameObject("[ServiceRunner]") { hideFlags = HideFlags.HideInHierarchy };
                DontDestroyOnLoad(go);
                instance = go.AddComponent<ServiceRunner>();
                return instance;
            }
        }

        /// <summary>Gọi <paramref name="action"/> sau <paramref name="seconds"/> giây thực (không theo timeScale).</summary>
        public static void After(float seconds, Action action)
        {
            if (action == null) return;
            if (!Application.isPlaying) { action(); return; }
            Instance.StartCoroutine(Run(seconds, action));
        }

        private static IEnumerator Run(float seconds, Action action)
        {
            if (seconds > 0f) yield return new WaitForSecondsRealtime(seconds);
            action();
        }
    }
}
