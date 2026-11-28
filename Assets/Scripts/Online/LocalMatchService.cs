using System;
using UnityEngine;
using Coinpybara.Tutorial;

namespace Coinpybara.Online
{
    /// <summary>
    /// Ván online giả lập (HANDOFF Chơi online bản 2 mục 5.7, 5.8). Vào trận thì ghi ván vào PlayerPrefs; Rời ván / ván xong thì
    /// xoá. Tắt game (hoặc dừng Play) giữa ván → lần mở sau vẫn còn bản ghi = ván dở dang, màn Loading đưa về bàn.
    /// <see cref="OnlineFakeConfig.resumeEnded"/> = ván đã khép lại trước khi kịp vào. Mạng: <see cref="OnlineFakeConfig.pingMs"/>,
    /// rớt mạng bằng menu Coinpybara ▸ Giả lập (<see cref="SimulateSelfOffline"/>, <see cref="SimulateOtherOffline"/>).
    /// </summary>
    public class LocalMatchService : IMatchService
    {
        private const string Key = "coinpybara.online.match";

        private MatchInfo current;
        private bool connected = true;
        private int lastPing = -1;

        public MatchInfo Current => current;
        public bool HasUnfinished => current == null && !string.IsNullOrEmpty(PlayerPrefs.GetString(Key, string.Empty));
        public bool Connected => connected;
        public int PingMs => OnlineFake.Config.pingMs;

        public event Action<bool> ConnectionChanged;
        public event Action<int> PingChanged;
        public event Action<string, bool> PlayerConnectionChanged;

        public LocalMatchService()
        {
            OnlineRunner.AddTick(Tick);
        }

        public void CheckUnfinished(Action<ResumeInfo> done)
        {
            var saved = Load();
            OnlineRunner.After(0.3f, () =>
            {
                if (saved == null) { done?.Invoke(null); return; }
                var info = new ResumeInfo { match = saved, ended = OnlineFake.Config.resumeEnded };
                int n = saved.players.Count;
                // Số liệu giả: bảo vật, xu; ván đã xong thì mình hạng chót, những người khác chia nhau hạng 1..n−1.
                var order = new System.Collections.Generic.List<int>();
                for (int i = 1; i < n; i++) order.Add(i);
                for (int i = 0; i < n; i++)
                {
                    var s = new ResumeSeat
                    {
                        player = saved.players[i],
                        relics = UnityEngine.Random.Range(1, 6),
                        coins = UnityEngine.Random.Range(0, 6),
                    };
                    if (info.ended)
                    {
                        if (i == 0) s.rank = n;
                        else
                        {
                            int k = UnityEngine.Random.Range(0, order.Count);
                            s.rank = order[k];
                            order.RemoveAt(k);
                        }
                    }
                    info.seats.Add(s);
                }
                if (info.ended)
                {
                    Clear();
                    PlayerProfile.RecordRecentRank(n);
                }
                done?.Invoke(info);
            });
        }

        /// <summary>Bản giả: những người khác trong ván coi như đã load xong ngay (user chốt 29/11/2026).</summary>
        public void ReportLoaded(MatchInfo match, Action allLoaded) => allLoaded?.Invoke();

        public void Enter(MatchInfo match)
        {
            current = match;
            connected = true;
            PlayerPrefs.SetString(Key, JsonUtility.ToJson(match));
            PlayerPrefs.Save();
        }

        public void Leave()
        {
            if (current == null) return;
            PlayerProfile.RecordRecentRank(current.players.Count);   // rời là bị tính về chót
            current = null;
            Clear();
        }

        /// <summary>Scene ván đóng mà ván chưa xong: bỏ ván khỏi "đang chơi", bản ghi giữ lại (= ván dở dang).</summary>
        public void Suspend()
        {
            current = null;
            connected = true;
        }

        public void Finish()
        {
            current = null;
            Clear();
        }

        private static void Clear()
        {
            PlayerPrefs.DeleteKey(Key);
            PlayerPrefs.Save();
        }

        private static MatchInfo Load()
        {
            string json = PlayerPrefs.GetString(Key, string.Empty);
            if (string.IsNullOrEmpty(json)) return null;
            var m = JsonUtility.FromJson<MatchInfo>(json);
            return m != null && m.players != null && m.players.Count >= Room.MinSeats ? m : null;
        }

        // ============================================================
        //  GIẢ LẬP MẠNG
        // ============================================================

        /// <summary>Mình mất mạng <see cref="OnlineFakeConfig.selfOfflineSeconds"/> giây rồi có lại.</summary>
        public void SimulateSelfOffline()
        {
            if (current == null || !connected) return;
            connected = false;
            ConnectionChanged?.Invoke(false);
            OnlineRunner.After(OnlineFake.Config.selfOfflineSeconds, () =>
            {
                if (connected) return;
                connected = true;
                ConnectionChanged?.Invoke(true);
            });
        }

        /// <summary>Một người khác (ngẫu nhiên) mất kết nối <see cref="OnlineFakeConfig.otherOfflineSeconds"/> giây.</summary>
        public void SimulateOtherOffline()
        {
            if (current == null || current.players.Count < 2) return;
            var p = current.players[UnityEngine.Random.Range(1, current.players.Count)];
            PlayerConnectionChanged?.Invoke(p.name, false);
            OnlineRunner.After(OnlineFake.Config.otherOfflineSeconds, () => PlayerConnectionChanged?.Invoke(p.name, true));
        }

        private void Tick()
        {
            int ping = PingMs;
            if (ping == lastPing) return;
            lastPing = ping;
            PingChanged?.Invoke(ping);
        }
    }
}
