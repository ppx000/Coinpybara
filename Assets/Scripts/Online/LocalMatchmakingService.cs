using System;
using System.Collections.Generic;
using UnityEngine;

namespace Coinpybara.Online
{
    /// <summary>
    /// Ghép bàn giả lập trên máy (HANDOFF Chơi online bản 2 mục 3.2, 5.2), chép theo logic JS của mockup GhepNhanh:
    ///   • người cùng phòng có mặt từ đầu, người lạ vào ở giây 3 / 6 / 9;
    ///   • đủ người thì đếm 15 giây, các "người" khác bấm Sẵn sàng ở giây 2 / 4 / 6 … (bot của phòng bấm ngay);
    ///   • hết giờ: mình chưa bấm → <see cref="ExpelReason.SelfNotReady"/> + khoá ghép trận; người cùng phòng chưa bấm →
    ///     <see cref="ExpelReason.MateNotReady"/>; chỉ người lạ chưa bấm → thay người lạ đó, ghép lại.
    /// Người lạ là bot giấu kín (<see cref="FakePeople"/>). Cờ thử ở <see cref="OnlineFakeConfig"/>.
    /// </summary>
    public class LocalMatchmakingService : IMatchmakingService
    {
        public const float ConfirmSeconds = 15f;
        private static readonly float[] JoinAt = { 3f, 6f, 9f };

        private enum Phase { Idle, Search, Confirm, Done }

        private class Seat
        {
            public OnlinePlayer player;
            public bool mate;        // cùng phòng (gồm bot của phòng)
            public float joinAt;     // giây trong giai đoạn tìm
            public float readyAt;    // giây trong giai đoạn xác nhận, < 0 = không bấm
        }

        private Phase phase;
        private float phaseStart;
        private int round;
        private bool meReady;
        private MatchTicket ticket;
        private OnlinePlayer me;
        private readonly List<Seat> others = new List<Seat>();
        private readonly MatchSeats seats = new MatchSeats();
        private string lastSignature;

        public MatchBan Ban => MatchBanRules.Current;
        public bool Active => phase == Phase.Search || phase == Phase.Confirm;
        public MatchTicket Ticket => ticket;
        public MatchSeats Seats => seats;
        public bool Confirming => phase == Phase.Confirm;
        public int Round => round;
        public bool MeReady => meReady;
        public float SearchSeconds => phase == Phase.Search ? OnlineRunner.Now - phaseStart : 0f;
        public float ConfirmSecondsLeft => phase == Phase.Confirm ? Mathf.Max(0f, ConfirmSeconds - (OnlineRunner.Now - phaseStart)) : 0f;

        public event Action<MatchSeats> SeatsChanged;
        public event Action<float> ConfirmStarted;
        public event Action Requeued;
        public event Action<ExpelReason> Expelled;
        public event Action<MatchInfo> MatchReady;

        public void Queue(int tableSize, Action<MatchTicket> started)
        {
            var t = new MatchTicket { tableSize = Mathf.Clamp(tableSize, Room.MinSeats, Room.MaxSeats), fromRoom = false };
            t.group.Add(FakePeople.Me());
            Begin(t);
            started?.Invoke(t);
        }

        public void Resume(MatchTicket t) => Begin(t);

        public void Cancel()
        {
            phase = Phase.Idle;
            OnlineRunner.RemoveTick(Tick);
        }

        public void Abandon()
        {
            if (!Active) return;
            Stop();
            MatchBanRules.RecordViolation();
        }

        public void SetReady()
        {
            if (phase != Phase.Confirm || meReady) return;
            meReady = true;
            if (me != null) me.ready = true;
            Publish(true);
        }

        // ============================================================

        private void Begin(MatchTicket t)
        {
            ticket = t;
            round = 1;
            meReady = false;
            others.Clear();
            me = null;
            foreach (var p in t.group)
            {
                var copy = p.Copy();
                copy.ready = false;
                if (me == null) { me = copy; continue; }   // mình đứng đầu nhóm
                others.Add(new Seat { player = copy, mate = true, joinAt = 0f });
            }
            FillStrangers();
            StartPhase(Phase.Search);
            OnlineRunner.AddTick(Tick);
        }

        /// <summary>Thêm người lạ cho đủ bàn, vào ở giây 3 / 6 / 9 của lượt tìm này.</summary>
        private void FillStrangers()
        {
            int k = 0;
            foreach (var s in others) if (!s.mate) k++;
            while (others.Count < ticket.tableSize - 1)
            {
                var taken = new List<OnlinePlayer> { me };
                foreach (var s in others) taken.Add(s.player);
                others.Add(new Seat { player = FakePeople.Stranger(taken), mate = false, joinAt = JoinAt[Mathf.Min(k, JoinAt.Length - 1)] });
                k++;
            }
        }

        private void StartPhase(Phase p)
        {
            phase = p;
            phaseStart = OnlineRunner.Now;
            lastSignature = null;
            if (p == Phase.Confirm)
            {
                meReady = false;
                me.ready = false;
                var cfg = OnlineFake.Config;
                int strangerIndex = 0, mateIndex = 0, order = 0;
                int lastStranger = -1;
                for (int i = 0; i < others.Count; i++) if (!others[i].mate) lastStranger = i;
                for (int i = 0; i < others.Count; i++)
                {
                    var s = others[i];
                    s.player.ready = false;
                    if (s.player.isBot) { s.readyAt = 0.5f; continue; }
                    s.readyAt = 2f + order * 2f;
                    order++;
                    if (s.mate)
                    {
                        if (cfg.mateNotReady && mateIndex == 0) s.readyAt = -1f;
                        mateIndex++;
                    }
                    else
                    {
                        if (cfg.strangerNotReady && round == 1 && i == lastStranger) s.readyAt = -1f;
                        strangerIndex++;
                    }
                }
                ConfirmStarted?.Invoke(ConfirmSeconds);
            }
            Publish(true);
        }

        private void Tick()
        {
            float t = OnlineRunner.Now - phaseStart;
            switch (phase)
            {
                case Phase.Search:
                {
                    bool full = true;
                    foreach (var s in others) if (t < s.joinAt) full = false;
                    Publish(false);
                    if (full) StartPhase(Phase.Confirm);
                    break;
                }
                case Phase.Confirm:
                {
                    bool allReady = meReady;
                    foreach (var s in others)
                    {
                        if (s.readyAt >= 0f && t >= s.readyAt) s.player.ready = true;
                        if (!s.player.ready) allReady = false;
                    }
                    Publish(false);
                    if (allReady) { Finish(); return; }
                    if (t >= ConfirmSeconds) Timeout();
                    break;
                }
            }
        }

        private void Timeout()
        {
            if (!meReady)
            {
                MatchBanRules.RecordViolation();
                Stop();
                Expelled?.Invoke(ExpelReason.SelfNotReady);
                return;
            }
            foreach (var s in others)
                if (s.mate && !s.player.ready)
                {
                    // Người cùng phòng từ chối: người đó bị khoá (ở máy của họ), mình thì không.
                    Stop();
                    Expelled?.Invoke(ExpelReason.MateNotReady);
                    return;
                }

            // Chỉ người lạ chưa sẵn sàng: bỏ họ ra, nhóm (mình + người cùng phòng + người lạ đã sẵn sàng) giữ chỗ, tìm người mới thay vào.
            others.RemoveAll(s => !s.mate && !s.player.ready);
            round++;
            FillStrangers();
            // Người lạ đã sẵn sàng ở lượt trước coi như đã có mặt ngay.
            foreach (var s in others) if (s.player.ready) s.joinAt = 0f;
            StartPhase(Phase.Search);
            Requeued?.Invoke();
        }

        private void Finish()
        {
            Stop();
            phase = Phase.Done;
            var info = new MatchInfo { matchId = "m" + DateTime.Now.Ticks };
            info.players.Add(me);
            foreach (var s in others) info.players.Add(s.player);
            MatchReady?.Invoke(info);
        }

        private void Stop()
        {
            phase = Phase.Idle;
            OnlineRunner.RemoveTick(Tick);
        }

        /// <summary>Dựng lại danh sách ghế; chỉ bắn sự kiện khi có gì đổi (hoặc <paramref name="force"/>).</summary>
        private void Publish(bool force)
        {
            float t = OnlineRunner.Now - phaseStart;
            seats.tableSize = ticket.tableSize;
            seats.seats.Clear();
            seats.seats.Add(me);
            var sig = new System.Text.StringBuilder();
            sig.Append(phase).Append(meReady);
            foreach (var s in others)
            {
                bool present = phase != Phase.Search || t >= s.joinAt;
                seats.seats.Add(present ? s.player : null);
                sig.Append(present).Append(s.player.ready);
            }
            string signature = sig.ToString();
            if (!force && signature == lastSignature) return;
            lastSignature = signature;
            SeatsChanged?.Invoke(seats);
        }
    }
}
