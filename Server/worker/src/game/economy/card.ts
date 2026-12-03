// Hồ sơ công khai của một người chơi (K27, Đợt 4): GET /v1/players/{id}/card cho người khác xem. Bản máy chủ của
// Assets/Scripts/Online/SelfCard.cs — cùng số liệu, nhưng đọc từ `state` của người đó. Hàm THUẦN.
//
// Chỉ có điều công khai: tên, đồ đang dùng, số liệu ván, chuỗi ngày, 5 hạng gần nhất, số thành tựu xong từng khu. KHÔNG có uid, email,
// tiền, đồ đang có. Tên không nằm trong `state` (danh bạ tên giữ — NameRegistryDO) nên worker ghép vào sau: { name, ...stats }.
import { claimedTiers } from './achievements';
import { EconomyConfig } from './config';
import { State } from './state';

/** Phần của hồ sơ lấy từ state (không có tên). */
export interface PlayerCardStats {
  characterId: string;
  diceId: string;
  backId: string;
  played: number;
  wins: number;
  relics: number;
  auctions: number;
  /** Chuỗi ngày ghé hiện tại (SelfCard dùng AchievementService.CurrentStreak). */
  streak: number;
  /** Hạng các ván Thường gần đây, ván cũ trước (tối đa 5). */
  recentRanks: number[];
  /** Số thành tựu đã nhận ít nhất 1 bậc, theo từng khu (thứ tự trong cấu hình) — AchievementService.Done. */
  areaDone: number[];
  /** Số thành tựu của từng khu — AchievementService.Count. */
  areaTotal: number[];
}

/** Hồ sơ gửi ra ngoài. */
export interface PlayerCard extends PlayerCardStats { name: string }

/** Số liệu công khai của một state. Ô trang bị chưa có món (không xảy ra với state hợp lệ) thì chuỗi rỗng. */
export function buildCardStats(state: State, cfg: EconomyConfig): PlayerCardStats {
  const areas = cfg.achievements;
  return {
    characterId: state.equipped.Character ?? '',
    diceId: state.equipped.Dice ?? '',
    backId: state.equipped.CardBack ?? '',
    played: state.stats.played,
    wins: state.stats.wins,
    relics: state.stats.relics,
    auctions: state.stats.auctions,
    streak: state.ach.streak,
    recentRanks: [...state.recentRanks],
    areaDone: areas.map(a => a.achievements.filter(d => claimedTiers(state, d) > 0).length),
    areaTotal: areas.map(a => a.achievements.length),
  };
}
