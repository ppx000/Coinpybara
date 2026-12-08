// Bản TypeScript của Assets/Scripts/Rules/MatchEvents.cs.
// Mỗi sự kiện là một đối tượng thường có `type` = tên lớp C#, các trường đúng tên + đúng nghĩa bên C#.
// Đây chính là thứ máy chủ ghi vào /matches/{id}/events (đợt 3) và Unity phát lại.
import { CoinSide, MinigameType } from './enums';

export type DeckTop = 'Empty' | 'Normal' | 'Mystery';

export interface BuffInfo {
  perRound: number;
  roundsLeft: number;
}

/** Ảnh chụp trạng thái tù / lương / buff của một người. */
export interface PlayerStatus {
  inJail: boolean;
  jailLeft: number;
  pendingJail: number;
  frozenNext: boolean;
  buffs: BuffInfo[];
}

export type RollPurpose = 'Relic' | 'Effect';

/**
 * Cặp bảo vật (Docs/HANDOFF_Coinpybara_XungKhacCongHuong.md): Cộng hưởng = nhận xu; Xung khắc mất xu = mất xu (không đủ thì về 0);
 * Xung khắc đi tù = đi tù vòng sau.
 */
export type PairKind = 'Resonance' | 'ConflictCoins' | 'ConflictJail';

/** Một cặp của một ghế; a < b. */
export interface PairInfo {
  player: number;
  kind: PairKind;
  a: number;
  b: number;
}

export type NoticeCode =
  // Thẻ
  | 'Police' | 'Penalty' | 'GainDice' | 'IncomeBuff'
  | 'BlackMarketMinigame' | 'BlackMarketDrew' | 'BlackMarketSkip' | 'BlackMarketBroke' | 'BlackMarketEmpty'
  | 'SafeBreakHit' | 'SafeBreakMiss' | 'StealHit' | 'StealMiss' | 'CapitalRaise'
  | 'CancelDealNone' | 'CancelDealDone' | 'FreezeOne' | 'FreezeAll'
  | 'FortuneHeads' | 'FortuneTails' | 'Invest' | 'SelfJail' | 'Charity' | 'Donation'
  | 'SelfDestructHit' | 'SelfDestructMiss' | 'ClawHit' | 'ClawFull' | 'DebtFull' | 'DebtPartial'
  | 'MoneyRain' | 'Manipulate'
  // Minigame
  | 'MiniJailOut' | 'MiniAllJailed'
  | 'SoGiDayLess' | 'SoGiDayMore' | 'SoGiDayEqual'
  | 'SoBeRoll' | 'SoBeWin'
  | 'TaiPhu'
  | 'SapHayNguaHeads' | 'SapHayNguaTails'
  | 'SaoKeHeads' | 'SaoKeTails'
  | 'ConSoHit' | 'ConSoMiss'
  | 'RanhGioiLow' | 'RanhGioiHigh';

export type MatchEvent =
  // ---------- Cặp bảo vật ----------
  /**
   * Đầu ván (trước DeckShuffled): 3 cặp của mọi ghế, mỗi ghế theo thứ tự Cộng hưởng → Xung khắc mất xu → Xung khắc đi tù; kèm số xu của
   * ván (chỉnh trên trang quản trị) để giao diện ghi "+3" / "−3" (bảng kích hoạt luôn ghi mức phạt, kể cả khi không đủ xu).
   */
  | { type: 'PairsDealt'; resonanceCoins: number; conflictCoins: number; pairs: PairInfo[] }
  /**
   * Một ghế vừa nhận món thứ hai của một cặp (kể cả gom lại sau khi mất). Phát sau sự kiện nhận bảo vật (RelicChanged / RelicRollResult /
   * dòng bảng tin của thẻ), TRƯỚC CoinsChanged / StatusChanged do cặp gây ra. coins = số xu THỰC SỰ cộng (+) hoặc trừ (−); đi tù = 0.
   */
  | { type: 'PairTriggered'; player: number; kind: PairKind; a: number; b: number; coins: number }
  // ---------- Chồng bài ----------
  /** initial = lúc mở ván; false = hết chồng rút, xáo chồng bỏ lên. */
  | { type: 'DeckShuffled'; initial: boolean; top: DeckTop; drawCount: number }
  | { type: 'DeckScripted'; top: DeckTop; drawCount: number }
  | { type: 'CardDrawn'; cardId: string; top: DeckTop; drawCount: number }
  /** Chợ đen bốc thêm — rút im lặng. */
  | { type: 'ExtraCardDrawn'; cardId: string; top: DeckTop; drawCount: number }
  | { type: 'CardDiscarded'; cardId: string; silent: boolean; top: DeckTop; drawCount: number }
  | { type: 'DrawFailed' }
  | { type: 'DeckExhausted' }
  // ---------- Vòng / lượt ----------
  | { type: 'RoundStarted'; round: number }
  | { type: 'TurnStarted'; player: number; round: number }
  | { type: 'TurnEnded'; player: number }
  | { type: 'TurnSkippedJail'; player: number }
  | { type: 'GameWon'; player: number }
  // ---------- Trạng thái người chơi ----------
  | { type: 'CoinsChanged'; player: number; total: number; delta: number }
  | { type: 'RelicChanged'; player: number; relic: number; gained: boolean }
  | { type: 'StatusChanged'; player: number; status: PlayerStatus }
  | { type: 'JailReleased'; player: number; status: PlayerStatus }
  | { type: 'IncomeFrozenApplied'; player: number; status: PlayerStatus }
  | { type: 'IncomeBuffExpired'; player: number; perRound: number; status: PlayerStatus }
  /** Cướp kho bạc: báo TRƯỚC hai RelicChanged. */
  | { type: 'RelicStolen'; from: number; to: number; relic: number }
  // ---------- Đấu giá ----------
  | { type: 'AuctionStarted'; cardId: string; startBid: number; firstBidder: number }
  | { type: 'BidderTurn'; player: number; currentBid: number; minBid: number; highest: number }
  | { type: 'BidPlaced'; player: number; amount: number }
  /** timeout = hết giờ suy nghĩ nên bị bỏ cuộc hộ. */
  | { type: 'Passed'; player: number; timeout: boolean }
  | { type: 'AuctionWon'; player: number; cardId: string; price: number }
  | { type: 'AuctionCancelled'; cardId: string }
  // ---------- Giải thẻ ----------
  /** nested = lá Chợ đen bốc thêm, giải lồng bên trong lá Chợ đen. */
  | { type: 'ResolveStarted'; player: number; cardId: string; price: number; nested: boolean }
  | { type: 'ResolveFinished'; player: number; cardId: string; nested: boolean }
  | { type: 'OfferAnswered'; player: number; cardId: string; buy: boolean }
  // ---------- Xúc xắc / đồng xu ----------
  | { type: 'RelicRollsStarted'; player: number; count: number }
  | { type: 'RelicRollsFinished'; player: number }
  | { type: 'DiceRolled'; player: number; value: number; purpose: RollPurpose; context: string }
  | { type: 'RelicRollResult'; player: number; value: number; isNew: boolean }
  | { type: 'CoinFlipped'; player: number; side: CoinSide; context: string }
  // ---------- Minigame ----------
  /** Bên C# trường này tên `type` — trùng khoá phân biệt sự kiện, nên trong JSON (và ở đây) đổi thành `minigameType`. */
  | { type: 'MinigameStarted'; cardId: string; minigameType: MinigameType }
  | { type: 'MinigameFinished'; cardId: string }
  // ---------- Nhịp + bảng tin ----------
  /** Nhịp nghỉ cố ý giữa các bước của một lá bài (giây) — chỉ để hiển thị. */
  | { type: 'Beat'; seconds: number }
  /** actor / target = id ghế (-1 = không có); a, b = số đi kèm; cardId = thẻ nhắc tới. */
  | { type: 'Notice'; code: NoticeCode; actor: number; target: number; a: number; b: number; cardId: string | null };

export type MatchEventType = MatchEvent['type'];
