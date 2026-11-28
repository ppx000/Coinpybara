using System;
using System.Collections.Generic;
using UnityEngine;
using Coinpybara.Shop;

namespace Coinpybara.Online
{
    /// <summary>
    /// Phòng chờ giả lập trên máy (HANDOFF Chơi online bản 2 mục 3.2, 5.3, 5.4).
    ///   • Mở phòng: 2 ghế, mình là chủ; <see cref="OnlineFakeConfig.friendsJoin"/> bạn giả vào ở giây 3 / 6 / 9 (nếu còn ghế)
    ///     rồi bấm Sẵn sàng sau 2 giây.
    ///   • Nhập mã: kết quả theo <see cref="OnlineFakeConfig.joinResult"/> (mã của phòng mình từng bị mời ra thì luôn Kicked).
    ///     Ok → vào phòng bạn bè giả: chủ phòng Minh Anh + Tuấn (đã sẵn sàng), 3 ghế. Mọi người sẵn sàng thì chủ phòng giả
    ///     bấm XUẤT PHÁT sau 3 giây. <see cref="OnlineFakeConfig.hostLeavesAfterSeconds"/> &gt; 0 thì chủ phòng giả rời phòng.
    ///   • Quá <see cref="OnlineFakeConfig.roomTimeoutMinutes"/> chưa xuất phát → tự đóng (đang ghép bàn thì không tính;
    ///     huỷ ghép về lại phòng thì đếm lại từ đầu).
    /// </summary>
    public class LocalRoomService : IRoomService
    {
        private static readonly string[] FriendNames = { "Minh Anh", "Tuấn", "Hải Đăng" };
        private static readonly string[] FriendCharacters = { ShopIds.CapyGa, ShopIds.CapyCaSau, ShopIds.CapyVit };
        private static readonly (string name, string character)[] Bots =
        {
            ("Bé Ong (bot)", ShopIds.Bumblebara), ("Bé Vịt (bot)", ShopIds.Vit),
        };

        private Room room;
        private float openedAt;
        private bool departed;          // đã bấm XUẤT PHÁT, đang ở màn ghép bàn
        private bool fakeHost;          // phòng bạn bè giả (chủ phòng là người giả)
        private float allReadySince = -1f;
        private int friendsJoined, botSerial;
        private readonly List<(float at, OnlinePlayer who)> joining = new List<(float, OnlinePlayer)>();
        private readonly Dictionary<string, float> readyAt = new Dictionary<string, float>();
        private readonly HashSet<string> banned = new HashSet<string>();         // id bị mời ra khỏi phòng này
        private readonly HashSet<string> kickedFrom = new HashSet<string>();     // mã phòng mình từng bị mời ra
        private float hostLeaveAt = -1f;

        public Room Current => room;
        public bool IsHost => room != null && room.hostId == FakePeople.MyId;

        public event Action<Room> Changed;
        public event Action<ChatLine> Chat;
        public event Action<RoomClosedReason> Closed;
        public event Action<MatchTicket> GoToMatchmaking;
        public event Action<MatchInfo> GoToMatch;

        // ============================================================
        //  MỞ / VÀO / RỜI
        // ============================================================

        public void Create(Action<Room> done)
        {
            Reset();
            room = new Room { code = NewCode(), seatCount = Room.MinSeats };
            var me = FakePeople.Me();
            room.hostId = me.id;
            room.players.Add(me);
            fakeHost = false;

            int n = Mathf.Clamp(OnlineFake.Config.friendsJoin, 0, FriendNames.Length);
            for (int i = 0; i < n; i++)
                joining.Add((OnlineRunner.Now + 3f * (i + 1), FakePeople.Person(FriendNames[i], FriendCharacters[i])));

            OnlineRunner.AddTick(Tick);
            done?.Invoke(room);
            Changed?.Invoke(room);
        }

        public void JoinByCode(string code, Action<JoinResult> done)
        {
            OnlineRunner.After(0.6f, () =>
            {
                var result = kickedFrom.Contains(code) ? JoinResult.Kicked : OnlineFake.Config.joinResult;
                if (result != JoinResult.Ok) { done?.Invoke(result); return; }

                Reset();
                room = new Room { code = code, seatCount = 3 };
                var host = FakePeople.Person(FriendNames[0], FriendCharacters[0]);
                var mate = FakePeople.Person(FriendNames[1], FriendCharacters[1]);
                mate.ready = true;
                room.hostId = host.id;
                room.players.Add(host);
                room.players.Add(mate);
                room.players.Add(FakePeople.Me());   // vào sau cùng → ngồi cuối (thứ tự vào phòng)
                fakeHost = true;
                float leave = OnlineFake.Config.hostLeavesAfterSeconds;
                if (leave > 0f) hostLeaveAt = OnlineRunner.Now + leave;
                OnlineRunner.AddTick(Tick);
                done?.Invoke(JoinResult.Ok);
                Changed?.Invoke(room);
            });
        }

        public void Leave()
        {
            if (room == null) return;
            // Mình là chủ mà còn người khác: vương miện chuyển cho người ghế kế tiếp (ở máy của họ) — bản giả không còn ai xem.
            Reset();
        }

        private void Reset()
        {
            OnlineRunner.RemoveTick(Tick);
            room = null;
            departed = false;
            fakeHost = false;
            allReadySince = -1f;
            hostLeaveAt = -1f;
            friendsJoined = 0;
            joining.Clear();
            readyAt.Clear();
            banned.Clear();
            openedAt = OnlineRunner.Now;
        }

        private static string NewCode() => UnityEngine.Random.Range(100000, 1000000).ToString();

        // ============================================================
        //  CHỦ PHÒNG
        // ============================================================

        public void SetSeatCount(int count)
        {
            if (!IsHost) return;
            count = Mathf.Clamp(count, Room.MinSeats, Room.MaxSeats);
            if (count < room.players.Count) return;   // không đóng được ghế đang có người
            room.seatCount = count;
            Changed?.Invoke(room);
        }

        public void AddBot()
        {
            if (!IsHost || room.EmptySeats <= 0) return;
            var def = Bots[botSerial % Bots.Length];
            botSerial++;
            var bot = FakePeople.Person(def.name, def.character);
            bot.isBot = true;
            bot.ready = true;
            room.players.Add(bot);
            Changed?.Invoke(room);
        }

        public void RemoveBot(string botId)
        {
            if (!IsHost) return;
            var p = room.Find(botId);
            if (p == null || !p.isBot) return;
            room.players.Remove(p);
            Changed?.Invoke(room);
        }

        public void Kick(string playerId)
        {
            if (!IsHost) return;
            var p = room.Find(playerId);
            if (p == null || p.id == room.hostId) return;
            room.players.Remove(p);
            banned.Add(p.id);
            readyAt.Remove(p.id);
            Changed?.Invoke(room);
        }

        public void Start()
        {
            if (!IsHost || !room.GuestsReady) return;
            StartRoom();
        }

        private void StartRoom()
        {
            if (room.EmptySeats > 0)
            {
                departed = true;
                var t = new MatchTicket { tableSize = room.seatCount, fromRoom = true };
                var me = room.Find(FakePeople.MyId);
                t.group.Add(me);
                foreach (var p in room.players) if (p != me) t.group.Add(p);
                GoToMatchmaking?.Invoke(t);
                return;
            }
            var info = new MatchInfo { matchId = "m" + DateTime.Now.Ticks };
            var mine = room.Find(FakePeople.MyId);
            info.players.Add(mine.Copy());
            foreach (var p in room.players) if (p != mine) info.players.Add(p.Copy());
            Reset();
            GoToMatch?.Invoke(info);
        }

        public void BackFromMatchmaking()
        {
            if (room == null) return;
            departed = false;
            openedAt = OnlineRunner.Now;   // về lại phòng: đếm lại 10 phút
            allReadySince = -1f;
            Changed?.Invoke(room);
        }

        // ============================================================
        //  MỌI NGƯỜI
        // ============================================================

        public void SetReady(bool ready)
        {
            if (room == null || IsHost) return;
            var me = room.Find(FakePeople.MyId);
            if (me == null || me.ready == ready) return;
            me.ready = ready;
            Changed?.Invoke(room);
        }

        public void SendChat(string text)
        {
            if (room == null || string.IsNullOrWhiteSpace(text)) return;
            var me = room.Find(FakePeople.MyId);
            Chat?.Invoke(new ChatLine { whoId = FakePeople.MyId, who = me != null ? me.name : string.Empty, text = text.Trim() });
        }

        // ============================================================
        //  NHỊP GIẢ LẬP
        // ============================================================

        private void Tick()
        {
            if (room == null) return;
            float now = OnlineRunner.Now;
            var cfg = OnlineFake.Config;

            if (!departed && now - openedAt >= cfg.roomTimeoutMinutes * 60f)
            {
                Reset();
                Closed?.Invoke(RoomClosedReason.Timeout);
                return;
            }

            bool changed = false;

            // Bạn giả vào phòng mình (còn ghế thì vào, hết ghế thì thôi).
            for (int i = joining.Count - 1; i >= 0; i--)
            {
                if (joining[i].at > now) continue;
                var who = joining[i].who;
                joining.RemoveAt(i);
                if (departed || room.EmptySeats <= 0 || banned.Contains(who.id)) continue;
                room.players.Add(who);
                readyAt[who.id] = now + 2f;
                friendsJoined++;
                changed = true;
            }
            var done = new List<string>();
            foreach (var kv in readyAt)
                if (kv.Value <= now)
                {
                    var p = room.Find(kv.Key);
                    if (p != null && !p.ready) { p.ready = true; changed = true; }
                    done.Add(kv.Key);
                }
            foreach (var id in done) readyAt.Remove(id);

            // Phòng bạn bè giả: chủ phòng rời → vương miện cho người ghế kế tiếp.
            if (fakeHost && hostLeaveAt > 0f && now >= hostLeaveAt)
            {
                hostLeaveAt = -1f;
                var old = room.Host;
                room.players.Remove(old);
                var next = room.players[0];
                room.hostId = next.id;
                next.ready = false;
                fakeHost = next.id != FakePeople.MyId;
                Chat?.Invoke(new ChatLine { system = true, text = $"{old.name} đã rời phòng. {next.name} giờ là chủ phòng." });
                changed = true;
            }

            // Phòng bạn bè giả: mọi người sẵn sàng thì chủ phòng giả bấm XUẤT PHÁT sau 3 giây.
            if (fakeHost && !departed)
            {
                if (room.GuestsReady) { if (allReadySince < 0f) allReadySince = now; }
                else allReadySince = -1f;
                if (allReadySince >= 0f && now - allReadySince >= 3f)
                {
                    allReadySince = -1f;
                    if (changed) Changed?.Invoke(room);
                    StartRoom();
                    return;
                }
            }

            if (changed) Changed?.Invoke(room);
        }
    }
}
