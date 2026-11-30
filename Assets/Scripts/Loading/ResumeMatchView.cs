using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Online;

namespace Coinpybara.Loading
{
    /// <summary>
    /// Mở lại game khi ván online còn chạy (HANDOFF Chơi online bản 2 mục 5.8, mockup VaoLai) — chỉ khi rớt mạng / tắt game
    /// giữa ván, không áp dụng khi đã bấm Rời ván. Pop-up rộng 1300, cao vừa nội dung, giữa màn hình, không có nút:
    ///   ĐANG ĐƯA BẠN VỀ BÀN · thẻ từng người (avatar, tên thật, "x bảo vật · y xu") · vòng xoay + bước tải · thanh · dòng nhỏ.
    /// Ván đã kết thúc trước khi kịp vào: KHÔNG dùng màn này nữa (user chốt 30/11/2026) — Loading vào màn hình chính và hiện hộp
    /// "Ván đã kết thúc", không hạng; lịch sử đấu sẽ thiết kế sau. <see cref="ShowEnded"/> (VÁN ĐÃ KHÉP LẠI, nhãn "Hạng n",
    /// nút VỀ MÀN HÌNH CHÍNH) giữ lại cùng prefab nhưng hiện không ai gọi.
    /// Prefab Resources/Online/ResumeMatch, dựng bằng Coinpybara ▸ Dựng giao diện online; LoadingScreenController tạo khi cần.
    /// </summary>
    public class ResumeMatchView : MonoBehaviour
    {
        public const string ResourcePath = "Online/ResumeMatch";

        [Serializable]
        public class Card
        {
            public GameObject root;
            public Image background;
            public Image avatar;
            public Image ring;
            public TextMeshProUGUI nameText;
            public TextMeshProUGUI statText;
            public GameObject rank;
            public Image rankBackground;
            public TextMeshProUGUI rankText;
        }

        public TextMeshProUGUI title;
        public Card[] cards = new Card[4];
        public Sprite cardMe, cardOther;
        public Color ringMe = new Color32(0xFF, 0x9F, 0x2E, 0xFF);
        public Color ringOther = new Color32(0x6E, 0xC6, 0xFF, 0xFF);
        public Sprite rankFirst, rankOther;
        public GameObject running;
        public TextMeshProUGUI stepText;
        public RectTransform barFill;
        public Button homeButton;
        [Tooltip("Hang chua nut VE MAN HINH CHINH (an khi van con chay de hop co lai)")]
        public GameObject endedRow;

        [Tooltip("Moi buoc tai keo dai ngan nay giay (mockup: 3 nhip x 0,45 giay)")]
        public float stepSeconds = 1.35f;

        private static readonly string[] Steps =
        {
            "Đang nối lại máy chủ…", "Đang bày lại bàn chơi…", "Đang trả bạn về đúng ghế…", "Vào bàn thôi!",
        };

        public static ResumeMatchView Create()
        {
            var prefab = Resources.Load<ResumeMatchView>(ResourcePath);
            if (prefab == null)
            {
                Debug.LogError($"[ResumeMatchView] Thiếu Resources/{ResourcePath}.prefab — chạy Coinpybara ▸ Dựng giao diện online.");
                return null;
            }
            var v = Instantiate(prefab);
            v.name = prefab.name;
            return v;
        }

        /// <summary>Ván còn chạy: chạy các bước tải; <paramref name="ready"/> = scene ván đã nạp xong. Hết bước + ready → done.</summary>
        public IEnumerator Run(ResumeInfo info, Func<bool> ready)
        {
            Bind(info);
            title.text = "ĐANG ĐƯA BẠN VỀ BÀN";
            running.SetActive(true);
            endedRow.SetActive(false);
            float total = stepSeconds * Steps.Length, t = 0f;
            while (t < total || !ready())
            {
                int step = Mathf.Min(Steps.Length - 1, Mathf.FloorToInt(t / stepSeconds));
                stepText.text = Steps[step];
                barFill.anchorMax = new Vector2(Mathf.Clamp01(t / total), 1f);
                yield return null;
                t += Time.unscaledDeltaTime;
            }
            barFill.anchorMax = Vector2.one;
        }

        /// <summary>Ván đã kết thúc: hạng trên từng thẻ + VỀ MÀN HÌNH CHÍNH. Hiện không dùng (30/11/2026 — xem đầu lớp).</summary>
        public void ShowEnded(ResumeInfo info, Action home)
        {
            Bind(info);
            title.text = "VÁN ĐÃ KHÉP LẠI";
            running.SetActive(false);
            endedRow.SetActive(true);
            homeButton.onClick.RemoveAllListeners();
            homeButton.onClick.AddListener(() => home?.Invoke());
        }

        private void Bind(ResumeInfo info)
        {
            for (int i = 0; i < cards.Length; i++)
            {
                var c = cards[i];
                bool used = i < info.seats.Count;
                c.root.SetActive(used);
                if (!used) continue;
                var s = info.seats[i];
                bool me = i == 0;
                c.background.sprite = me ? cardMe : cardOther;
                c.ring.color = me ? ringMe : ringOther;
                c.avatar.sprite = MatchSeatView.Avatar(s.player.characterId);
                Coinpybara.UI.NameFit.Set(c.nameText, s.player.name);
                c.statText.text = $"{s.relics} bảo vật · {s.coins} xu";
                c.rank.SetActive(info.ended);
                if (info.ended)
                {
                    c.rankText.text = "Hạng " + s.rank;
                    c.rankBackground.sprite = s.rank == 1 ? rankFirst : rankOther;
                }
            }
        }
    }
}
