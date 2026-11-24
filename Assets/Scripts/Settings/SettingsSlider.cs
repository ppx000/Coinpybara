using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Thanh trượt âm lượng (HANDOFF Cài đặt mục 3.4): Slider của Unity 0–100 bước 1, bấm vào ray là nhảy tới đó.
    /// Ray 300×18, phần đã kéo vàng → cam, núm Ø40 viền cam (bằng 0 thì viền xám), số 0–100 bên phải (bằng 0 thì xám).
    /// <see cref="Dragged"/> báo liên tục lúc kéo; <see cref="Released"/> khi thả tay (lúc đó mới ghi xuống đĩa).
    /// Nằm cùng GameObject với Slider để nhận sự kiện thả tay của chính Slider.
    /// </summary>
    public class SettingsSlider : MonoBehaviour, IPointerUpHandler
    {
        public Slider slider;
        public GameObject fill;
        public Image knob;
        public Sprite knobOn;
        public Sprite knobZero;
        public TextMeshProUGUI valueText;
        public Color valueColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);
        public Color zeroColor = new Color32(0x8F, 0xA4, 0xBC, 0xFF);

        public event Action<int> Dragged;
        public event Action Released;

        private void Awake()
        {
            slider.onValueChanged.AddListener(v =>
            {
                int value = Mathf.RoundToInt(v);
                ShowValue(value);
                Dragged?.Invoke(value);
            });
        }

        /// <summary>Hiện một giá trị mà không báo Dragged.</summary>
        public void Show(int value)
        {
            slider.SetValueWithoutNotify(value);
            ShowValue(value);
        }

        private void ShowValue(int value)
        {
            if (fill != null) fill.SetActive(value > 0);   // ray rỗng khi bằng 0 (phần bo tròn không méo)
            if (knob != null) knob.sprite = value > 0 ? knobOn : knobZero;
            if (valueText != null)
            {
                valueText.text = value.ToString();
                valueText.color = value > 0 ? valueColor : zeroColor;
            }
        }

        public void OnPointerUp(PointerEventData eventData) => Released?.Invoke();
    }
}
