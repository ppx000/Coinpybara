using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Core;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Bảng "khoảnh khắc kích hoạt" giữa sân (HANDOFF 3.5, board 04 / 05) — CHỈ khi chính mình kích hoạt (người chơi !isAI).
    /// Đối thủ kích hoạt: không có bảng, chỉ chip trên dải của họ nảy (PairStripView). Phủ tối nhẹ, bảng 880 phóng ra (cppop 0,32 s),
    /// tự đóng sau GameManager.PairOwnSeconds (2,4 s) hoặc chạm để đóng sớm. Không có dòng "&lt;tên&gt; gom đủ…".
    /// Đặt trên Canvas ván; bảng nằm trong Canvas con sort 605 (dưới pop-up Cài đặt 610), đóng rồi thì tắt hẳn → không chặn bấm.
    /// </summary>
    public class PairTriggerView : MonoBehaviour
    {
        [SerializeField] private GameObject panel;
        [SerializeField] private Button tapButton;
        [SerializeField] private RectTransform box;
        [SerializeField] private CanvasGroup boxGroup;
        [SerializeField] private Image boxImage;
        [SerializeField] private Sprite[] boxSprites = new Sprite[3];
        [SerializeField] private TextMeshProUGUI title;
        [Tooltip("Vật liệu chữ tiêu đề: viền màu đậm của từng loại cặp")]
        [SerializeField] private Material[] titleMaterials = new Material[3];
        [SerializeField] private Image tokenA;
        [SerializeField] private Image tokenB;
        [SerializeField] private Sprite[] tokenSprites = new Sprite[3];
        [SerializeField] private TextMeshProUGUI numberA;
        [SerializeField] private TextMeshProUGUI numberB;
        [SerializeField] private Image centerIcon;
        [SerializeField] private Sprite conflictIcon;
        [SerializeField] private Sprite resonanceIcon;
        [SerializeField] private RectTransform pill;
        [SerializeField] private Image pillIcon;
        [SerializeField] private Sprite coinSprite;
        [SerializeField] private Sprite jailSprite;
        [SerializeField] private TextMeshProUGUI pillText;
        [SerializeField] private float popSeconds = 0.32f;

        private Coroutine routine;

        private void Awake()
        {
            if (panel != null) panel.SetActive(false);
        }

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            if (tapButton != null) { tapButton.onClick.RemoveAllListeners(); tapButton.onClick.AddListener(Hide); }
        }

        private void OnDestroy() => MatchFeed.OnEvent -= HandleEvent;

        private void HandleEvent(MatchEvent e)
        {
            if (!(e is PairTriggered t)) return;
            var p = MatchFeed.Player(t.player);
            if (p == null || p.isAI) return;   // đối thủ: không có bảng giữa sân
            Show(t);
        }

        public void Hide()
        {
            if (routine != null) { StopCoroutine(routine); routine = null; }
            if (panel != null) panel.SetActive(false);
        }

        private void Show(PairTriggered t)
        {
            if (panel == null) return;
            int k = (int)t.kind;
            var gm = GameManager.Instance;

            if (boxImage != null) boxImage.sprite = boxSprites[k];
            if (title != null)
            {
                title.fontSharedMaterial = titleMaterials[k];
                title.text = t.kind == PairKind.Resonance ? "CỘNG HƯỞNG!" : "XUNG KHẮC!";
            }
            if (tokenA != null) tokenA.sprite = tokenSprites[k];
            if (tokenB != null) tokenB.sprite = tokenSprites[k];
            if (numberA != null) numberA.text = t.a.ToString();
            if (numberB != null) numberB.text = t.b.ToString();
            if (centerIcon != null) centerIcon.sprite = t.kind == PairKind.Resonance ? resonanceIcon : conflictIcon;

            if (pillIcon != null)
            {
                pillIcon.sprite = t.kind == PairKind.ConflictJail ? jailSprite : coinSprite;
                pillIcon.color = t.kind == PairKind.ConflictJail ? PairStyle.Dark[k] : Color.white;
            }
            if (pillText != null)
            {
                pillText.color = PairStyle.Dark[k];
                // −N XU LUÔN ghi mức phạt của ván, kể cả khi người chơi không đủ xu để trừ hết (t.coins là số thực trừ).
                pillText.text = t.kind == PairKind.Resonance ? $"+{t.coins} XU"
                              : t.kind == PairKind.ConflictCoins ? $"−{(gm != null ? gm.PairConflictCoins : -t.coins)} XU"
                              : "ĐI TÙ VÒNG SAU";
            }

            panel.SetActive(true);
            if (pill != null) LayoutRebuilder.ForceRebuildLayoutImmediate(pill);
            if (routine != null) StopCoroutine(routine);
            routine = StartCoroutine(Run(gm != null ? gm.PairOwnSeconds : 2.4f));
        }

        private IEnumerator Run(float seconds)
        {
            float t = 0f;
            while (t < seconds)
            {
                t += Time.unscaledDeltaTime;
                // CSS cppop: 0,7 → 1,05 (70%) → 1, độ mờ 0 → 1.
                float k = Mathf.Clamp01(t / popSeconds);
                float s = k < 0.7f ? Mathf.Lerp(0.7f, 1.05f, k / 0.7f) : Mathf.Lerp(1.05f, 1f, (k - 0.7f) / 0.3f);
                if (box != null) box.localScale = Vector3.one * s;
                if (boxGroup != null) boxGroup.alpha = Mathf.Clamp01(k / 0.7f);
                yield return null;
            }
            routine = null;
            if (panel != null) panel.SetActive(false);
        }
    }
}
