using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Coinpybara.Rules;

namespace Coinpybara.Player
{
    [Serializable]
    public class IncomeBuff
    {
        public int coinsPerRound;
        public int roundsRemaining;

        public IncomeBuff(int coins, int rounds)
        {
            coinsPerRound = coins;
            roundsRemaining = rounds;
        }
    }

    /// <summary>
    /// BẢN HIỂN THỊ của một người chơi: xu, 6 bảo vật, án tù, đóng băng lương, buff — đúng như đang hiện trên bàn.
    ///
    /// Luật không nằm ở đây nữa (lõi Coinpybara.Rules quyết định). GameManager phát lại sự kiện của lõi và gọi
    /// các hàm Apply… đúng lúc hoạt ảnh tới (vd bảo vật chỉ hiện khi xúc xắc đã nằm yên), nên số trên bàn luôn
    /// khớp với cái người chơi đang thấy. Các sự kiện bên dưới giữ y như trước để bảng góc, xu bay, tượng bảo vật,
    /// lồng tù… không phải đổi cách nghe.
    /// </summary>
    public class PlayerController : MonoBehaviour
    {
        [Header("Player Identification")]
        public int playerId;
        public string playerName;
        public Color playerColor = Color.white;
        public bool isAI = false;

        [Header("Economy & Inventory")]
        [SerializeField] private int coins = 0;
        [SerializeField] private bool[] relics = new bool[6]; // Index 0..5 represents Relics 1..6

        [Header("Status & Buffs")]
        public bool willBeInJailNextRound = false; // có án, ngồi từ vòng sau
        public bool isCurrentlyInJail = false;     // đang ngồi tù cả vòng này
        public bool isIncomeFrozenNextRound = false;
        public List<IncomeBuff> activeIncomeBuffs = new List<IncomeBuff>();

        [Tooltip("An tu da tuyen nhung chua bat dau ngoi — bat dau tu dau vong sau, dai bao nhieu vong")]
        public int pendingJailRounds = 0;

        [Tooltip("Con phai ngoi them bao nhieu vong nua, ke ca vong dang chay")]
        [SerializeField] private int jailRoundsLeft = 0;

        public int Coins => coins;
        public bool IsInJail => isCurrentlyInJail;

        /// <summary>Còn phải ngồi tù bao nhiêu vòng nữa, kể cả vòng đang chạy.</summary>
        public int JailRoundsLeft => jailRoundsLeft;

        /// <summary>Án tù đã tuyên nhưng chưa bắt đầu ngồi — dài bao nhiêu vòng.</summary>
        public int PendingJailRounds => pendingJailRounds;
        public int RelicCount => relics.Count(r => r);

        public event Action<int> OnCoinsChanged;
        public event Action<int, bool> OnRelicChanged; // (relicNumber 1-6, isAcquired)
        public event Action<PlayerController> OnPlayerStatusChanged;

        /// <summary>Vừa mãn hạn tù ở đầu vòng này — vào tù có báo thì ra tù cũng phải báo.</summary>
        public event Action<PlayerController> OnJailReleased;

        /// <summary>Án đóng băng lương vừa được thi hành: vòng này mất lương.</summary>
        public event Action<PlayerController> OnIncomeFrozenApplied;

        /// <summary>Một buff thu nhập vừa hết hạn (tham số là số xu/vòng của buff đó).</summary>
        public event Action<PlayerController, int> OnIncomeBuffExpired;

        /// <summary>
        /// GameManager gọi lúc tạo ván, theo trạng thái máy chủ gửi (lúc mở ván, hoặc ảnh chụp hiện trạng khi vào lại):
        /// xu, bảo vật đang có (<paramref name="relicsOwned"/>[i] = có bảo vật số i+1), tù / đóng băng / buff.
        /// </summary>
        public void Initialize(int id, string name, Color color, bool ai, int startCoins, bool[] relicsOwned, PlayerStatus status)
        {
            playerId = id;
            playerName = name;
            playerColor = color;
            isAI = ai;
            coins = startCoins;
            relics = new bool[6];
            if (relicsOwned != null) Array.Copy(relicsOwned, relics, Math.Min(6, relicsOwned.Length));
            SetStatus(status);

            OnCoinsChanged?.Invoke(coins);
            OnPlayerStatusChanged?.Invoke(this);
        }

        // ============================================================
        //  ÁP SỰ KIỆN CỦA LÕI (chỉ GameManager gọi)
        // ============================================================

        internal void ApplyCoins(int total)
        {
            coins = Mathf.Max(0, total);
            OnCoinsChanged?.Invoke(coins);
        }

        internal void ApplyRelic(int relicNumber1To6, bool gained)
        {
            int i = relicNumber1To6 - 1;
            if (i < 0 || i >= 6) return;
            relics[i] = gained;
            if (gained) Debug.Log($"<color=green>[Player {playerName}] NHAN Bao vat #{relicNumber1To6} ({RelicCount}/6)</color>");
            else Debug.Log($"<color=red>[Player {playerName}] MAT Bao vat #{relicNumber1To6} ({RelicCount}/6)</color>");
            OnRelicChanged?.Invoke(relicNumber1To6, gained);
        }

        // ============================================================
        //  CẶP BẢO VẬT (Xung khắc & Cộng hưởng — HANDOFF_Coinpybara_XungKhacCongHuong)
        // ============================================================

        private readonly List<RelicPair> pairs = new List<RelicPair>();

        /// <summary>3 cặp của người này (rỗng = ván không có cơ chế, vd Hướng dẫn), theo thứ tự Cộng hưởng → Xung khắc mất xu → đi tù.</summary>
        public IReadOnlyList<RelicPair> Pairs => pairs;

        /// <summary>Có đủ cả 2 món của cặp.</summary>
        public bool PairComplete(RelicPair p) => HasRelic(p.a) && HasRelic(p.b);

        /// <summary>Bộ cặp vừa được gán (PairsDealt lúc mở ván, hoặc ảnh chụp khi vào lại ván).</summary>
        public event Action<PlayerController> OnPairsChanged;

        internal void ApplyPairs(IEnumerable<RelicPair> list)
        {
            pairs.Clear();
            if (list != null) pairs.AddRange(list);
            pairs.Sort((x, y) => ((int)x.kind).CompareTo((int)y.kind));
            OnPairsChanged?.Invoke(this);
        }

        internal void ApplyStatus(PlayerStatus s)
        {
            SetStatus(s);
            OnPlayerStatusChanged?.Invoke(this);
        }

        internal void ApplyJailReleased(PlayerStatus s)
        {
            SetStatus(s);
            OnJailReleased?.Invoke(this);
        }

        internal void ApplyIncomeFrozen(PlayerStatus s)
        {
            SetStatus(s);
            OnIncomeFrozenApplied?.Invoke(this);
        }

        internal void ApplyBuffExpired(PlayerStatus s, int perRound)
        {
            SetStatus(s);
            OnIncomeBuffExpired?.Invoke(this, perRound);
        }

        private void SetStatus(PlayerStatus s)
        {
            isCurrentlyInJail = s.inJail;
            jailRoundsLeft = s.jailLeft;
            pendingJailRounds = s.pendingJail;
            willBeInJailNextRound = s.pendingJail > 0;
            isIncomeFrozenNextRound = s.frozenNext;
            activeIncomeBuffs.Clear();
            if (s.buffs != null)
                foreach (var b in s.buffs) activeIncomeBuffs.Add(new IncomeBuff(b.perRound, b.roundsLeft));
        }

        // ============================================================
        //  ĐỌC
        // ============================================================

        public bool HasRelic(int relicNumber1To6)
        {
            int index = relicNumber1To6 - 1;
            return index >= 0 && index < 6 && relics[index];
        }

        public List<int> GetOwnedRelics()
        {
            var list = new List<int>();
            for (int i = 0; i < 6; i++) if (relics[i]) list.Add(i + 1);
            return list;
        }

        public List<int> GetMissingRelics()
        {
            var list = new List<int>();
            for (int i = 0; i < 6; i++) if (!relics[i]) list.Add(i + 1);
            return list;
        }

        public bool HasWon() => relics.All(r => r);
    }
}
