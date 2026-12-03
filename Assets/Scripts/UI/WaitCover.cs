using System.Collections;
using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>
    /// Lớp phủ "đang chờ máy chủ" (user chốt 04/12/2026): mờ nhẹ cả màn hình + vòng xoay giữa màn, chặn mọi cú bấm. Hiện lúc một
    /// lệnh mua / nhận / quay đang chờ trả lời (<see cref="Coinpybara.Net.CommandRunner"/>). Lớp chặn bấm bật NGAY; phần nhìn thấy
    /// (mờ + vòng xoay) chỉ hiện sau <see cref="ShowDelay"/> giây — lệnh nhanh thì không nháy.
    /// Prefab Assets/Resources/UI/WaitCover.prefab (Canvas riêng sort <see cref="SortOrder"/>, dưới NoticeDialog 900), dựng bằng
    /// Coinpybara ▸ Dựng hộp báo. Mỗi scene tạo một bản khi cần.
    /// </summary>
    public class WaitCover : MonoBehaviour
    {
        public const string ResourcePath = "UI/WaitCover";
        public const int SortOrder = 890;
        /// <summary>Chờ quá ngần này giây mới hiện mờ + vòng xoay.</summary>
        public const float ShowDelay = 0.4f;

        [Tooltip("Gốc lớp phủ: Image chặn bấm + CanvasGroup (alpha 0 → 1 sau ShowDelay) + vòng xoay.")]
        public GameObject root;
        public CanvasGroup group;

        private static WaitCover instance;
        private static bool warned;
        private static int holds;
        private Coroutine routine;

        private static WaitCover Instance
        {
            get
            {
                if (instance != null) return instance;
                var prefab = Resources.Load<WaitCover>(ResourcePath);
                if (prefab == null)
                {
                    if (!warned)
                    {
                        warned = true;
                        Debug.LogError($"[WaitCover] Chưa có Assets/Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng hộp báo.");
                    }
                    return null;
                }
                instance = Instantiate(prefab);
                instance.name = "WaitCover";
                instance.root.SetActive(false);
                return instance;
            }
        }

        /// <summary>Bắt đầu chờ. Gọi bao nhiêu lần thì phải <see cref="Release"/> bấy nhiêu lần.</summary>
        public static void Hold()
        {
            holds++;
            var w = Instance;
            if (w == null) return;
            if (holds == 1) w.Begin();
        }

        public static void Release()
        {
            if (holds > 0) holds--;
            if (holds > 0) return;
            if (instance != null) instance.End();
        }

        /// <summary>Scene đổi (bản cũ bị huỷ): bỏ đếm, để lần sau tạo bản mới.</summary>
        private void OnDestroy()
        {
            if (instance == this) { instance = null; holds = 0; }
        }

        private void Begin()
        {
            if (routine != null) StopCoroutine(routine);
            group.alpha = 0f;
            root.SetActive(true);
            routine = StartCoroutine(Reveal());
        }

        private void End()
        {
            if (routine != null) StopCoroutine(routine);
            routine = null;
            root.SetActive(false);
        }

        private IEnumerator Reveal()
        {
            yield return new WaitForSecondsRealtime(ShowDelay);
            group.alpha = 1f;
            routine = null;
        }
    }
}
