// Từ chuỗi sự kiện của một ván → số liệu của MỘT ghế, đúng những gì app đang đếm (Docs/KeHoach_MayChuGiuDuLieu.md Đợt 3, quyết định 3).
// Bản máy chủ của Assets/Scripts/Quests/QuestGameTracker.cs (nghe MatchFeed của ghế mình): GameWon → ván đã chơi / thắng / hạng /
// thắng khi từng vào tù, AuctionWon (+ thẻ Bí ẩn), DiceRolled mục đích Relic, RelicChanged gained, MinigameStarted lúc KHÔNG ở tù,
// CoinsChanged (số xu lớn nhất), mọi sự kiện mang `status` (từng vào tù). Hàm THUẦN — không đọc đồng hồ, không đụng state.
//
// Người đã Rời ván (quyết định 3): chỉ tính các sự kiện TRƯỚC lúc rời (`leftAt` = số sự kiện đã phát lúc bấm Rời ván — MatchHost.leftAt),
// không tính thắng. "Đã chơi" vẫn tính nếu họ rời SAU khi ván đã mở (có ít nhất một sự kiện); rời từ lúc chờ load / bốc thẻ (chưa có
// sự kiện nào) thì không tính là đã chơi — chặn mẹo vào bàn rồi thoát ngay để lấy nhiệm vụ "chơi 2 ván".
import type { MatchEvent } from '../../rules/matchEvents';

/** Phần của bảng thẻ mà file này cần (CardCatalog khớp sẵn). */
export interface CardLookup {
  get(id: string | null | undefined): { type: string } | null;
}

export interface SeatStats {
  /** Ván thường đã chơi (QuestStat.NormalGamePlayed) — kể cả thua. */
  played: boolean;
  /** Thắng (QuestStat.NormalGameWon). Người Rời ván không bao giờ thắng. */
  won: boolean;
  /** Hạng 1..n theo bục thắng (cho `recentRanks`); 0 = không ghi hạng. */
  rank: number;
  auctionsWon: number;
  mysteryBought: number;
  relicDiceRolled: number;
  relicsGained: number;
  minigamesPlayed: number;
  /** Số xu lớn nhất từng giữ trong ván (Thành tựu "Đại Gia Phố Hồ"). */
  coinsHeldMax: number;
  /** Từng vào tù trong ván. */
  everJailed: boolean;
  /** Thắng mà từng vào tù (QuestStat.JailWinner — Thành tựu bí mật "Ra Tù Làm Vua"). */
  jailWinner: boolean;
}

/**
 * Số liệu của ghế `seat`. `leftAt`: số sự kiện đã phát lúc ghế này bấm Rời ván (null / vắng = không rời). `rank`: hạng của ghế trong
 * kết quả ván (MatchResult.ranks) — người gọi đưa vào vì hạng còn xét bảo vật / xu cuối ván, không suy ra riêng từ sự kiện được.
 */
export function computeSeatStats(events: readonly MatchEvent[], seat: number, cards: CardLookup, leftAt?: number | null, rank = 0): SeatStats {
  const left = leftAt != null;
  const seen = left ? events.slice(0, Math.max(0, leftAt)) : events;
  const out: SeatStats = {
    played: false, won: false, rank: 0, auctionsWon: 0, mysteryBought: 0, relicDiceRolled: 0, relicsGained: 0, minigamesPlayed: 0,
    coinsHeldMax: 0, everJailed: false, jailWinner: false,
  };
  let jailed = false;
  let gameWon = false;

  for (const e of seen) {
    // Mọi sự kiện mang ảnh chụp trạng thái của một người (StatusChanged, JailReleased, IncomeFrozenApplied, IncomeBuffExpired) cập nhật tù.
    if ('status' in e && e.player === seat) {
      jailed = e.status.inJail;
      if (jailed) out.everJailed = true;
    }
    switch (e.type) {
      case 'GameWon':
        gameWon = true;
        if (e.player === seat) out.won = true;
        break;
      case 'AuctionWon':
        if (e.player !== seat) break;
        out.auctionsWon++;
        if (cards.get(e.cardId)?.type === 'Mystery') out.mysteryBought++;
        break;
      case 'DiceRolled':
        if (e.player === seat && e.purpose === 'Relic') out.relicDiceRolled++;
        break;
      case 'RelicChanged':
        if (e.player === seat && e.gained) out.relicsGained++;
        break;
      case 'MinigameStarted':
        if (!jailed) out.minigamesPlayed++;   // người đang ở tù đứng ngoài minigame → không tính
        break;
      case 'CoinsChanged':
        if (e.player === seat && e.total > out.coinsHeldMax) out.coinsHeldMax = e.total;
        break;
    }
  }

  if (left) {
    out.won = false;
    out.played = seen.length > 0;
  } else {
    out.played = gameWon;
  }
  out.jailWinner = out.won && out.everJailed;
  out.rank = out.played && rank > 0 ? rank : 0;
  return out;
}
