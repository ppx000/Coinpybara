// Kịch bản 10 màn Hướng dẫn trên máy chủ (HANDOFF_Coinpybara_LuatChayMayChu mục 4.2, cách A).
// tutorialLevels.json do Unity xuất (Coinpybara ▸ Công cụ lẻ ▸ Xuất kịch bản Hướng dẫn cho máy chủ; lưu một màn là tự
// xuất) — đừng sửa tay. Máy khách chỉ gửi số màn.
import { CoinSide, Command, MatchConfig, MatchState, Pending, matchConfig } from '../rules';
import data from './tutorialLevels.json';

export type BotAction = 'Pass' | 'BidMin' | 'BidUpTo';
export type CardRole = 'PlayerMustBuy' | 'BotBuys';

export interface TutorialLevel {
  level: number;
  type: 'Guided' | 'Explore' | 'Graduation';
  /** Số bot (1–3). Người chơi ngồi ghế 0, bot ghế 1..bots. */
  bots: number;
  startCoins: number;
  startRelics: number[];
  /** null = bộ 88 lá có xáo. */
  deck: string[] | null;
  dice: number[] | null;
  coins: CoinSide[] | null;
  /** Bot ngồi yên, không rút bài (màn dắt tay). */
  skipBots: boolean;
  winRelics: number;
  botScript: { cardId: string; action: BotAction; upTo: number }[];
  cardRoles: { cardId: string; role: CardRole }[];
}

export const TUTORIAL_LEVELS: readonly TutorialLevel[] = (data as unknown as { levels: TutorialLevel[] }).levels;

export function tutorialLevel(n: number): TutorialLevel | null {
  return TUTORIAL_LEVELS.find(l => l.level === n) ?? null;
}

/** Cấu hình lõi luật của màn — như TutorialManager.Begin phía Unity. Ghế theo thứ tự lượt: người chơi đi trước. */
export function tutorialConfig(l: TutorialLevel, seed: number, seats: number[]): MatchConfig {
  return matchConfig({
    seed, seats,
    startCoins: l.startCoins,
    scriptedDeck: l.deck,
    scriptedDice: l.dice,
    scriptedCoins: l.coins,
    startRelics: l.startRelics.length > 0 ? l.startRelics : null,
    skipTurnSeats: l.skipBots ? seats.filter(s => s !== 0) : null,
    winRelics: Math.min(6, Math.max(1, l.winRelics)),
  });
}

/**
 * Màn Guided: bot đặt giá theo kịch bản cho lá đang đấu giá (bản duy nhất; bản C# TutorialManager.TryGetScriptedBotBid đã bỏ 29/11/2026).
 * Không có dòng kịch bản thì theo vai trò thẻ (BotBuys → đặt giá sàn, còn lại Bỏ cuộc). Không phải màn Guided /
 * không phải lượt đặt giá → null (bot thường quyết).
 */
export function tutorialBotBid(l: TutorialLevel, s: MatchState, p: Pending): Command | null {
  if (l.type !== 'Guided' || p.kind !== 'Bid') return null;
  const cardId = s.auction?.cardId;
  if (cardId == null) return null;
  const entry = l.botScript.find(e => e.cardId === cardId);
  let action: BotAction;
  let upTo = 0;
  if (entry) { action = entry.action; upTo = entry.upTo; }
  else action = l.cardRoles.find(r => r.cardId === cardId)?.role === 'BotBuys' ? 'BidMin' : 'Pass';

  const coins = s.player(p.player)?.coins ?? 0;
  const affordable = coins >= p.minBid;
  let bid = 0;
  if (action === 'BidMin') bid = affordable ? p.minBid : 0;
  else if (action === 'BidUpTo') bid = affordable && p.minBid <= upTo ? p.minBid : 0;
  return bid > 0 ? Command.bid(p.player, bid) : Command.pass(p.player);
}
