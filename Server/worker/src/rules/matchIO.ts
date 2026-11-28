// Bản TypeScript của Assets/Scripts/Rules/MatchIO.cs — chỗ chờ (Pending) và lệnh (Command).
import { CardActionType } from './enums';
import { RollPurpose } from './matchEvents';

export type PendingKind =
  /** Đặt giá hoặc Bỏ cuộc. */
  | 'Bid'
  /** Tung xúc xắc. */
  | 'Roll'
  /** Tung đồng xu. */
  | 'Flip'
  | 'ChooseOpponent'
  | 'ChooseRelic'
  /** Chợ đen: mua hay bỏ lá vừa bốc. */
  | 'OfferBuy'
  /** Ván đã có người thắng. */
  | 'GameOver'
  /** Ván dừng giữa chừng (hết bộ bài kịch bản, không rút được bài). */
  | 'Halted';

/** Lõi đang chờ ai làm gì. Chỉ đúng người, đúng loại lệnh mới được nhận. Mặc định các trường y như C#. */
export class Pending {
  kind: PendingKind;
  player = -1;

  // Bid
  currentBid = 0;
  minBid = 0;
  highest = -1;

  // Roll / Flip
  purpose: RollPurpose = 'Relic';
  context: string | null = null;

  // ChooseOpponent / ChooseRelic
  options: number[] | null = null;
  /** Hiệu ứng đang hỏi (để ghép câu hỏi). */
  action: CardActionType = 'RollDiceForRelic';
  /** Số đi kèm câu hỏi (số xu bị trừ / phải trả thay). */
  amount = 0;
  /** ChooseRelic: khay của ai (Máy gắp = mình, Huỷ giao dịch = đối thủ). */
  trayOwner = -1;
  /** ChooseRelic: chọn để huỷ (ô đỏ) hay để nhận. */
  destroy = false;

  // OfferBuy
  cardId: string | null = null;
  price = 0;

  constructor(kind: PendingKind, fields: Partial<Omit<Pending, 'kind' | 'isOver'>> = {}) {
    this.kind = kind;
    Object.assign(this, fields);
  }

  get isOver(): boolean {
    return this.kind === 'GameOver' || this.kind === 'Halted';
  }
}

export type CommandKind = 'Bid' | 'Pass' | 'Roll' | 'Flip' | 'ChooseOpponent' | 'ChooseRelic' | 'OfferBuy';

/** Một lệnh gửi vào lõi. Ván = hạt giống + chuỗi lệnh; phát lại chuỗi lệnh là ra đúng ván cũ. */
export interface Command {
  kind: CommandKind;
  player: number;
  /** Bid */
  amount: number;
  /** Pass: hết giờ suy nghĩ */
  timeout: boolean;
  /** ChooseOpponent: id ghế */
  target: number;
  /** ChooseRelic: 1..6 */
  relic: number;
  /** OfferBuy */
  buy: boolean;
}

function cmd(kind: CommandKind, player: number, f: Partial<Command> = {}): Command {
  return { kind, player, amount: 0, timeout: false, target: 0, relic: 0, buy: false, ...f };
}

export const Command = {
  bid: (player: number, amount: number): Command => cmd('Bid', player, { amount }),
  pass: (player: number, timeout = false): Command => cmd('Pass', player, { timeout }),
  roll: (player: number): Command => cmd('Roll', player),
  flip: (player: number): Command => cmd('Flip', player),
  opponent: (player: number, target: number): Command => cmd('ChooseOpponent', player, { target }),
  relic: (player: number, relic: number): Command => cmd('ChooseRelic', player, { relic }),
  offer: (player: number, buy: boolean): Command => cmd('OfferBuy', player, { buy }),
  /** `default(Command)` bên C#. */
  none: (): Command => cmd('Bid', 0),

  toString(c: Command): string {
    switch (c.kind) {
      case 'Bid': return `Bid(${c.player},${c.amount})`;
      case 'Pass': return c.timeout ? `Pass(${c.player},timeout)` : `Pass(${c.player})`;
      case 'ChooseOpponent': return `Opponent(${c.player}->${c.target})`;
      case 'ChooseRelic': return `Relic(${c.player}->${c.relic})`;
      case 'OfferBuy': return `Offer(${c.player},${c.buy ? 'buy' : 'skip'})`;
      default: return `${c.kind}(${c.player})`;
    }
  },
};
