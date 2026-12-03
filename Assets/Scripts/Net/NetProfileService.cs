using System;
using Newtonsoft.Json.Linq;
using UnityEngine;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Hồ sơ người khác (K27, Đợt 6): GET /v1/players/{id}/card — số liệu thật của máy chủ (ván chơi, thắng, bảo vật, đấu giá, chuỗi ngày,
    /// 5 hạng gần đây, số thành tựu xong từng khu, nhân vật / xúc xắc / lưng thẻ đang dùng). Bot, người chưa có state, người vừa xoá →
    /// máy chủ trả <c>card: null</c> → <see cref="PlayerCard.unknown"/> (giữ tên + nhân vật từ <see cref="OnlinePlayer"/>; ô số liệu trống,
    /// câu 9 — hồ sơ của máy hiện trống). Không có mạng / máy chủ lỗi: cũng hiện trống và ghi log.
    /// </summary>
    public sealed class NetProfileService : IProfileService
    {
        public void Get(OnlinePlayer player, Action<PlayerCard> done)
        {
            if (player == null) { done?.Invoke(null); return; }
            var unknown = new PlayerCard { name = player.name, characterId = player.characterId, idText = "—", unknown = true };
            if (player.isBot || string.IsNullOrEmpty(player.id)) { done?.Invoke(unknown); return; }

            GameApi.GetCard(player.id, r =>
            {
                if (r.Global) return;   // đang về màn Loading
                var card = r.Ok ? r.Raw?["card"] as JObject : null;
                if (!r.Ok)
                {
                    Debug.LogWarning($"[Hồ sơ] Chưa lấy được hồ sơ {player.id}: HTTP {r.Http} {r.Code} — {ServerConfig.Label}");
                    done?.Invoke(unknown);
                    return;
                }
                if (card == null) { done?.Invoke(unknown); return; }
                try { done?.Invoke(Build(player, card)); }
                catch (Exception e)
                {
                    Debug.LogError($"[Hồ sơ] Hồ sơ máy chủ sai dạng: {e.Message} — {card}");
                    done?.Invoke(unknown);
                }
            });
        }

        private static PlayerCard Build(OnlinePlayer player, JObject c)
        {
            var card = new PlayerCard
            {
                name = string.IsNullOrEmpty((string)c["name"]) ? player.name : (string)c["name"],
                idText = "—",
                characterId = string.IsNullOrEmpty((string)c["characterId"]) ? player.characterId : (string)c["characterId"],
                diceId = (string)c["diceId"],
                backId = (string)c["backId"],
                played = (int)c["played"], wins = (int)c["wins"], relics = (int)c["relics"], auctions = (int)c["auctions"],
                streak = (int)c["streak"],
            };
            foreach (var r in (JArray)c["recentRanks"]) card.recent.Add((int)r);
            // Máy chủ trả mọi khu (thứ tự trong cấu hình); pop-up Hồ sơ chỉ có 3 khu đầu: Sưu Tầm, Dấu Chân, Vinh Quang.
            var done = (JArray)c["areaDone"];
            var total = (JArray)c["areaTotal"];
            for (int i = 0; i < card.areaDone.Length && i < done.Count && i < total.Count; i++)
            {
                card.areaDone[i] = (int)done[i];
                card.areaTotal[i] = (int)total[i];
            }
            return card;
        }
    }
}
