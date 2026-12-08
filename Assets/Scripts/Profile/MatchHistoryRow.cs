using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Coinpybara.Profile
{
    /// <summary>Một dòng của Lịch sử đấu: ngày giờ + chế độ + hạng của mình + tối đa 4 ô người chơi.</summary>
    public class MatchHistoryRow : MonoBehaviour
    {
        [Serializable]
        public class PlayerCell
        {
            public GameObject root;
            public Image background;
            public Image badge;
            public TextMeshProUGUI rank;
            public TextMeshProUGUI playerName;
            public TextMeshProUGUI coins;
        }

        public TextMeshProUGUI timeText;
        public TextMeshProUGUI modeText;
        public TextMeshProUGUI myRankText;
        public PlayerCell[] cells = new PlayerCell[4];
        [Tooltip("Nền ô người chơi: thường, của mình")]
        public Sprite cellNormal;
        public Sprite cellMine;
        [Tooltip("Huy hiệu hạng 1..4: vàng, bạc, đồng, xám (như phong độ trong Hồ sơ)")]
        public Sprite[] rankSprites = new Sprite[4];
        public Color rankInkTop = Color.white;
        public Color rankInkLast = new Color32(0x7A, 0x8B, 0xA3, 0xFF);

        public void Bind(MatchHistoryEntry e)
        {
            timeText.text = e.LocalTime.ToString("dd/MM HH:mm");
            modeText.text = e.solo ? "Chơi với máy" : "Online";
            myRankText.text = $"Hạng {e.MyRank}/{e.players.Count}";
            for (int i = 0; i < cells.Length; i++)
            {
                var c = cells[i];
                bool has = i < e.players.Count;
                c.root.SetActive(has);
                if (!has) continue;
                var p = e.players[i];
                bool mine = p.seat == e.you;
                int r = Mathf.Clamp(p.rank, 1, 4);
                c.background.sprite = mine ? cellMine : cellNormal;
                c.badge.sprite = rankSprites[r - 1];
                c.rank.text = p.rank.ToString();
                c.rank.color = r == 4 ? rankInkLast : rankInkTop;
                c.playerName.text = p.name;
                c.coins.text = $"{p.coins} xu";
            }
        }
    }
}
