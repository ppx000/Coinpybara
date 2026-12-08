using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Net;
using Coinpybara.Tutorial;

namespace Coinpybara.Shop
{
    /// <summary>
    /// Điều khiển màn Cửa hàng (scene Shop): header số dư + nút quay lại, 7 tab dọc, các trang, popup.
    /// Scene dựng bằng menu Coinpybara ▸ Dựng màn Cửa hàng — đừng kéo thả tay.
    ///
    /// Luồng mua (HANDOFF mục 4): bấm MUA / viền giá → Xác nhận mua → MUA trừ Quýt → Nhận được →
    /// TRANG BỊ NGAY (Đang dùng) hoặc ĐỂ SAU (Đã có) → về tab trước.
    /// Gacha (tab Giới hạn): ShopLimitedPage. Nạp Ngọc: nút "+" hoặc NẠP NGỌC ở popup Thiếu Ngọc → ẩn thanh tab,
    /// header đổi "NẠP NGỌC" chỉ còn ô Ngọc; nút ← quay về tab trước.
    /// Tab chưa có trang (Trang phục, Mặt thẻ) và Giới hạn khi sự kiện không mở → báo "sắp ra mắt".
    /// </summary>
    public class ShopController : MonoBehaviour
    {
        [SerializeField] private ShopCatalog catalog;
        [Tooltip("Scene quay ve khi mo thang scene Shop (khong mo chong)")]
        [SerializeField] private string menuScene = "MainMenu";
        [Tooltip("Tab mo dau. Gioi han ma su kien khong mo thi vao Noi bat")]
        [SerializeField] private ShopTab startTab = ShopTab.Limited;

        [Header("Header")]
        [SerializeField] private Button backButton;
        [SerializeField] private TextMeshProUGUI titleText;
        [SerializeField] private GameObject quytPill;
        [SerializeField] private TextMeshProUGUI quytText;
        [SerializeField] private TextMeshProUGUI ngocText;
        [SerializeField] private Button topUpButton;

        [Header("Nen")]
        [Tooltip("Lop phu sang cua cac tab")]
        [SerializeField] private GameObject shopVeil;
        [Tooltip("Lop phu tim cua man Nap Ngoc")]
        [SerializeField] private GameObject topUpVeil;

        [Header("Tab + trang")]
        [SerializeField] private GameObject tabBar;
        [SerializeField] private ShopTabView[] tabs = new ShopTabView[7];
        [SerializeField] private ShopLimitedPage limitedPage;
        [SerializeField] private ShopFeaturedPage featuredPage;
        [SerializeField] private ShopCatalogPage charactersPage;
        [SerializeField] private ShopCatalogPage dicePage;
        [SerializeField] private ShopCatalogPage cardBacksPage;
        [SerializeField] private ShopTopUpPage topUpPage;

        [Header("Popup")]
        [SerializeField] private ShopConfirmPopup confirmPopup;
        [SerializeField] private ShopReceivedPopup receivedPopup;
        [SerializeField] private GachaResultPopup gachaResultPopup;
        [SerializeField] private GachaInfoPopup gachaInfoPopup;
        [SerializeField] private ShopNoGemsPopup noGemsPopup;
        [Tooltip("Lop trong suot chan cham luc cay dang rung")]
        [SerializeField] private GameObject busyBlocker;

        [Header("Thong bao")]
        [SerializeField] private GameObject toast;
        [SerializeField] private TextMeshProUGUI toastText;
        [SerializeField] private float toastSeconds = 2f;

        public ShopCatalog Catalog => catalog;

        private ShopTab current;
        private bool topUpMode;
        private string shopTitle;
        private Coroutine toastRoutine;

        private void Start()
        {
            if (catalog == null)
            {
                Debug.LogError("[Shop] ShopController chưa gắn ShopCatalog — chạy lại Coinpybara ▸ Dựng màn Cửa hàng.");
                return;
            }

            Coinpybara.Analytics.GameAnalytics.Screen("shop");
            shopTitle = titleText != null ? titleText.text : string.Empty;
            if (backButton != null) backButton.onClick.AddListener(Back);
            if (topUpButton != null) topUpButton.onClick.AddListener(OpenTopUp);
            foreach (var t in tabs)
            {
                if (t == null || t.button == null) continue;
                var tab = t.tab;
                t.button.onClick.AddListener(() => ShowTab(tab));
            }

            if (limitedPage != null) limitedPage.Init(this);
            if (featuredPage != null) featuredPage.Init(this);
            foreach (var p in CatalogPages()) p.Init(this);
            if (topUpPage != null) topUpPage.Init(this);

            if (confirmPopup != null) confirmPopup.Hide();
            Hide(receivedPopup != null ? receivedPopup.root : null);
            Hide(gachaResultPopup != null ? gachaResultPopup.root : null);
            if (gachaInfoPopup != null) gachaInfoPopup.Hide();
            if (noGemsPopup != null) noGemsPopup.Hide();
            Hide(busyBlocker);
            Hide(toast);
            SetTopUpMode(false);

            // Cấu hình máy chủ (giá, ưu đãi, Rung Cây…): màn hiện ngay bản đang giữ, hỏi ngầm bản mới — có thì vẽ lại (không chặn).
            ShopConfig.Audit(catalog);
            GameConfig.Changed += OnConfigChanged;
            GameConfig.Refresh();

            var want = ShopScene.TakeRequestedTab() ?? startTab;
            var first = want == ShopTab.Limited && !GachaService.IsActive() ? ShopTab.Featured : want;
            current = first;
            ShowTab(first);
            if (ShopScene.TakeRequestedTopUp())
            {
                topUpFromMenu = true;   // user chốt 06/12/2026: mở từ nút + ở màn hình chính thì Quay lại về thẳng màn hình chính
                OpenTopUp();
            }
        }

        private void OnDestroy() => GameConfig.Changed -= OnConfigChanged;

        /// <summary>Có cấu hình mới từ máy chủ (đổi giá, ưu đãi, Rung Cây…): vẽ lại. Sự kiện Rung Cây vừa hết mà đang ở tab Giới hạn thì về Nổi bật.</summary>
        private void OnConfigChanged()
        {
            ShopConfig.Audit(catalog);
            if (busyBlocker != null && busyBlocker.activeSelf) return;   // cây đang rung: ShowGachaResults sẽ vẽ lại ngay sau đó
            if (!topUpMode && current == ShopTab.Limited && PageOf(current) == null) ShowTab(ShopTab.Featured);
            else RefreshAll();
        }

        private static void Hide(GameObject go)
        {
            if (go != null) go.SetActive(false);
        }

        /// <summary>Đóng Cửa hàng về màn hình chính (LIÊN KẾT NGAY của hộp nhắc liên kết ở trang Nạp Ngọc).</summary>
        public void CloseShop() => ShopScene.Close(menuScene);

        private bool topUpFromMenu;

        private void Back()
        {
            if (topUpMode && topUpFromMenu)
            {
                topUpFromMenu = false;
                ShopScene.Close(menuScene);
                return;
            }
            if (topUpMode)
            {
                SetTopUpMode(false);
                ShowTab(PageOf(current) != null ? current : ShopTab.Featured);   // sự kiện vừa hết hạn lúc đang nạp
                return;
            }
            ShopScene.Close(menuScene);
        }

        // ============================================================
        //  TAB
        // ============================================================

        public void ShowTab(ShopTab tab)
        {
            var page = PageOf(tab);
            if (page == null)
            {
                Toast($"{TabName(tab)} — sắp ra mắt!");
                return;
            }

            current = tab;
            foreach (var t in tabs) if (t != null) t.SetActive(t.tab == tab);
            foreach (var p in AllPages()) if (p != null) p.SetActive(p == page);
            RefreshAll();
        }

        private GameObject PageOf(ShopTab tab)
        {
            switch (tab)
            {
                case ShopTab.Limited:
                    return limitedPage != null && GachaService.IsActive() ? limitedPage.gameObject : null;
                case ShopTab.Featured:   return featuredPage != null ? featuredPage.gameObject : null;
                case ShopTab.Characters: return charactersPage != null ? charactersPage.gameObject : null;
                case ShopTab.Dice:       return dicePage != null ? dicePage.gameObject : null;
                case ShopTab.CardBacks:  return cardBacksPage != null ? cardBacksPage.gameObject : null;
                default:                 return null;
            }
        }

        private GameObject[] AllPages() => new[]
        {
            limitedPage != null ? limitedPage.gameObject : null,
            featuredPage != null ? featuredPage.gameObject : null,
            charactersPage != null ? charactersPage.gameObject : null,
            dicePage != null ? dicePage.gameObject : null,
            cardBacksPage != null ? cardBacksPage.gameObject : null,
            topUpPage != null ? topUpPage.gameObject : null,
        };

        private IEnumerable<ShopCatalogPage> CatalogPages()
        {
            if (charactersPage != null) yield return charactersPage;
            if (dicePage != null) yield return dicePage;
            if (cardBacksPage != null) yield return cardBacksPage;
        }

        private static string TabName(ShopTab tab)
        {
            switch (tab)
            {
                case ShopTab.Limited:   return "Giới hạn";
                case ShopTab.Outfits:   return "Trang phục";
                case ShopTab.CardFaces: return "Mặt thẻ";
                default:                return tab.ToString();
            }
        }

        // ============================================================
        //  NẠP NGỌC
        // ============================================================

        public void OpenTopUp()
        {
            if (topUpMode || topUpPage == null) return;
            SetTopUpMode(true);
            foreach (var p in AllPages()) if (p != null) p.SetActive(p == topUpPage.gameObject);
            RefreshAll();
        }

        private void SetTopUpMode(bool on)
        {
            topUpMode = on;
            if (tabBar != null) tabBar.SetActive(!on);
            if (quytPill != null) quytPill.SetActive(!on);
            if (shopVeil != null) shopVeil.SetActive(!on);
            if (topUpVeil != null) topUpVeil.SetActive(on);
            if (titleText != null) titleText.text = on ? "NẠP NGỌC" : shopTitle;
        }

        // ============================================================
        //  LÀM MỚI
        // ============================================================

        public void RefreshAll()
        {
            ShowBalances(PlayerProfile.Quyt, PlayerProfile.Ngoc);

            if (topUpMode && topUpFromMenu)
            {
                topUpFromMenu = false;
                ShopScene.Close(menuScene);
                return;
            }
            if (topUpMode)
            {
                if (topUpPage != null) topUpPage.Refresh();
                return;
            }
            switch (current)
            {
                case ShopTab.Limited:    if (limitedPage != null) limitedPage.Refresh(); break;
                case ShopTab.Featured:   if (featuredPage != null) featuredPage.Refresh(); break;
                case ShopTab.Characters: if (charactersPage != null) charactersPage.Refresh(); break;
                case ShopTab.Dice:       if (dicePage != null) dicePage.Refresh(); break;
                case ShopTab.CardBacks:  if (cardBacksPage != null) cardBacksPage.Refresh(); break;
            }
        }

        /// <summary>Hiện số dư trên header (gacha: Ngọc trừ ngay, Quýt chờ tới lúc lật kết quả).</summary>
        public void ShowBalances(int quyt, int ngoc)
        {
            if (quytText != null) quytText.text = ShopText.Money(quyt);
            if (ngocText != null) ngocText.text = ShopText.Money(ngoc);
        }

        // ============================================================
        //  GACHA
        // ============================================================

        public void SetBusy(bool busy)
        {
            if (busyBlocker != null) busyBlocker.SetActive(busy);
        }

        public void ShowGachaInfo()
        {
            if (gachaInfoPopup != null) gachaInfoPopup.Show(catalog);
        }

        public void ShowGachaResults(List<GachaResult> results, Action closed)
        {
            RefreshAll();
            if (gachaResultPopup == null) { closed?.Invoke(); return; }
            gachaResultPopup.Show(catalog, results, () => { RefreshAll(); closed?.Invoke(); });
        }

        public void ShowNoGems(int cost)
        {
            if (noGemsPopup != null) noGemsPopup.Show(cost - PlayerProfile.Ngoc, PlayerProfile.Ngoc, OpenTopUp);
        }

        // ============================================================
        //  MUA / TRANG BỊ
        // ============================================================

        /// <summary>Nút ở panel xem trước hoặc viền giá ô ưu đãi: Mua → hỏi xác nhận; Đã có → trang bị luôn.</summary>
        public void RequestAction(ShopItem item, ShopItemState state)
        {
            switch (state)
            {
                case ShopItemState.Buy:
                    if (confirmPopup != null) confirmPopup.Show(item, () => Purchase(item));
                    break;
                case ShopItemState.Owned:
                    ShopService.Equip(item, _ => RefreshAll());
                    break;
            }
        }

        private void Purchase(ShopItem item)
        {
            ShopService.Buy(catalog, item, ok =>
            {
                RefreshAll();   // lỗi (không đủ Quýt, đã có, giá đổi…) đã được báo nhanh; state đã tải lại cho khớp
                if (!ok || receivedPopup == null) return;
                receivedPopup.Show(item, () => ShopService.Equip(item, _ => RefreshAll()), RefreshAll);
            });
        }

        // ============================================================
        //  THÔNG BÁO
        // ============================================================

        private void Toast(string message)
        {
            if (toast == null || toastText == null) return;
            if (toastRoutine != null) StopCoroutine(toastRoutine);
            toastRoutine = StartCoroutine(ToastRoutine(message));
        }

        private IEnumerator ToastRoutine(string message)
        {
            toastText.text = message;
            toast.SetActive(true);
            yield return new WaitForSecondsRealtime(toastSeconds);
            toast.SetActive(false);
            toastRoutine = null;
        }
    }
}
