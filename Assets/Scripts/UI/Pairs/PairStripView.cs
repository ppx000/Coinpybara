using UnityEngine;
using UnityEngine.UI;
using Coinpybara.Core;
using Coinpybara.Player;
using Coinpybara.Rules;

namespace Coinpybara.UI
{
    /// <summary>
    /// Dải 3 cặp 112×125 đứng sát cạnh phía trong màn hình của khung người chơi (HANDOFF 3.2, board 02). Đặt trên một nút giữ chỗ
    /// luôn bật; phần nhìn thấy (<see cref="visual"/>) chỉ bật khi người này có đủ 3 cặp — ván Hướng dẫn không có cặp nên ẩn hẳn.
    /// PlayerSlotUI.Bind gắn người chơi vào. Chạm cả dải → bảng chi tiết (PairDetailView).
    /// </summary>
    public class PairStripView : MonoBehaviour
    {
        [SerializeField] private GameObject visual;
        [SerializeField] private Button button;
        [SerializeField] private PairChip[] chips = new PairChip[3];

        private PlayerController player;

        public PlayerController Player => player;
        public bool IsMine => player != null && !player.isAI;

        private void Start()
        {
            MatchFeed.OnEvent -= HandleEvent;
            MatchFeed.OnEvent += HandleEvent;
            if (button != null) { button.onClick.RemoveAllListeners(); button.onClick.AddListener(OnClick); }
        }

        private void OnDestroy()
        {
            MatchFeed.OnEvent -= HandleEvent;
            Unbind();
        }

        public void Bind(PlayerController p)
        {
            Unbind();
            player = p;
            if (player != null)
            {
                player.OnRelicChanged += OnRelic;
                player.OnPairsChanged += OnPairs;
            }
            Refresh();
        }

        private void Unbind()
        {
            if (player == null) return;
            player.OnRelicChanged -= OnRelic;
            player.OnPairsChanged -= OnPairs;
        }

        private void OnRelic(int relic, bool gained) => Refresh();
        private void OnPairs(PlayerController p) => Refresh();

        public void Refresh()
        {
            bool on = player != null && player.Pairs.Count == 3;
            if (visual != null && visual.activeSelf != on) visual.SetActive(on);
            if (!on) return;
            for (int i = 0; i < chips.Length && i < 3; i++)
                if (chips[i] != null) chips[i].Refresh(player, player.Pairs[i], IsMine);
        }

        private void HandleEvent(MatchEvent e)
        {
            // Chip của cặp vừa kích hoạt nảy 4 nhịp — cả của mình lẫn đối thủ.
            if (e is PairTriggered t && player != null && t.player == player.playerId)
                foreach (var c in chips)
                    if (c != null && c.Kind == t.kind) { c.Bounce(); break; }
        }

        private void OnClick()
        {
            if (player != null && PairDetailView.Instance != null) PairDetailView.Instance.Toggle(player);
        }
    }
}
