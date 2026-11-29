using System;
using Coinpybara.Online;

namespace Coinpybara.Net
{
    /// <summary>
    /// Hồ sơ người khác khi chơi với máy chủ thật (đợt 2, user chốt 29/11/2026): máy chủ chưa giữ hồ sơ, nên chỉ có tên +
    /// nhân vật thật; các ô số liệu để trống (<see cref="PlayerCard.unknown"/>), không bịa số.
    /// </summary>
    public sealed class NetProfileService : IProfileService
    {
        public void Get(OnlinePlayer player, Action<PlayerCard> done)
        {
            if (player == null) { done?.Invoke(null); return; }
            done?.Invoke(new PlayerCard { name = player.name, characterId = player.characterId, idText = "—", unknown = true });
        }
    }
}
