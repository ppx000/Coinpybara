using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>Hai điều kiện mật khẩu, đổi theo từng ký tự gõ (mục 4.2).</summary>
    public class PasswordChecks : MonoBehaviour
    {
        public Image[] icons = new Image[2];
        public TextMeshProUGUI[] labels = new TextMeshProUGUI[2];
        public Sprite passSprite;
        public Sprite pendingSprite;
        public Color passColor = new Color32(0x2F, 0x9C, 0x6C, 0xFF);
        public Color pendingIconColor = new Color32(0x8F, 0xA4, 0xBC, 0xFF);
        public Color pendingTextColor = new Color32(0x5A, 0x73, 0x91, 0xFF);

        public void Show(string password)
        {
            Set(0, PasswordRules.LongEnough(password));
            Set(1, PasswordRules.LettersAndDigits(password));
        }

        private void Set(int i, bool ok)
        {
            icons[i].sprite = ok ? passSprite : pendingSprite;
            icons[i].color = ok ? passColor : pendingIconColor;
            labels[i].color = ok ? passColor : pendingTextColor;
        }
    }

}
