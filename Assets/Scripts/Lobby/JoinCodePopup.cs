using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Online;

namespace Coinpybara.Lobby
{
    /// <summary>
    /// Pop-up VÀO PHÒNG BẠN BÈ (HANDOFF mục 5.3, mockup PhongBanBe): 6 ô mã (ô đang nhập viền cam, ô có số viền xanh, lỗi viền đỏ),
    /// DÁN MÃ (lấy từ clipboard), bàn phím số tự vẽ 3×4 (1–9, XOÁ, 0, VÀO) — không bật bàn phím hệ thống vì màn ngang.
    /// VÀO chỉ sáng khi đủ 6 số. Dòng báo căn giữa: Đang vào phòng… (xanh lá) hoặc câu lỗi (hồng #C2405E). Vào không được thì
    /// vẫn ở phòng đang ở (NetRoomService thử mã trên kết nối riêng — Đợt 3, 30/11/2026).
    /// Trên máy tính gõ phím số / Backspace / Enter cũng được.
    /// </summary>
    public class JoinCodePopup : MonoBehaviour
    {
        private const int Length = 6;

        public GameObject root;
        public Button closeButton;
        public Button pasteButton;
        public Image[] boxes = new Image[Length];
        public TextMeshProUGUI[] digits = new TextMeshProUGUI[Length];
        public Sprite boxEmpty, boxCurrent, boxFilled, boxError;
        public TextMeshProUGUI message;
        public Color joiningColor = new Color32(0x2F, 0x9C, 0x6C, 0xFF);
        public Color errorColor = new Color32(0xC2, 0x40, 0x5E, 0xFF);
        [Tooltip("0..9 theo so")]
        public Button[] digitKeys = new Button[10];
        public CanvasGroup[] digitGroups = new CanvasGroup[10];
        public Button deleteKey;
        public Button enterKey;
        public Image enterBackground;
        public Sprite enterOn, enterOff;
        public TextMeshProUGUI enterLabel;
        public Material enterOnMaterial, enterOffMaterial;
        public Color enterOffColor = new Color32(0xA9, 0xBC, 0xD0, 0xFF);

        /// <summary>Đã vào phòng mới.</summary>
        public event Action Joined;

        private string code = string.Empty;
        private enum Status { Typing, Joining, Error }
        private Status status;

        public bool IsOpen => root.activeSelf;

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            pasteButton.onClick.AddListener(Paste);
            for (int d = 0; d < 10; d++)
            {
                string ch = d.ToString();
                digitKeys[d].onClick.AddListener(() => Type(ch));
            }
            deleteKey.onClick.AddListener(Delete);
            enterKey.onClick.AddListener(Submit);
        }

        public void Open()
        {
            code = string.Empty;
            status = Status.Typing;
            root.SetActive(true);
            Render();
        }

        /// <summary>Đang "Đang vào phòng…" thì không đóng được (kết quả sắp về).</summary>
        public void Close()
        {
            if (status == Status.Joining) return;
            root.SetActive(false);
        }

        private void Update()
        {
            if (!IsOpen || status == Status.Joining) return;
            foreach (char c in Input.inputString)
            {
                if (c >= '0' && c <= '9') Type(c.ToString());
                else if (c == '\b') Delete();
                else if (c == '\n' || c == '\r') Submit();
            }
        }

        private void Type(string d)
        {
            if (status == Status.Joining || code.Length >= Length) return;
            code += d;
            status = Status.Typing;
            Render();
        }

        private void Delete()
        {
            if (status == Status.Joining || code.Length == 0) return;
            code = code.Substring(0, code.Length - 1);
            status = Status.Typing;
            Render();
        }

        private void Paste()
        {
            if (status == Status.Joining) return;
            string digitsOnly = string.Empty;
            foreach (char c in GUIUtility.systemCopyBuffer ?? string.Empty)
                if (c >= '0' && c <= '9') digitsOnly += c;
            if (digitsOnly.Length == 0) return;
            code = digitsOnly.Length > Length ? digitsOnly.Substring(0, Length) : digitsOnly;
            status = Status.Typing;
            Render();
        }

        private void Submit()
        {
            if (status == Status.Joining || code.Length != Length) return;
            status = Status.Joining;
            Render();
            GameServices.Rooms.JoinByCode(code, r =>
            {
                if (this == null) return;   // Phòng chờ đã đóng trong lúc chờ
                if (r == JoinResult.Ok)
                {
                    status = Status.Typing;
                    Close();
                    Joined?.Invoke();
                    return;
                }
                status = Status.Error;
                Render(ErrorText(r));
            });
        }

        public static string ErrorText(JoinResult r)
        {
            switch (r)
            {
                case JoinResult.NotFound: return "Mã phòng không tồn tại.";
                case JoinResult.Full:     return "Phòng đã đủ người.";
                case JoinResult.Started:  return "Phòng đã vào trận.";
                case JoinResult.Kicked:   return "Bạn đã bị mời ra khỏi phòng này.";
                // Chỉ máy khách (Đợt 3, 30/11/2026): thử mã trên kết nối riêng, phòng đang ở vẫn giữ nguyên.
                case JoinResult.NoConnection: return "Không kết nối được máy chủ.";
                case JoinResult.SameRoom: return "Bạn đang ở trong phòng này rồi.";
                default:                  return string.Empty;
            }
        }

        private void Render(string error = null)
        {
            bool full = code.Length == Length;
            for (int i = 0; i < Length; i++)
            {
                bool has = i < code.Length;
                digits[i].text = has ? code[i].ToString() : string.Empty;
                boxes[i].sprite = status == Status.Error ? boxError
                                : i == code.Length && status == Status.Typing ? boxCurrent
                                : has ? boxFilled : boxEmpty;
            }

            switch (status)
            {
                case Status.Joining:
                    message.text = "Đang vào phòng…";
                    message.color = joiningColor;
                    break;
                case Status.Error:
                    message.text = error ?? message.text;
                    message.color = errorColor;
                    break;
                default:
                    message.text = string.Empty;
                    break;
            }

            // Phím số mờ khi đã đủ 6 số; XOÁ khoá khi chưa có số; VÀO chỉ sáng khi đủ 6 số.
            foreach (var k in digitKeys) k.interactable = !full;
            foreach (var g in digitGroups) g.alpha = full ? 0.5f : 1f;
            deleteKey.interactable = code.Length > 0;
            enterKey.interactable = full;
            enterBackground.sprite = full ? enterOn : enterOff;
            enterLabel.fontSharedMaterial = full ? enterOnMaterial : enterOffMaterial;
            enterLabel.color = full ? Color.white : enterOffColor;
        }
    }
}
