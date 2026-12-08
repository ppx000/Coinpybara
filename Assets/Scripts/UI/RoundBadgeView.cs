using System.Collections;
using TMPro;
using UnityEngine;
using Coinpybara.Core;
using Coinpybara.Menu;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Ô số vòng cố định "Vòng n" (pill nhỏ, user chốt 06/12/2026). Đứng trong cột điều khiển bên phải, ngay phía trên nút cài đặt
    /// (khoảng trống giữa dải cặp của khung trên-phải và bánh răng) và đi theo nút đó khi Nhật ký mở / thu (ChatLogDrawer dời nút, ô này
    /// copy x của nút). Ẩn trước vòng 1; vào lại ván thì hiện đúng số vòng (GameManager.CurrentRound); Hướng dẫn cũng hiện.
    /// Đổi số thì nảy nhẹ. Đặt trên Canvas ván, ô nằm trong vùng an toàn (cùng neo phải-giữa với bánh răng).
    /// </summary>
    public class RoundBadgeView : MonoBehaviour
    {
        [SerializeField] private RectTransform pill;
        [SerializeField] private TextMeshProUGUI text;
        [Tooltip("y tâm ô so với tâm dọc màn: đỉnh bánh răng (138 + 36) + hở 12 + nửa cao 22")]
        [SerializeField] private float centerY = 208f;
        [SerializeField] private float defaultX = -394f;

        private int shown;
        private Coroutine bounce;

        private void Awake()
        {
            if (pill != null) pill.gameObject.SetActive(false);
        }

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            var gm = GameManager.Instance;
            if (gm != null && gm.CurrentRound > 0) Set(gm.CurrentRound, false);
        }

        private void OnDestroy() => MatchFeed.OnEvent -= HandleEvent;

        private void HandleEvent(MatchEvent e)
        {
            if (e is RoundStarted r) Set(r.round, true);
        }

        private void Set(int round, bool animate)
        {
            if (pill == null || text == null || round <= 0) return;
            bool changed = round != shown;
            shown = round;
            text.text = $"Vòng {round}";
            pill.gameObject.SetActive(true);
            UnityEngine.UI.LayoutRebuilder.ForceRebuildLayoutImmediate(pill);
            Follow();
            if (animate && changed)
            {
                if (bounce != null) StopCoroutine(bounce);
                bounce = StartCoroutine(Bounce());
            }
        }

        private void LateUpdate()
        {
            // Vào lại ván giữa chừng: số vòng tới từ ảnh chụp SAU Start, không có RoundStarted → hiện khi GameManager đã có số vòng.
            if (shown == 0)
            {
                var gm = GameManager.Instance;
                if (gm != null && gm.CurrentRound > 0) Set(gm.CurrentRound, false);
            }
            Follow();
        }

        private void Follow()
        {
            if (pill == null || !pill.gameObject.activeSelf) return;
            var menu = InGameMenu.Instance;
            var gear = menu != null ? menu.ButtonRect : null;
            float x = gear != null ? gear.anchoredPosition.x : defaultX;
            pill.anchoredPosition = new Vector2(x, centerY);
        }

        private IEnumerator Bounce()
        {
            const float seconds = 0.3f, peak = 1.18f;
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                pill.localScale = Vector3.one * (1f + (peak - 1f) * Mathf.Sin(Mathf.Clamp01(t / seconds) * Mathf.PI));
                yield return null;
            }
            pill.localScale = Vector3.one;
            bounce = null;
        }
    }
}
