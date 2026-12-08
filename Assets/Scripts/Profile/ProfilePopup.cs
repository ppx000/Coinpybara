using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;
using Coinpybara.Achievements;
using Coinpybara.Characters;
using Coinpybara.Online;
using Coinpybara.Settings;
using Coinpybara.Shop;

namespace Coinpybara.Profile
{
    /// <summary>
    /// Pop-up Hồ sơ người chơi (HANDOFF Chơi online bản 2 mục 5.6, mockup HoSo) — mở khi chạm capy / bảng tên ở Phòng chờ,
    /// avatar ở màn hình chính (hồ sơ của mình) và bảng người chơi trong ván online.
    ///   • Cột trái: capy 3D nhân vật đang diện trên mây + bục, tên, viên ID (bấm để chép). Của mình: nút bút đổi tên.
    ///   • Cột phải: hạng mùa (chỗ giữ cho Xếp hạng), 6 ô số liệu, phong độ 5 ván, Đang diện (+ ĐỔI ĐỒ nếu là mình và nơi mở cho
    ///     phép), Thành tựu 3 khu "đã xong/9". Không có danh hiệu. Hồ sơ của mình có thêm nút LỊCH SỬ ĐẤU (K33, mở
    ///     <see cref="MatchHistoryPopup"/>), góc trên phải cạnh khối hạng.
    /// Prefab Resources/Online/ProfilePopup (Canvas riêng), dựng bằng Coinpybara ▸ Dựng giao diện online. Mỗi scene tạo một bản
    /// khi cần (<see cref="Open"/>). Người khác: số liệu lấy từ <see cref="IProfileService"/>.
    /// </summary>
    public class ProfilePopup : MonoBehaviour
    {
        public const string ResourcePath = "Online/ProfilePopup";

        [Serializable]
        public class FormDot
        {
            public GameObject root;
            public Image background;
            public TextMeshProUGUI label;
        }

        public GameObject root;
        public Button closeButton;
        public Button outsideButton;

        [Header("Cot trai")]
        public CapyPortrait portrait;
        public TextMeshProUGUI nameText;
        public Button renameButton;
        public Button idButton;
        public TextMeshProUGUI idText;

        [Header("Hang (cho giu)")]
        public TextMeshProUGUI rankName;
        public TextMeshProUGUI rankNext;
        public TextMeshProUGUI rankPoints;
        public RectTransform rankFill;

        [Header("So lieu: van, ve nhat, ti le, bao vat, dau gia, ngay")]
        public TextMeshProUGUI[] statValues = new TextMeshProUGUI[6];

        [Header("Phong do")]
        public FormDot[] form = new FormDot[5];
        [Tooltip("Nen hang 1..4: vang, bac, dong, xam")]
        public Sprite[] formSprites = new Sprite[4];
        public Color formInkTop = Color.white;
        public Color formInkLast = new Color32(0x7A, 0x8B, 0xA3, 0xFF);

        [Header("Dang dien")]
        public Image characterImage;
        public TextMeshProUGUI characterName;
        public Image diceImage;
        public TextMeshProUGUI diceName;
        public Image backImage;
        public TextMeshProUGUI backName;
        public Button changeOutfitButton;

        [Header("Lich su dau (chi ho so cua minh)")]
        public Button historyButton;

        [Header("Thanh tuu")]
        public TextMeshProUGUI[] areaDone = new TextMeshProUGUI[3];

        [Header("Du lieu")]
        public ShopCatalog shopCatalog;
        public AchievementCatalog achievementCatalog;
        public RenameDialog renameDialog;

        private static ProfilePopup instance;
        private Action changeOutfit;
        private OnlinePlayer showing;
        private int request;

        /// <summary>
        /// Mở hồ sơ. <paramref name="player"/> null = của mình. <paramref name="onChangeOutfit"/> khác null thì hồ sơ của mình
        /// có nút ĐỔI ĐỒ (pop-up tự đóng rồi gọi).
        /// </summary>
        public static void Open(OnlinePlayer player, Action onChangeOutfit = null)
        {
            if (instance == null)
            {
                var prefab = Resources.Load<ProfilePopup>(ResourcePath);
                if (prefab == null)
                {
                    Debug.LogError($"[ProfilePopup] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                    return;
                }
                instance = Instantiate(prefab);
                instance.name = prefab.name;
            }
            instance.Show(player, onChangeOutfit);
        }

        public static bool IsOpen => instance != null && instance.root.activeSelf;

        /// <summary>Đóng nếu đang mở (Phòng chờ vào ghép bàn / vào ván — rà lỗi 02/12 #17).</summary>
        public static void CloseIfOpen()
        {
            if (IsOpen) instance.Close();
        }

        private void Awake()
        {
            closeButton.onClick.AddListener(Close);
            if (outsideButton != null) outsideButton.onClick.AddListener(Close);
            renameButton.onClick.AddListener(() => renameDialog.Show(GameServices.Account.DisplayName));
            // Hộp Đổi tên chỉ phát Saved khi máy chủ đã lưu xong (Đợt 4). Tên trên hồ sơ đổi theo NameChanged — kể cả khi bấm
            // HUỶ / đóng hồ sơ lúc đang lưu mà máy chủ vẫn lưu xong.
            renameDialog.Saved += n =>
            {
                var box = Coinpybara.UI.NoticeDialog.Instance;
                if (box != null) box.Toast("Đã đổi tên thành " + n);
            };
            GameServices.Account.NameChanged += OnNameChanged;
            idButton.onClick.AddListener(() => GUIUtility.systemCopyBuffer = idText.text.Replace("ID ", string.Empty));
            changeOutfitButton.onClick.AddListener(() =>
            {
                var act = changeOutfit;
                Close();
                act?.Invoke();
            });
            historyButton.onClick.AddListener(MatchHistoryPopup.Open);
            renameDialog.Hide();
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            GameServices.Account.NameChanged -= OnNameChanged;
            if (instance == this) instance = null;
        }

        /// <summary>Tên của mình vừa đổi (máy chủ đã lưu): đang xem hồ sơ của mình thì đổi tên theo.</summary>
        private void OnNameChanged()
        {
            if (this == null || !root.activeSelf) return;
            bool self = showing == null || showing.id == Coinpybara.Net.ServerConfig.MyUid;
            if (self) nameText.text = GameServices.Account.DisplayName;
        }

        private void Show(OnlinePlayer player, Action onChangeOutfit)
        {
            bool self = player == null || player.id == Coinpybara.Net.ServerConfig.MyUid;
            showing = player;
            changeOutfit = self ? onChangeOutfit : null;
            // Bản tạo ở màn hình chính có thể đang bị tắt cùng các gốc khác (Phòng chờ / Kho đồ mở chồng lên).
            gameObject.SetActive(true);
            root.SetActive(true);
            renameDialog.Hide();
            int my = ++request;
            if (self) Bind(SelfCard.Build(shopCatalog, achievementCatalog));
            else
            {
                // Hiện ngay tên + nhân vật, số liệu điền khi máy chủ trả về. Trong lúc chờ để trống (unknown → "—"), kẻo các ô
                // hiện số 0 / 0% của thẻ rỗng rồi mới nhảy sang số thật (30/11/2026).
                Bind(new PlayerCard { name = player.name, characterId = player.characterId, idText = "…", unknown = true });
                GameServices.Profiles.Get(player, card =>
                {
                    if (this == null || my != request || card == null || !root.activeSelf) return;   // đã đổi scene / mở hồ sơ khác
                    Bind(card);
                });
            }
        }

        public void Close()
        {
            renameDialog.Hide();
            root.SetActive(false);
        }

        /// <summary>
        /// Bot chủ phòng thêm ở Phòng chờ có tên kiểu "Bé Ong (máy)" (máy chủ đặt, Server/worker/src/game/people.ts). Hồ sơ chỉ hiện
        /// "Bé Ong" (user chốt 06/12/2026, ảnh 662); Phòng chờ vẫn giữ đuôi "(máy)".
        /// </summary>
        private static string ShownName(string name)
        {
            const string botSuffix = " (máy)";
            return name != null && name.EndsWith(botSuffix) ? name.Substring(0, name.Length - botSuffix.Length) : name;
        }

        private void Bind(PlayerCard c)
        {
            portrait.Show(c.characterId);
            nameText.text = ShownName(c.name);
            renameButton.gameObject.SetActive(c.self);
            idText.text = "ID " + c.idText;

            // unknown: máy chủ chưa có hồ sơ người này — để trống, không bịa số (user chốt 29/11/2026).
            const string blank = "—";
            // Chưa có chế độ Xếp hạng: "Chưa xếp hạng", không dòng "Lên …", không thanh tiến độ (user chốt 30/11/2026).
            bool ranked = !c.unknown && !string.IsNullOrEmpty(c.rankName);
            rankName.text = c.unknown ? blank : ranked ? c.rankName : "Chưa xếp hạng";
            rankNext.text = ranked ? c.rankNext : string.Empty;
            rankPoints.text = ranked ? $"{c.rankPoints}/{c.rankMax}" : string.Empty;
            rankFill.anchorMax = new Vector2(ranked && c.rankMax > 0 ? Mathf.Clamp01((float)c.rankPoints / c.rankMax) : 0f, 1f);
            if (rankFill.parent != null) rankFill.parent.gameObject.SetActive(ranked);

            statValues[0].text = c.unknown ? blank : c.played.ToString();
            statValues[1].text = c.unknown ? blank : c.wins.ToString();
            statValues[2].text = c.unknown ? blank : c.WinRate + "%";
            statValues[3].text = c.unknown ? blank : c.relics.ToString();
            statValues[4].text = c.unknown ? blank : c.auctions.ToString();
            statValues[5].text = c.unknown ? blank : c.streak.ToString();

            for (int i = 0; i < form.Length; i++)
            {
                bool has = !c.unknown && i < c.recent.Count;
                form[i].root.SetActive(has);
                if (!has) continue;
                int r = Mathf.Clamp(c.recent[i], 1, 4);
                form[i].background.sprite = formSprites[r - 1];
                form[i].label.text = "#" + r;
                form[i].label.color = r == 4 ? formInkLast : formInkTop;
            }

            SetItem(characterImage, characterName, c.characterId);
            SetItem(diceImage, diceName, c.diceId);
            SetItem(backImage, backName, c.backId);
            changeOutfitButton.gameObject.SetActive(c.self && changeOutfit != null);
            historyButton.gameObject.SetActive(c.self);

            for (int i = 0; i < areaDone.Length; i++) areaDone[i].text = c.unknown ? blank : $"{c.areaDone[i]}/{c.areaTotal[i]}";
        }

        private void SetItem(Image img, TextMeshProUGUI label, string id)
        {
            var item = shopCatalog != null && !string.IsNullOrEmpty(id) ? shopCatalog.Find(id) : null;
            img.enabled = item != null && item.image != null;
            if (img.enabled) img.sprite = item.image;
            label.text = item != null ? item.displayName : string.Empty;
        }
    }
}
