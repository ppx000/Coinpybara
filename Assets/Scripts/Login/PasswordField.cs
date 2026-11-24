using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>Ô mật khẩu có nút mắt (mục 4.2). Hiện / ẩn dùng chung cho mọi ô trong một lần mở màn.</summary>
    public class PasswordField : MonoBehaviour
    {
        public InputBox box;
        [Tooltip("Nut mat — null = khong co (hop Them email)")]
        public Button eyeButton;
        public Image eyeIcon;
        public Sprite eyeShow;
        public Sprite eyeHide;

        private static bool shown;
        private static event Action VisibilityChanged;

        /// <summary>Mở lại màn Đăng nhập / hộp Thêm email: mọi ô về ẩn.</summary>
        public static void ResetVisibility()
        {
            shown = false;
            VisibilityChanged?.Invoke();
        }

        private void Awake()
        {
            if (eyeButton != null) eyeButton.onClick.AddListener(() =>
            {
                shown = !shown;
                VisibilityChanged?.Invoke();
            });
        }

        private void OnEnable()
        {
            VisibilityChanged += Apply;
            Apply();
        }

        private void OnDisable() => VisibilityChanged -= Apply;

        private void Apply()
        {
            bool show = shown && eyeButton != null;
            box.input.contentType = show ? TMP_InputField.ContentType.Standard : TMP_InputField.ContentType.Password;
            box.input.ForceLabelUpdate();
            if (eyeIcon != null) eyeIcon.sprite = show ? eyeHide : eyeShow;
        }
    }

}
