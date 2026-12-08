using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Menu
{
    /// <summary>
    /// Pop-up CHẾ ĐỘ (HANDOFF Chơi online bản 2 mục 5.1, mockup Main.dc.html) — mở từ nút "Chế độ Thường" ở màn hình chính.
    /// 3 thẻ: Ghép nhanh (chọn 2 / 3 / 4 người + TÌM VÁN), Lập đội (TẠO PHÒNG; đang chờ máy chủ thì "ĐANG TẠO…" xám —
    /// <see cref="SetRoomBusy"/>), Chơi với máy (2 / 3 / 4 + CHƠI NGAY).
    /// Mỗi thẻ nhớ lựa chọn số người riêng (PlayerPrefs), mặc định 4. Có bị khoá ghép trận hay không là việc của OnlineMenu.
    /// </summary>
    public class ModeSelectPopup : MonoBehaviour
    {
        [Serializable]
        public class SizePicker
        {
            public Button[] options = new Button[3];
            public Image[] backgrounds = new Image[3];
            public TextMeshProUGUI[] labels = new TextMeshProUGUI[3];
            [Tooltip("Mo ta co {0} = so nguoi con lai")]
            public TextMeshProUGUI description;
            public string descriptionFormat;
            public Color inkOff = Color.black;
            [HideInInspector] public int value = 4;
        }

        private const string KeyQuick = "coinpybara.mode.quickSize";
        private const string KeyBots = "coinpybara.mode.botSize";

        public GameObject root;
        public Button closeButton;
        public Button outsideButton;
        public SizePicker quick = new SizePicker();
        public Button findButton;
        [Tooltip("Nut MO PHONG cua the Lap doi")]
        public Button roomCard;
        [Tooltip("Chu tren nut MO PHONG (doi thanh DANG MO… khi cho may chu)")]
        public TextMeshProUGUI roomLabel;
        public SizePicker bots = new SizePicker();
        public Button playBotsButton;
        [Tooltip("Nen lua chon dang chon / chua chon")]
        public Sprite optionOn, optionOff;
        public Color inkOn = new Color32(0xFF, 0xD5, 0x4A, 0xFF);

        /// <summary>TÌM VÁN với cỡ bàn.</summary>
        public event Action<int> FindRequested;
        /// <summary>Bấm thẻ Lập đội.</summary>
        public event Action RoomRequested;
        /// <summary>CHƠI NGAY với số người.</summary>
        public event Action<int> PlayBotsRequested;

        private bool wired;
        /// <summary>Chữ builder đặt trên nút TẠO PHÒNG (trả lại sau khi hết chờ).</summary>
        private string roomIdleText;

        public bool IsOpen => root != null && root.activeSelf;

        /// <summary>
        /// Đang chờ máy chủ mở phòng (Đợt 3, 30/11/2026): nút TẠO PHÒNG đổi chữ "ĐANG TẠO…", xám (màu khoá mặc định của Button) và
        /// không bấm được; xong thì trả lại như cũ.
        /// </summary>
        public void SetRoomBusy(bool busy)
        {
            Wire();
            roomCard.interactable = !busy;
            if (roomLabel == null)
            {
                Debug.LogError("[ModeSelectPopup] Thiếu chữ nút TẠO PHÒNG (roomLabel) — chạy Coinpybara ▸ Dựng giao diện online.");
                return;
            }
            roomLabel.text = busy ? "ĐANG TẠO…" : roomIdleText;
        }

        public void Open()
        {
            Wire();
            Select(quick, PlayerPrefs.GetInt(KeyQuick, 4), null);
            Select(bots, PlayerPrefs.GetInt(KeyBots, 4), null);
            root.SetActive(true);
            Coinpybara.Analytics.GameAnalytics.Screen("mode_select");
        }

        public void Close()
        {
            if (root != null) root.SetActive(false);
        }

        private void Awake() => Wire();

        private void Wire()
        {
            if (wired) return;
            wired = true;
            roomIdleText = roomLabel != null ? roomLabel.text : null;
            closeButton.onClick.AddListener(Close);
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            for (int i = 0; i < 3; i++)
            {
                int n = i + 2;
                quick.options[i].onClick.AddListener(() => Select(quick, n, KeyQuick));
                bots.options[i].onClick.AddListener(() => Select(bots, n, KeyBots));
            }
            findButton.onClick.AddListener(() => FindRequested?.Invoke(quick.value));
            roomCard.onClick.AddListener(() => RoomRequested?.Invoke());
            playBotsButton.onClick.AddListener(() => PlayBotsRequested?.Invoke(bots.value));
        }

        private void Select(SizePicker p, int n, string key)
        {
            p.value = Mathf.Clamp(n, 2, 4);
            if (key != null)
            {
                PlayerPrefs.SetInt(key, p.value);
                PlayerPrefs.Save();
            }
            for (int i = 0; i < 3; i++)
            {
                bool on = i + 2 == p.value;
                p.backgrounds[i].sprite = on ? optionOn : optionOff;
                p.labels[i].color = on ? inkOn : p.inkOff;
            }
            if (p.description != null) p.description.text = string.Format(p.descriptionFormat, p.value - 1);
        }
    }
}
