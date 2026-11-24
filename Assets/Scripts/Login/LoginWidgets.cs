using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Login
{
    /// <summary>Ô nhập có viền đỏ khi lỗi (HANDOFF Đăng nhập mục 4.2): nền đổi sprite thường / lỗi.</summary>
    [Serializable]
    public class InputBox
    {
        public TMP_InputField input;
        public Image background;
        public Sprite normal;
        public Sprite error;

        public string Text => input.text ?? string.Empty;

        public void SetError(bool on) => background.sprite = on ? error : normal;

        public void Set(string value)
        {
            input.SetTextWithoutNotify(value ?? string.Empty);
            SetError(false);
        }
    }

    /// <summary>
    /// Nút chính rộng hết panel (mục 4.2): chưa đủ điều kiện thì VẪN bấm được nhưng xám cả mặt lẫn độ dày, alpha 0,5.
    /// Đang chờ máy chủ thì đổi chữ (mục 5.7).
    /// </summary>
    [Serializable]
    public class ActionButton
    {
        public Button button;
        public Image background;
        public Sprite on;
        public Sprite off;
        public CanvasGroup group;
        public TextMeshProUGUI label;

        public void SetDim(bool dim)
        {
            background.sprite = dim ? off : on;
            group.alpha = dim ? 0.5f : 1f;
        }
    }

    /// <summary>Dòng "Chưa nhận được thư? Gửi lại sau 0:59" → hết giờ thì hiện link "Gửi lại thư" (mục 5.4). Chờ 60 giây.</summary>
    [Serializable]
    public class ResendRow
    {
        public const float WaitSeconds = 60f;

        public TextMeshProUGUI text;
        public Button link;

        private float readyAt;

        public bool Ready => Time.realtimeSinceStartup >= readyAt;

        public void Restart() => readyAt = Time.realtimeSinceStartup + WaitSeconds;

        public void Tick()
        {
            bool ready = Ready;
            string t = ready ? "Chưa nhận được thư?" : "Chưa nhận được thư? Gửi lại sau " + AuthText.MinSec(readyAt - Time.realtimeSinceStartup);
            if (text.text != t) text.text = t;
            if (link.gameObject.activeSelf != ready) link.gameObject.SetActive(ready);
        }
    }

    /// <summary>Dòng báo (mục 4.2): đỏ / xanh / trung tính, căn giữa, cao tối thiểu 30.</summary>
    public static class MessageColors
    {
        public static readonly Color Error = new Color32(0xD9, 0x3B, 0x3B, 0xFF);
        public static readonly Color Ok = new Color32(0x2F, 0x9C, 0x6C, 0xFF);
        public static readonly Color Neutral = new Color32(0x5A, 0x73, 0x91, 0xFF);
    }
}
