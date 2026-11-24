using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Công tắc 132×60 (HANDOFF Cài đặt mục 3.4). BẬT: nền xanh, chữ "BẬT" trắng bên trái, núm bên phải.
    /// TẮT: nền xám, chữ "TẮT" xám xanh bên phải, núm bên trái. Núm trượt 0,15 giây.
    /// </summary>
    public class SettingsSwitch : MonoBehaviour
    {
        public Button button;
        public Image background;
        public Sprite onSprite;
        public Sprite offSprite;
        public TextMeshProUGUI label;
        public Color onLabelColor = Color.white;
        public Color offLabelColor = new Color32(0x5A, 0x73, 0x91, 0xFF);
        [Tooltip("Le chu tinh tu mep cong tac")]
        public float labelInset = 16f;
        public RectTransform knob;
        [Tooltip("anchoredPosition.x cua num khi BAT / TAT")]
        public float knobOnX;
        public float knobOffX;
        public float slideSeconds = 0.15f;

        public event Action Clicked;

        private Coroutine slide;

        private void Awake()
        {
            button.onClick.AddListener(() => Clicked?.Invoke());
        }

        public void Set(bool on, bool animate)
        {
            background.sprite = on ? onSprite : offSprite;
            label.text = on ? "BẬT" : "TẮT";
            label.color = on ? onLabelColor : offLabelColor;
            label.alignment = on ? TextAlignmentOptions.MidlineLeft : TextAlignmentOptions.MidlineRight;
            label.margin = on ? new Vector4(labelInset, 0f, 0f, 0f) : new Vector4(0f, 0f, labelInset, 0f);

            float x = on ? knobOnX : knobOffX;
            if (slide != null) StopCoroutine(slide);
            slide = null;
            if (animate && slideSeconds > 0f && isActiveAndEnabled) slide = StartCoroutine(Slide(x));
            else knob.anchoredPosition = new Vector2(x, knob.anchoredPosition.y);
        }

        private IEnumerator Slide(float to)
        {
            float from = knob.anchoredPosition.x;
            for (float t = 0f; t < slideSeconds; t += Time.unscaledDeltaTime)
            {
                float k = t / slideSeconds;
                k = k * k * (3f - 2f * k);
                knob.anchoredPosition = new Vector2(Mathf.Lerp(from, to, k), knob.anchoredPosition.y);
                yield return null;
            }
            knob.anchoredPosition = new Vector2(to, knob.anchoredPosition.y);
            slide = null;
        }
    }
}
