using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Một dòng của hộp Ngôn ngữ, cao 84: tên chữ 28 + dòng phụ chữ 18, vòng chọn Ø42 bên phải.
    /// Đang dùng: nền xanh nhạt viền xanh (ảnh <see cref="selectedBackground"/>), vòng xanh có ✓.
    /// Chưa có bản dịch: mờ 0,55, không bấm được.
    /// </summary>
    public class LanguageRow : MonoBehaviour
    {
        public Button button;
        public Image normalBackground;
        public Image selectedBackground;
        public TextMeshProUGUI nameText;
        public TextMeshProUGUI subText;
        public Image mark;
        public Sprite markOn;
        public Sprite markOff;
        public GameObject check;
        public CanvasGroup group;

        public void Bind(string displayName, string sub, bool selected, bool available)
        {
            nameText.text = displayName;
            subText.text = sub;
            subText.gameObject.SetActive(!string.IsNullOrEmpty(sub));
            normalBackground.enabled = !selected;
            selectedBackground.enabled = selected;
            mark.sprite = selected ? markOn : markOff;
            check.SetActive(selected);
            button.interactable = available;
            group.alpha = available ? 1f : 0.55f;
        }
    }
}
