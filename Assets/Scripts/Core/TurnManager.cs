using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Coinpybara.Player;
using Coinpybara.Enums;

namespace Coinpybara.Core
{
    public class TurnManager : MonoBehaviour
    {
        public static TurnManager Instance { get; private set; }

        [Header("Turn & Round State")]
        [SerializeField] private int currentRound = 0;
        [SerializeField] private int currentPlayerIndex = 0;
        [SerializeField] private List<PlayerController> players = new List<PlayerController>();

        public int CurrentRound => currentRound;
        public int CurrentPlayerIndex => currentPlayerIndex;
        public List<PlayerController> Players => players;
        public PlayerController CurrentPlayer => (players != null && players.Count > 0 && currentPlayerIndex >= 0 && currentPlayerIndex < players.Count) 
            ? players[currentPlayerIndex] : null;

        public event Action<List<PlayerController>> OnPlayersSetup;
        public event Action<int> OnRoundStarted;
        public event Action<PlayerController> OnTurnStarted;
        public event Action<PlayerController> OnPlayerSkippedJail;
        public event Action<PlayerController> OnGameWon;

        private void Awake()
        {
            if (Instance == null)
            {
                Instance = this;
            }
            else
            {
                Destroy(gameObject);
            }
        }

        public void SetupPlayers(List<PlayerController> playerList)
        {
            players = playerList;
            currentRound = 0;
            currentPlayerIndex = 0;
            OnPlayersSetup?.Invoke(players);
        }

        public void StartGame()
        {
            if (players == null || players.Count == 0)
            {
                Debug.LogError("[TurnManager] Cannot start game without players!");
                return;
            }

            Debug.Log($"<color=cyan>[TurnManager] GAME STARTED with {players.Count} players!</color>");
            currentRound = 0;
            StartNewRound();
        }

        public void StartNewRound()
        {
            currentRound++;
            currentPlayerIndex = 0;
            Debug.Log($"<color=yellow>================= START OF ROUND {currentRound} =================</color>");

            // Distribute round income (+2 coins, buffs, update jail status)
            foreach (var player in players)
            {
                player.ProcessRoundStartIncome(2);
            }

            OnRoundStarted?.Invoke(currentRound);
            StartPlayerTurn();
        }

        public void StartPlayerTurn()
        {
            var activePlayer = CurrentPlayer;
            if (activePlayer == null) return;

            Debug.Log($"[TurnManager] Turn of: <b>{activePlayer.playerName}</b> (Round {currentRound})");

            // Màn hướng dẫn có dắt tay: bot không rút bài, lượt nào cũng là của người chơi.
            if (Tutorial.TutorialManager.ShouldSkipTurn(activePlayer))
            {
                Debug.Log($"[TurnManager] Huong dan: bo qua luot cua {activePlayer.playerName}.");
                NextTurn();
                return;
            }

            // If player is in jail, they skip turn
            if (activePlayer.IsInJail)
            {
                Debug.Log($"[TurnManager] {activePlayer.playerName} is IN JAIL! Turn skipped.");
                OnPlayerSkippedJail?.Invoke(activePlayer);
                NextTurn();
                return;
            }

            OnTurnStarted?.Invoke(activePlayer);
        }

        public void NextTurn()
        {
            // Check victory condition first
            // Ván thường: HasWon() (đủ 6). Màn hướng dẫn có thể đặt mức khác.
            var winner = players.FirstOrDefault(p => Tutorial.TutorialManager.HasReachedGoal(p));
            if (winner != null)
            {
                Debug.Log($"<color=green>🏆 [TurnManager] VICTORY! {winner.playerName} has collected all 6 Relics!</color>");
                OnGameWon?.Invoke(winner);
                return;
            }

            currentPlayerIndex++;
            if (currentPlayerIndex >= players.Count)
            {
                StartNewRound();
            }
            else
            {
                StartPlayerTurn();
            }
        }

        public PlayerController GetPlayerById(int id)
        {
            return players.FirstOrDefault(p => p.playerId == id);
        }

        public List<PlayerController> GetOpponents(PlayerController self)
        {
            return players.Where(p => p.playerId != self.playerId).ToList();
        }
    }
}
