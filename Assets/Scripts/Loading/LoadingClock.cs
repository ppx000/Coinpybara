using UnityEngine;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Đồng hồ chung của màn Loading. Mỗi khung hình tính tối đa <see cref="MaxStep"/> giây: khung bị khựng
    /// (đang nạp scene, vừa bấm Play trong Editor) thì thanh và capy chỉ chậm lại một chút,
    /// không nhảy cóc để bù phần thời gian bị mất.
    /// </summary>
    public static class LoadingClock
    {
        public const float MaxStep = 1f / 30f;

        public static float Delta => Mathf.Min(Time.unscaledDeltaTime, MaxStep);
    }
}
