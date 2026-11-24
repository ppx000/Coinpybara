using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>Một tab dọc (Figma "Shop/Tab"): Default nền kem chữ navy, Active nền cam chữ trắng viền navy.</summary>
    public class ShopTabView : MonoBehaviour
    {
        public ShopTab tab;
        public Button button;
        public Image background;
        public TextMeshProUGUI label;
        public Sprite defaultSprite;
        public Sprite activeSprite;
        public Material defaultMaterial;
        public Material activeMaterial;
        public Color defaultColor = new Color32(0x1E, 0x3A, 0x5F, 0xFF);

        public void SetActive(bool active)
        {
            if (background != null) background.sprite = active ? activeSprite : defaultSprite;
            if (label == null) return;
            label.color = active ? Color.white : defaultColor;
            var mat = active ? activeMaterial : defaultMaterial;
            if (mat != null) label.fontSharedMaterial = mat;
        }
    }
}
