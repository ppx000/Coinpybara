// Bản TypeScript của Assets/Scripts/Rules/BotBrain.cs. Máy chủ dùng cho ghế bot và ghế rớt mạng.
// Bot dùng máy ngẫu nhiên RIÊNG (không đụng máy của lõi), nên đổi cách bot nghĩ không làm lệch xúc xắc / bộ bài.
import { CardCatalog } from './cardCatalog';
import { Command, Pending } from './matchIO';
import { MatchState, PlayerState } from './matchState';
import { pairOf, partnerOf } from './pairs';
import { Rng } from './rng';

export const BotBrain = {
  /** Đủ xu và giá còn hợp lý thì đặt đúng mức tối thiểu (75%), không thì bỏ cuộc. Thẻ bảo vật: dám trả hết túi. */
  bid(s: MatchState, p: Pending, rng: Rng): Command {
    const bot = s.player(p.player);
    const card = CardCatalog.get(p.cardId);
    const min = p.minBid;
    if (bot != null && card != null && bot.coins >= min) {
      let willing = Math.trunc(bot.coins / 2) + 1;
      if (willing < min) willing = min;
      if (card.type === 'Artifact') willing = bot.coins;
      if (min <= willing && rng.next(100) < 75) return Command.bid(p.player, min);
    }
    return Command.pass(p.player);
  },

  /** Nhắm người nhiều bảo vật nhất, hoà thì người nhiều xu nhất, vẫn hoà thì người đứng trước theo thứ tự lượt. */
  target(s: MatchState, options: number[]): number {
    let best: PlayerState | null = null;
    for (const id of options) {
      const p = s.player(id);
      if (p == null) continue;
      if (best == null || p.relicCount > best.relicCount
        || (p.relicCount === best.relicCount && p.coins > best.coins)) best = p;
    }
    return best != null ? best.id : (options.length > 0 ? options[0] : -1);
  },

  /**
   * Chọn bảo vật, có tính cặp của chủ khay (HANDOFF Xung khắc mục 2):
   * • nhận (Máy gắp — khay của mình): ưu tiên số hoàn thành Cộng hưởng, tránh số hoàn thành Xung khắc;
   * • phá (Huỷ giao dịch… — khay đối thủ): ưu tiên món thuộc cặp Xung khắc ĐÃ ĐỦ của họ (gom lại là bị phạt lần nữa), tránh món thuộc
   *   Cộng hưởng đã đủ (gom lại là được cộng lần nữa).
   * Bốc ngẫu nhiên trong nhóm ưu tiên → nhóm thường → nhóm tránh; luôn đúng một lần rng.next như trước.
   */
  relic(s: MatchState, p: Pending, rng: Rng): number {
    const options = p.options!;
    const owner = s.player(p.trayOwner);
    if (owner == null || owner.pairs.length === 0) return options[rng.next(options.length)];
    const good: number[] = [], plain: number[] = [], bad: number[] = [];
    for (const n of options) {
      const pair = pairOf(owner.pairs, n);
      let side = 0;
      if (pair != null) {
        if (!p.destroy) {
          if (owner.hasRelic(partnerOf(pair, n))) side = pair.kind === 'Resonance' ? 1 : -1;
        } else if (owner.hasRelic(pair.a) && owner.hasRelic(pair.b)) side = pair.kind === 'Resonance' ? -1 : 1;
      }
      (side > 0 ? good : side < 0 ? bad : plain).push(n);
    }
    const pool = good.length > 0 ? good : plain.length > 0 ? plain : bad;
    return pool[rng.next(pool.length)];
  },

  /** Chợ đen: thẻ bảo vật thì mua ngay; thẻ khác chỉ mua khi giá ≤ nửa túi + 1, và 70%. */
  wantsToBuy(s: MatchState, p: Pending, rng: Rng): boolean {
    const buyer = s.player(p.player);
    const card = CardCatalog.get(p.cardId);
    if (buyer == null || card == null || buyer.coins < p.price) return false;
    if (card.type === 'Artifact') return true;
    const ceiling = Math.trunc(buyer.coins / 2) + 1;
    return p.price <= ceiling && rng.next(100) < 70;
  },

  /** Câu trả lời của bot cho bất kỳ chỗ chờ nào. */
  decide(s: MatchState, p: Pending, rng: Rng): Command {
    switch (p.kind) {
      case 'Bid': return BotBrain.bid(s, p, rng);
      case 'Roll': return Command.roll(p.player);
      case 'Flip': return Command.flip(p.player);
      case 'ChooseOpponent': return Command.opponent(p.player, BotBrain.target(s, p.options!));
      case 'ChooseRelic': return Command.relic(p.player, BotBrain.relic(s, p, rng));
      case 'OfferBuy': return Command.offer(p.player, BotBrain.wantsToBuy(s, p, rng));
    }
    return Command.none();
  },
};
