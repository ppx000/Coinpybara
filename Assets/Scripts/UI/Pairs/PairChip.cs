using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Player;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Một chip 112×38 của dải cặp (board 02): vòng icon (+3 / −3 / cửa ngục) + hai ô số dồn sát mép phải.
    /// Chưa đủ cặp: nền trắng viền màu cặp; đủ cặp: gradient màu cặp, viền trắng, phát sáng. Dựng bởi PairUIBuilder.
    /// </summary>
    public class PairChip : MonoBehaviour
    {
        [SerializeField] private PairKind kind;
        [SerializeField] private Image background;
        [SerializeField] private Sprite idleSprite;
        [SerializeField] private Sprite fullSprite;
        [SerializeField] private Image iconDisc;
        [SerializeField] private TextMeshProUGUI symbol;
        [SerializeField] private Image jailIcon;
        [SerializeField] private PairToken tokenA;
        [SerializeField] private PairToken tokenB;

        public PairKind Kind => kind;

        private Coroutine bounceRoutine;

        /// <param name="warn">Cảnh báo nhấp nháy (chỉ dải của mình): cặp Xung khắc đã có 1 món thì ô còn thiếu viền màu cặp + vòng đỏ lan ra.</param>
        public void Refresh(PlayerController p, RelicPair pair, bool warn)
        {
            bool a = p.HasRelic(pair.a), b = p.HasRelic(pair.b), full = a && b;
            if (background != null) background.sprite = full ? fullSprite : idleSprite;
            if (iconDisc != null) iconDisc.color = full ? new Color(1f, 1f, 1f, 0.22f) : PairStyle.Main[(int)kind];
            if (symbol != null)
            {
                string s = PairStyle.Symbol(kind);
                symbol.gameObject.SetActive(s != null);
                if (s != null) symbol.text = s;
            }
            if (jailIcon != null) jailIcon.gameObject.SetActive(kind == PairKind.ConflictJail);

            bool conflict = kind != PairKind.Resonance;
            if (tokenA != null) tokenA.Set(pair.a, State(a, full, conflict && warn && b), kind, warn);
            if (tokenB != null) tokenB.Set(pair.b, State(b, full, conflict && warn && a), kind, warn);
        }

        private static PairTokenState State(bool has, bool full, bool warnMissing)
            => full ? PairTokenState.Full : has ? PairTokenState.Have : warnMissing ? PairTokenState.Warn : PairTokenState.Empty;

        /// <summary>Nảy 4 nhịp: phóng 1,12 rồi về, mỗi nhịp 0,5 s (CSS cpflash).</summary>
        public void Bounce()
        {
            if (!isActiveAndEnabled) return;
            if (bounceRoutine != null) StopCoroutine(bounceRoutine);
            bounceRoutine = StartCoroutine(BounceRoutine());
        }

        private IEnumerator BounceRoutine()
        {
            const float beat = 0.5f, scale = 1.12f;
            int beats = 4;
            float total = beat * beats, t = 0f;
            while (t < total)
            {
                t += Time.unscaledDeltaTime;
                float phase = (t % beat) / beat;
                float k = CssEase.Bezier(0.42f, 0f, 0.58f, 1f, phase < 0.5f ? phase * 2f : 2f - phase * 2f);
                transform.localScale = Vector3.one * (1f + (scale - 1f) * k);
                yield return null;
            }
            transform.localScale = Vector3.one;
            bounceRoutine = null;
        }

        private void OnDisable()
        {
            bounceRoutine = null;
            transform.localScale = Vector3.one;
        }
    }
}
