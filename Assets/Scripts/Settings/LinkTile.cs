using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Settings
{
    /// <summary>
    /// Một ô trong thẻ Liên kết tài khoản (HANDOFF Đăng nhập mục 8.3): đã liên kết = nền xanh nhạt, "✓ nhãn", không bấm
    /// được; chưa liên kết = viền xanh dương có độ dày, "+ Liên kết" (Email: "+ Thêm"), cả ô là một nút.
    /// </summary>
    public class LinkTile : MonoBehaviour
    {
        public AuthProvider provider;
        public Button button;
        public Image background;
        public Sprite linkedSprite;
        public Sprite unlinkedSprite;
        public TextMeshProUGUI sub;
        [Tooltip("Dau tich truoc nhan da lien ket — Baloo 2 khong co ky tu ✓")]
        public GameObject subCheck;
        public Color linkedColor = new Color32(0x2F, 0x9C, 0x6C, 0xFF);
        public Color unlinkedColor = new Color32(0x2A, 0x6F, 0xA8, 0xFF);

        public void Show(bool linked, string label)
        {
            background.sprite = linked ? linkedSprite : unlinkedSprite;
            button.interactable = !linked;
            subCheck.SetActive(linked);
            sub.text = linked ? label : provider == AuthProvider.Email ? "+ Thêm" : "+ Liên kết";
            sub.color = linked ? linkedColor : unlinkedColor;
        }
    }
}
