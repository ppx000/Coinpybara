using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Ô chọn một (HANDOFF Cài đặt mục 3.4): hộp xám xanh, lựa chọn đang chọn là viên cam (chữ trắng viền cam),
    /// lựa chọn khác trong suốt (chữ #3B5675). Dùng cho Chất lượng, Khung hình và Loại góp ý.
    /// </summary>
    public class SettingsSegment : MonoBehaviour
    {
        public Button[] options;
        [Tooltip("Vien cam cua tung lua chon - chi hien o lua chon dang chon")]
        public Image[] selected;
        public TextMeshProUGUI[] labels;
        public Material onMaterial;
        public Material offMaterial;
        public Color onColor = Color.white;
        public Color offColor = new Color32(0x3B, 0x56, 0x75, 0xFF);

        public event Action<int> Picked;

        private void Awake()
        {
            for (int i = 0; i < options.Length; i++)
            {
                int index = i;
                options[i].onClick.AddListener(() => Picked?.Invoke(index));
            }
        }

        public void Set(int index)
        {
            for (int i = 0; i < options.Length; i++)
            {
                bool on = i == index;
                if (selected[i] != null) selected[i].enabled = on;
                labels[i].fontSharedMaterial = on ? onMaterial : offMaterial;
                labels[i].color = on ? onColor : offColor;
            }
        }
    }
}
