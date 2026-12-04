using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Popup sự kiện Rung Cây (Figma Shop_GioiHan_ThongTin / _LichSu): hai tab "Thông tin chi tiết" (tỉ lệ, bảo
    /// hiểm, luật) và "Lịch sử quay" (bảng Lượt / Nhận được / Kết quả / Thời gian, mới nhất ở trên, dòng
    /// nhân vật giới hạn tô vàng). Mọi con số lấy từ cấu hình máy chủ (ShopConfig) nên đổi trên trang quản trị là chữ đổi theo.
    /// </summary>
    public class GachaInfoPopup : MonoBehaviour
    {
        public GameObject root;
        public Button closeButton;

        [Header("Tab")]
        public Button infoTab;
        public Image infoTabBg;
        public Button historyTab;
        public Image historyTabBg;
        public Sprite tabOn, tabOff;
        public GameObject infoPage;
        public GameObject historyPage;

        [Header("Ti le")]
        public Image limitedPicture;
        public TextMeshProUGUI limitedName;
        public TextMeshProUGUI limitedPercent;
        [Tooltip("Anh cac nhan vat thuong, chong nhau")]
        public Image[] commonPictures = new Image[3];
        public TextMeshProUGUI commonPercent;
        [Tooltip("Moi muc Quyt mot dong, cung thu tu gacha.quyt cua may chu (= catalog.gachaQuyt)")]
        public TextMeshProUGUI[] tierNames = new TextMeshProUGUI[3];
        public TextMeshProUGUI[] tierPercents = new TextMeshProUGUI[3];

        [Header("Bao hiem + luat")]
        public Image pityFill;
        public TextMeshProUGUI pityText;
        public TextMeshProUGUI[] rules = new TextMeshProUGUI[4];

        [Header("Lich su")]
        public RectTransform historyContent;
        public GachaHistoryRow rowTemplate;
        public ScrollRect historyScroll;
        public Color rowColor = Color.white;
        public Color limitedRowColor = new Color32(0xFF, 0xF1, 0xB8, 0xFF);

        private ShopCatalog catalog;
        private readonly List<GachaHistoryRow> rows = new List<GachaHistoryRow>();

        private void Awake()
        {
            if (closeButton != null) closeButton.onClick.AddListener(Hide);
            if (infoTab != null) infoTab.onClick.AddListener(() => SetTab(false));
            if (historyTab != null) historyTab.onClick.AddListener(() => SetTab(true));
            if (rowTemplate != null) rowTemplate.gameObject.SetActive(false);
        }

        public void Show(ShopCatalog cat)
        {
            catalog = cat;
            if (root != null) root.SetActive(true);
            SetTab(false);
        }

        public void Hide()
        {
            if (root != null) root.SetActive(false);
        }

        private void SetTab(bool history)
        {
            if (infoTabBg != null) infoTabBg.sprite = history ? tabOff : tabOn;
            if (historyTabBg != null) historyTabBg.sprite = history ? tabOn : tabOff;
            if (infoPage != null) infoPage.SetActive(!history);
            if (historyPage != null) historyPage.SetActive(history);
            if (history) FillHistory(); else FillInfo();
        }

        // ============================================================
        //  THÔNG TIN CHI TIẾT
        // ============================================================

        private void FillInfo()
        {
            var limited = catalog.Find(ShopConfig.LimitedId);
            string limitedTitle = limited != null ? limited.displayName : ShopConfig.LimitedId;
            if (limitedPicture != null) { limitedPicture.sprite = limited?.image; limitedPicture.enabled = limited?.image != null; }
            if (limitedName != null) limitedName.text = limitedTitle;
            if (limitedPercent != null) limitedPercent.text = GachaService.Percent(ShopConfig.LimitedWeight);

            for (int i = 0; i < commonPictures.Length; i++)
            {
                if (commonPictures[i] == null) continue;
                var commonIds = ShopConfig.CommonIds;
                var it = i < commonIds.Length ? catalog.Find(commonIds[i]) : null;
                commonPictures[i].sprite = it?.image;
                commonPictures[i].enabled = it?.image != null;
            }
            if (commonPercent != null) commonPercent.text = GachaService.Percent(ShopConfig.CommonWeight);

            var tierCfg = ShopConfig.Tiers;
            int tiers = tierCfg.Length;
            if (tiers != tierNames.Length)
                Debug.LogError($"[Shop] Danh mục có {tiers} mức Quýt nhưng popup có {tierNames.Length} dòng — chạy lại Coinpybara ▸ Dựng màn Cửa hàng.");
            for (int i = 0; i < tierNames.Length; i++)
            {
                bool on = i < tiers;
                if (tierNames[i] != null) tierNames[i].text = on ? $"+{ShopText.Money(tierCfg[i].amount)} Quýt" : string.Empty;
                if (tierPercents[i] != null) tierPercents[i].text = on ? GachaService.Percent(tierCfg[i].weight) : string.Empty;
            }

            if (pityFill != null) pityFill.fillAmount = GachaService.PityProgress();
            if (pityText != null) pityText.text = $"Còn {GachaService.PityLeft()} lượt nữa chắc chắn ra {limitedTitle}.";

            string[] lines =
            {
                $"Lượt thứ {ShopConfig.Pity} chắc chắn ra {limitedTitle}. Ra rồi thì bộ đếm về 0.",
                $"Nhân vật thường đã có thì đổi thành {ShopText.Money(ShopConfig.DuplicateQuyt)} Quýt.",
                $"Đã có {limitedTitle} thì lượt giới hạn đổi thành {ShopText.Money(ShopConfig.LimitedOwnedQuyt)} Quýt.",
                $"Sự kiện kết thúc sau {GachaService.DaysLeft()} ngày.",
            };
            for (int i = 0; i < rules.Length && i < lines.Length; i++)
                if (rules[i] != null) rules[i].text = "•  " + lines[i];
        }

        // ============================================================
        //  LỊCH SỬ QUAY
        // ============================================================

        private void FillHistory()
        {
            if (historyContent == null || rowTemplate == null) return;
            var history = GachaService.History();
            while (rows.Count < history.Count)
            {
                var row = Instantiate(rowTemplate, historyContent);
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                bool on = i < history.Count;
                rows[i].gameObject.SetActive(on);
                if (on) rows[i].Bind(catalog, history[i], history[i].IsLimited ? limitedRowColor : rowColor);
            }
            if (historyScroll != null) historyScroll.verticalNormalizedPosition = 1f;
        }
    }
}
