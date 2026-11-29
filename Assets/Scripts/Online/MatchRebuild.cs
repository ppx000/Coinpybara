using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Online
{
    /// <summary>
    /// Dựng lại bàn ván online từ ảnh chụp máy chủ (user chốt 29/11/2026): khi việc bị lỡ nhiều tới mức tua nhanh quá 10 giây,
    /// GameManager nạp lại scene ván theo đúng đường "vào lại ván" (bày bàn theo ảnh chụp, không phát lại từng việc).
    /// Lớp mờ + vòng xoay (chặn bấm, không chữ) được giữ qua lúc nạp scene, scene mới bày bàn xong thì gỡ.
    /// <see cref="InProgress"/>: OnlineMatchHud đừng đóng phiên ván lúc scene cũ bị huỷ.
    /// </summary>
    public static class MatchRebuild
    {
        public static bool InProgress { get; private set; }

        private static GameObject root;

        public static void Begin(OnlineMatchHud hud)
        {
            InProgress = true;
            if (root != null) return;
            root = new GameObject("BayLaiBan_GiuQuaScene", typeof(RectTransform));
            var canvas = root.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 890;   // trên mọi thứ của ván, dưới hộp báo lỗi (NoticeDialog 900) để lỗi vẫn đọc + bấm được
            var scaler = root.AddComponent<CanvasScaler>();
            var src = hud != null ? hud.GetComponentInParent<CanvasScaler>() : null;
            if (src != null)
            {
                scaler.uiScaleMode = src.uiScaleMode;
                scaler.referenceResolution = src.referenceResolution;
                scaler.screenMatchMode = src.screenMatchMode;
                scaler.matchWidthOrHeight = src.matchWidthOrHeight;
            }
            root.AddComponent<GraphicRaycaster>();
            root.AddComponent<Timeout>();
            if (hud == null || hud.CloneResyncCover(root.transform) == null)
                Debug.LogError("[Bày lại bàn] Không có lớp mờ + vòng xoay (thiếu OnlineMatchHud) — vẫn dựng lại bàn.");
            Object.DontDestroyOnLoad(root);
        }

        /// <summary>Phòng kẹt: dựng mãi không xong (máy chủ không trả ảnh chụp…) thì gỡ lớp mờ sau ngần này giây.</summary>
        private const float MaxSeconds = 20f;

        private sealed class Timeout : MonoBehaviour
        {
            private float startedAt;
            private void Start() => startedAt = Time.realtimeSinceStartup;
            private void Update()
            {
                if (Time.realtimeSinceStartup - startedAt < MaxSeconds) return;
                Debug.LogWarning($"[Bày lại bàn] Quá {MaxSeconds:0} s chưa dựng xong — gỡ lớp mờ.");
                End();
            }
        }

        /// <summary>Scene mới đã bày bàn theo ảnh chụp (hoặc ván không còn / quá giờ): gỡ lớp mờ.</summary>
        public static void End()
        {
            InProgress = false;
            if (root != null) Object.Destroy(root);
            root = null;
        }
    }
}
