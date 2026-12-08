using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    public enum PairTokenState
    {
        /// <summary>Chưa có: nền #EEF1F5, viền đứt xám.</summary>
        Empty,
        /// <summary>Chưa có nhưng cặp Xung khắc đã có món kia: viền đứt màu cặp (+ vòng đỏ lan ra nếu bật pulse).</summary>
        Warn,
        /// <summary>Đã có: tô màu cặp, chữ trắng.</summary>
        Have,
        /// <summary>Cả cặp đủ: nền trắng, chữ màu đậm.</summary>
        Full,
    }

    /// <summary>Ô số tròn của một món trong cặp (chip 28, dòng bảng chi tiết 28). Dựng bởi PairUIBuilder.</summary>
    public class PairToken : MonoBehaviour
    {
        [SerializeField] private Image fill;
        [SerializeField] private Image dash;
        [SerializeField] private TextMeshProUGUI number;
        [Tooltip("Vòng đỏ lan ra nhấp nháy (cảnh báo). Nằm DƯỚI fill.")]
        [SerializeField] private Image pulse;
        [SerializeField] private float pulsePeriod = 1.2f;
        [SerializeField] private float pulseSpread = 7f;

        private bool pulsing;
        private float baseSize;

        private void Awake()
        {
            if (fill != null) baseSize = fill.rectTransform.rect.width;
            if (pulse != null) pulse.enabled = false;
        }

        public void Set(int relic, PairTokenState state, PairKind kind, bool pulseOn)
        {
            if (number != null) number.text = relic.ToString();
            Color main = PairStyle.Main[(int)kind], dark = PairStyle.Dark[(int)kind];
            Color f, d = Color.clear, t;
            bool showDash = false;
            switch (state)
            {
                case PairTokenState.Have: f = main; t = Color.white; break;
                case PairTokenState.Full: f = Color.white; t = dark; break;
                case PairTokenState.Warn: f = PairStyle.EmptyFill; d = main; t = PairStyle.EmptyText; showDash = true; break;
                default: f = PairStyle.EmptyFill; d = PairStyle.EmptyDash; t = PairStyle.EmptyText; showDash = true; break;
            }
            if (fill != null) fill.color = f;
            if (dash != null) { dash.enabled = showDash; dash.color = d; }
            if (number != null) number.color = t;
            pulsing = pulseOn && state == PairTokenState.Warn && pulse != null;
            if (pulse != null) { pulse.enabled = pulsing; if (!pulsing) pulse.rectTransform.localScale = Vector3.one; }
        }

        private void Update()
        {
            if (!pulsing) return;
            // CSS cpwarn: box-shadow 0 0 0 0 rgba(red,.9) → 0 0 0 7px rgba(red,0), 1,2 s ease-in-out lặp.
            float p = (Time.unscaledTime % pulsePeriod) / pulsePeriod;
            float k = CssEase.Bezier(0.42f, 0f, 0.58f, 1f, p);
            float size = baseSize > 0f ? baseSize : 28f;
            pulse.rectTransform.localScale = Vector3.one * ((size + 2f * pulseSpread * k) / size);
            var c = PairStyle.WarnPulse; c.a = 0.9f * (1f - k);
            pulse.color = c;
        }

        private void OnDisable() { pulsing = false; }
    }
}
