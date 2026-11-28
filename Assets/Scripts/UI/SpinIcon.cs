using UnityEngine;

namespace Coinpybara.UI
{
    /// <summary>Vòng xoay chờ (mockup: animation spin, một vòng mỗi <see cref="secondsPerTurn"/> giây).</summary>
    public class SpinIcon : MonoBehaviour
    {
        public float secondsPerTurn = 1.2f;

        private void Update()
        {
            if (secondsPerTurn <= 0f) return;
            transform.Rotate(0f, 0f, -360f / secondsPerTurn * Time.unscaledDeltaTime);
        }
    }
}
