using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.UI
{
    /// <summary>
    /// Một cột thẻ của pop-up Bốc thẻ chọn lượt (HANDOFF_Coinpybara_BocTheChonLuot mục 4.3–4.4): thẻ 250×416 + ô tên bên
    /// dưới (cách 22). Dựng bằng Coinpybara ▸ Dựng pop-up Bốc thẻ; <see cref="TurnDrawPopup"/> điều khiển.
    /// </summary>
    public class TurnDrawCardView : MonoBehaviour
    {
        [Header("Thẻ")]
        public Button button;
        [Tooltip("Thân thẻ — nhô lên 14 khi đã có người chọn")]
        public RectTransform lift;
        [Tooltip("Viền 7 quanh thẻ khi đã có người chọn (chưa lật): mình cam, người khác xanh")]
        public Image ring;
        [Tooltip("Mờ 45% các thẻ không phải số 1 khi có kết quả")]
        public CanvasGroup bodyGroup;
        [Tooltip("Phần xoay quanh trục Y khi lật (và phóng 1,06 cho thẻ số 1)")]
        public RectTransform flip;
        public GameObject back;
        public Image backImage;
        public GameObject face;
        public Image faceImage;
        [Tooltip("Lớp mặt số đã giảm bão hoà 50% — hiện dần đè lên mặt số khi thẻ bị mờ")]
        public Image faceDim;
        public GameObject glow;
        public TextMeshProUGUI bigNumber;
        public TextMeshProUGUI cornerTop;
        public TextMeshProUGUI cornerBottom;
        [Tooltip("Nhãn ĐI TRƯỚC đè mép trên thẻ")]
        public CanvasGroup badge;

        [Header("Mặt số")]
        public Sprite faceNormal;
        public Sprite faceMine;
        public Sprite faceWin;
        public Sprite faceNormalDim;
        public Sprite faceMineDim;

        [Header("Ô tên")]
        public GameObject freePill;
        public CanvasGroup pickedPill;
        public GameObject pillMine;
        public GameObject pillOther;
        public Image avatar;
        public TextMeshProUGUI nameText;

        [Header("Màu")]
        public Color ringMine = new Color32(0xFF, 0x9F, 0x2E, 0xFF);
        public Color ringOther = new Color32(0x6E, 0xC6, 0xFF, 0xFF);

        [Header("Nhịp (mockup Main.dc.html)")]
        public float liftHeight = 14f;
        public float liftSeconds = 0.2f;
        public float popSeconds = 0.28f;
        public float flipSeconds = 0.6f;
        public float winScale = 1.06f;
        public float dimSeconds = 0.4f;
        [Range(0f, 1f)] public float dimAlpha = 0.45f;

        public int Slot { get; set; }
        public bool Taken { get; private set; }

        private Color numberColor, cornerColor;
        private Coroutine liftRoutine;

        private void Awake()
        {
            numberColor = bigNumber.color;
            cornerColor = cornerTop.color;
        }

        /// <summary>Thẻ úp, chưa ai chọn.</summary>
        public void ResetCard(Sprite backSprite)
        {
            Taken = false;
            if (backSprite != null) backImage.sprite = backSprite;
            lift.anchoredPosition = Vector2.zero;
            ring.gameObject.SetActive(false);
            bodyGroup.alpha = 1f;
            flip.localRotation = Quaternion.identity;
            flip.localScale = Vector3.one;
            back.SetActive(true);
            face.SetActive(false);
            faceDim.color = new Color(1f, 1f, 1f, 0f);
            glow.SetActive(false);
            badge.gameObject.SetActive(false);
            freePill.SetActive(true);
            pickedPill.gameObject.SetActive(false);
            bigNumber.color = numberColor;
            cornerTop.color = cornerBottom.color = cornerColor;
        }

        public void SetInteractable(bool on) => button.interactable = on;

        /// <summary>Có người chọn thẻ này (đã xác nhận): thẻ vẫn úp, nhô lên + viền màu, ô tên hiện avatar + tên.</summary>
        public void ShowPicked(string who, Sprite face, bool mine)
        {
            Taken = true;
            ring.color = mine ? ringMine : ringOther;
            ring.gameObject.SetActive(true);
            MoveLift(liftHeight);
            freePill.SetActive(false);
            pillMine.SetActive(mine);
            pillOther.SetActive(!mine);
            avatar.sprite = face;
            nameText.text = who;
            pickedPill.gameObject.SetActive(true);
            StartCoroutine(Pop(pickedPill));
        }

        /// <summary>Lật thẻ (0,6 s, hơi nảy). Thẻ số 1 sáng vàng + ĐI TRƯỚC ngay lúc bắt đầu lật; thẻ khác mờ dần.</summary>
        public void Reveal(int number, bool mine, bool winner)
        {
            ring.gameObject.SetActive(false);
            MoveLift(0f);
            string n = number.ToString();
            bigNumber.text = cornerTop.text = cornerBottom.text = n;
            faceImage.sprite = winner ? faceWin : mine ? faceMine : faceNormal;
            faceDim.sprite = mine ? faceMineDim : faceNormalDim;
            glow.SetActive(winner);
            StartCoroutine(Flip(winner));
            if (winner)
            {
                badge.gameObject.SetActive(true);
                StartCoroutine(Pop(badge));
            }
            else StartCoroutine(Dim());
        }

        private void MoveLift(float y)
        {
            if (liftRoutine != null) StopCoroutine(liftRoutine);
            liftRoutine = StartCoroutine(Lift(y));
        }

        private IEnumerator Lift(float to)
        {
            float from = lift.anchoredPosition.y;
            for (float e = 0f; e < liftSeconds; e += Time.unscaledDeltaTime)
            {
                lift.anchoredPosition = new Vector2(0f, Mathf.LerpUnclamped(from, to, CssEase.Ease(e / liftSeconds)));
                yield return null;
            }
            lift.anchoredPosition = new Vector2(0f, to);
        }

        /// <summary>Mockup .pop: scale 0,8 → 1, mờ → rõ trong 0,28 s ease-out.</summary>
        private IEnumerator Pop(CanvasGroup g)
        {
            var t = g.transform;
            for (float e = 0f; e < popSeconds; e += Time.unscaledDeltaTime)
            {
                float k = CssEase.EaseOut(e / popSeconds);
                g.alpha = k;
                t.localScale = Vector3.one * Mathf.Lerp(0.8f, 1f, k);
                yield return null;
            }
            g.alpha = 1f;
            t.localScale = Vector3.one;
        }

        /// <summary>rotateY 0 → 180° (+ scale 1,06 cho thẻ số 1), cubic-bezier(.3, 1.35, .5, 1). Quá 90° thì thấy mặt số.</summary>
        private IEnumerator Flip(bool winner)
        {
            for (float e = 0f; ; e += Time.unscaledDeltaTime)
            {
                float p = CssEase.Bezier(0.3f, 1.35f, 0.5f, 1f, e / flipSeconds);
                float angle = 180f * p;
                flip.localRotation = Quaternion.Euler(0f, angle, 0f);
                float s = winner ? Mathf.LerpUnclamped(1f, winScale, p) : 1f;
                flip.localScale = new Vector3(s, s, 1f);
                bool faceUp = Mathf.Cos(angle * Mathf.Deg2Rad) < 0f;
                back.SetActive(!faceUp);
                face.SetActive(faceUp);
                if (e >= flipSeconds) yield break;
                yield return null;
            }
        }

        /// <summary>Mờ 45% + giảm bão hoà 50% trong 0,4 s.</summary>
        private IEnumerator Dim()
        {
            var numDim = Desaturate(numberColor, 0.5f);
            var cornerDim = Desaturate(cornerColor, 0.5f);
            for (float e = 0f; ; e += Time.unscaledDeltaTime)
            {
                float k = CssEase.Ease(Mathf.Clamp01(e / dimSeconds));
                bodyGroup.alpha = Mathf.Lerp(1f, dimAlpha, k);
                faceDim.color = new Color(1f, 1f, 1f, k);
                bigNumber.color = Color.Lerp(numberColor, numDim, k);
                cornerTop.color = cornerBottom.color = Color.Lerp(cornerColor, cornerDim, k);
                if (e >= dimSeconds) yield break;
                yield return null;
            }
        }

        /// <summary>CSS saturate(1 − k): kéo màu về độ xám cùng độ sáng.</summary>
        private static Color Desaturate(Color c, float k)
        {
            float l = 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b;
            var g = Color.Lerp(c, new Color(l, l, l, c.a), k);
            g.a = c.a;
            return g;
        }
    }
}
