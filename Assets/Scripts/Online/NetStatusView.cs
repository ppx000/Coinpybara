using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Online
{
    /// <summary>
    /// Chỉ báo mạng của mình trong ván online (HANDOFF mục 5.7): viên xanh đậm cao 52, icon Icon_Wifi_Good / Medium / Weak + chữ.
    /// Tốt "45 ms" xanh lá #9BF5CB, chậm "380 ms" vàng #FFD54A, mất mạng "Mất mạng" hồng #FF8FA3.
    /// Đặt sát bên phải, đáy thẳng đáy bảng người chơi của mình (OnlineMatchHud gắn vào bảng lúc vào ván).
    /// </summary>
    public class NetStatusView : MonoBehaviour
    {
        public const int SlowFromMs = 150;

        public Image icon;
        public Sprite good, medium, weak;
        public TextMeshProUGUI label;
        public Color goodColor = new Color32(0x9B, 0xF5, 0xCB, 0xFF);
        public Color slowColor = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
        public Color offColor = new Color32(0xFF, 0x8F, 0xA3, 0xFF);

        public void Show(bool connected, int pingMs)
        {
            if (!connected)
            {
                icon.sprite = weak;
                label.text = "Mất mạng";
                label.color = offColor;
                return;
            }
            bool slow = pingMs >= SlowFromMs;
            icon.sprite = slow ? medium : good;
            label.text = pingMs + " ms";
            label.color = slow ? slowColor : goodColor;
        }
    }
}
