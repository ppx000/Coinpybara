using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using Coinpybara.Core;

namespace Coinpybara.UI
{
    /// <summary>Một người trong pop-up Bốc thẻ (theo vòng bàn).</summary>
    public struct TurnDrawPerson
    {
        public string name;
        public Sprite avatar;
        public bool mine;
    }

    /// <summary>
    /// Pop-up Bốc thẻ chọn lượt đầu ván (Docs/HANDOFF_Coinpybara_BocTheChonLuot.md, mockup Docs/boc-the-mockup/).
    /// Lớp tối phủ cả màn; tiêu đề → thanh thời gian 5 s → hàng n thẻ úp căn giữa. Mỗi người chọn một thẻ; cả bàn chọn xong
    /// hoặc hết giờ thì lật tất cả cùng lúc, thẻ số 1 sáng vàng + ĐI TRƯỚC, tiêu đề đổi tên người đi trước. Giữ 1 s từ lúc
    /// lật rồi đóng (~0,55 s). Không có thông báo sau khi đóng (user bỏ 29/11/2026).
    /// Prefab Resources/Online/TurnDrawPopup (Canvas riêng), dựng bằng Coinpybara ▸ Dựng pop-up Bốc thẻ.
    /// Dùng cho ván online và Chơi với máy; màn Hướng dẫn không bốc thẻ.
    /// </summary>
    public class TurnDrawPopup : MonoBehaviour
    {
        public const string ResourcePath = "Online/TurnDrawPopup";
        private const string DefaultBack = "CardsRounded/BACK_Normal";

        [Header("Tham chiếu")]
        public CanvasGroup dimGroup;
        [Tooltip("Cả khối tiêu đề + thanh + hàng thẻ (hiệu ứng đóng)")]
        public RectTransform block;
        public CanvasGroup blockGroup;
        public TextMeshProUGUI title;
        [Tooltip("Rãnh thanh thời gian — tắt khi lật (vẫn giữ chỗ)")]
        public GameObject bar;
        public RectTransform barFill;
        public HorizontalGradient barGradient;
        [Tooltip("4 cột thẻ; dùng n cột đầu")]
        public TurnDrawCardView[] cards;

        [Header("Bố cục (đơn vị khung 2145×965)")]
        public float cardWidth = 250f;
        public float cardGap = 60f;
        public float barWidth = 560f;

        [Header("Chữ")]
        public string pickTitle = "BỐC THẺ CHỌN LƯỢT";
        public string meFirstTitle = "BẠN ĐI TRƯỚC!";
        [Tooltip("{0} = tên người đi trước, in hoa")]
        public string otherFirstTitle = "{0} ĐI TRƯỚC!";

        [Header("Thanh thời gian")]
        [Tooltip("Còn bấy nhiêu giây thì đổi sang đỏ (user chốt 29/11/2026: 2 giây cuối)")]
        public float hotSeconds = 2f;
        public Color barLeft = new Color32(0xFF, 0xD5, 0x4A, 0xFF);
        public Color barRight = new Color32(0xFF, 0x9F, 0x2E, 0xFF);
        public Color hotLeft = new Color32(0xFF, 0x8F, 0xA3, 0xFF);
        public Color hotRight = new Color32(0xE5, 0x48, 0x5F, 0xFF);

        [Header("Nhịp (mockup Main.dc.html)")]
        [Tooltip("Giữ pop-up bấy lâu tính từ lúc bắt đầu lật")]
        public float holdSeconds = 1f;
        [Tooltip("Khối: 1 → 1,04 (30% đầu) → 0,7 và mờ hẳn, ease-in")]
        public float blockOutSeconds = 0.45f;
        [Tooltip("Lớp tối mờ dần, trễ sau khối")]
        public float dimOutDelay = 0.2f;
        public float dimOutSeconds = 0.35f;

        /// <summary>Tạo pop-up từ prefab. Thiếu prefab thì báo lỗi, trả null.</summary>
        public static TurnDrawPopup Create()
        {
            var prefab = Resources.Load<TurnDrawPopup>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[TurnDrawPopup] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng pop-up Bốc thẻ.");
                return null;
            }
            var p = Instantiate(prefab);
            p.name = prefab.name;
            return p;
        }

        /// <summary>Chạy cả luồng bốc thẻ tới lúc pop-up tắt hẳn (rồi tự huỷ). Kết quả đọc ở <paramref name="draw"/>.First.</summary>
        public IEnumerator Play(ITurnDraw draw, IReadOnlyList<TurnDrawPerson> people)
        {
            int n = draw.Cards;
            if (n > cards.Length || people.Count != n)
            {
                Debug.LogError($"[TurnDrawPopup] {n} thẻ, {people.Count} người, prefab có {cards.Length} cột — không chạy được.");
                Destroy(gameObject);
                yield break;
            }

            var back = BackSprite();
            float total = n * cardWidth + (n - 1) * cardGap;
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                bool used = i < n;
                c.gameObject.SetActive(used);
                if (!used) continue;
                var rt = (RectTransform)c.transform;
                rt.anchoredPosition = new Vector2(-total * 0.5f + cardWidth * 0.5f + i * (cardWidth + cardGap), rt.anchoredPosition.y);
                c.Slot = i;
                c.ResetCard(back);
                int slot = i;
                c.button.onClick.RemoveAllListeners();
                c.button.onClick.AddListener(() => { if (CanPick(draw, slot)) draw.RequestPick(slot); });
            }
            title.text = pickTitle;
            bar.SetActive(true);
            dimGroup.alpha = 1f;
            blockGroup.alpha = 1f;
            block.localScale = Vector3.one;

            void OnPicked(int who, int slot)
            {
                var p = people[who];
                cards[slot].ShowPicked(p.name, p.avatar, p.mine);
            }
            draw.Picked += OnPicked;
            // Vào lại giữa lúc bốc (bản máy chủ): các thẻ đã có người chọn.
            for (int who = 0; who < n; who++) if (draw.Picks[who] >= 0) OnPicked(who, draw.Picks[who]);

            while (!draw.Revealed)
            {
                RefreshBar(draw.SecondsLeft);
                for (int i = 0; i < n; i++) cards[i].SetInteractable(CanPick(draw, i));
                yield return null;
                draw.Tick(Time.unscaledDeltaTime);
            }
            draw.Picked -= OnPicked;

            // Lật tất cả cùng lúc; highlight người số 1 ngay lúc bắt đầu lật.
            bar.SetActive(false);
            int first = draw.First;
            var winner = people[first];
            title.text = winner.mine ? meFirstTitle : string.Format(otherFirstTitle, winner.name.ToUpperInvariant());
            for (int who = 0; who < n; who++)
            {
                int slot = draw.Picks[who];
                var p = people[who];
                cards[slot].SetInteractable(false);
                // Hết giờ được chọn hộ: không có tin "đã chọn" riêng — hiện ô tên ngay lúc lật.
                if (!cards[slot].Taken) cards[slot].ShowPicked(p.name, p.avatar, p.mine);
                cards[slot].Reveal(draw.Numbers[slot], p.mine, who == first);
            }

            yield return new WaitForSecondsRealtime(holdSeconds);
            yield return Close();
            Destroy(gameObject);
        }

        private static bool CanPick(ITurnDraw draw, int slot)
        {
            if (draw.Revealed || draw.Picks[draw.Me] >= 0) return false;
            for (int i = 0; i < draw.Picks.Count; i++) if (draw.Picks[i] == slot) return false;
            return true;
        }

        private void RefreshBar(float left)
        {
            float k = Mathf.Clamp01(left / TurnDraw.PickSeconds);
            barFill.sizeDelta = new Vector2(barWidth * k, barFill.sizeDelta.y);
            bool hot = left <= hotSeconds;
            barGradient.Set(hot ? hotLeft : barLeft, hot ? hotRight : barRight);
        }

        /// <summary>Lưng thẻ người chơi đang diện (Cửa hàng), chưa diện thì lưng thẻ thường.</summary>
        private static Sprite BackSprite()
        {
            if (Coinpybara.Shop.EquippedCosmetics.TryCardBacks(out var normal, out _)) return normal;
            var s = Resources.Load<Sprite>(DefaultBack);
            if (s == null) Debug.LogError($"[TurnDrawPopup] Không thấy Resources/{DefaultBack}.png.");
            return s;
        }

        /// <summary>Mockup: khối boxOut 0,45 s ease-in; lớp tối fadeOut 0,35 s ease-in trễ 0,2 s.</summary>
        private IEnumerator Close()
        {
            float end = Mathf.Max(blockOutSeconds, dimOutDelay + dimOutSeconds);
            for (float e = 0f; ; e += Time.unscaledDeltaTime)
            {
                float b = Mathf.Clamp01(e / blockOutSeconds);
                float scale, alpha;
                if (b < 0.3f)
                {
                    scale = Mathf.Lerp(1f, 1.04f, CssEase.EaseIn(b / 0.3f));
                    alpha = 1f;
                }
                else
                {
                    float k = CssEase.EaseIn((b - 0.3f) / 0.7f);
                    scale = Mathf.Lerp(1.04f, 0.7f, k);
                    alpha = 1f - k;
                }
                block.localScale = new Vector3(scale, scale, 1f);
                blockGroup.alpha = alpha;
                dimGroup.alpha = 1f - CssEase.EaseIn(Mathf.Clamp01((e - dimOutDelay) / dimOutSeconds));
                if (e >= end) yield break;
                yield return null;
            }
        }
    }
}
