using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Account;

namespace Coinpybara.Online
{
    /// <summary>
    /// Màn GHÉP BÀN (HANDOFF Chơi online bản 2 mục 5.2, mockup GhepNhanh / GhepPhong) — overlay trên màn hình chính làm tối,
    /// dùng chung cho Ghép nhanh và Phòng chờ bấm XUẤT PHÁT khi còn ghế trống.
    ///
    /// | Giai đoạn        | Tiêu đề         | Đồng hồ          | Dòng trạng thái · đếm                           | Nút           |
    /// | Đang tìm         | ĐANG GHÉP BÀN   | 0:12 đã chờ      | Đang tìm bạn cùng bàn xứng tầm… · x/N người     | HUỶ GHÉP      |
    /// | Ghép lại         | ĐANG GHÉP LẠI…  | như trên         | Có người chưa sẵn sàng, đang tìm người mới…     | HUỶ GHÉP      |
    /// | Đủ người         | ĐÃ ĐỦ N CAPY!   | Còn 12 giây (≤5 đỏ) | Bấm Sẵn sàng trước khi hết giờ… · x/N sẵn sàng | SẴN SÀNG → ĐÃ SẴN SÀNG |
    /// | Cả bàn sẵn sàng  | VÀO TRẬN THÔI!  | Đang vào…        | Cả bàn đã sẵn sàng!                             | (tự sang Loading) |
    /// Kết thúc (hết giờ, huỷ, vào trận) báo qua <see cref="Finished"/>; OnlineMenu quyết đi đâu.
    /// </summary>
    public class MatchmakingOverlay : MonoBehaviour
    {
        public enum Outcome { Cancelled, SelfNotReady, MateNotReady, Match }

        private const float CardW = 292f, CardGap = 30f, RowX = 70f, RowW = 1260f, RowY = 200f;

        public GameObject root;
        public TextMeshProUGUI title;
        public Image clockPill;
        public Sprite clockNavy, clockRed;
        public TextMeshProUGUI clockText;
        public RectTransform seatRow;
        public MatchSeatView[] seats = new MatchSeatView[4];
        public TextMeshProUGUI hint;
        public TextMeshProUGUI counter;
        public RectTransform barFill;
        public Image barImage;
        public Sprite barSearch, barRed, barGreen;
        public Button cancelButton;
        public Button readyButton;
        public Image readyBackground;
        public Sprite readyOn, readyDone;
        public TextMeshProUGUI readyLabel;
        [Tooltip("Giu chu VAO TRAN THOI! ngan nay giay roi moi sang Loading")]
        public float goHoldSeconds = 1.2f;

        /// <summary>Kết quả + ván (khi vào trận) + vé (để biết đi từ phòng hay Ghép nhanh).</summary>
        public event Action<Outcome, MatchInfo, MatchTicket> Finished;

        private IMatchmakingService mm;
        private MatchTicket ticket;
        private bool going;
        private float confirmTotal = 15f;

        private void OnConfirm(float seconds) => confirmTotal = Mathf.Max(0.01f, seconds);

        public bool IsOpen => root != null && root.activeSelf;

        private void Awake()
        {
            cancelButton.onClick.AddListener(Cancel);
            readyButton.onClick.AddListener(() => mm?.SetReady());
        }

        public void StartQuick(int tableSize)
        {
            Open();
            mm.Queue(tableSize, t => ticket = t);
            Refresh();
        }

        public void StartFromRoom(MatchTicket t)
        {
            Open();
            ticket = t;
            mm.Resume(t);
            Refresh();
        }

        private void Open()
        {
            mm = GameServices.Matchmaking;
            going = false;
            mm.SeatsChanged += OnSeats;
            mm.Expelled += OnExpelled;
            mm.MatchReady += OnMatchReady;
            mm.ConfirmStarted += OnConfirm;
            root.SetActive(true);
        }

        private void Close()
        {
            if (mm != null)
            {
                mm.SeatsChanged -= OnSeats;
                mm.Expelled -= OnExpelled;
                mm.MatchReady -= OnMatchReady;
                mm.ConfirmStarted -= OnConfirm;
            }
            root.SetActive(false);
        }

        private void OnDestroy()
        {
            // Màn hình chính bị đóng giữa lúc ghép (đăng nhập ở máy khác / bị khoá → Loading): rời hàng chờ ngay và tính
            // một lần từ chối ghép trận (user chốt 27/11/2026: lúc nào cũng tính, kể cả đang tìm người).
            if (mm != null && mm.Active && root != null && root.activeSelf)
            {
                mm.Abandon();
                if (ticket != null && ticket.fromRoom) GameServices.Rooms.Leave();
            }
            Close();
        }

        private void Cancel()
        {
            if (going) return;
            mm.Cancel();
            Close();
            Finished?.Invoke(Outcome.Cancelled, null, ticket);
        }

        private void OnSeats(MatchSeats s) => Refresh();

        private void OnExpelled(ExpelReason r)
        {
            Close();
            Finished?.Invoke(r == ExpelReason.SelfNotReady ? Outcome.SelfNotReady : Outcome.MateNotReady, null, ticket);
        }

        private void OnMatchReady(MatchInfo info)
        {
            going = true;
            Refresh();
            StartCoroutine(GoLater(info));
        }

        private IEnumerator GoLater(MatchInfo info)
        {
            yield return new WaitForSecondsRealtime(goHoldSeconds);
            Close();
            Finished?.Invoke(Outcome.Match, info, ticket);
        }

        private void Update()
        {
            if (IsOpen) RefreshClock();
        }

        // ============================================================

        private void Refresh()
        {
            if (mm == null || ticket == null && mm.Ticket == null) return;
            var s = CurrentSeats();
            int n = s.tableSize;
            bool confirm = mm.Confirming;

            // Ghế căn giữa trong dải 1260 (x 70, y 200).
            float w = n * CardW + (n - 1) * CardGap;
            float left = RowX + (RowW - w) * 0.5f;
            for (int i = 0; i < seats.Length; i++)
            {
                bool used = i < n;
                seats[i].gameObject.SetActive(used);
                if (!used) continue;
                var rt = (RectTransform)seats[i].transform;
                rt.anchoredPosition = new Vector2(left + i * (CardW + CardGap), -RowY);
                var p = i < s.seats.Count ? s.seats[i] : null;
                seats[i].Bind(p, confirm || going);
            }

            if (going)
            {
                title.text = "VÀO TRẬN THÔI!";
                hint.text = "Cả bàn đã sẵn sàng!";
                counter.text = $"{n}/{n} sẵn sàng";
                foreach (var v in seats) if (v.gameObject.activeSelf) MarkReady(v);
            }
            else if (confirm)
            {
                title.text = $"ĐÃ ĐỦ {n} CAPY!";
                hint.text = "Bấm Sẵn sàng trước khi hết giờ để vào trận.";
                counter.text = $"{s.Ready}/{n} sẵn sàng";
            }
            else
            {
                bool again = mm.Round > 1;
                title.text = again ? "ĐANG GHÉP LẠI…" : "ĐANG GHÉP BÀN";
                hint.text = again ? "Có người chưa sẵn sàng, đang tìm người mới thay vào…" : "Đang tìm bạn cùng bàn xứng tầm…";
                counter.text = $"{s.Filled}/{n} người";
            }

            cancelButton.gameObject.SetActive(!confirm && !going);
            readyButton.gameObject.SetActive(confirm && !going);
            bool done = mm.MeReady;
            readyButton.interactable = !done;
            readyBackground.sprite = done ? readyDone : readyOn;
            readyLabel.text = done ? "ĐÃ SẴN SÀNG" : "SẴN SÀNG";
            RefreshClock();
        }

        /// <summary>
        /// Ghế đang có. Máy chủ chưa gửi danh sách ghế (vừa bấm TÌM VÁN / vào từ Phòng chờ) thì vẽ tạm theo vé: đúng số ghế đã
        /// chọn, mình (hoặc cả nhóm Phòng chờ) ngồi đầu, còn lại "đang tìm". Trước đây đọc Seats khi chưa có → lỗi
        /// NullReferenceException mỗi frame, pop-up giữ nguyên bản dựng sẵn 4 ghế tới lúc máy chủ trả lời (user báo 30/11/2026).
        /// </summary>
        private MatchSeats CurrentSeats()
        {
            if (mm.Seats != null) return mm.Seats;
            var tk = ticket ?? mm.Ticket;
            if (tk == null) return null;
            var s = new MatchSeats { tableSize = Mathf.Max(2, tk.tableSize) };
            if (tk.group.Count > 0) foreach (var p in tk.group) s.seats.Add(p);
            else
            {
                string ch = Coinpybara.Shop.EquippedCharacter.CurrentId;
                s.seats.Add(new OnlinePlayer
                {
                    id = Coinpybara.Net.ServerConfig.MyUid, name = GameServices.Account.DisplayName,
                    characterId = string.IsNullOrEmpty(ch) ? Coinpybara.Shop.ShopIds.CapyCa : ch,
                });
            }
            while (s.seats.Count < s.tableSize) s.seats.Add(null);
            return s;
        }

        private static void MarkReady(MatchSeatView v)
        {
            v.card.sprite = v.cardReady;
            v.avatarRing.color = v.ringReady;
        }

        private void RefreshClock()
        {
            if (mm == null) return;
            float fill;
            bool red = false;
            if (going)
            {
                clockText.text = "Đang vào…";
                fill = 1f;
                barImage.sprite = barGreen;
            }
            else if (mm.Confirming)
            {
                float left = mm.ConfirmSecondsLeft;
                int sec = Mathf.CeilToInt(left);
                red = sec <= 5;
                clockText.text = $"Còn {sec} giây";
                fill = left / confirmTotal;
                barImage.sprite = red ? barRed : barSearch;
            }
            else
            {
                int t = Mathf.FloorToInt(mm.SearchSeconds);
                clockText.text = $"{t / 60}:{t % 60:00}";
                var s = CurrentSeats();
                fill = s != null && s.tableSize > 0 ? (float)s.Filled / s.tableSize : 0f;
                barImage.sprite = barSearch;
            }
            clockPill.sprite = red ? clockRed : clockNavy;
            barFill.anchorMax = new Vector2(Mathf.Clamp01(fill), 1f);
            barFill.gameObject.SetActive(fill > 0.001f);
        }
    }
}
