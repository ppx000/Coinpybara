using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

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
        public bool willBeInJailNextRound = false; // Flag set during current round
        public bool isCurrentlyInJail = false;     // Active during the whole round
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

        public void Initialize(int id, string name, Color color, bool ai = false, int initialCoins = 0)
        {
            playerId = id;
            playerName = name;
            playerColor = color;
            isAI = ai;
            coins = initialCoins;
            relics = new bool[6];
            willBeInJailNextRound = false;
            isCurrentlyInJail = false;
            isIncomeFrozenNextRound = false;
            pendingJailRounds = 0;
            jailRoundsLeft = 0;
            activeIncomeBuffs.Clear();

            OnCoinsChanged?.Invoke(coins);
            OnPlayerStatusChanged?.Invoke(this);
        }

        public void AddCoins(int amount)
        {
            if (amount <= 0) return;
            coins += amount;
            Debug.Log($"[Player {playerName}] +{amount} coins. Total: {coins}");
            OnCoinsChanged?.Invoke(coins);
        }

        public bool TrySpendCoins(int amount)
        {
            if (amount < 0) return false;
            if (coins >= amount)
            {
                coins -= amount;
                Debug.Log($"[Player {playerName}] -{amount} coins. Remaining: {coins}");
                OnCoinsChanged?.Invoke(coins);
                return true;
            }
            return false;
        }

        public void SetCoins(int amount)
        {
            coins = Mathf.Max(0, amount);
            Debug.Log($"[Player {playerName}] Coins set to {coins}");
            OnCoinsChanged?.Invoke(coins);
        }

        /// <summary>
        /// Trừ xu của người chơi; nếu không đủ thì vét sạch những gì còn lại.
        /// Trả về SỐ XU THỰC SỰ lấy được, để bên gọi không tạo ra xu từ hư không.
        /// Dùng cho mọi hiệu ứng "trừ xu đối thủ" (khác với TrySpendCoins - dùng khi phải trả đủ hoặc không trả gì).
        /// </summary>
        public int PayOrDrain(int amount)
        {
            if (amount <= 0) return 0;

            int taken = Mathf.Min(amount, coins);
            if (taken <= 0) return 0;

            coins -= taken;
            Debug.Log($"[Player {playerName}] -{taken} coins (yeu cau {amount}). Remaining: {coins}");
            OnCoinsChanged?.Invoke(coins);
            return taken;
        }

        /// <summary>
        /// Bật/tắt trạng thái đóng băng lương vòng sau. Luôn dùng hàm này thay vì gán thẳng field,
        /// nếu không HUD sẽ không cập nhật badge trạng thái.
        /// </summary>
        public void SetIncomeFrozen(bool frozen)
        {
            if (isIncomeFrozenNextRound == frozen) return;

            isIncomeFrozenNextRound = frozen;
            Debug.Log($"[Player {playerName}] Dong bang luong vong sau = {frozen}");
            OnPlayerStatusChanged?.Invoke(this);
        }

        public bool HasRelic(int relicNumber1To6)
        {
            int index = relicNumber1To6 - 1;
            if (index >= 0 && index < 6)
            {
                return relics[index];
            }
            return false;
        }

        public bool AddRelic(int relicNumber1To6)
        {
            int index = relicNumber1To6 - 1;
            if (index >= 0 && index < 6)
            {
                if (!relics[index])
                {
                    relics[index] = true;
                    Debug.Log($"<color=green>[Player {playerName}] ACQUIRED Relic #{relicNumber1To6}! Total: {RelicCount}/6</color>");
                    OnRelicChanged?.Invoke(relicNumber1To6, true);
                    return true;
                }
                else
                {
                    Debug.Log($"[Player {playerName}] Already owns Relic #{relicNumber1To6}. (Duplicate roll = No reward)");
                    return false;
                }
            }
            return false;
        }

        public bool RemoveRelic(int relicNumber1To6)
        {
            int index = relicNumber1To6 - 1;
            if (index >= 0 && index < 6 && relics[index])
            {
                relics[index] = false;
                Debug.Log($"<color=red>[Player {playerName}] LOST Relic #{relicNumber1To6}! Total: {RelicCount}/6</color>");
                OnRelicChanged?.Invoke(relicNumber1To6, false);
                return true;
            }
            return false;
        }

        public bool RemoveRandomRelic(out int removedRelicNumber)
        {
            var owned = GetOwnedRelics();
            if (owned.Count > 0)
            {
                int pick = owned[UnityEngine.Random.Range(0, owned.Count)];
                RemoveRelic(pick);
                removedRelicNumber = pick;
                return true;
            }
            removedRelicNumber = -1;
            return false;
        }

        public List<int> GetOwnedRelics()
        {
            var list = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                if (relics[i]) list.Add(i + 1);
            }
            return list;
        }

        public List<int> GetMissingRelics()
        {
            var list = new List<int>();
            for (int i = 0; i < 6; i++)
            {
                if (!relics[i]) list.Add(i + 1);
            }
            return list;
        }

        public bool HasWon()
        {
            return relics.All(r => r);
        }

        public void AddIncomeBuff(int coinsPerRound, int durationRounds)
        {
            activeIncomeBuffs.Add(new IncomeBuff(coinsPerRound, durationRounds));
            Debug.Log($"[Player {playerName}] Received Income Buff: +{coinsPerRound} coins/round for {durationRounds} rounds.");
            OnPlayerStatusChanged?.Invoke(this);
        }

        /// <summary>
        /// Tuyên án tù <paramref name="rounds"/> vòng, bắt đầu ngồi từ đầu vòng sau.
        ///
        /// Trước đây tham số này bị bỏ qua hoàn toàn — thẻ ghi mấy vòng cũng chỉ giam đúng một.
        /// Đang có án mà bị tuyên tiếp thì lấy án NẶNG hơn chứ không cộng dồn: cộng dồn thì
        /// hai lá bài đen đủi liên tiếp là loại hẳn một người ra khỏi ván.
        /// </summary>
        public void SendToJail(int rounds = 1)
        {
            int sentence = Mathf.Max(1, rounds);
            pendingJailRounds = Mathf.Max(pendingJailRounds, sentence);
            willBeInJailNextRound = true;

            Debug.Log($"[Player {playerName}] Bi phat vao tu {pendingJailRounds} vong, tinh tu VONG TIEP THEO!");
            OnPlayerStatusChanged?.Invoke(this);
        }

        public void ProcessRoundStartIncome(int baseIncome = 2)
        {
            // 1. Tính lại án tù cho vòng này: trừ một vòng đã ngồi, rồi nhận án mới (nếu có).
            bool wasInJail = isCurrentlyInJail;
            if (jailRoundsLeft > 0) jailRoundsLeft--;

            if (pendingJailRounds > 0)
            {
                jailRoundsLeft += pendingJailRounds;
                pendingJailRounds = 0;
                willBeInJailNextRound = false;
                Debug.Log($"<color=red>[Player {playerName}] BAT DAU NGOI TU {jailRoundsLeft} vong: " +
                          "Khong nhan luong va khong tham gia dau gia!</color>");
            }

            isCurrentlyInJail = jailRoundsLeft > 0;
            if (wasInJail && !isCurrentlyInJail) OnJailReleased?.Invoke(this);

            // 2. Base salary & Frozen check.
            //    Án đóng băng LUÔN bị tiêu thụ ở đây, kể cả khi đang ở tù. Trước đây cờ này chỉ
            //    được xoá trong nhánh else-if, nên ai vừa bị đóng băng mà vòng đó lại đang ngồi
            //    tù thì cờ còn nguyên và trôi sang vòng sau — phạt hai lần cho một lá bài.
            bool frozenThisRound = isIncomeFrozenNextRound;
            isIncomeFrozenNextRound = false;

            if (isCurrentlyInJail)
            {
                // In jail -> No salary!
                Debug.Log($"[Player {playerName}] Đang ở tù ({jailRoundsLeft} vòng nữa) -> Không nhận 2 xu phát đầu vòng.");
            }
            else if (frozenThisRound)
            {
                Debug.Log($"[Player {playerName}] Tài khoản bị đóng băng -> Nhận 0 xu lương.");
                OnIncomeFrozenApplied?.Invoke(this);
            }
            else
            {
                AddCoins(baseIncome);
            }

            // 3. Process active income buffs (only if active / not jailed)
            if (!isCurrentlyInJail)
            {
                for (int i = activeIncomeBuffs.Count - 1; i >= 0; i--)
                {
                    var buff = activeIncomeBuffs[i];
                    AddCoins(buff.coinsPerRound);
                    buff.roundsRemaining--;
                    if (buff.roundsRemaining <= 0)
                    {
                        activeIncomeBuffs.RemoveAt(i);
                        OnIncomeBuffExpired?.Invoke(this, buff.coinsPerRound);
                    }
                }
            }

            OnPlayerStatusChanged?.Invoke(this);
        }
    }
}
