// Bản TypeScript của Assets/Scripts/Enums/GameEnums.cs (chỉ các enum lõi luật dùng).
// Enum viết bằng chuỗi đúng tên C# — ván mẫu (Server/golden) ghi enum bằng tên, nên so khớp trực tiếp.
// GIÁ TRỊ MẶC ĐỊNH của enum C# là phần tử ĐẦU TIÊN — chỗ nào C# để mặc định thì TS ghi đúng phần tử đó.

export type CardType = 'Artifact' | 'Opportunity' | 'Mystery' | 'Minigame';

export type EffectTargetType = 'Self' | 'SingleOpponent' | 'AllOpponents' | 'AllPlayers';

export type CardActionType =
  // Artifact / Dice
  | 'RollDiceForRelic'
  | 'ChooseAnyRelic'
  | 'DestroyTargetRelicByDice'
  | 'StealTargetRelicByDice'
  | 'DestroyTargetRelicAny'
  | 'DestroyAllOpponentsRelic'
  | 'SelfDestroyRelicByDice'
  // Economy
  | 'GainCoinsFromBank'
  | 'GainCoinsEqualDiceRoll'
  | 'StealCoinsFromTarget'
  | 'PenaltyCoinsPaidPlusExtra'
  | 'StealCoinsFromAll'
  | 'CapitalRaise'
  | 'DistributeCoinsToAll'
  | 'TransferAuctionCostToTarget'
  | 'InvestCard'
  // Status & Buffs
  | 'SendTargetToJail'
  | 'SendSelfToJail'
  | 'AddIncomeBuff'
  | 'FreezeIncomeNextRound'
  // Special
  | 'DrawExtraCardExclusive'
  | 'CoinFlipFortune'
  | 'ExecuteMinigame';

export type MinigameType =
  | 'None'
  | 'SoGiDay'
  | 'SoBeThuongTo'
  | 'TaiPhuVoBien'
  | 'SapHayNgua'
  | 'SaoKe'
  | 'ConSoMayMan'
  | 'RanhGioiDinhMenh';

/** Heads = Sấp, Tails = Ngửa. */
export type CoinSide = 'Heads' | 'Tails';
