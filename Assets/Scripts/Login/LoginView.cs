using UnityEngine;

namespace Coinpybara.Login
{
    /// <summary>Một màn trong panel Đăng nhập (HANDOFF Đăng nhập mục 5). LoginScreen bật / tắt và gọi OnShow.</summary>
    public abstract class LoginView : MonoBehaviour
    {
        [Tooltip("Hien nut Quay lai o goc tren-trai panel")]
        public bool hasBack;
        [Tooltip("An tam khi ban phim ao mo (muc 4.5)")]
        public GameObject[] hideOnKeyboard;

        protected LoginScreen screen;

        public void Bind(LoginScreen owner)
        {
            screen = owner;
            Wire();
        }

        /// <summary>Nối nút một lần.</summary>
        protected abstract void Wire();

        /// <summary>Vừa hiện ra (đã bật GameObject).</summary>
        public virtual void OnShow() { }

        /// <summary>Nút Quay lại / Back của Android.</summary>
        public virtual void Back() { }

        /// <summary>Đổi trạng thái theo bàn phím (mặc định: ẩn các mục trong <see cref="hideOnKeyboard"/>).</summary>
        public virtual void SetKeyboard(bool open)
        {
            if (hideOnKeyboard == null) return;
            foreach (var go in hideOnKeyboard) if (go != null) go.SetActive(!open);
        }
    }
}
